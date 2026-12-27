using Api.Contracts;
using Api.Data;
using Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Api.Controllers;

[ApiController]
[Route("api/users")]
// Iteration 3b: user_mgmt gates the page; the mutating actions add RequireWrite below.
    [RequirePermission(PermissionKeys.UserMgmt)]
public class UsersController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly AuditService _audit;
    public UsersController(AppDbContext db, AuditService audit) { _db = db; _audit = audit; }

    [HttpGet]
    public async Task<ActionResult<List<UserDto>>> List()
    {
        var users = await _db.Users.Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .OrderBy(u => u.Username).ToListAsync();
        // Iteration 4: one extra query feeds every user's permissions into the list - the User
        // Management checkbox matrix (Iteration 5) reads them from here, and it also lets the page
        // show "Admin (full access)" without a role special case on the frontend.
        var allPerms = await _db.UserPermissions.ToListAsync();
        var adminIds = users
            .Where(u => u.UserRoles.Any(ur => ur.Role.Name == "Admin"))
            .Select(u => u.Id).ToHashSet();
        return Ok(users.Select(u =>
        {
            var full = adminIds.Contains(u.Id)
                ? PermissionKeys.All.Select(k => new PermissionDto(k, true)).ToList()
                : allPerms.Where(p => p.UserId == u.Id)
                    .Select(p => new PermissionDto(p.PermissionKey, p.CanWrite)).ToList();
            return AuthController.ToDto(u, full);
        }).ToList());
    }

    [HttpGet("roles")]
    public async Task<ActionResult<List<RoleDto>>> Roles()
        => Ok(await _db.Roles.OrderBy(r => r.Name).Select(r => new RoleDto(r.Id, r.Name, r.Description)).ToListAsync());

    [RequirePermission(PermissionKeys.UserMgmt, RequireWrite = true)]
    [HttpPost]
    public async Task<ActionResult<UserDto>> Create(CreateUserRequest req)
    {
        // Iteration 7 hardening: account creation always assigns a role, and role assignment
        // is Admin-role-only (see Update) - so the whole endpoint is.
        if (!User.IsInRole("Admin"))
            return BadRequest(new { message = "Hanya Admin yang boleh membuat akun baru" });
        var errors = new Dictionary<string, string>();
        if (string.IsNullOrWhiteSpace(req.Username)) errors["username"] = "Username is required";
        if (string.IsNullOrWhiteSpace(req.Password) || req.Password.Length < 6) errors["password"] = "Password must be at least 6 characters";
        if (errors.Count > 0) return BadRequest(new { message = "Validation failed", errors });

        if (await _db.Users.AnyAsync(u => u.Username == req.Username))
            return BadRequest(new { message = "Validation failed", errors = new Dictionary<string, string> { ["username"] = "Username is already taken" } });

        var roles = await _db.Roles.Where(r => req.RoleIds.Contains(r.Id)).ToListAsync();
        var user = new Api.Domain.AppUser
        {
            Username = req.Username.Trim(),
            Email = req.Email ?? "",
            FullName = req.FullName ?? "",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.Password),
            IsActive = req.IsActive,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = User.Identity?.Name ?? "system"
        };
        foreach (var r in roles) user.UserRoles.Add(new Api.Domain.AppUserRole { Role = r });
        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        // Iteration 5: a NEW user starts with the same default grant the Iteration-1 migration
        // gave every existing non-admin - without this, users created after the rework would see
        // nothing but the Dashboard until an admin hand-fills the matrix. Admin-role users get
        // NO rows (implicit full access, exempt from the table - Iteration 1 guarantee).
        // Seeded AFTER the first SaveChanges because the rows need the generated user.Id.
        if (!roles.Any(r => r.Name == "Admin"))
        {
            _db.UserPermissions.AddRange(DefaultPermissions(roles.Select(r => r.Name))
                .Select(k => new Api.Domain.UserPermission { UserId = user.Id, PermissionKey = k.Key, CanWrite = k.Write }));
            await _db.SaveChangesAsync();
        }

        var created = await _db.Users.Include(u => u.UserRoles).ThenInclude(ur => ur.Role).FirstAsync(u => u.Id == user.Id);
        var actor = User.Identity?.Name ?? "unknown";
        await _audit.LogAsync(
            AuditActions.UserCreate, "User Management", $"Created user \"{created.Username}\"",
            username: actor, targetId: created.Id.ToString(),
            details: new { roles = roles.Select(r => r.Name).ToArray(), isActive = created.IsActive });
        return Ok(AuthController.ToDto(created));
    }

    [RequirePermission(PermissionKeys.UserMgmt, RequireWrite = true)]
    [HttpPut("{id:int}")]
    public async Task<ActionResult<UserDto>> Update(int id, UpdateUserRequest req)
    {
        var user = await _db.Users.Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == id);
        if (user is null) return NotFound();

        // Iteration 7 hardening: user_mgmt write must delegate PAGE access, not privileges.
        // Changing roles is a privilege escalation (Admin role = implicit full access), and
        // deactivating the built-in 'admin' is a lockout vector - both stay Admin-role-only.
        // A delegated user can still edit profile fields and reset passwords.
        var actorIsAdmin = User.IsInRole("Admin");
        if (req.RoleIds is not null && !actorIsAdmin)
            return BadRequest(new { message = "Hanya Admin yang boleh mengubah role" });
        if (req.IsActive is false && user.Username == "admin" && !actorIsAdmin)
            return BadRequest(new { message = "Hanya Admin yang boleh menonaktifkan akun 'admin'" });

        if (req.Email is not null) user.Email = req.Email;
        if (req.FullName is not null) user.FullName = req.FullName;
        if (req.IsActive is not null) user.IsActive = req.IsActive.Value;
        if (!string.IsNullOrEmpty(req.Password))
        {
            if (req.Password.Length < 6) return BadRequest(new { message = "Password must be at least 6 characters" });
            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.Password);
        }
        if (req.RoleIds is not null)
        {
            var roles = await _db.Roles.Where(r => req.RoleIds.Contains(r.Id)).ToListAsync();
            _db.UserRoles.RemoveRange(user.UserRoles);
            await _db.SaveChangesAsync();
            foreach (var r in roles) user.UserRoles.Add(new Api.Domain.AppUserRole { Role = r });
        }

        await _db.SaveChangesAsync();
        var updated = await _db.Users.Include(u => u.UserRoles).ThenInclude(ur => ur.Role).FirstAsync(u => u.Id == id);
        // Flags only, never the values: an audit row that stored an email address or a role
        // change payload would duplicate exactly the credential-adjacent data this trail
        // should stay clear of. "which fields did the admin touch" is the useful question.
        await _audit.LogAsync(
            AuditActions.UserUpdate, "User Management", $"Updated user \"{updated.Username}\"",
            username: User.Identity?.Name ?? "unknown", targetId: id.ToString(),
            details: new
            {
                changed = new
                {
                    email = req.Email is not null,
                    fullName = req.FullName is not null,
                    isActive = req.IsActive,
                    password = !string.IsNullOrEmpty(req.Password),
                    roles = req.RoleIds is not null
                }
            });
        return Ok(AuthController.ToDto(updated));
    }

    [RequirePermission(PermissionKeys.UserMgmt, RequireWrite = true)]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var user = await _db.Users.Include(u => u.UserRoles).ThenInclude(ur => ur.Role).FirstOrDefaultAsync(u => u.Id == id);
        if (user is null) return NotFound();
        if (user.Username == "admin")
            return BadRequest(new { message = "User 'admin' bawaan tidak bisa dihapus" });
        // Iteration 7 hardening: deleting the LAST active Admin is a lockout vector, so
        // removing an Admin-role account stays Admin-role-only for the actor.
        if (!User.IsInRole("Admin") && user.UserRoles.Any(ur => ur.Role.Name == "Admin"))
            return BadRequest(new { message = "Hanya Admin yang boleh menghapus akun Admin" });
        _db.Users.Remove(user);
        await _db.SaveChangesAsync();
        await _audit.LogAsync(
            AuditActions.UserDelete, "User Management", $"Deleted user \"{user.Username}\"",
            username: User.Identity?.Name ?? "unknown", targetId: id.ToString());
        return NoContent();
    }

    /// <summary>
    /// Iteration 5: replace a user's page-permission set. Row existence = view, CanWrite = write,
    /// so a "write" entry with no base row is impossible from this payload - the matrix UI sends
    /// view-only as { key, canWrite: false }. Admin-role targets are rejected: their access is
    /// implicit and deliberately lives OUTSIDE the table (Iteration 1 guarantee).
    /// </summary>
    [RequirePermission(PermissionKeys.UserMgmt, RequireWrite = true)]
    [HttpPut("{id:int}/permissions")]
    public async Task<ActionResult> UpdatePermissions(int id, List<PermissionDto> req)
    {
        var user = await _db.Users.Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == id);
        if (user is null) return NotFound();
        if (user.UserRoles.Any(ur => ur.Role.Name == "Admin"))
            return BadRequest(new { message = "Admin memiliki akses penuh secara implisit dan tidak diatur lewat matriks ini" });

        // Reject unknown keys outright: a typo in the matrix would silently mean "no access".
        var known = new HashSet<string>(PermissionKeys.All, StringComparer.Ordinal);
        var bad = req.Where(p => !known.Contains(p.Key)).Select(p => p.Key).ToList();
        if (bad.Count > 0) return BadRequest(new { message = $"Unknown permission keys: {string.Join(", ", bad)}" });

        var existing = await _db.UserPermissions.Where(p => p.UserId == id).ToListAsync();
        _db.UserPermissions.RemoveRange(existing);
        foreach (var p in req.DistinctBy(p => p.Key))
            _db.UserPermissions.Add(new Api.Domain.UserPermission { UserId = id, PermissionKey = p.Key, CanWrite = p.CanWrite });
        await _db.SaveChangesAsync();

        await _audit.LogAsync(
            AuditActions.UserUpdate, "User Management", $"Updated permissions of \"{user.Username}\"",
            username: User.Identity?.Name ?? "unknown", targetId: id.ToString(),
            details: new { granted = req.Select(p => p.Key + (p.CanWrite ? ":w" : "")).ToArray() });
        return Ok(new { ok = true });
    }

    /// <summary>
    /// The default grant for a newly created non-admin user - mirrors the Iteration-1 migration
    /// seed exactly (registers write, support pages read, dashboard read, nothing admin-area).
    /// Keep the two in sync deliberately: the migration seeds ONCE, this seeds EVERY new user.
    /// </summary>
    private static IEnumerable<(string Key, bool Write)> DefaultPermissions(IEnumerable<string> roleNames) =>
        roleNames.Contains("Manager", StringComparer.OrdinalIgnoreCase)
            ? ManagerPermissions()
            : StaffPermissions();

    /// <summary>
    /// Manager default (HIRO, 2026-12-27, extended same day): full edit on the four
    /// registers (PC Ledger + Standby/Dispose, Factory PC, CCTV Access Log, Handover Log),
    /// plus Networks (Access Point + Rack), UPS, SATO printers, and read-only Log Audit.
    /// Still no data_import or user_mgmt.
    /// </summary>
    private static IEnumerable<(string Key, bool Write)> ManagerPermissions() =>
    [
        (PermissionKeys.Dashboard, false),
        (PermissionKeys.PcLedger, true),
        (PermissionKeys.FactoryPc, true),
        (PermissionKeys.CctvLog, true),
        (PermissionKeys.HandoverLog, true),
        (PermissionKeys.Network, true),
        (PermissionKeys.Ups, true),
        (PermissionKeys.Sato, true),
        (PermissionKeys.AuditLog, false),
    ];

    private static IEnumerable<(string Key, bool Write)> StaffPermissions() =>
    [
        (PermissionKeys.Dashboard, false),
        (PermissionKeys.PcLedger, true),
        (PermissionKeys.FactoryPc, true),
        (PermissionKeys.CctvLog, true),
        (PermissionKeys.HandoverLog, true),
        (PermissionKeys.Network, false),
        (PermissionKeys.Ups, false),
        (PermissionKeys.Sato, false),
        (PermissionKeys.DataImport, true),
    ];
}
