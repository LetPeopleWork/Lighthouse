using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lighthouse.Backend.Migrations;

/// <inheritdoc />
public partial class _20261129202323_FeatureLevelSettingsInTheirOwnRecords : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "DefaultSizeGuesses",
            columns: table => new
            {
                PortfolioId = table.Column<int>(type: "INTEGER", nullable: false),
                DefaultAmountOfWorkItemsPerFeature = table.Column<int>(type: "INTEGER", nullable: false),
                UsePercentileToCalculateDefaultAmountOfWorkItems = table.Column<bool>(type: "INTEGER", nullable: false),
                PercentileHistoryInDays = table.Column<int>(type: "INTEGER", nullable: true),
                DefaultWorkItemPercentile = table.Column<int>(type: "INTEGER", nullable: false),
                OverrideRealChildCountStates = table.Column<string>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_DefaultSizeGuesses", x => x.PortfolioId);
                table.ForeignKey(
                    name: "FK_DefaultSizeGuesses_Portfolios_PortfolioId",
                    column: x => x.PortfolioId,
                    principalTable: "Portfolios",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "ForecastFingerprints",
            columns: table => new
            {
                PortfolioId = table.Column<int>(type: "INTEGER", nullable: false),
                Fingerprint = table.Column<string>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ForecastFingerprints", x => x.PortfolioId);
                table.ForeignKey(
                    name: "FK_ForecastFingerprints_Portfolios_PortfolioId",
                    column: x => x.PortfolioId,
                    principalTable: "Portfolios",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "DefaultSizeGuesses");

        migrationBuilder.DropTable(
            name: "ForecastFingerprints");
    }
}
