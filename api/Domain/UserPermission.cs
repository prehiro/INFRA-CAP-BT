namespace Api.Domain;

/**
 * Iteration 1 of the per-user permission rework (approved plan 2026-12-21).
 *
 * ONE row per (user, permission key): the row's EXISTENCE grants VIEW, the
 * CanWrite flag adds WRITE. No row = no access. Admin-role users are exempt:
 * they get implicit FULL access and are never seeded here, so an Admin can
 * never lock themselves out via this table (their permissions are not stored).
 *
 * Permission keys (fixed catalogue, mirrors the sidebar):
 *   dashboard, pc_ledger, factory_pc, cctv_log, handover_log, network, ups,
 *   sato, data_import, audit_log, user_mgmt, entity_admin
 *
 * Seeding for existing users happens in the migration that creates this
 * table: every current Manager/Staff keeps EXACTLY their present abilities
 * (write the record registers + import; read-only dashboard/network/ups/sato),
 * so the upgrade changes no one's access on day one.
 */
public class UserPermission
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public AppUser User { get; set; } = null!;
    public string PermissionKey { get; set; } = string.Empty;
    public bool CanWrite { get; set; }
}
