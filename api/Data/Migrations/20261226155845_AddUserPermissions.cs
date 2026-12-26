using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddUserPermissions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "UserPermissions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    PermissionKey = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CanWrite = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserPermissions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UserPermissions_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_UserPermissions_UserId_PermissionKey",
                table: "UserPermissions",
                columns: new[] { "UserId", "PermissionKey" },
                unique: true);

            // Seed: every EXISTING non-Admin user keeps EXACTLY the abilities they have today
            // (measured from the live API authorization map, 2026-12-21): Manager and Staff
            // both write all record registers + Data Import, and read dashboard/network/ups/sato;
            // nobody but Admin gets audit_log/user_mgmt/entity_admin. Admin-role users are
            // deliberately NOT seeded - Admin role means implicit full access and is exempt
            // from this table, so it can never lock an Admin out.
            // Row existence = view; CanWrite = write.
            migrationBuilder.Sql(@"
INSERT INTO UserPermissions (UserId, PermissionKey, CanWrite)
SELECT u.Id, k.PermissionKey, k.CanWrite
FROM Users u
JOIN UserRoles ur ON ur.UserId = u.Id
JOIN Roles r ON r.Id = ur.RoleId
CROSS JOIN (VALUES
    ('dashboard',      0),
    ('pc_ledger',      1),
    ('factory_pc',     1),
    ('cctv_log',       1),
    ('handover_log',   1),
    ('network',        0),
    ('ups',            0),
    ('sato',           0),
    ('data_import',    1)
) AS k (PermissionKey, CanWrite)
WHERE r.Name <> 'Admin';
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UserPermissions");
        }
    }
}
