using Api.Data;
using Api.Domain;
using Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Api.Controllers;

public record UpsInput(string? Brand, string? Model, string? SerialNumber, string? Location, string? AssetType);

/// <summary>The UPS register: list, add, edit, delete.</summary>
[ApiController]
[Route("api/ups")]
[Authorize]
public class UpsController(AppDbContext db, AuditService audit) : ControllerBase
{
    // Same claim the record endpoints log under; kept local so this controller stays self-contained.
    private string Username => User.Identity?.Name ?? "unknown";

    private const int MaxBrandLength = 60;
    private const int MaxModelLength = 120;
    private const int MaxSerialLength = 60;
    private const int MaxLocationLength = 160;

    /// <summary>The only two values the asset-classification field accepts. A UPS is a fixed asset by
    /// default; "Non Fixed Asset" exists for units that are expensed/consumable rather than capitalised.</summary>
    private const string FixedAsset = "Fixed Asset";
    private const string NonFixedAsset = "Non Fixed Asset";

    // The dashboard UPS fleet card reads this list; dashboard is visible to all users (HIRO).
    [Authorize]
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var units = await db.UpsUnits
            .AsNoTracking()
            .OrderBy(x => x.Id)
            .Select(x => new { x.Id, x.Brand, x.Model, x.SerialNumber, x.Location, x.AssetType, x.CreatedAt })
            .ToListAsync(ct);
        return Ok(units);
    }

    [Authorize]
    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id, CancellationToken ct)
    {
        var unit = await db.UpsUnits.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new { x.Id, x.Brand, x.Model, x.SerialNumber, x.Location, x.AssetType, x.CreatedAt })
            .SingleOrDefaultAsync(ct);
        return unit is null ? NotFound() : Ok(unit);
    }

    [HttpPost]
    // Iteration 3f: ups key - mutations require the write claim.
    [RequirePermission(PermissionKeys.Ups, RequireWrite = true)]
    public async Task<IActionResult> Create(UpsInput input, CancellationToken ct)
    {
        var error = await Validate(input, null, ct);
        if (error is not null) return BadRequest(new { message = error });

        var unit = new UpsUnit
        {
            Brand = input.Brand!.Trim(),
            Model = input.Model!.Trim(),
            SerialNumber = input.SerialNumber!.Trim(),
            Location = input.Location!.Trim(),
            AssetType = NormalizeAssetType(input.AssetType)
        };
        db.UpsUnits.Add(unit);
        await db.SaveChangesAsync(ct);
        // The register is a standalone table with a hard delete, so the trail carries the unit's
        // identity in the entry itself - after a delete there is no row left to read it from.
        await audit.LogAsync(
            AuditActions.UpsCreate, "UPS",
            $"Added UPS {unit.Brand} {unit.Model} (S/N {unit.SerialNumber}) to the register",
            username: Username, targetId: unit.Id.ToString(), details: Identity(unit));
        return CreatedAtAction(nameof(Get), new { id = unit.Id }, ToDto(unit));
    }

    [HttpPut("{id:int}")]
    // Iteration 3f: ups key - mutations require the write claim.
    [RequirePermission(PermissionKeys.Ups, RequireWrite = true)]
    public async Task<IActionResult> Update(int id, UpsInput input, CancellationToken ct)
    {
        var unit = await db.UpsUnits.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (unit is null) return NotFound(new { message = "UPS not found." });

        var error = await Validate(input, id, ct);
        if (error is not null) return BadRequest(new { message = error });

        var before = Identity(unit);
        unit.Brand = input.Brand!.Trim();
        unit.Model = input.Model!.Trim();
        unit.SerialNumber = input.SerialNumber!.Trim();
        unit.Location = input.Location!.Trim();
        unit.AssetType = NormalizeAssetType(input.AssetType);
        await db.SaveChangesAsync(ct);

        var after = Identity(unit);
        // Only the fields that actually moved, same rule as the record log: the form posts the
        // whole unit, so "every field" would make every edit look like a rewrite.
        var changed = after
            .Where(kv => !Equals(before.GetValueOrDefault(kv.Key), kv.Value))
            .Select(kv => kv.Key)
            .ToArray();
        await audit.LogAsync(
            AuditActions.UpsUpdate, "UPS",
            $"Updated UPS {unit.Brand} {unit.Model} (S/N {unit.SerialNumber}) in the register",
            username: Username, targetId: unit.Id.ToString(),
            details: new { serialNumber = unit.SerialNumber, brand = unit.Brand, model = unit.Model, location = unit.Location, assetType = unit.AssetType, changed });
        return Ok(ToDto(unit));
    }

    [HttpDelete("{id:int}")]
    // Iteration 3f: ups key - mutations require the write claim.
    [RequirePermission(PermissionKeys.Ups, RequireWrite = true)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var unit = await db.UpsUnits.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (unit is null) return NotFound(new { message = "UPS not found." });
        var identity = Identity(unit);
        db.UpsUnits.Remove(unit);
        await db.SaveChangesAsync(ct);
        await audit.LogAsync(
            AuditActions.UpsDelete, "UPS",
            $"Removed UPS {unit.Brand} {unit.Model} (S/N {unit.SerialNumber}) from the register",
            username: Username, targetId: id.ToString(), details: identity);
        return NoContent();
    }

    private async Task<string?> Validate(UpsInput input, int? editingId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(input.Brand)) return "Brand is required.";
        if (input.Brand.Trim().Length > MaxBrandLength) return $"Brand is too long (maximum {MaxBrandLength} characters).";

        if (string.IsNullOrWhiteSpace(input.Model)) return "Model is required.";
        if (input.Model.Trim().Length > MaxModelLength) return $"Model is too long (maximum {MaxModelLength} characters).";

        if (string.IsNullOrWhiteSpace(input.SerialNumber)) return "Serial number is required.";
        if (input.SerialNumber.Trim().Length > MaxSerialLength) return $"Serial number is too long (maximum {MaxSerialLength} characters).";

        if (string.IsNullOrWhiteSpace(input.Location)) return "Location is required.";
        if (input.Location.Trim().Length > MaxLocationLength) return $"Location is too long (maximum {MaxLocationLength} characters).";

        // Anything other than the two known values is a typo from a caller that is not our form, so it
        // is refused rather than stored - a third spelling would silently split every filter on this.
        if (!string.IsNullOrWhiteSpace(input.AssetType)
            && !string.Equals(input.AssetType.Trim(), FixedAsset, StringComparison.OrdinalIgnoreCase)
            && !string.Equals(input.AssetType.Trim(), NonFixedAsset, StringComparison.OrdinalIgnoreCase))
            return $"Asset type must be either \"{FixedAsset}\" or \"{NonFixedAsset}\".";

        // The serial is the sheet's natural key: two rows for one unit would let an edit silently
        // fork the register, so a duplicate is a friendly refusal rather than a database error.
        var serial = input.SerialNumber.Trim();
        var duplicate = await db.UpsUnits.AnyAsync(x => x.SerialNumber == serial && x.Id != (editingId ?? 0), ct);
        if (duplicate) return $"Serial number \"{serial}\" is already registered.";

        return null;
    }

    /// <summary>The unit's identity as a name/value bag: what the register row said, kept in the
    /// entry so a deleted unit is still identifiable after its row is gone.</summary>
    private static Dictionary<string, string?> Identity(UpsUnit x) => new()
    {
        ["brand"] = x.Brand,
        ["model"] = x.Model,
        ["serialNumber"] = x.SerialNumber,
        ["location"] = x.Location,
        ["assetType"] = x.AssetType
    };

    private static object ToDto(UpsUnit x) => new
    {
        x.Id,
        x.Brand,
        x.Model,
        x.SerialNumber,
        x.Location,
        x.AssetType,
        x.CreatedAt
    };

    /// <summary>Missing means the default; a known value is canonicalised so the stored spelling never
    /// drifts by case or spacing.</summary>
    private static string NormalizeAssetType(string? value)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrWhiteSpace(trimmed)) return FixedAsset;
        return string.Equals(trimmed, NonFixedAsset, StringComparison.OrdinalIgnoreCase) ? NonFixedAsset : FixedAsset;
    }
}
