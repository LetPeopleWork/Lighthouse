using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lighthouse.Migrations.Postgres.Migrations;

/// <inheritdoc />
public partial class _20261218162649_NameRoleScopesByUnit : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Until now the level of a role's scope was derived from its kind, so a role on an upper unit at level 3 or deeper was stored with level 2.
        // Each row takes the level of the unit it names; a row whose unit is gone keeps the level it has.
        foreach (var table in new[] { "UserPermissions", "ApiKeyPermissions", "RbacGroupMappings" })
        {
            migrationBuilder.Sql($"""
                UPDATE "{table}"
                SET "LevelId" = COALESCE(
                    (SELECT "Units"."LevelId" FROM "Units" WHERE "Units"."Kind" = 'Team' AND "Units"."Id" = "{table}"."ScopeId"),
                    "LevelId")
                WHERE "ScopeType" = 1
                """);

            migrationBuilder.Sql($"""
                UPDATE "{table}"
                SET "LevelId" = COALESCE(
                    (SELECT "Units"."LevelId" FROM "Units" WHERE "Units"."Kind" <> 'Team' AND "Units"."Id" = "{table}"."ScopeId"),
                    "LevelId")
                WHERE "ScopeType" = 2
                """);
        }
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {

    }
}
