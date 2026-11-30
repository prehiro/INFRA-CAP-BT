using System.Globalization;
using Api.Contracts;
using Api.Data;
using Api.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Api.Services;

public class RecordValidationException : Exception
{
    public Dictionary<string, string> Errors { get; }
    public RecordValidationException(Dictionary<string, string> errors) : base("Validation failed")
        => Errors = errors;
}

public class NotFoundException : Exception
{
    public NotFoundException(string msg) : base(msg) { }
}

/// <summary>
/// Metadata-driven CRUD engine. All dynamic entities share the Record/RecordValue tables,
/// so a new master-data or transaction type is created at runtime with zero code changes.
/// </summary>
public class DynamicRecordService
{
    private readonly AppDbContext _db;
    private readonly ISequentialNumberProvider? _numbers;
    public DynamicRecordService(AppDbContext db, ISequentialNumberProvider? numbers = null)
    {
        _db = db;
        _numbers = numbers;
    }

    // ---------- metadata ----------

    public async Task<DynamicEntity> GetEntityAsync(int id)
    {
        var e = await _db.Entities.Include(x => x.Fields).FirstOrDefaultAsync(x => x.Id == id)
            ?? throw new NotFoundException($"Entity {id} not found");
        return e;
    }

    public async Task<DynamicEntity> GetEntityBySlugAsync(string slug)
    {
        var e = await _db.Entities.Include(x => x.Fields).FirstOrDefaultAsync(x => x.Slug == slug)
            ?? throw new NotFoundException($"Entity '{slug}' not found");
        return e;
    }

    public async Task<List<EntityDto>> ListEntitiesAsync(bool activeOnly = true)
    {
        var q = _db.Entities
            .Include(e => e.Fields)
            .AsQueryable();
        if (activeOnly) q = q.Where(e => e.IsActive);
        var list = await q.OrderBy(e => e.SortOrder).ThenBy(e => e.Name).ToListAsync();
        var counts = await _db.Records.Where(r => !r.IsDeleted)
            .GroupBy(r => r.EntityId)
            .Select(g => new { EntityId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.EntityId, x => x.Count);
        return list.Select(e => ToEntityDto(e, counts.GetValueOrDefault(e.Id))).ToList();
    }

    public static EntityDto ToEntityDto(DynamicEntity e, int recordCount) => new(
        e.Id, e.Name, e.Slug, e.Description ?? "", e.Kind.ToString(),
        e.DisplayField, e.IsSystem, e.IsActive, e.SortOrder, recordCount,
        e.Fields.OrderBy(f => f.SortOrder).Select(ToFieldDto).ToList());

    public static FieldDto ToFieldDto(DynamicField f) => new(
        f.Id, f.Name, f.Label, f.Type.ToString(), f.IsRequired, f.IsUnique,
        f.IsSearchable, f.IsVisible, f.SortOrder, f.MaxLength,
        f.DefaultValue, f.OptionsJson, f.LookupEntityId, f.LookupDisplayField);

    // ---------- records ----------

    public async Task<RecordPage> ListAsync(
        int entityId, int page, int pageSize,
        string? search = null, int? lookupFieldId = null, long? lookupValue = null,
        string? sortField = null, bool sortDesc = false)
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize < 1 ? 20 : Math.Clamp(pageSize, 1, 500);

        var entity = await GetEntityAsync(entityId);
        var total = await _db.Records.CountAsync(r => r.EntityId == entityId && !r.IsDeleted);

        var q = _db.Records
            .Include(r => r.Values)
            .Where(r => r.EntityId == entityId && !r.IsDeleted);

        if (lookupFieldId.HasValue && lookupValue.HasValue)
            q = q.Where(r => r.Values.Any(v => v.FieldId == lookupFieldId && v.LookupValue == lookupValue));

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            var searchable = entity.Fields.Where(f => f.IsSearchable).ToList();
            var textFieldIds = searchable.Where(f => f.Type is FieldType.Text or FieldType.TextArea or FieldType.Email)
                                            .Select(f => f.Id).ToList();

            // Matching target record ids for lookup fields, so search also covers resolved display labels.
            var lookupHits = new List<long>();
            foreach (var lf in searchable.Where(f => f.Type == FieldType.Lookup && f.LookupEntityId.HasValue))
            {
                var targetEntityId = lf.LookupEntityId!.Value;
                var targetDisplay = lf.LookupDisplayField;
                if (targetDisplay is null) continue;

                var target = await _db.Entities.AsNoTracking().FirstOrDefaultAsync(e => e.Id == targetEntityId);
                if (target is null) continue;
                var targetField = await _db.Fields.AsNoTracking().FirstOrDefaultAsync(f => f.EntityId == targetEntityId && f.Name == targetDisplay);
                if (targetField is null) continue;

                var ids = await _db.RecordValues
                    .Where(v => v.FieldId == targetField.Id && v.TextValue != null && v.TextValue.Contains(term))
                    .Select(v => v.RecordId)
                    .ToListAsync();
                if (ids.Count > 0) lookupHits.AddRange(ids);
            }

            q = q.Where(r =>
                (textFieldIds.Count > 0 && r.Values.Any(v => textFieldIds.Contains(v.FieldId) && v.TextValue != null && v.TextValue.Contains(term)))
                || r.Values.Any(v => v.LookupValue != null && lookupHits.Contains(v.LookupValue.Value))
                || r.CreatedBy.Contains(term));
        }

        // Sorting on a dynamic column is done in memory after materialising the page;
        // for correctness on large sets a dedicated projection should replace this.
        if (string.IsNullOrWhiteSpace(sortField))
            q = q.OrderByDescending(r => r.Id);
        else
            q = q.OrderBy(r => r.Id);

        var rows = await q.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        if (!string.IsNullOrWhiteSpace(sortField))
            rows = SortRows(rows, entity, sortField, sortDesc);

        var items = await ToDtoListAsync(entity, rows);
        return new RecordPage(page, pageSize, total, items);
    }

    private static List<Record> SortRows(List<Record> rows, DynamicEntity entity, string sortField, bool desc)
    {
        var field = entity.Fields.FirstOrDefault(f => f.Name == sortField);
        if (field is null) return rows;
        Comparison<Record> cmp = (a, b) =>
        {
            var av = a.Values.FirstOrDefault(v => v.FieldId == field.Id);
            var bv = b.Values.FirstOrDefault(v => v.FieldId == field.Id);
            int c = field.Type switch
            {
                FieldType.Number or FieldType.Decimal =>
                    Nullable.Compare(av?.NumberValue, bv?.NumberValue),
                FieldType.Date => Nullable.Compare(av?.DateValue, bv?.DateValue),
                FieldType.Boolean => Nullable.Compare(av?.BoolValue, bv?.BoolValue),
                FieldType.Lookup => Nullable.Compare(av?.LookupValue, bv?.LookupValue),
                _ => string.Compare(av?.TextValue ?? "", bv?.TextValue ?? "", StringComparison.OrdinalIgnoreCase),
            };
            return c;
        };
        rows.Sort(cmp);
        if (desc) rows.Reverse();
        return rows;
    }

    public async Task<RecordDto> GetAsync(int entityId, long recordId)
    {
        var entity = await GetEntityAsync(entityId);
        var rec = await _db.Records.Include(r => r.Values)
            .FirstOrDefaultAsync(r => r.Id == recordId && r.EntityId == entityId && !r.IsDeleted)
            ?? throw new NotFoundException($"Record {recordId} not found");
        var list = await ToDtoListAsync(entity, new List<Record> { rec });
        return list[0];
    }

    /// <summary>
    /// Reads one record whether or not it is soft-deleted, for the audit trail's record view.
    /// Every other read path filters <c>!IsDeleted</c>, which is exactly why a deleted row cannot
    /// be reached from the register - this is the one door, and it opens on a record the caller
    /// already knows the id of (the trail stored it), not on a search.
    /// </summary>
    public async Task<AuditRecordDto?> GetRecordAsync(int entityId, long recordId)
    {
        var entity = await GetEntityAsync(entityId);
        var rec = await _db.Records.AsNoTracking().Include(r => r.Values)
            .FirstOrDefaultAsync(r => r.Id == recordId && r.EntityId == entityId);
        if (rec is null) return null;

        var dto = (await ToDtoListAsync(entity, new List<Record> { rec }))[0];

        var fields = entity.Fields
            .OrderBy(f => f.SortOrder)
            .Select(f => new AuditFieldDto(f.Name, f.Label, (int)f.Type, DisplayValue(f, dto.Values)))
            .ToList();

        return new AuditRecordDto(rec.Id, entity.Name, entity.Slug, rec.IsDeleted,
            rec.CreatedAt, rec.CreatedBy, rec.UpdatedAt, rec.UpdatedBy,
            dto.Display, fields);
    }

    /// <summary>Value of one field as a display string; dates stay ISO so the client localises them.</summary>
    private static string? DisplayValue(DynamicField f, Dictionary<string, object?> values)
    {
        if (!values.TryGetValue(f.Name, out var v) || v is null) return null;
        return f.Type switch
        {
            FieldType.Date => ((DateTime)v).ToString("O"),
            FieldType.Boolean => (bool)v ? "true" : "false",
            FieldType.Number or FieldType.Decimal => ((decimal)v).ToString(System.Globalization.CultureInfo.InvariantCulture),
            _ => v.ToString()
        };
    }

    /// <summary>
    /// Injects the sequential NO into the raw input dictionary when the UI omitted it.
    ///
    /// This MUST run BEFORE <see cref="MaterializeAsync"/>, because MaterializeAsync throws
    /// immediately for any missing REQUIRED field (see its `if (!has)` branch), so a
    /// post-materialize fix-up never gets a chance to run — that was the original bug:
    /// saving without a NO returned 400 "NO wajib diisi" even with the auto-number code in
    /// place. Working on the input dictionary means the value flows through the normal
    /// materialize/validate path unchanged, including the unique check.
    ///
    /// The CCTV Log Book's `nomor` field is required+unique in the database but its column
    /// was hidden from the table and the form on 2026-10-02.
    /// </summary>
    private async Task InjectAutoNumberAsync(DynamicEntity entity, Dictionary<string, object?> input)
    {
        if (_numbers is null) return;

        var noField = entity.Fields.FirstOrDefault(f => f.Name == LogbookNumberService.NO_FIELD);
        if (noField is null) return;

        input ??= new Dictionary<string, object?>();

        // Only fill when absent OR blank. Look ONLY at the NO field: an earlier version
        // bailed out when ANY value was non-empty, which was almost always true
        // (Department "ISD", PIC name, ...) so the auto-number never fired.
        bool has = input.TryGetValue(noField.Name, out var raw);
        if (!has) has = input.TryGetValue(noField.Id.ToString(), out raw);
        if (has && !string.IsNullOrWhiteSpace(raw?.ToString())) return;

        var (handled, next) = await _numbers.TryNextAsync(entity.Slug, null, default);
        if (!handled) return;

        input[noField.Name] = next;
    }

    private static void ValidateDispositionInput(DynamicEntity entity, Dictionary<string, object?> input)
    {
        if (entity.Slug == LogbookNumberService.FACTORY_PC_SLUG)
        {
            var factoryField = entity.Fields.FirstOrDefault(f => f.Name == "status");
            if (!input.TryGetValue("status", out var factoryStatusRaw)
                && (factoryField is null || !input.TryGetValue(factoryField.Id.ToString(), out factoryStatusRaw))) return;
            if (factoryStatusRaw?.ToString()?.Trim() is "Standby" or "Plan Dispose" or "Domain PC")
                throw new RecordValidationException(new()
                {
                    ["status"] = "Use the PC Ledger transfer endpoint to move a Factory PC."
                });
            return;
        }
        if (entity.Slug != LogbookNumberService.PC_LEDGER_SLUG) return;
        var field = entity.Fields.FirstOrDefault(f => f.Name == "asset_status");
        if (!input.TryGetValue("asset_status", out var raw)
            && (field is null || !input.TryGetValue(field.Id.ToString(), out raw))) return;
        var status = raw?.ToString()?.Trim() ?? "";
        if (status is "" or "Standby" or "Plan Dispose") return;
        throw new RecordValidationException(new()
        {
            ["asset_status"] = status == "Convert Factory PC"
                ? "Use the Factory PC conversion endpoint to move this record."
                : "Choose Standby, Plan Dispose, or clear the status."
        });
    }

    public async Task<RecordDto> CreateAsync(int entityId, SaveRecordRequest req, string username)
    {
        var entity = await GetEntityAsync(entityId);

        // Copy into a mutable dictionary: SaveRecordRequest.Values is init-only, so the
        // auto-number has to be injected into a local copy and passed down explicitly.
        var input = req.Values is null
            ? new Dictionary<string, object?>()
            : new Dictionary<string, object?>(req.Values);
        ValidateDispositionInput(entity, input);
        await InjectAutoNumberAsync(entity, input);
        await using var serialTransaction = await LockChangedSerialAsync(entity, input);

        var values = await MaterializeAsync(entity, input);
        await ValidateAsync(entity, values, null);

        var rec = new Record
        {
            EntityId = entityId,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = username
        };
        foreach (var v in values) rec.Values.Add(v);

        _db.Records.Add(rec);
        await _db.SaveChangesAsync();

        var dto = (await ToDtoListAsync(entity, new List<Record> { rec }))[0];
        if (serialTransaction is not null) await serialTransaction.CommitAsync();
        return dto;
    }

    /// <summary>
    /// Saves an edit and reports WHICH fields actually changed.
    ///
    /// The UI sends the whole record on save, so "the fields in the payload" is every field - an
    /// audit entry built from that says nothing. The comparison is against the stored values before
    /// they are overwritten, which is the only honest answer to "what did this edit touch".
    /// </summary>
    public async Task<(RecordDto Dto, List<string> ChangedFields)> UpdateAsync(int entityId, long recordId, SaveRecordRequest req, string username)
    {
        var entity = await GetEntityAsync(entityId);
        var rec = await _db.Records.Include(r => r.Values)
            .FirstOrDefaultAsync(r => r.Id == recordId && r.EntityId == entityId && !r.IsDeleted)
            ?? throw new NotFoundException($"Record {recordId} not found");

        // Same auto-number handling as CreateAsync, but DIFFERENT intent: on create we
        // generate the next number, on edit we must PRESERVE the one the row already has.
        // MaterializeAsync throws on any missing required field, so an edit from the UI
        // (which no longer sends `nomor`) would 400 without this.
        //
        // The value is read from the stored RecordValue, NOT regenerated — generating here
        // would renumber the row on every save and break the printed logbook.
        // Copy to a mutable dictionary because SaveRecordRequest.Values is init-only.
        var input = req.Values is null
            ? new Dictionary<string, object?>()
            : new Dictionary<string, object?>(req.Values);
        ValidateDispositionInput(entity, input);

        var noField = entity.Fields.FirstOrDefault(f => f.Name == LogbookNumberService.NO_FIELD);
        if (noField is not null)
        {
            bool present = input.TryGetValue(noField.Name, out _)
                          || input.TryGetValue(noField.Id.ToString(), out _);
            if (!present)
            {
                var storedNo = rec.Values.FirstOrDefault(v => v.FieldId == noField.Id)?.TextValue;
                if (!string.IsNullOrWhiteSpace(storedNo))
                {
                    // Keep the existing number.
                    input[noField.Name] = storedNo;
                }
                else
                {
                    // No number stored at all (legacy row): generate one.
                    var (handled, next) = await (_numbers?.TryNextAsync(entity.Slug, null, default)
                                               ?? Task.FromResult((false, "")));
                    if (handled) input[noField.Name] = next;
                }
            }
        }

        // The "before" picture, taken while the stored values are still intact. It is compared as
        // the UI sees it (lookups already resolved to labels, blanks as null) so a round-trip of the
        // same record is not reported as a change.
        var before = (await ToDtoListAsync(entity, new List<Record> { rec }))[0];

        await using var serialTransaction = await LockChangedSerialAsync(entity, input, rec);
        var values = await MaterializeAsync(entity, input);
        await ValidateAsync(entity, values, recordId, rec.Values);

        foreach (var incoming in values)
        {
            var existing = rec.Values.FirstOrDefault(v => v.FieldId == incoming.FieldId);
            if (existing is null)
            {
                incoming.Record = rec;
                incoming.RecordId = rec.Id;
                _db.RecordValues.Add(incoming);
            }
            else
            {
                existing.TextValue = incoming.TextValue;
                existing.NumberValue = incoming.NumberValue;
                existing.DateValue = incoming.DateValue;
                existing.BoolValue = incoming.BoolValue;
                existing.LookupValue = incoming.LookupValue;
            }
        }

        rec.UpdatedAt = DateTime.UtcNow;
        rec.UpdatedBy = username;
        await _db.SaveChangesAsync();

        await _db.Entry(rec).Collection(r => r.Values).LoadAsync();
        var dto = (await ToDtoListAsync(entity, new List<Record> { rec }))[0];
        if (serialTransaction is not null) await serialTransaction.CommitAsync();

        // Diff the two DTOs, not the raw columns: the client only ever sees the DTO shape, so a
        // field whose stored id and incoming label resolve to the same text is NOT a change.
        var changed = entity.Fields
            .Where(f => !Equals(before.Values.GetValueOrDefault(f.Name), dto.Values.GetValueOrDefault(f.Name)))
            .Select(f => f.Name)
            .ToList();

        return (dto, changed);
    }

    public async Task DeleteAsync(int entityId, long recordId, string username)
    {
        var rec = await _db.Records.FirstOrDefaultAsync(r => r.Id == recordId && r.EntityId == entityId)
            ?? throw new NotFoundException($"Record {recordId} not found");
        if (rec.IsDeleted) return;
        rec.IsDeleted = true;
        rec.UpdatedAt = DateTime.UtcNow;
        rec.UpdatedBy = username;
        await _db.SaveChangesAsync();
    }

    public async Task<int> BulkDeleteAsync(int entityId, List<long> ids, string username)
    {
        var rows = await _db.Records
            .Where(r => r.EntityId == entityId && ids.Contains(r.Id) && !r.IsDeleted)
            .ToListAsync();
        foreach (var r in rows)
        {
            r.IsDeleted = true;
            r.UpdatedAt = DateTime.UtcNow;
            r.UpdatedBy = username;
        }
        await _db.SaveChangesAsync();
        return rows.Count;
    }

    // ---------- value materialisation / validation ----------

    private async Task<List<RecordValue>> MaterializeAsync(DynamicEntity entity, Dictionary<string, object?> input)
    {
        input ??= new Dictionary<string, object?>();
        var result = new List<RecordValue>();

        foreach (var f in entity.Fields)
        {
            var key = f.Name;
            var has = input.TryGetValue(key, out var raw);
            if (!has)
            {
                // fall back to field id as key
                if (input.TryGetValue(f.Id.ToString(), out raw)) has = true;
            }
            if (!has)
            {
                if (f.IsRequired)
                    throw new RecordValidationException(new Dictionary<string, string> { [f.Name] = $"{f.Label} wajib diisi" });
                continue;
            }

            var rv = new RecordValue { FieldId = f.Id };
            switch (f.Type)
            {
                case FieldType.Text:
                case FieldType.TextArea:
                case FieldType.Email:
                    rv.TextValue = raw?.ToString();
                    if (f.MaxLength is > 0 && rv.TextValue?.Length > f.MaxLength)
                        throw new RecordValidationException(new Dictionary<string, string> { [f.Name] = $"{f.Label} maksimal {f.MaxLength} karakter" });
                    break;

                case FieldType.Number:
                case FieldType.Decimal:
                    if (raw is not null and not "")
                    {
                        if (!TryToDecimal(raw, out var num))
                            throw new RecordValidationException(new Dictionary<string, string> { [f.Name] = $"{f.Label} harus berupa angka" });
                        rv.NumberValue = num;
                    }
                    break;

                case FieldType.Date:
                    if (raw is not null and not "")
                    {
                        if (!TryToDate(raw, out var dt))
                            throw new RecordValidationException(new Dictionary<string, string> { [f.Name] = $"{f.Label} harus berupa tanggal" });
                        rv.DateValue = dt;
                    }
                    break;

                case FieldType.Boolean:
                    rv.BoolValue = raw switch
                    {
                        null => null,
                        bool b => b,
                        string s => s is "1" or "true" or "True" ? true : s is "0" or "false" or "False" ? false : null,
                        int i => i != 0,
                        _ => null
                    };
                    break;

                case FieldType.Lookup:
                    if (raw is not null and not "")
                    {
                        if (!TryToLong(raw, out var lv))
                            throw new RecordValidationException(new Dictionary<string, string> { [f.Name] = $"{f.Label} tidak valid" });
                        if (f.LookupEntityId is int targetId)
                        {
                            var ok = await _db.Records.AnyAsync(r => r.Id == lv && r.EntityId == targetId && !r.IsDeleted);
                            if (!ok)
                                throw new RecordValidationException(new Dictionary<string, string> { [f.Name] = $"{f.Label} tidak ditemukan" });
                        }
                        rv.LookupValue = lv;
                    }
                    break;
            }

            if (f.IsRequired && IsEmpty(rv))
                throw new RecordValidationException(new Dictionary<string, string> { [f.Name] = $"{f.Label} wajib diisi" });

            result.Add(rv);
        }

        return result;
    }

    private static bool IsEmpty(RecordValue v) =>
        string.IsNullOrEmpty(v.TextValue) && v.NumberValue is null && v.DateValue is null
        && v.BoolValue is null && v.LookupValue is null;

    // Only device identity fields may retain a legacy collision on unrelated edits.
    // Other metadata-driven unique fields/entities keep their existing validation policy.
    private static bool IsDeviceIdentityField(string slug, string name) =>
        (slug == "pc_ledger" && name is "japan_hostname" or "computer_sn") ||
        (slug == "factory_pc" && name == "sn");

    private static bool IsCrossRegisterSerial(string slug, string name) =>
        (slug == LogbookNumberService.PC_LEDGER_SLUG && name == "computer_sn") ||
        (slug == LogbookNumberService.FACTORY_PC_SLUG && name == "sn");

    private async Task<IDbContextTransaction?> LockChangedSerialAsync(DynamicEntity entity,
        Dictionary<string, object?> input, Record? existing = null)
    {
        var fieldName = entity.Slug == LogbookNumberService.PC_LEDGER_SLUG ? "computer_sn" :
            entity.Slug == LogbookNumberService.FACTORY_PC_SLUG ? "sn" : null;
        if (fieldName is null || !input.TryGetValue(fieldName, out var raw)) return null;
        var serial = raw?.ToString()?.Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(serial)) return null;
        // SQLite is used only by the isolated CRUD regression suite; production uses SQL Server.
        if (!_db.Database.IsSqlServer()) return null;
        if (existing is not null)
        {
            var fieldId = entity.Fields.First(f => f.Name == fieldName).Id;
            var old = existing.Values.FirstOrDefault(v => v.FieldId == fieldId)?.TextValue?.Trim();
            if (string.Equals(serial, old, StringComparison.OrdinalIgnoreCase)) return null;
        }

        // Serialize check + write across both entity types and all API instances.
        // Conversion reuses its existing transaction instead of committing it here.
        var owner = _db.Database.CurrentTransaction is null
            ? await _db.Database.BeginTransactionAsync() : null;
        try
        {
            await using var cmd = _db.Database.GetDbConnection().CreateCommand();
            cmd.Transaction = _db.Database.CurrentTransaction!.GetDbTransaction();
            cmd.CommandText = "DECLARE @result int; EXEC @result = sp_getapplock " +
                "@Resource = @resource, @LockMode = 'Exclusive', " +
                "@LockOwner = 'Transaction', @LockTimeout = 30000; SELECT @result";
            var parameter = cmd.CreateParameter();
            parameter.ParameterName = "@resource";
            parameter.Value = "INFRA-CAP:device-serial:" + serial;
            cmd.Parameters.Add(parameter);
            if (await cmd.ExecuteScalarAsync() is not int result || result < 0)
                throw new InvalidOperationException("Serial number validation is busy. Please retry.");
            return owner;
        }
        catch
        {
            if (owner is not null) await owner.DisposeAsync();
            throw;
        }
    }

    private async Task<string?> FindSerialConflictAsync(string normalized, long? excludeRecordId)
    {
        // Standby and Dispose are status views of pc_ledger; Factory PC is a separate entity.
        // Read both serial fields by metadata, rather than hard-coding DEV field IDs.
        var fields = await _db.Fields
            .Where(f => (f.Entity!.Slug == LogbookNumberService.PC_LEDGER_SLUG && f.Name == "computer_sn") ||
                        (f.Entity!.Slug == LogbookNumberService.FACTORY_PC_SLUG && f.Name == "sn"))
            .Select(f => new { f.Id, f.EntityId, Slug = f.Entity!.Slug })
            .ToListAsync();
        var serialIds = fields.Select(f => f.Id).ToList();
        if (serialIds.Count == 0) return null;
        var match = await _db.RecordValues
            .Where(v => serialIds.Contains(v.FieldId) && v.TextValue != null &&
                        v.TextValue.Trim().ToUpper() == normalized &&
                        (excludeRecordId == null || v.RecordId != excludeRecordId) &&
                        _db.Records.Any(r => r.Id == v.RecordId && !r.IsDeleted))
            .Select(v => new { v.RecordId, v.FieldId })
            .FirstOrDefaultAsync();
        if (match is null) return null;

        var source = fields.First(f => f.Id == match.FieldId);
        var isFactory = source.Slug == LogbookNumberService.FACTORY_PC_SLUG;
        var statusField = await _db.Fields
            .Where(f => f.EntityId == source.EntityId && f.Name == (isFactory ? "status" : "asset_status"))
            .Select(f => f.Id).FirstOrDefaultAsync();
        var status = statusField == 0 ? null : await _db.RecordValues
            .Where(v => v.RecordId == match.RecordId && v.FieldId == statusField)
            .Select(v => v.TextValue).FirstOrDefaultAsync();
        status = string.IsNullOrWhiteSpace(status) ? "Active" : status.Trim();
        var register = isFactory ? "Factory PC" : status == "Standby" ? "Standby PC" :
            status == "Plan Dispose" ? "Dispose" : "PC Ledger";
        return $"{register} (Status: {status})";
    }

    private async Task ValidateAsync(DynamicEntity entity, List<RecordValue> values, long? excludeRecordId,
        ICollection<RecordValue>? storedValues = null)
    {
        var errors = new Dictionary<string, string>();

        foreach (var f in entity.Fields.Where(x => x.IsUnique || IsDeviceIdentityField(entity.Slug, x.Name)))
        {
            var v = values.FirstOrDefault(x => x.FieldId == f.Id);
            if (v is null) continue;

            if (IsDeviceIdentityField(entity.Slug, f.Name))
            {
                var normalized = (v.TextValue ?? "").Trim().ToUpperInvariant();
                if (normalized.Length == 0) continue; // Requiredness is enforced by MaterializeAsync.
                var stored = storedValues?.FirstOrDefault(x => x.FieldId == f.Id);
                if (excludeRecordId.HasValue && stored is not null &&
                    string.Equals(normalized, (stored.TextValue ?? "").Trim(), StringComparison.OrdinalIgnoreCase))
                    continue;
                if (IsCrossRegisterSerial(entity.Slug, f.Name))
                {
                    var location = await FindSerialConflictAsync(normalized, excludeRecordId);
                    if (location is not null) errors[f.Name] = $"{f.Label} sudah dipakai di {location}";
                    continue;
                }

                var duplicate = await _db.RecordValues.AnyAsync(rv =>
                    rv.FieldId == f.Id && rv.TextValue != null && rv.TextValue.Trim().ToUpper() == normalized &&
                    (excludeRecordId == null || rv.RecordId != excludeRecordId) &&
                    _db.Records.Any(r => r.Id == rv.RecordId && r.EntityId == entity.Id && !r.IsDeleted));
                if (duplicate) errors[f.Name] = $"{f.Label} sudah dipakai";
                continue;
            }

            bool clash = f.Type switch
            {
                FieldType.Text or FieldType.TextArea or FieldType.Email =>
                    v.TextValue != null && await _db.RecordValues.AnyAsync(rv =>
                        rv.FieldId == f.Id && rv.TextValue == v.TextValue &&
                        (excludeRecordId == null || rv.RecordId != excludeRecordId) &&
                        _db.Records.Any(r => r.Id == rv.RecordId && !r.IsDeleted)),

                FieldType.Lookup =>
                    v.LookupValue != null && await _db.RecordValues.AnyAsync(rv =>
                        rv.FieldId == f.Id && rv.LookupValue == v.LookupValue &&
                        (excludeRecordId == null || rv.RecordId != excludeRecordId) &&
                        _db.Records.Any(r => r.Id == rv.RecordId && !r.IsDeleted)),

                _ => false
            };

            if (clash) errors[f.Name] = $"{f.Label} sudah dipakai";
        }

        if (errors.Count > 0) throw new RecordValidationException(errors);
    }

    // ---------- projection ----------

    private async Task<List<RecordDto>> ToDtoListAsync(DynamicEntity entity, List<Record> rows)
    {
        if (rows.Count == 0) return new List<RecordDto>();

        // Batch-resolve every lookup column across the page in one query per target entity.
        var lookupFields = entity.Fields.Where(f => f.Type == FieldType.Lookup && f.LookupEntityId.HasValue).ToList();
        var lookupMaps = new Dictionary<int, Dictionary<long, string>>();

        foreach (var lf in lookupFields)
        {
            var ids = rows.SelectMany(r => r.Values)
                .Where(v => v.FieldId == lf.Id && v.LookupValue != null)
                .Select(v => v.LookupValue!.Value).Distinct().ToList();
            if (ids.Count == 0) { lookupMaps[lf.Id] = new(); continue; }

            var targetId = lf.LookupEntityId!.Value;
            var targetDisplay = lf.LookupDisplayField
                ?? (await _db.Entities.AsNoTracking().Where(e => e.Id == targetId).Select(e => e.DisplayField).FirstOrDefaultAsync());

            var targetEntity = await _db.Entities.AsNoTracking().FirstOrDefaultAsync(e => e.Id == targetId);
            var displayName = targetDisplay ?? targetEntity?.Fields.OrderBy(f => f.SortOrder).FirstOrDefault()?.Name;
            if (displayName is null) { lookupMaps[lf.Id] = new(); continue; }

            var targetField = await _db.Fields.AsNoTracking()
                .FirstOrDefaultAsync(f => f.EntityId == targetId && f.Name == displayName);
            if (targetField is null) { lookupMaps[lf.Id] = new(); continue; }

            var map = new Dictionary<long, string>();
            var targetRecordIds = await _db.RecordValues
                .Where(v => v.FieldId == targetField.Id && ids.Contains(v.RecordId))
                .Select(v => new { v.RecordId, v.TextValue, v.NumberValue })
                .ToListAsync();

            foreach (var t in targetRecordIds)
            {
                map[t.RecordId] = targetField.Type switch
                {
                    FieldType.Number or FieldType.Decimal => t.NumberValue?.ToString() ?? "",
                    _ => t.TextValue ?? ""
                };
            }
            lookupMaps[lf.Id] = map;
        }

        var list = new List<RecordDto>(rows.Count);
        foreach (var r in rows)
        {
            var dict = new Dictionary<string, object?>();
            foreach (var f in entity.Fields)
            {
                var v = r.Values.FirstOrDefault(x => x.FieldId == f.Id);
                dict[f.Name] = f.Type switch
                {
                    FieldType.Text or FieldType.TextArea or FieldType.Email => v?.TextValue,
                    FieldType.Number or FieldType.Decimal => v?.NumberValue,
                    FieldType.Date => v?.DateValue,
                    FieldType.Boolean => v?.BoolValue,
                    FieldType.Lookup => v?.LookupValue == null
                        ? null
                        : (lookupMaps.TryGetValue(f.Id, out var m) && m.TryGetValue(v!.LookupValue!.Value, out var lbl) ? lbl : v.LookupValue.ToString()),
                    _ => null
                };
            }

            var displayField = entity.DisplayField
                ?? entity.Fields.OrderBy(f => f.SortOrder).FirstOrDefault()?.Name;
            var display = displayField != null && dict.TryGetValue(displayField, out var dv) ? dv?.ToString() : null;
            if (string.IsNullOrWhiteSpace(display)) display = $"#{r.Id}";

            list.Add(new RecordDto(r.Id, entity.Id, entity.Slug, r.CreatedAt, r.CreatedBy,
                r.UpdatedAt, r.UpdatedBy, dict, display));
        }

        return list;
    }

    // ---------- distribution (dashboard pie) ----------

    /// <summary>
    /// How many records hold each distinct value of one text field - the PC Ledger's chassis mix,
    /// for example. Exists because the dashboard otherwise has to page through all 453 rows to count
    /// three values; this returns three rows of one column instead. Soft-deleted records are excluded,
    /// and blanks are reported under "(kosong)" rather than dropped, so the pie's total still matches
    /// the entity's record count.
    /// </summary>
    public async Task<object> FieldDistributionAsync(int entityId, string fieldName, string? splitBy = null)
    {
        var entity = await _db.Entities.AsNoTracking().Include(e => e.Fields)
            .FirstOrDefaultAsync(e => e.Id == entityId)
            ?? throw new NotFoundException($"Entity {entityId} tidak ditemukan");

        var field = entity.Fields.FirstOrDefault(f =>
            string.Equals(f.Name, fieldName, StringComparison.OrdinalIgnoreCase));
        if (field is null)
            throw new NotFoundException($"Field '{fieldName}' tidak ada di {entity.Name}");

        var splitField = string.IsNullOrWhiteSpace(splitBy)
            ? null
            : entity.Fields.FirstOrDefault(f => string.Equals(f.Name, splitBy, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(splitBy) && splitField is null)
            throw new NotFoundException($"Field '{splitBy}' tidak ada di {entity.Name}");

        // One pass over the entity's records, pulling just the two columns we need. Counting a
        // cross-tab in SQL would need a self-join per split value; the biggest table here is 453 rows,
        // so reading them is both cheaper to write and easier to check.
        var recordIds = await _db.Records.AsNoTracking()
            .Where(r => r.EntityId == entityId && !r.IsDeleted)
            .Select(r => r.Id)
            .ToListAsync();
        var idSet = recordIds.ToHashSet();

        var primary = await _db.RecordValues.AsNoTracking()
            .Where(rv => rv.FieldId == field.Id && idSet.Contains(rv.RecordId))
            .Select(rv => new { rv.RecordId, rv.TextValue })
            .ToListAsync();

        if (splitField is null)
        {
            var counts = primary
                .Where(x => !string.IsNullOrWhiteSpace(x.TextValue))
                .GroupBy(x => x.TextValue!.Trim())
                .ToDictionary(x => x.Key, x => x.Count());

            var blank = primary.Count(x => string.IsNullOrWhiteSpace(x.TextValue));
            if (blank > 0) counts["(kosong)"] = blank;

            var items = counts
                .Select(kv => new { value = kv.Key, count = kv.Value })
                .OrderByDescending(x => x.count)
                .ToList();

            return new { field = field.Name, label = field.Label, total = items.Sum(x => x.count), items };
        }

        var secondary = await _db.RecordValues.AsNoTracking()
            .Where(rv => rv.FieldId == splitField.Id && idSet.Contains(rv.RecordId))
            .Select(rv => new { rv.RecordId, rv.TextValue })
            .ToListAsync();

        // A record without a row for the split field counts as empty, which is exactly how the
        // register pages read it (an empty asset_status means PC Ledger).
        var splitOf = secondary
            .GroupBy(x => x.RecordId)
            .ToDictionary(g => g.Key, g => Key(g.First().TextValue));

        var buckets = primary
            .GroupBy(x => Key(x.TextValue))
            .Select(g => new
            {
                value = g.Key,
                count = g.Count(),
                split = g
                    .GroupBy(x => splitOf.GetValueOrDefault(x.RecordId, "(kosong)"))
                    .Select(s => new { value = s.Key, count = s.Count() })
                    .OrderByDescending(s => s.count)
                    .ToList()
            })
            .OrderByDescending(x => x.count)
            .ToList();

        return new
        {
            field = field.Name,
            label = field.Label,
            splitBy = splitField.Name,
            splitLabel = splitField.Label,
            total = buckets.Sum(x => x.count),
            items = buckets
        };
    }

    /// <summary>Blank values are reported as "(kosong)" rather than dropped, so totals still add up.</summary>
    private static string Key(string? value) =>
        string.IsNullOrWhiteSpace(value) ? "(kosong)" : value.Trim();

    // ---------- conversion helpers ----------

    private static bool TryToDecimal(object raw, out decimal value)
    {
        value = 0m;
        switch (raw)
        {
            case decimal d: value = d; return true;
            case int i: value = i; return true;
            case long l: value = l; return true;
            case double db: value = (decimal)db; return true;
            case float f: value = (decimal)f; return true;
        }
        var s = raw.ToString();
        if (string.IsNullOrWhiteSpace(s)) { value = 0m; return true; }
        return decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out value);
    }

    private static bool TryToDate(object raw, out DateTime value)
    {
        value = default;
        switch (raw)
        {
            case DateTime dt: value = dt; return true;
            case DateTimeOffset dto: value = dto.DateTime; return true;
        }
        var s = raw.ToString()?.Trim();
        if (string.IsNullOrWhiteSpace(s)) return false;
        if (DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out value)) return true;
        return DateTime.TryParse(s, out value);
    }

    private static bool TryToLong(object raw, out long value)
    {
        value = 0;
        switch (raw)
        {
            case long l: value = l; return true;
            case int i: value = i; return true;
            case decimal d: value = (long)d; return true;
        }
        var s = raw.ToString();
        return long.TryParse(s, out value);
    }
}
