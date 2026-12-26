using Api.Data;
using Api.Domain;
using Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Api.Controllers;

public record SatoPrinterInput(string? Model, string? SerialNumber, string? Location, string? Pic, DateTime? LastMaintenanceDate, DateTime? NextMaintenanceDate, string? MaintenanceChecklistJson, string? Remarks = null);

/// <summary>The SATO printer register: list, add, edit, delete.</summary>
[ApiController]
[Route("api/sato-printers")]
[Authorize]
public class SatoPrintersController(AppDbContext db, AuditService audit) : ControllerBase
{
    // Same claim the record endpoints log under; kept local so this controller stays self-contained.
    private string Username => User.Identity?.Name ?? "unknown";

    private const int MaxModelLength = 120;
    private const int MaxSerialLength = 60;
    private const int MaxLocationLength = 160;
    private const int MaxPicLength = 80;
    private const int MaxRemarksLength = 500;

    [RequirePermission(PermissionKeys.Sato)]
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var printers = await db.SatoPrinters
            .AsNoTracking()
            .OrderBy(x => x.Id)
            .Select(x => new { x.Id, x.Model, x.SerialNumber, x.Location, x.Pic, x.Remarks, x.LastMaintenanceDate, x.NextMaintenanceDate, x.MaintenanceChecklistJson, x.CreatedAt })
            .ToListAsync(ct);
        return Ok(printers);
    }

    [RequirePermission(PermissionKeys.Sato)]
    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id, CancellationToken ct)
    {
        var printer = await db.SatoPrinters.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new { x.Id, x.Model, x.SerialNumber, x.Location, x.Pic, x.Remarks, x.LastMaintenanceDate, x.NextMaintenanceDate, x.MaintenanceChecklistJson, x.CreatedAt })
            .SingleOrDefaultAsync(ct);
        return printer is null ? NotFound() : Ok(printer);
    }

    [HttpPost]
    // Iteration 3f: sato key - mutations require the write claim.
    [RequirePermission(PermissionKeys.Sato, RequireWrite = true)]
    public async Task<IActionResult> Create(SatoPrinterInput input, CancellationToken ct)
    {
        var error = await Validate(input, null, ct);
        if (error is not null) return BadRequest(new { message = error });

        var printer = new SatoPrinter
        {
            Model = input.Model!.Trim(),
            SerialNumber = input.SerialNumber!.Trim(),
            Location = input.Location!.Trim(),
            Pic = input.Pic!.Trim(),
            Remarks = (input.Remarks ?? string.Empty).Trim(),
            LastMaintenanceDate = input.LastMaintenanceDate,
            NextMaintenanceDate = input.NextMaintenanceDate,
            MaintenanceChecklistJson = input.MaintenanceChecklistJson
        };
        db.SatoPrinters.Add(printer);
        await db.SaveChangesAsync(ct);
        // The register is a standalone table with a hard delete, so the trail carries the printer's
        // identity in the entry itself - after a delete there is no row left to read it from.
        await audit.LogAsync(
            AuditActions.PrinterCreate, "SATO printer",
            $"Added SATO printer {printer.Model} (S/N {printer.SerialNumber}) to the register",
            username: Username, targetId: printer.Id.ToString(), details: Identity(printer));
        return CreatedAtAction(nameof(Get), new { id = printer.Id }, ToDto(printer));
    }

    [HttpPut("{id:int}")]
    // Iteration 3f: sato key - mutations require the write claim.
    [RequirePermission(PermissionKeys.Sato, RequireWrite = true)]
    public async Task<IActionResult> Update(int id, SatoPrinterInput input, CancellationToken ct)
    {
        var printer = await db.SatoPrinters.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (printer is null) return NotFound(new { message = "SATO printer not found." });

        var error = await Validate(input, id, ct);
        if (error is not null) return BadRequest(new { message = error });

        var before = Identity(printer);
        printer.Model = input.Model!.Trim();
        printer.SerialNumber = input.SerialNumber!.Trim();
        printer.Location = input.Location!.Trim();
        printer.Pic = input.Pic!.Trim();
        // The edit form posts the whole printer, so only overwrite remarks when the field was sent at all
        // (null means "not part of this payload", e.g. the maintenance checklist flow).
        if (input.Remarks is not null) printer.Remarks = input.Remarks.Trim();
        // The edit form does not post maintenance dates; only the checklist flow sends them.
        // Overwriting with null here would erase the maintenance history on every ordinary edit.
        if (input.LastMaintenanceDate.HasValue) printer.LastMaintenanceDate = input.LastMaintenanceDate;
        if (input.NextMaintenanceDate.HasValue) printer.NextMaintenanceDate = input.NextMaintenanceDate;
        // Same rule for the checklist state: the edit form does not post it, only the checklist flow does ("[]" clears it).
        if (input.MaintenanceChecklistJson is not null)
        {
            printer.MaintenanceChecklistJson = input.MaintenanceChecklistJson;
            // An explicitly empty checklist means no maintenance was done: clear the dates too,
            // so the row reads Not Maintained instead of keeping a stale last-maintenance stamp.
            if (input.MaintenanceChecklistJson.Trim() == "[]")
            {
                printer.LastMaintenanceDate = null;
                printer.NextMaintenanceDate = null;
            }
        }
        await db.SaveChangesAsync(ct);

        var after = Identity(printer);
        // Only the fields that actually moved, same rule as the record log: the form posts the
        // whole printer, so "every field" would make every edit look like a rewrite.
        var changed = after
            .Where(kv => !Equals(before.GetValueOrDefault(kv.Key), kv.Value))
            .Select(kv => kv.Key)
            .ToArray();
        // A checklist save lands on this same endpoint, so without this the trail cannot tell a
        // maintenance recording from an ordinary edit - both read "Updated ... in the register"
        // with an empty change list. The maintenance keys moving is what separates them.
        var maintenanceChanged = changed.Intersect(new[] { "lastMaintenanceDate", "nextMaintenanceDate", "maintenanceChecklistJson" }).Any();
        var maintenanceCleared = input.MaintenanceChecklistJson?.Trim() == "[]";
        var summary = maintenanceCleared
            ? $"Cleared maintenance for SATO printer {printer.Model} (S/N {printer.SerialNumber})"
            : maintenanceChanged
                ? $"Recorded maintenance for SATO printer {printer.Model} (S/N {printer.SerialNumber})"
                : $"Updated SATO printer {printer.Model} (S/N {printer.SerialNumber}) in the register";
        await audit.LogAsync(
            AuditActions.PrinterUpdate, "SATO printer",
            summary,
            username: Username, targetId: printer.Id.ToString(),
            details: new
            {
                serialNumber = printer.SerialNumber,
                model = printer.Model,
                location = printer.Location,
                pic = printer.Pic,
                remarks = printer.Remarks,
                lastMaintenanceDate = Stamp(printer.LastMaintenanceDate),
                nextMaintenanceDate = Stamp(printer.NextMaintenanceDate),
                maintenanceChecklistJson = printer.MaintenanceChecklistJson,
                maintenanceTasksDone = CountMaintenanceTasks(printer.MaintenanceChecklistJson),
                changed
            });
        return Ok(ToDto(printer));
    }

    [HttpDelete("{id:int}")]
    // Iteration 3f: sato key - mutations require the write claim.
    [RequirePermission(PermissionKeys.Sato, RequireWrite = true)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var printer = await db.SatoPrinters.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (printer is null) return NotFound(new { message = "SATO printer not found." });
        var identity = Identity(printer);
        db.SatoPrinters.Remove(printer);
        await db.SaveChangesAsync(ct);
        await audit.LogAsync(
            AuditActions.PrinterDelete, "SATO printer",
            $"Removed SATO printer {printer.Model} (S/N {printer.SerialNumber}) from the register",
            username: Username, targetId: id.ToString(), details: identity);
        return NoContent();
    }

    private async Task<string?> Validate(SatoPrinterInput input, int? editingId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(input.Model)) return "Model is required.";
        if (input.Model.Trim().Length > MaxModelLength) return $"Model is too long (maximum {MaxModelLength} characters).";

        if (string.IsNullOrWhiteSpace(input.SerialNumber)) return "Serial number is required.";
        if (input.SerialNumber.Trim().Length > MaxSerialLength) return $"Serial number is too long (maximum {MaxSerialLength} characters).";

        if (string.IsNullOrWhiteSpace(input.Location)) return "Location is required.";
        if (input.Location.Trim().Length > MaxLocationLength) return $"Location is too long (maximum {MaxLocationLength} characters).";

        if (string.IsNullOrWhiteSpace(input.Pic)) return "PIC is required.";
        if (input.Pic.Trim().Length > MaxPicLength) return $"PIC is too long (maximum {MaxPicLength} characters).";

        if (input.Remarks is not null && input.Remarks.Trim().Length > MaxRemarksLength) return $"Remarks is too long (maximum {MaxRemarksLength} characters).";

        if (input.MaintenanceChecklistJson is not null && input.MaintenanceChecklistJson.Length > 500)
            return "Maintenance checklist data is too long.";

        if (!string.IsNullOrWhiteSpace(input.MaintenanceChecklistJson))
        {
            try
            {
                using var doc = System.Text.Json.JsonDocument.Parse(input.MaintenanceChecklistJson);
                if (doc.RootElement.ValueKind != System.Text.Json.JsonValueKind.Array)
                    return "Maintenance checklist data is invalid.";
            }
            catch (System.Text.Json.JsonException)
            {
                return "Maintenance checklist data is invalid.";
            }
        }

        // The serial is the sheet's natural key: two rows for one printer would let an edit silently
        // fork the register, so a duplicate is a friendly refusal rather than a database error.
        var serial = input.SerialNumber.Trim();
        var duplicate = await db.SatoPrinters.AnyAsync(x => x.SerialNumber == serial && x.Id != (editingId ?? 0), ct);
        if (duplicate) return $"Serial number \"{serial}\" is already registered.";

        return null;
    }

    // datetime2 has no zone, so a date re-read from the DB comes back Unspecified while the same
    // instant straight from a request is Utc ("o" then differs by the host offset - the audit
    // dialog showed one maintenance at 22:31 and the rename after it at 15:31). Everything this
    // register stores originates as a browser ISO instant, so Unspecified is read as UTC.
    private static string? Stamp(DateTime? d)
    {
        if (d == null) return null;
        var v = d.Value;
        if (v.Kind == DateTimeKind.Unspecified) v = DateTime.SpecifyKind(v, DateTimeKind.Utc);
        return v.ToString("o");
    }

    /// <summary>The printer's identity as a name/value bag: what the register row said, kept in the
    /// entry so a deleted printer is still identifiable after its row is gone.</summary>
    private static Dictionary<string, string?> Identity(SatoPrinter x) => new()
    {
        ["model"] = x.Model,
        ["serialNumber"] = x.SerialNumber,
        ["location"] = x.Location,
        ["pic"] = x.Pic,
        ["remarks"] = x.Remarks,
        ["lastMaintenanceDate"] = Stamp(x.LastMaintenanceDate),
        ["nextMaintenanceDate"] = Stamp(x.NextMaintenanceDate),
        ["maintenanceChecklistJson"] = x.MaintenanceChecklistJson
    };

    /// <summary>Ticks recorded in a checklist JSON array; anything unparsable counts as none.</summary>
    private static int CountMaintenanceTasks(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return 0;
        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(json);
            return doc.RootElement.ValueKind == System.Text.Json.JsonValueKind.Array
                ? doc.RootElement.EnumerateArray().Count(e => e.ValueKind == System.Text.Json.JsonValueKind.Number)
                : 0;
        }
        catch (System.Text.Json.JsonException)
        {
            return 0;
        }
    }

    private static object ToDto(SatoPrinter x) => new
    {
        x.Id,
        x.Model,
        x.SerialNumber,
        x.Location,
        x.Pic,
        x.Remarks,
        x.LastMaintenanceDate,
        x.NextMaintenanceDate,
        x.MaintenanceChecklistJson,
        x.CreatedAt
    };
}
