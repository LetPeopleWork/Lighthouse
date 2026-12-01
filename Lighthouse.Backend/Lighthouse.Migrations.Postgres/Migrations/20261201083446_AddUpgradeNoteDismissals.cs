using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Lighthouse.Migrations.Postgres.Migrations;

/// <inheritdoc />
public partial class _20261201083446_AddUpgradeNoteDismissals : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "UpgradeNoteDismissals",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                ConnectionId = table.Column<int>(type: "integer", nullable: false),
                Type = table.Column<string>(type: "text", nullable: false),
                NormalizedType = table.Column<string>(type: "text", nullable: false),
                DismissedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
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
