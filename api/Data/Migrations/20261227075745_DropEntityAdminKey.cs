using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class DropEntityAdminKey : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The entity_admin permission key was removed from the catalogue (HIRO, 2026-12-27):
            // the Entity Designer UI no longer exists, so the key had nothing to gate. Purge any
            // rows already stored so the matrix and login payload carry only the 11 live keys.
            migrationBuilder.Sql("DELETE FROM UserPermissions WHERE PermissionKey = 'entity_admin'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // No-op: the key's default grant set was empty (admin-area only), so there is
            // nothing to re-seed on a downgrade.
        }
    }
}
