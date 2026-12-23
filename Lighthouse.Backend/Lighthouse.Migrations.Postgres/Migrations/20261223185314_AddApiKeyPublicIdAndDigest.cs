using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lighthouse.Migrations.Postgres.Migrations;

/// <inheritdoc />
public partial class _20261223185314_AddApiKeyPublicIdAndDigest : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "KeyDigest",
            table: "ApiKeys",
            type: "text",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "PublicId",
            table: "ApiKeys",
            type: "text",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_ApiKeys_KeyDigest",
            table: "ApiKeys",
            column: "KeyDigest",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ApiKeys_PublicId",
            table: "ApiKeys",
            column: "PublicId",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_ApiKeys_KeyDigest",
            table: "ApiKeys");

        migrationBuilder.DropIndex(
            name: "IX_ApiKeys_PublicId",
            table: "ApiKeys");

        migrationBuilder.DropColumn(
            name: "KeyDigest",
            table: "ApiKeys");

        migrationBuilder.DropColumn(
            name: "PublicId",
            table: "ApiKeys");
    }
}
