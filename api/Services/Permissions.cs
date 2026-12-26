using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;

namespace Api.Services;

/**
 * Iteration 2 of the per-user permission rework (approved plan 2026-12-26).
 *
 * SCAFFOLDING ONLY - no controller uses RequirePermission yet (that is Iteration 3).
 *
 * Claim scheme inside the JWT: one claim of type "perm" per granted key.
 *   "pc_ledger"   = VIEW
 *   "pc_ledger:w" = WRITE (emitted IN ADDITION to the view claim)
 * Admin-role users carry no perm claims at all: the handler grants them everything,
 * so the permission table can never lock an Admin out (see Iteration 1).
 */
public static class PermissionKeys
{
    public const string Dashboard = "dashboard";
    public const string PcLedger = "pc_ledger";      // includes Standby + Dispose views
    public const string FactoryPc = "factory_pc";
    public const string CctvLog = "cctv_log";
    public const string HandoverLog = "handover_log";
    public const string Network = "network";        // floor maps, APs, racks, 3D
    public const string Ups = "ups";
    public const string Sato = "sato";
    public const string DataImport = "data_import";
    public const string AuditLog = "audit_log";
    public const string UserMgmt = "user_mgmt";
    public const string EntityAdmin = "entity_admin";

    /// <summary>Full catalogue - drives the checkbox matrix in User Management (Iteration 5).</summary>
    public static readonly string[] All =
    [
        Dashboard, PcLedger, FactoryPc, CctvLog, HandoverLog, Network,
        Ups, Sato, DataImport, AuditLog, UserMgmt, EntityAdmin
    ];
}

public sealed class PermissionRequirement : IAuthorizationRequirement
{
    public required string Key { get; init; }
    /// <summary>True = the WRITE claim (key + ":w") is required; false = VIEW is enough.</summary>
    public required bool RequireWrite { get; init; }
}

/// <summary>
/// [RequirePermission(PermissionKeys.AuditLog)] on a controller action. Add `, RequireWrite = true`
/// for write endpoints. Resolves to a dynamic policy "PERM:<key>[:w]" built on demand.
/// </summary>
public sealed class RequirePermissionAttribute : AuthorizeAttribute
{
    public const string PolicyPrefix = "PERM:";
    public RequirePermissionAttribute(string key, bool requireWrite = false)
        => Policy = requireWrite ? $"{PolicyPrefix}{key}:w" : $"{PolicyPrefix}{key}";
}

/// <summary>Builds policies for the "PERM:" namespace so no policy needs pre-registration.</summary>
public sealed class PermissionPolicyProvider : DefaultAuthorizationPolicyProvider
{
    public PermissionPolicyProvider(Microsoft.Extensions.Options.IOptions<AuthorizationOptions> options)
        : base(options) { }

    public override async Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        if (!policyName.StartsWith(RequirePermissionAttribute.PolicyPrefix, StringComparison.OrdinalIgnoreCase))
            return await base.GetPolicyAsync(policyName);

        var spec = policyName[RequirePermissionAttribute.PolicyPrefix.Length..];
        var requireWrite = spec.EndsWith(":w", StringComparison.OrdinalIgnoreCase);
        var key = requireWrite ? spec[..^2] : spec;
        return new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .AddRequirements(new PermissionRequirement { Key = key, RequireWrite = requireWrite })
            .Build();
    }
}

public sealed class PermissionAuthorizationHandler : AuthorizationHandler<PermissionRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirement requirement)
    {
        // Admin role = implicit FULL access (never seeded in UserPermissions; see Iteration 1).
        if (context.User.IsInRole("Admin"))
        {
            context.Succeed(requirement);
            return Task.CompletedTask;
        }

        var hasView = context.User.HasClaim(c => c.Type == "perm" && c.Value == requirement.Key);
        if (!hasView) return Task.CompletedTask; // no view = no write either

        if (!requirement.RequireWrite)
            context.Succeed(requirement);
        else if (context.User.HasClaim(c => c.Type == "perm" && c.Value == $"{requirement.Key}:w"))
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}

public static class PermissionClaimExtensions
{
    /// <summary>JWT claim emitted for a stored permission row: "key" for view, plus "key:w" when CanWrite.</summary>
    public static IEnumerable<Claim> ToClaims(this IEnumerable<Domain.UserPermission> rows) =>
        rows.SelectMany(p => p.CanWrite
            ? (IEnumerable<Claim>) [new Claim("perm", p.PermissionKey), new Claim("perm", $"{p.PermissionKey}:w")]
            : [new Claim("perm", p.PermissionKey)]);
}
