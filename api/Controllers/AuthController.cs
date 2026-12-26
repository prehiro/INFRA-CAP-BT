using Api.Contracts;
using Api.Data;
using Api.Domain;
using Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly TokenService _tokens;
    private readonly SeedService _seed;
    private readonly AuditService _audit;

    public AuthController(AppDbContext db, TokenService tokens, SeedService seed, AuditService audit)
    { _db = db; _tokens = tokens; _seed = seed; _audit = audit; }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Username) || string.IsNullOrWhiteSpace(req.Password))
            return BadRequest(new { message = "Username dan password wajib diisi" });

        var user = await _db.Users
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Username == req.Username);

        if (user is null || !user.IsActive || !BCrypt.Net.BCrypt.Verify(req.Password, user.PasswordHash))
        {
            // Recorded on BOTH failure branches. A trail that only holds successes cannot
            // answer "was anyone trying to get in?", which is the main reason to keep one.
            // No password or hash ever reaches this row.
            await _audit.LogAsync(
                AuditActions.LoginFailed,
                "Authentication",
                $"Failed sign-in for \"{req.Username}\"",
                username: req.Username,
                details: new { reason = user is null ? "no_such_user" : !user.IsActive ? "inactive" : "bad_password" },
                success: false,
                ip: HttpContext.Connection.RemoteIpAddress?.ToString());
            return Unauthorized(new { message = "Username atau password salah" });
        }

        var roles = user.UserRoles.Select(ur => ur.Role.Name).ToList();

        // Iteration 2: load this user's stored page permissions (Admins are skipped - their
        // access is implicit) and put them on the JWT. One query at login, none per request.
        var isAdmin = roles.Contains("Admin", StringComparer.OrdinalIgnoreCase);
        var permissions = isAdmin
            ? null
            : await _db.UserPermissions.Where(p => p.UserId == user.Id).ToListAsync();

        var t = _tokens.Create(user, roles, permissions);
        await _audit.LogAsync(
            AuditActions.Login,
            "Authentication",
            $"Signed in as {user.Username}",
            username: user.Username,
            userId: user.Id,
            details: new { roles },
            ip: HttpContext.Connection.RemoteIpAddress?.ToString());
        return Ok(new LoginResponse(t.Token, t.ExpiresAt, ToDto(user, PermissionDtos(user, roles, permissions))));
    }

    /// <summary>
    /// Iteration 4: the page-permission set that travels to the SPA alongside the roles. Admin-role
    /// users do not store permissions (Iteration 1 guarantee), so they are expanded to the full
    /// catalogue with write everywhere - the frontend then never needs a role special case.
    /// </summary>
    private static List<PermissionDto> PermissionDtos(AppUser user, List<string> roles, IEnumerable<Domain.UserPermission>? rows)
    {
        if (roles.Contains("Admin", StringComparer.OrdinalIgnoreCase))
            return PermissionKeys.All.Select(k => new PermissionDto(k, true)).ToList();
        return (rows ?? []).Select(p => new PermissionDto(p.PermissionKey, p.CanWrite)).ToList();
    }

    /// <summary>Authenticated user's own profile — used by the frontend to restore session on reload.</summary>
    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<UserDto>> Me()
    {
        var id = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value);
        var user = await _db.Users.Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == id);
        if (user is null) return NotFound();
        var roles = user.UserRoles.Select(ur => ur.Role.Name).ToList();
        var isAdmin = roles.Contains("Admin", StringComparer.OrdinalIgnoreCase);
        var rows = isAdmin ? null : await _db.UserPermissions.Where(p => p.UserId == user.Id).ToListAsync();
        return Ok(ToDto(user, PermissionDtos(user, roles, rows)));
    }

    /// <summary>
    /// Iteration 4: optional permissions so every caller can pass what it already loaded. When
    /// omitted the list is EMPTY, not null - callers that did not load rows (a freshly created
    /// user has none yet) must not be forced to query. UsersController fills it for the list.
    /// </summary>
    public static UserDto ToDto(AppUser u, List<PermissionDto>? permissions = null) => new(
        u.Id, u.Username, u.Email ?? "", u.FullName ?? "", u.IsActive, u.CreatedAt, u.CreatedBy ?? "",
        u.UserRoles.Select(ur => new RoleDto(ur.Role.Id, ur.Role.Name, ur.Role.Description)).ToList(),
        permissions ?? []);
}
