using Api.Contracts;
using Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

/// <summary>
/// Generic record endpoints. One set of routes serves every dynamic entity:
/// the {entityId} route segment selects which metadata-driven entity is addressed.
/// </summary>
[ApiController]
[Route("api/records/{entityId:int}")]
[Authorize]
public class RecordsController : ControllerBase
{
    private readonly DynamicRecordService _svc;
    private readonly DeviceDispositionService _disposition;
        private readonly AuditService _audit;
        public RecordsController(DynamicRecordService svc, DeviceDispositionService disposition, AuditService audit)
        { _svc = svc; _disposition = disposition; _audit = audit; }

    private string Username => User.Identity?.Name ?? "unknown";

    /// <summary>
    /// Iteration 3g: per-entity permission gate. The built-in registers map to their page keys
    /// (pc_ledger / factory_pc / cctv_log / handover_log); any other entity maps to null and stays
    /// open to every authenticated user, preserving its pre-rework behaviour. Reads need the view
    /// claim, writes the ":w" claim; Admin role bypasses everything (see PermissionChecker).
    /// Returns true when the caller must be rejected.
    /// </summary>
    private async Task<bool> DeniedAsync(int entityId, bool write)
    {
        string? slug;
        try
        {
            var e = await _svc.GetEntityAsync(entityId);
            slug = e.Slug;
        }
        catch { return false; } // unknown entity id: let the service produce its own 404
        var key = RecordPermissionMap.KeyFor(slug);
        if (key is null) return false;
        return !User.HasPermission(key, write);
    }

    /// <summary>
    /// Resolve the human name of an entity so the audit row says "CCTV Access Request Log"
    /// rather than "entity 7". Falls back to the raw id if the entity is gone, because a
    /// failed lookup must never stop the real work from being recorded.
    /// </summary>
    private async Task<string> TargetNameAsync(int entityId)
    {
        try
        {
            var e = await _svc.GetEntityAsync(entityId);
            return string.IsNullOrWhiteSpace(e.Name) ? $"Entity {entityId}" : e.Name;
        }
        catch
        {
            return $"Entity {entityId}";
        }
    }

    [HttpGet]
    public async Task<ActionResult<RecordPage>> List(
        [FromRoute] int entityId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null,
        [FromQuery] int? lookupFieldId = null,
        [FromQuery] long? lookupValue = null,
        [FromQuery] string? sort = null,
        [FromQuery] bool desc = false)
    {
        if (await DeniedAsync(entityId, write: false)) return Forbid();
        return Ok(await _svc.ListAsync(entityId, page, pageSize, search, lookupFieldId, lookupValue, sort, desc));
    }

    [HttpGet("distribution")]
    public async Task<ActionResult<object>> Distribution(
        [FromRoute] int entityId,
        [FromQuery] string field,
        [FromQuery] string? splitBy = null)
    {
        // Deliberately NOT claim-gated: this returns aggregate COUNTS only, and the dashboard
        // chassis/model cards read it - every user sees the dashboard (HIRO, 2026-12-26). The
        // row-level reads (List/Get) stay gated by the entity view claim.
        return Ok(await _svc.FieldDistributionAsync(entityId, field, splitBy));
    }

    [HttpGet("{recordId:long}")]
    public async Task<ActionResult<RecordDto>> Get([FromRoute] int entityId, [FromRoute] long recordId)
    {
        if (await DeniedAsync(entityId, write: false)) return Forbid();
        return Ok(await _svc.GetAsync(entityId, recordId));
    }

    [HttpPost]
        public async Task<ActionResult<RecordDto>> Create([FromRoute] int entityId, [FromBody] SaveRecordRequest req)
        {
            if (await DeniedAsync(entityId, write: true)) return Forbid();
            var dto = await _svc.CreateAsync(entityId, req, Username);
            var target = await TargetNameAsync(entityId);
            await _audit.LogAsync(
                AuditActions.RecordCreate, target, $"Created record #{dto.Id} in {target}",
                username: Username, targetId: dto.Id.ToString(),
                // Field NAMES only. Storing the values would put free text and signature data
                // into an append-only table that is read far more freely than the logbooks.
                details: new { fields = dto.Values.Keys.ToArray() });
            return Ok(dto);
        }

        [HttpPut("{recordId:long}")]
        public async Task<ActionResult<RecordDto>> Update(
            [FromRoute] int entityId, [FromRoute] long recordId, [FromBody] SaveRecordRequest req)
        {
            if (await DeniedAsync(entityId, write: true)) return Forbid();
            var (dto, changed) = await _svc.UpdateAsync(entityId, recordId, req, Username);
            var target = await TargetNameAsync(entityId);
            await _audit.LogAsync(
                AuditActions.RecordUpdate, target, $"Updated record #{recordId} in {target}",
                username: Username, targetId: recordId.ToString(),
                // Only what actually moved. The payload carries every field, so logging its keys
                // would make every update look like it rewrote the whole record.
                details: new { fields = changed.ToArray() });
            return Ok(dto);
        }

        [HttpPost("{recordId:long}/convert-factory")]
        public async Task<ActionResult<RecordDto>> ConvertFactory(
            [FromRoute] int entityId, [FromRoute] long recordId, [FromBody] SaveRecordRequest req)
        {
            // A conversion WRITES to the destination entity too (a new Factory record is created),
            // so the caller needs write on both the source register and factory_pc.
            if (await DeniedAsync(entityId, write: true)) return Forbid();
            if (!User.HasPermission(PermissionKeys.FactoryPc, write: true)) return Forbid();
            return Ok(await _disposition.ConvertToFactoryAsync(entityId, recordId, req, Username));
        }

        [HttpPost("{recordId:long}/convert-ledger")]
        public async Task<ActionResult<RecordDto>> ConvertLedger(
            [FromRoute] int entityId, [FromRoute] long recordId, [FromBody] SaveRecordRequest req)
        {
            // Same reasoning: converting back creates a new PC Ledger row.
            if (await DeniedAsync(entityId, write: true)) return Forbid();
            if (!User.HasPermission(PermissionKeys.PcLedger, write: true)) return Forbid();
            return Ok(await _disposition.ConvertToLedgerAsync(entityId, recordId, req, Username));
        }

        [HttpDelete("{recordId:long}")]
        public async Task<IActionResult> Delete([FromRoute] int entityId, [FromRoute] long recordId)
        {
            if (await DeniedAsync(entityId, write: true)) return Forbid();
            // Resolved before the delete so the name is available even if the record had already
            // been soft-deleted and the service's own lookup would have thrown.
            var target = await TargetNameAsync(entityId);
            await _svc.DeleteAsync(entityId, recordId, Username);
            await _audit.LogAsync(
                AuditActions.RecordDelete, target, $"Deleted record #{recordId} from {target}",
                username: Username, targetId: recordId.ToString());
            return NoContent();
        }

    [HttpPost("bulk-delete")]
    public async Task<IActionResult> BulkDelete([FromRoute] int entityId, [FromBody] List<long> ids)
    {
        if (await DeniedAsync(entityId, write: true)) return Forbid();
        var n = await _svc.BulkDeleteAsync(entityId, ids ?? new List<long>(), Username);
        return Ok(new { deleted = n });
    }
}
