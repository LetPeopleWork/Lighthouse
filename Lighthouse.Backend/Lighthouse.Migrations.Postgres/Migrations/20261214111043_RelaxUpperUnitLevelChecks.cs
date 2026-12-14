using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lighthouse.Migrations.Postgres.Migrations;

/// <inheritdoc />
public partial class _20261214111043_RelaxUpperUnitLevelChecks : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "CK_ForecastFingerprints_PortfolioLevelId",
            table: "ForecastFingerprints");

        migrationBuilder.DropCheckConstraint(
            name: "CK_Features_HolderLevelId",
            table: "Features");

        migrationBuilder.DropCheckConstraint(
            name: "CK_FeaturePortfolio_PortfoliosLevelId",
            table: "FeaturePortfolio");

        migrationBuilder.DropCheckConstraint(
            name: "CK_FeatureBlockedTransitions_PortfolioLevelId",
            table: "FeatureBlockedTransitions");

        migrationBuilder.DropCheckConstraint(
            name: "CK_Deliveries_PortfolioLevelId",
            table: "Deliveries");

        migrationBuilder.DropCheckConstraint(
            name: "CK_DefaultSizeGuesses_PortfolioLevelId",
            table: "DefaultSizeGuesses");

        migrationBuilder.AddCheckConstraint(
            name: "CK_ForecastFingerprints_PortfolioLevelId",
            table: "ForecastFingerprints",
            sql: "\"PortfolioLevelId\" <> 1");

        migrationBuilder.AddCheckConstraint(
            name: "CK_Features_HolderLevelId",
            table: "Features",
            sql: "\"HolderLevelId\" IS NULL OR \"HolderLevelId\" <> 1");

        migrationBuilder.AddCheckConstraint(
            name: "CK_FeaturePortfolio_PortfoliosLevelId",
            table: "FeaturePortfolio",
            sql: "\"PortfoliosLevelId\" <> 1");

        migrationBuilder.AddCheckConstraint(
            name: "CK_FeatureBlockedTransitions_PortfolioLevelId",
            table: "FeatureBlockedTransitions",
            sql: "\"PortfolioLevelId\" <> 1");

        migrationBuilder.AddCheckConstraint(
            name: "CK_Deliveries_PortfolioLevelId",
            table: "Deliveries",
            sql: "\"PortfolioLevelId\" <> 1");

        migrationBuilder.AddCheckConstraint(
            name: "CK_DefaultSizeGuesses_PortfolioLevelId",
            table: "DefaultSizeGuesses",
            sql: "\"PortfolioLevelId\" <> 1");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "CK_ForecastFingerprints_PortfolioLevelId",
            table: "ForecastFingerprints");

        migrationBuilder.DropCheckConstraint(
            name: "CK_Features_HolderLevelId",
            table: "Features");

        migrationBuilder.DropCheckConstraint(
            name: "CK_FeaturePortfolio_PortfoliosLevelId",
            table: "FeaturePortfolio");

        migrationBuilder.DropCheckConstraint(
            name: "CK_FeatureBlockedTransitions_PortfolioLevelId",
            table: "FeatureBlockedTransitions");

        migrationBuilder.DropCheckConstraint(
            name: "CK_Deliveries_PortfolioLevelId",
            table: "Deliveries");

        migrationBuilder.DropCheckConstraint(
            name: "CK_DefaultSizeGuesses_PortfolioLevelId",
            table: "DefaultSizeGuesses");

        migrationBuilder.AddCheckConstraint(
            name: "CK_ForecastFingerprints_PortfolioLevelId",
            table: "ForecastFingerprints",
            sql: "\"PortfolioLevelId\" = 2");

        migrationBuilder.AddCheckConstraint(
            name: "CK_Features_HolderLevelId",
            table: "Features",
            sql: "\"HolderLevelId\" IS NULL OR \"HolderLevelId\" = 2");

        migrationBuilder.AddCheckConstraint(
            name: "CK_FeaturePortfolio_PortfoliosLevelId",
            table: "FeaturePortfolio",
            sql: "\"PortfoliosLevelId\" = 2");

        migrationBuilder.AddCheckConstraint(
            name: "CK_FeatureBlockedTransitions_PortfolioLevelId",
            table: "FeatureBlockedTransitions",
            sql: "\"PortfolioLevelId\" = 2");

        migrationBuilder.AddCheckConstraint(
            name: "CK_Deliveries_PortfolioLevelId",
            table: "Deliveries",
            sql: "\"PortfolioLevelId\" = 2");

        migrationBuilder.AddCheckConstraint(
            name: "CK_DefaultSizeGuesses_PortfolioLevelId",
            table: "DefaultSizeGuesses",
            sql: "\"PortfolioLevelId\" = 2");
    }
}
