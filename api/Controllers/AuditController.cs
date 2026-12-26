using Api.Contracts;
using Api.Data;
using Api.Domain;
using Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Api.Controllers;

/// <summary>
/// Read-only audit trail. Admin only, like User Management: the trail records who did what
/// across the whole app, so a non-admin reading it would be reading everyone else's activity.
///
/// Deliberately has NO write, update or delete endpoint. The trail is written by the
/// endpoints that actually did the work (AuditService.LogAsync at each call site), so a
/// route here that could remove a row would defeat the purpose of having one.
/// </summary>
[ApiController]
[Route("api/audit")]
// Iteration 3a: audit_log is a normal view-permission key (checkbox-manageable); read-only page, no write concept.
    [RequirePermission(PermissionKeys.AuditLog)]
public class AuditController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly DynamicRecordService _svc;
    public AuditController(AppDbContext db, DynamicRecordService svc) { _db = db; _svc = svc; }

    /// <summary>
    /// Paginated, newest first.
    ///
    /// `from`/`to` are inclusive-lower / exclusive-upper DateTimes sent by the client in
    /// local time and converted server-side to UTC here, so a day boundary in the UI lands on
    /// the same instant regardless of which zone the browser is in.
    /// </summary>
    /// <summary>
    /// The record behind a create / update / delete entry, read straight from the row itself.
    ///
    /// The trail stores the entity NAME and the record id, never the values - that is deliberate,
    /// so the trail stays a record of who did what rather than a second copy of the register. This
    /// endpoint does not change that: it reads the values from the record that still exists, at the
    /// moment the admin opens the entry, and returns null when there is nothing to show (not one of
    /// those three actions, no id, entity gone, or the row was purged).
    /// </summary>
    [HttpGet("{id:long}/record")]
    public async Task<ActionResult<AuditRecordDto?>> Record(long id)
    {
        var entry = await _db.AuditEntries.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id);
        if (entry is null) return NotFound();

        // A transfer's TargetId is the record that was archived, which is exactly the row that
        // still carries the device's identity (model, serial) - so it is readable here too.
        var actedOnRecord = entry.Action is AuditActions.RecordCreate
            or AuditActions.RecordUpdate
            or AuditActions.RecordDelete
            or AuditActions.RecordTransfer;
        if (!actedOnRecord) return Ok((AuditRecordDto?)null);
        if (!long.TryParse(entry.TargetId, out var recordId)) return Ok((AuditRecordDto?)null);

        // The trail carries the display name ("PC Ledger"), which is what a person reads back;
        // resolve it to the entity the record actually belongs to.
        var entity = await _db.Entities.AsNoTracking()
            .FirstOrDefaultAsync(e => e.Name == entry.Target || e.Slug == entry.Target);
        if (entity is null) return Ok((AuditRecordDto?)null);

        return await _svc.GetRecordAsync(entity.Id, recordId);
    }

    [HttpGet]
    public async Task<ActionResult<AuditPage>> List(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        [FromQuery] string? search = null,
        [FromQuery] string? action = null,
        [FromQuery] string? username = null,
        [FromQuery] DateTime? from = null,
        [FromQuery] DateTime? to = null)
    {
        page = page < 1 ? 1 : page;
        pageSize = Math.Clamp(pageSize, 1, 200);

        var q = _db.AuditEntries.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(username))
        {
            var u = username.Trim();
            q = q.Where(a => a.Username == u);
        }

        if (!string.IsNullOrWhiteSpace(action))
        {
            var act = action.Trim();
            q = q.Where(a => a.Action == act);
        }

        // Compare in UTC: CreatedAt is stored UTC, and sending local DateTimes straight into
        // the query would silently shift every timestamp by the client's offset.
        if (from.HasValue) q = q.Where(a => a.CreatedAt >= from.Value.ToUniversalTime());
        if (to.HasValue) q = q.Where(a => a.CreatedAt < to.Value.ToUniversalTime());

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();

            // Record create/update/delete/transfer summaries carry only "#id in {target}"
            // and their details hold field NAMES, never values - so searching a trail
            // entry by a device serial (or any other field value) matched nothing.
            // Resolve the term against the records' own searchable text values (the same
            // fields register search uses) and match those records' audit rows by
            // TargetId. Records are soft-deleted, so entries for deleted records still
            // resolve here.
            var textFieldIds = await _db.Fields.AsNoTracking()
                .Where(f => f.IsSearchable && (f.Type == FieldType.Text || f.Type == FieldType.TextArea || f.Type == FieldType.Email))
                .Select(f => f.Id)
                .ToListAsync();
            var matchingIds = textFieldIds.Count == 0
                ? new List<string>()
                : (await _db.RecordValues.AsNoTracking()
                    .Where(v => textFieldIds.Contains(v.FieldId) && v.TextValue != null && v.TextValue.Contains(term))
                    .Select(v => v.RecordId)
                    .Distinct()
                    .ToListAsync()).Select(id => id.ToString()).ToList();

            q = q.Where(a => a.Summary.Contains(term) || a.Target.Contains(term) || a.Username.Contains(term)
                || a.DetailsJson.Contains(term)
                || ((a.Action == AuditActions.RecordCreate || a.Action == AuditActions.RecordUpdate
                     || a.Action == AuditActions.RecordDelete || a.Action == AuditActions.RecordTransfer)
                    && matchingIds.Contains(a.TargetId)));
        }

        var total = await q.CountAsync();
        var rows = await q.OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id)
                          .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        // Aggregates are computed over the FILTERED set, so the summary cards describe what
        // the user is currently looking at rather than the whole table.
        //
        // Four separate CountAsync calls rather than one `GroupBy(_ => 1)` with conditional
        // aggregates inside. The grouped form is what EF Core translates worst when the query
        // already carries optional Where clauses — it produced a 500 on this endpoint with no
        // usable message. Each of these is a plain COUNT with the same predicate, which EF
        // always translates correctly, and on an indexed table four of them cost less than the
        // row materialisation above.
        var loginCount = await q.CountAsync(a => a.Action == AuditActions.Login || a.Action == AuditActions.LoginFailed);
        var failedCount = await q.CountAsync(a => !a.Success);
        var deleteCount = await q.CountAsync(a => a.Action == AuditActions.RecordDelete || a.Action == AuditActions.UserDelete);

        // Actor breakdown.
        //
        // The projection MUST be an anonymous type, not `new AuditActor(...)`. Projecting a
        // positional record makes EF fall back to client evaluation of `g.Count()` — it emits
        // `g.AsQueryable().Count()` and then throws "could not be translated", which is the 500
        // this endpoint was returning. An anonymous type is a shape EF recognises, so the whole
        // thing stays server-side as `SELECT Username, COUNT(*) ... GROUP BY Username`.
        // The mapping to AuditActor then happens in memory over at most a handful of rows.
        var actorRows = await q.GroupBy(a => a.Username)
            .Select(g => new { Username = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ToListAsync();
        // Deleted users are hard-deleted from Users, so their usernames live on only in
        // historical trail rows. They must not be offered as filter choices: an actor
        // with no live AppUser row is dropped from the list (deactivated-but-existing
        // users still appear - they were not deleted).
        var liveUsernames = new HashSet<string>(
            await _db.Users.AsNoTracking().Select(u => u.Username).ToListAsync(),
            StringComparer.OrdinalIgnoreCase);
        var actors = actorRows
            .Where(x => liveUsernames.Contains(x.Username))
            .Select(x => new AuditActor(x.Username, x.Count))
            .ToList();

        return Ok(new AuditPage(
            page,
            pageSize,
            total,
            rows.Select(a => new AuditDto(
                a.Id, a.CreatedAt, a.Username, a.UserId, a.Action, a.Target, a.TargetId,
                a.Summary, a.Success, a.IpAddress, a.DetailsJson)).ToList(),
            new AuditStats(total, loginCount, failedCount, deleteCount, actors)));
    }
}