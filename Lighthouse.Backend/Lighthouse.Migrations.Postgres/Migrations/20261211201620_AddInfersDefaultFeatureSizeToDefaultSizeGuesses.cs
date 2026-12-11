using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lighthouse.Migrations.Postgres.Migrations;

/// <inheritdoc />
public partial class _20261211201620_AddInfersDefaultFeatureSizeToDefaultSizeGuesses : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "InfersDefaultFeatureSize",
            table: "DefaultSizeGuesses",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        // A Portfolio that guesses the size of a Feature must keep guessing the moment it is upgraded, so the copy
        // takes what its own column says rather than waiting for the start-up copy.
        migrationBuilder.Sql("""
            UPDATE "DefaultSizeGuesses"
            SET "InfersDefaultFeatureSize" = (SELECT "Portfolios"."InfersDefaultFeatureSize" FROM "Portfolios" WHERE "Portfolios"."Id" = "DefaultSizeGuesses"."PortfolioId")
            WHERE EXISTS (SELECT 1 FROM "Portfolios" WHERE "Portfolios"."Id" = "DefaultSizeGuesses"."PortfolioId")
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "InfersDefaultFeatureSize",
            table: "DefaultSizeGuesses");
    }
}
