using System.Net;
using Api.Data;
using Api.Domain;
using Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Api.Controllers;

public record AccessPointInput(string? Hostname, string? IpAddress, string? Position, double X, double Y, string ApType = "primary", string? BrandModel = null);
public record AccessPointPosition(double X, double Y);

[ApiController]
[Route("api/network/floor-maps")]
[Authorize]
public class NetworkFloorMapsController(AppDbContext db, FloorImageCache imageCache, AuditService audit) : ControllerBase
{
    private const int MaxImageBytes = 8 * 1024 * 1024;
    private string Username => User.Identity?.Name ?? "unknown";

    /// <summary>
    /// The two network pages keep completely separate plans (HIRO, 2026-11-16; the last shared
    /// "both" rows were split into one row per page on 2026-12-08). A plan created on one page is
    /// never listed on the other.
    /// </summary>
    // The dashboard Access Points tile reads this list; dashboard is visible to all users (HIRO).
    [Authorize]
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? scope, CancellationToken ct)
    {
        var query = db.NetworkFloorMaps.AsNoTracking().Where(x => !x.IsDeleted);
        if (ScopeFilter(scope) is { } wanted)
            query = query.Where(x => x.Scope == wanted);
        // One row per plan, already carrying how many access points of each type sit on it. The split is
        // projected here rather than in the browser because it is the question the dashboard card asks
        // ("how many main, how many BCP") and the alternative is one request per floor plan. A BCP unit is
        // standby capacity, not another AP on the same network, so it is counted separately instead of
        // being folded into the total.
        return Ok(await query.OrderBy(x => x.Name).ThenBy(x => x.Id)
            .Select(x => new
            {
                x.Id,
                x.Name,
                x.CreatedAt,
                x.Scope,
                AccessPointCount = x.AccessPoints.Count(a => !a.IsDeleted),
                PrimaryAccessPointCount = x.AccessPoints.Count(a => !a.IsDeleted && a.ApType != "bcp"),
                BcpAccessPointCount = x.AccessPoints.Count(a => !a.IsDeleted && a.ApType == "bcp"),
                RackCount = db.NetworkRacks.Count(r => r.FloorMapId == x.Id)
            })
            .ToListAsync(ct));
    }

    // Only the two page scopes are addressable; anything else means "no filter".
    private static string? ScopeFilter(string? scope) => scope?.Trim().ToLowerInvariant() switch
    {
        "ap" => "ap",
        "rack" => "rack",
        _ => null
    };

    [Authorize]
    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id, CancellationToken ct)
    {
        var floor = await db.NetworkFloorMaps.AsNoTracking().Where(x => x.Id == id && !x.IsDeleted)
            .Select(x => new { x.Id, x.Name, x.CreatedAt, AccessPoints = x.AccessPoints.Where(a => !a.IsDeleted)
                .OrderBy(a => a.Hostname).Select(a => new { a.Id, a.Hostname, a.IpAddress, a.Position, a.ApType, a.X, a.Y, a.BrandModel }).ToList() })
            .SingleOrDefaultAsync(ct);
        return floor is null ? NotFound() : Ok(floor);
    }

    /// <summary>
    /// The plans taken off a page, kept so a delete can be undone. Each row says how many markers
    /// went with it, because that is what a Restore brings back.
    /// </summary>
    [RequirePermission(PermissionKeys.Network)]
    [HttpGet("deleted")]
    public async Task<IActionResult> Deleted([FromQuery] string? scope, CancellationToken ct)
    {
        // Two ways a plan shows up here: it was deleted (from either page), or it simply lives on
        // the other page ("detached") - from here it can be brought over, or permanently deleted.
        var wanted = ScopeFilter(scope);
        var query = db.NetworkFloorMaps.AsNoTracking()
            .Where(x => x.IsDeleted || (wanted != null && x.Scope != wanted));

        var rows = await query.OrderByDescending(x => x.DeletedAt ?? x.CreatedAt)
            .Select(x => new
            {
                x.Id,
                x.Name,
                x.DeletedAt,
                x.Scope,
                Detached = !x.IsDeleted,
                AccessPointCount = x.AccessPoints.Count(a => a.IsDeleted),
                RackCount = db.NetworkRacks.Count(r => r.FloorMapId == x.Id)
            })
            .ToListAsync(ct);
        return Ok(rows);
    }

    /// <summary>Puts a deleted plan - and the markers that went with it - back on its page.</summary>
    [HttpPost("{id:int}/restore")]
    // Iteration 3d: network key - the map pages are viewable with the read claim; every
    // Admin-only action here is a mutation, so they all carry RequireWrite.
    [RequirePermission(PermissionKeys.Network, RequireWrite = true)]
    public async Task<IActionResult> Restore(int id, [FromQuery] string? scope, CancellationToken ct)
    {
        var floor = await db.NetworkFloorMaps.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (floor is null) return NotFound();
        var wanted = ScopeFilter(scope);
        if (!floor.IsDeleted && wanted is not null && floor.Scope == wanted)
            return Ok(new { restored = false, reason = "already on this page" });
        // A live plan belonging to the other page moves here; a deleted plan keeps its own scope
        // and returns to its own page whichever panel restored it.
        if (!floor.IsDeleted && wanted is not null) floor.Scope = wanted;
        floor.IsDeleted = false;
        floor.DeletedAt = null;
        var points = await db.NetworkAccessPoints.Where(p => p.FloorMapId == id && p.IsDeleted).ToListAsync(ct);
        foreach (var p in points)
        {
            p.IsDeleted = false;
            p.DeletedAt = null;
        }
        await db.SaveChangesAsync(ct);
        imageCache.Remove(id); // the plan may have been deleted a while ago; drop any stale entry
        await audit.LogAsync(
            AuditActions.FloorRestore, "Floor plan",
            $"Restored floor plan {floor.Name} with {points.Count} access point(s)",
            username: Username, targetId: id.ToString(),
            details: new { name = floor.Name, scope = floor.Scope, accessPoints = points.Count });
        return Ok(new { restored = true, accessPoints = points.Count });
    }

    /// <summary>Puts a single removed marker back on its plan.</summary>
    [HttpPost("{id:int}/access-points/{pointId:int}/restore")]
    // Iteration 3d: network key - the map pages are viewable with the read claim; every
    // Admin-only action here is a mutation, so they all carry RequireWrite.
    [RequirePermission(PermissionKeys.Network, RequireWrite = true)]
    public async Task<IActionResult> RestoreAccessPoint(int id, int pointId, CancellationToken ct)
    {
        var point = await db.NetworkAccessPoints.SingleOrDefaultAsync(x => x.Id == pointId && x.FloorMapId == id, ct);
        if (point is null) return NotFound();
        if (!point.IsDeleted) return Ok(new { restored = false, reason = "not deleted" });
        point.IsDeleted = false;
        point.DeletedAt = null;
        await db.SaveChangesAsync(ct);
        await audit.LogAsync(
            AuditActions.PointRestore, "Floor plan",
            $"Restored access point {point.Hostname} ({point.IpAddress}) on {floorName(id)}",
            username: Username, targetId: id.ToString(),
            details: new { floor = floorName(id), hostname = point.Hostname, ipAddress = point.IpAddress });
        return Ok(ToDto(point));
    }

    [Authorize]
    [HttpGet("{id:int}/image")]
    public async Task<IActionResult> Image(int id, CancellationToken ct)
    {
        var hit = imageCache.TryGet(id, out var image);
        if (!hit)
        {
            var gate = imageCache.MissGate(id);
            await gate.WaitAsync(ct);
            try
            {
                // Another request may have populated this floor while we waited.
                if (imageCache.TryGet(id, out image)) hit = true;
                else
                {
                    var generation = imageCache.Generation;
                    // Microsoft.Data.SqlClient async LOB reads are much slower on the dev SQL path.
                    // Only this cold, bounded image query uses synchronous execution.
                    var floor = db.NetworkFloorMaps.AsNoTracking().Where(x => x.Id == id && !x.IsDeleted)
                        .Select(x => new { x.ImageBytes, x.ImageContentType }).SingleOrDefault();
                    if (floor is null) return NotFound();
                    image = new FloorImage(floor.ImageBytes, floor.ImageContentType);
                    imageCache.StoreIfCurrent(id, image, generation);
                }
            }
            finally { gate.Release(); }
        }
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers.CacheControl = "private, no-store";
        Response.Headers["X-Floor-Image-Cache"] = hit ? "HIT" : "MISS";
        return File(image!.Bytes, image.ContentType);
    }

    [HttpPost]
    // Iteration 3d: network key - the map pages are viewable with the read claim; every
    // Admin-only action here is a mutation, so they all carry RequireWrite.
    [RequirePermission(PermissionKeys.Network, RequireWrite = true)]
    [RequestSizeLimit(MaxImageBytes + 65536)]
    public async Task<IActionResult> Create([FromForm] string? name, [FromForm] IFormFile? image, [FromForm] string? scope, CancellationToken ct)
    {
        name = name?.Trim();
        if (string.IsNullOrWhiteSpace(name) || name.Length > 120)
            return BadRequest(new { message = "Floor name is required (maximum 120 characters)." });
        if (image is null || image.Length == 0 || image.Length > MaxImageBytes)
            return BadRequest(new { message = "Choose a floor-plan image smaller than 8 MB." });
        await using var stream = image.OpenReadStream();
        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer, ct);
        var bytes = buffer.ToArray();
        var contentType = ImageType(bytes);
        if (contentType is null) return BadRequest(new { message = "Only PNG, JPEG or WebP floor-plan images are supported." });
        var cacheGeneration = imageCache.Generation;
        var floor = new NetworkFloorMap { Name = name, ImageBytes = bytes, ImageContentType = contentType, Scope = ScopeFilter(scope) ?? "ap" };
        db.NetworkFloorMaps.Add(floor);
        await db.SaveChangesAsync(ct);
        // The uploaded bytes are already here; avoid a needless SQL round-trip on first view.
        imageCache.StoreIfCurrent(floor.Id, new FloorImage(bytes, contentType), cacheGeneration);
        await audit.LogAsync(
            AuditActions.FloorCreate, "Floor plan",
            $"Added floor plan {floor.Name} to the {floor.Scope} page",
            username: Username, targetId: floor.Id.ToString(),
            details: new { name = floor.Name, scope = floor.Scope, accessPoints = PointSummary(floor.Id) });
        return CreatedAtAction(nameof(Get), new { id = floor.Id }, new { floor.Id, floor.Name, floor.CreatedAt, AccessPointCount = 0, RackCount = 0 });
    }

    /// <summary>
    /// Replaces a floor plan in place. The markers are untouched: their coordinates are fractions of
    /// the image box, so they keep their relative positions and can be dragged if the new drawing is
    /// cropped differently. Sending no file renames the floor only.
    /// </summary>
    [HttpPut("{id:int}")]
    // Iteration 3d: network key - the map pages are viewable with the read claim; every
    // Admin-only action here is a mutation, so they all carry RequireWrite.
    [RequirePermission(PermissionKeys.Network, RequireWrite = true)]
    [RequestSizeLimit(MaxImageBytes + 65536)]
    public async Task<IActionResult> Update(int id, [FromForm] string? name, [FromForm] IFormFile? image, CancellationToken ct)
    {
        var floor = await db.NetworkFloorMaps.FindAsync([id], ct);
        if (floor is null) return NotFound();

        var previousName = floor.Name;
        if (name is not null)
        {
            name = name.Trim();
            if (name.Length == 0 || name.Length > 120)
                return BadRequest(new { message = "Floor name is required (maximum 120 characters)." });
            floor.Name = name;
        }

        var replacedImage = image is not null && image.Length > 0;
        if (replacedImage)
        {
            if (image!.Length > MaxImageBytes)
                return BadRequest(new { message = "Choose a floor-plan image smaller than 8 MB." });
            await using var stream = image.OpenReadStream();
            using var buffer = new MemoryStream();
            await stream.CopyToAsync(buffer, ct);
            var bytes = buffer.ToArray();
            var contentType = ImageType(bytes);
            if (contentType is null) return BadRequest(new { message = "Only PNG, JPEG or WebP floor-plan images are supported." });
            floor.ImageBytes = bytes;
            floor.ImageContentType = contentType;
        }

        await db.SaveChangesAsync(ct);
        // The cached copy is the OLD picture; drop it so the next view reads the new one.
        if (replacedImage) imageCache.Remove(id);

        await audit.LogAsync(
            AuditActions.FloorUpdate, "Floor plan",
            replacedImage
                ? $"Replaced image of floor plan {floor.Name}"
                : previousName != floor.Name
                    ? $"Renamed floor plan {previousName} to {floor.Name}"
                    : $"Updated floor plan {floor.Name}",
            username: Username, targetId: id.ToString(),
            details: new
            {
                name = floor.Name,
                previousName = previousName == floor.Name ? null : previousName,
                scope = floor.Scope,
                imageReplaced = replacedImage,
                accessPoints = PointSummary(id)
            });

        var accessPointCount = await db.NetworkAccessPoints.CountAsync(x => x.FloorMapId == id, ct);
        return Ok(new { floor.Id, floor.Name, floor.CreatedAt, AccessPointCount = accessPointCount });
    }

    /// <summary>Deleting hides the plan and its markers (soft delete) so Restore can bring them
    /// back. Plans are per-page - a plan is never listed on the other page, so there is nothing
    /// to detach.</summary>
    [HttpDelete("{id:int}")]
    // Iteration 3d: network key - the map pages are viewable with the read claim; every
    // Admin-only action here is a mutation, so they all carry RequireWrite.
    [RequirePermission(PermissionKeys.Network, RequireWrite = true)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var floor = await db.NetworkFloorMaps.FindAsync([id], ct);
        if (floor is null) return NotFound();

        // Read what the plan holds BEFORE the markers are hidden - the summary filters on IsDeleted,
        // so asking afterwards would report an empty plan.
        var held = PointSummary(id);
        // The plan and every marker on it are hidden, not destroyed: the row keeps its image, so a
        // mis-click costs a Restore instead of the plan.
        floor.IsDeleted = true;
        floor.DeletedAt = DateTime.UtcNow;
        SoftDeletePoints(id);
        await db.SaveChangesAsync(ct);
        imageCache.Remove(id);
        await audit.LogAsync(
            AuditActions.FloorDelete, "Floor plan",
            $"Deleted floor plan {floor.Name} from the {floor.Scope} page",
            username: Username, targetId: id.ToString(),
            details: new { name = floor.Name, scope = floor.Scope, accessPoints = held });
        return NoContent();
    }

    /// <summary>Permanently removes a plan and its markers - there is no restore after this. A plan
    /// that still holds racks is refused: those racks are the Network Rack page's, and deleting them
    /// from here would take a live page down with it.</summary>
    [HttpDelete("{id:int}/permanent")]
    // Iteration 3d: network key - the map pages are viewable with the read claim; every
    // Admin-only action here is a mutation, so they all carry RequireWrite.
    [RequirePermission(PermissionKeys.Network, RequireWrite = true)]
    public async Task<IActionResult> PermanentDelete(int id, CancellationToken ct)
    {
        var floor = await db.NetworkFloorMaps.FindAsync([id], ct);
        if (floor is null) return NotFound();

        var racks = await db.NetworkRacks.CountAsync(r => r.FloorMapId == id, ct);
        if (racks > 0)
            return Conflict(new { message = $"This plan still holds {racks} rack{(racks == 1 ? "" : "s")}. Remove them from the Network Rack page before deleting this plan permanently." });

        var held = PointSummary(id);
        var points = await db.NetworkAccessPoints.CountAsync(p => p.FloorMapId == id, ct);
        db.NetworkAccessPoints.RemoveRange(db.NetworkAccessPoints.Where(p => p.FloorMapId == id));
        db.NetworkFloorMaps.Remove(floor);
        await db.SaveChangesAsync(ct);
        imageCache.Remove(id);
        await audit.LogAsync(
            AuditActions.FloorPurge, "Floor plan",
            $"Permanently deleted floor plan {floor.Name} with {points} access point{(points == 1 ? "" : "s")}",
            username: Username, targetId: id.ToString(),
            details: new { name = floor.Name, scope = floor.Scope, accessPoints = held });
        return NoContent();
    }

    /// <summary>Every Brand/Model the register has ever used, most used first.</summary>
    /// <remarks>
    /// The add dialog offers these as suggestions so the same access point is not spelled three ways.
    /// A grouped query, not a client-side distinct over the record list: the page only ever holds one
    /// floor's access points, while the useful suggestion pool is the whole register.
    /// </remarks>
    [RequirePermission(PermissionKeys.Network)]
    [HttpGet("access-points/values")]
    public async Task<IActionResult> AccessPointValues(CancellationToken ct)
    {
        var rows = await db.NetworkAccessPoints.AsNoTracking()
            .Where(x => x.BrandModel != null && x.BrandModel != "" && !x.IsDeleted)
            .GroupBy(x => x.BrandModel)
            .Select(g => new { Value = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.Value)
            .ToListAsync(ct);
        return Ok(rows);
    }

    /// <summary>Markers removed from a plan, for restoring one without restoring the whole plan.</summary>
    [RequirePermission(PermissionKeys.Network)]
    [HttpGet("{id:int}/access-points/deleted")]
    public async Task<IActionResult> DeletedAccessPoints(int id, CancellationToken ct)
    {
        var rows = await db.NetworkAccessPoints.AsNoTracking()
            .Where(p => p.FloorMapId == id && p.IsDeleted)
            .OrderByDescending(p => p.DeletedAt)
            .Select(p => new { p.Id, p.Hostname, p.IpAddress, p.BrandModel, p.ApType, p.DeletedAt })
            .ToListAsync(ct);
        return Ok(rows);
    }

    [HttpPost("{id:int}/access-points")]
    // Iteration 3d: network key - the map pages are viewable with the read claim; every
    // Admin-only action here is a mutation, so they all carry RequireWrite.
    [RequirePermission(PermissionKeys.Network, RequireWrite = true)]
    public async Task<IActionResult> AddAccessPoint(int id, AccessPointInput input, CancellationToken ct)
    {
        if (!await db.NetworkFloorMaps.AnyAsync(x => x.Id == id && !x.IsDeleted, ct)) return NotFound();
        var error = Validate(input);
        if (error is not null) return BadRequest(new { message = error });
        var point = new NetworkAccessPoint { FloorMapId = id };
        Copy(input, point);
        db.NetworkAccessPoints.Add(point);
        await db.SaveChangesAsync(ct);
        await audit.LogAsync(
            AuditActions.PointAdd, "Floor plan",
            $"Added access point {point.Hostname} ({point.IpAddress}) to {floorName(id)}",
            username: Username, targetId: id.ToString(),
            details: new { floor = floorName(id), hostname = point.Hostname, ipAddress = point.IpAddress, brandModel = point.BrandModel, apType = point.ApType });
        return CreatedAtAction(nameof(Get), new { id }, ToDto(point));
    }

    [HttpPut("{id:int}/access-points/{pointId:int}")]
    // Iteration 3d: network key - the map pages are viewable with the read claim; every
    // Admin-only action here is a mutation, so they all carry RequireWrite.
    [RequirePermission(PermissionKeys.Network, RequireWrite = true)]
    public async Task<IActionResult> UpdateAccessPoint(int id, int pointId, AccessPointInput input, CancellationToken ct)
    {
        var point = await db.NetworkAccessPoints.SingleOrDefaultAsync(x => x.Id == pointId && x.FloorMapId == id && !x.IsDeleted, ct);
        if (point is null) return NotFound();
        var error = Validate(input);
        if (error is not null) return BadRequest(new { message = error });
        Copy(input, point);
        await db.SaveChangesAsync(ct);
        await audit.LogAsync(
            AuditActions.PointUpdate, "Floor plan",
            $"Updated access point {point.Hostname} ({point.IpAddress}) on {floorName(id)}",
            username: Username, targetId: id.ToString(),
            details: new { floor = floorName(id), hostname = point.Hostname, ipAddress = point.IpAddress, brandModel = point.BrandModel, apType = point.ApType });
        return Ok(ToDto(point));
    }

    [HttpPatch("{id:int}/access-points/{pointId:int}/position")]
    // Iteration 3d: network key - the map pages are viewable with the read claim; every
    // Admin-only action here is a mutation, so they all carry RequireWrite.
    [RequirePermission(PermissionKeys.Network, RequireWrite = true)]
    public async Task<IActionResult> MoveAccessPoint(int id, int pointId, AccessPointPosition input, CancellationToken ct)
    {
        var point = await db.NetworkAccessPoints.SingleOrDefaultAsync(x => x.Id == pointId && x.FloorMapId == id && !x.IsDeleted, ct);
        if (point is null) return NotFound();
        if (!ValidCoordinate(input.X) || !ValidCoordinate(input.Y))
            return BadRequest(new { message = "Marker position must be within the floor plan." });
        point.X = input.X;
        point.Y = input.Y;
        await db.SaveChangesAsync(ct);
        return Ok(ToDto(point));
    }

    [HttpDelete("{id:int}/access-points/{pointId:int}")]
    // Iteration 3d: network key - the map pages are viewable with the read claim; every
    // Admin-only action here is a mutation, so they all carry RequireWrite.
    [RequirePermission(PermissionKeys.Network, RequireWrite = true)]
    public async Task<IActionResult> DeleteAccessPoint(int id, int pointId, CancellationToken ct)
    {
        var point = await db.NetworkAccessPoints.SingleOrDefaultAsync(x => x.Id == pointId && x.FloorMapId == id && !x.IsDeleted, ct);
        if (point is null) return NotFound();
        // Hidden, not destroyed - Restore puts the marker back on its plan.
        point.IsDeleted = true;
        point.DeletedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        await audit.LogAsync(
            AuditActions.PointDelete, "Floor plan",
            $"Removed access point {point.Hostname} ({point.IpAddress}) from {floorName(id)}",
            username: Username, targetId: id.ToString(),
            details: new { floor = floorName(id), hostname = point.Hostname, ipAddress = point.IpAddress, brandModel = point.BrandModel, apType = point.ApType });
        return NoContent();
    }

    /// <summary>Marks every marker on a plan as deleted without touching the rows.</summary>
    private void SoftDeletePoints(int floorId)
    {
        var now = DateTime.UtcNow;
        foreach (var p in db.NetworkAccessPoints.Where(p => p.FloorMapId == floorId && !p.IsDeleted))
        {
            p.IsDeleted = true;
            p.DeletedAt = now;
        }
    }

    /// <summary>What a plan held, as name/value pairs, so the trail still describes a deleted plan.</summary>
    private List<object> PointSummary(int floorId)
    {
        return db.NetworkAccessPoints.AsNoTracking()
            .Where(p => p.FloorMapId == floorId && !p.IsDeleted)
            .OrderBy(p => p.Hostname)
            .Select(p => new
            {
                hostname = p.Hostname,
                ipAddress = p.IpAddress,
                brandModel = p.BrandModel,
                position = p.Position,
                apType = p.ApType
            }).Cast<object>().ToList();
    }

    private string floorName(int id) =>
        db.NetworkFloorMaps.AsNoTracking().Where(f => f.Id == id).Select(f => f.Name).FirstOrDefault() ?? $"Floor #{id}";

    private static bool ValidCoordinate(double n) => double.IsFinite(n) && n >= 0 && n <= 1;
    private static string? Validate(AccessPointInput input)
    {
        var brand = input.BrandModel?.Trim();
        var host = input.Hostname?.Trim();
        var ip = input.IpAddress?.Trim();
        if (string.IsNullOrWhiteSpace(brand) || brand.Length > 120)
            return "Brand/Model is required (maximum 120 characters).";
        if (string.IsNullOrWhiteSpace(host) || host.Length > 160)
            return "Hostname is required (maximum 160 characters).";
        if (string.IsNullOrWhiteSpace(ip) || ip.Length > 45 || !IPAddress.TryParse(ip, out _))
            return "Enter a valid IP address.";
        if (input.Position?.Length > 200) return "Position description is too long (maximum 200 characters).";
        if (!string.Equals(input.ApType?.Trim(), "primary", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(input.ApType?.Trim(), "bcp", StringComparison.OrdinalIgnoreCase))
            return "Choose Primary or BCP for the access point type.";
        if (!ValidCoordinate(input.X) || !ValidCoordinate(input.Y)) return "Marker position must be within the floor plan.";
        return null;
    }
    private static void Copy(AccessPointInput source, NetworkAccessPoint target)
    {
        target.BrandModel = source.BrandModel!.Trim();
        target.Hostname = source.Hostname!.Trim();
        target.IpAddress = source.IpAddress!.Trim();
        target.Position = source.Position?.Trim() ?? string.Empty;
        target.ApType = source.ApType.Trim().ToLowerInvariant();
        target.X = source.X;
        target.Y = source.Y;
    }
    private static object ToDto(NetworkAccessPoint a) => new { a.Id, a.Hostname, a.IpAddress, a.Position, a.ApType, a.X, a.Y, a.BrandModel };
    private static string? ImageType(byte[] b)
    {
        if (b.Length >= 8 && b.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 })) return "image/png";
        if (b.Length >= 3 && b[0] == 255 && b[1] == 216 && b[2] == 255) return "image/jpeg";
        if (b.Length >= 12 && b.AsSpan(0, 4).SequenceEqual("RIFF"u8) && b.AsSpan(8, 4).SequenceEqual("WEBP"u8)) return "image/webp";
        return null;
    }
}
