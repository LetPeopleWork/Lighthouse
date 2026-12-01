using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lighthouse.Backend.Migrations;

/// <inheritdoc />
public partial class _20261201083435_AddUpgradeNoteDismissals : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "UpgradeNoteDismissals",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                ConnectionId = table.Column<int>(type: "INTEGER", nullable: false),
                Type = table.Column<string>(type: "TEXT", nullable: false),
                NormalizedType = table.Column<string>(type: "TEXT", nullable: false),
                DismissedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UpgradeNoteDismissals", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_UpgradeNoteDismissals_ConnectionId_NormalizedType",
            table: "UpgradeNoteDismissals",
            columns: new[] { "ConnectionId", "NormalizedType" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "UpgradeNoteDismissals");
    }
}
