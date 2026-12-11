using System.Text.Json;
using Api.Data;
using Api.Domain;

namespace Api.Services;

/// <summary>Canonical action codes. Free text elsewhere would fragment the filter options.</summary>
public static class AuditActions
{
    public const string Login = "login";
    public const string LoginFailed = "login_failed";
    public const string Logout = "logout";
    public const string RecordCreate = "record_create";
    public const string RecordUpdate = "record_update";
    public const string RecordDelete = "record_delete";
    public const string RecordTransfer = "record_transfer";
    public const string UserCreate = "user_create";
    public const string UserUpdate = "user_update";
    public const string UserDelete = "user_delete";
    // The UPS register is its own table, not a dynamic entity, so its events are their own class
    // rather than record_* with a different target.
    public const string UpsCreate = "ups_create";
    public const string UpsUpdate = "ups_update";
    public const string UpsDelete = "ups_delete";
    // The SATO printer register is its own table like the UPS register, so its events are their own class.
    public const string PrinterCreate = "sato_printer_create";
    public const string PrinterUpdate = "sato_printer_update";
    public const string PrinterDelete = "sato_printer_delete";
    // Floor plans and their markers. Deleting is a soft delete, so these entries are the record of
    // what a plan held at the moment it was taken off the page.
    public const string FloorCreate = "ap_floor_create";
    public const string FloorUpdate = "ap_floor_update";
    public const string FloorDelete = "ap_floor_delete";
    public const string FloorRestore = "ap_floor_restore";
    public const string FloorPurge = "ap_floor_purge";
    public const string PointAdd = "ap_point_add";
    public const string PointUpdate = "ap_point_update";
    public const string PointDelete = "ap_point_delete";
    public const string PointRestore = "ap_point_restore";
}

/// <summary>
/// Writes audit rows. Every mutating endpoint calls this AFTER the work succeeds, so the
/// trail contains events that really happened rather than attempts that were rolled back.
///
/// Deliberately NOT a middleware: a middleware sees every request including the ones the UI
/// makes speculatively (a search keystroke is a GET, an autosave retry is a POST that fails),
/// and it cannot tell whether a 400 was a validation error the user corrected or a rejection
/// worth recording. Recording at the call site is the only place that knows both.
/// </summary>
public class AuditService
{
    private readonly AppDbContext _db;
    private readonly IHttpContextAccessor _http;

    public AuditService(AppDbContext db, IHttpContextAccessor http)
    {
        _db = db;
        _http = http;
    }

    public async Task LogAsync(
        string action,
        string target,
        string summary,
        string? username = null,
        int? userId = null,
        string? targetId = null,
        object? details = null,
        bool success = true,
        string? ip = null)
    {
        _db.AuditEntries.Add(new AuditEntry
        {
            CreatedAt = DateTime.UtcNow,
            Username = string.IsNullOrWhiteSpace(username) ? "anonymous" : username!,
            UserId = userId,
            Action = action,
            Target = target,
            TargetId = targetId,
            Summary = summary,
            DetailsJson = details is null ? null : JsonSerializer.Serialize(details),
            Success = success,
            // Callers that know the address (the auth endpoints, which run before the ambient
            // context is meaningful) pass it; everything else inherits the current connection,
            // which is why "Source" used to be a dash on every record entry.
            IpAddress = ip ?? _http.HttpContext?.Connection.RemoteIpAddress?.ToString()
        });
        await _db.SaveChangesAsync();
    }
}