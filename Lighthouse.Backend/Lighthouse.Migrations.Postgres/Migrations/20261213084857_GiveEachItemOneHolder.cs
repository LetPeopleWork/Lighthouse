using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Lighthouse.Migrations.Postgres.Migrations;

/// <inheritdoc />
public partial class _20261213084857_GiveEachItemOneHolder : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "HolderLevelId",
            table: "Features",
            type: "integer",
            nullable: true,
            defaultValue: 2);

        migrationBuilder.AddColumn<int>(
            name: "HolderUnitId",
            table: "Features",
            type: "integer",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "ItemsMovedAtUpgrade",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                ItemId = table.Column<int>(type: "integer", nullable: false),
                ItemReferenceId = table.Column<string>(type: "text", nullable: false),
                ItemName = table.Column<string>(type: "text", nullable: false),
                LostByUnitId = table.Column<int>(type: "integer", nullable: false),
                LostByName = table.Column<string>(type: "text", nullable: false),
                HolderUnitId = table.Column<int>(type: "integer", nullable: false),
                HolderName = table.Column<string>(type: "text", nullable: false),
                LeftDeliveryId = table.Column<int>(type: "integer", nullable: true),
                LeftDeliveryName = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ItemsMovedAtUpgrade", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Features_HolderLevelId_HolderUnitId",
            table: "Features",
            columns: new[] { "HolderLevelId", "HolderUnitId" });

        migrationBuilder.AddCheckConstraint(
            name: "CK_Features_HolderLevelId",
            table: "Features",
            sql: "\"HolderLevelId\" IS NULL OR \"HolderLevelId\" = 2");

        migrationBuilder.AddForeignKey(
            name: "FK_Features_Units_HolderLevelId_HolderUnitId",
            table: "Features",
            columns: new[] { "HolderLevelId", "HolderUnitId" },
            principalTable: "Units",
            principalColumns: new[] { "LevelId", "Id" },
            onDelete: ReferentialAction.SetNull);

        // Each item goes to the lowest upper-unit number that claims it. Every other claimant loses it: the loss is
        // written down for the upgrade notes, with the active Deliveries of that unit it leaves, and then it leaves them.
        // Archived Deliveries keep what they held when they were closed.
        migrationBuilder.Sql(@"UPDATE ""Features"" SET ""HolderLevelId"" = 2, ""HolderUnitId"" = (
    SELECT MIN(claim.""PortfoliosId"") FROM ""FeaturePortfolio"" claim WHERE claim.""FeaturesId"" = ""Features"".""Id"");");

        migrationBuilder.Sql(@"INSERT INTO ""ItemsMovedAtUpgrade"" (""ItemId"", ""ItemReferenceId"", ""ItemName"", ""LostByUnitId"", ""LostByName"", ""HolderUnitId"", ""HolderName"", ""LeftDeliveryId"", ""LeftDeliveryName"")
SELECT item.""Id"", item.""ReferenceId"", item.""Name"", claim.""PortfoliosId"", loser.""Name"", item.""HolderUnitId"", holder.""Name"", delivery.""Id"", delivery.""Name""
FROM ""Features"" item
JOIN ""FeaturePortfolio"" claim ON claim.""FeaturesId"" = item.""Id"" AND claim.""PortfoliosId"" <> item.""HolderUnitId""
JOIN ""Units"" loser ON loser.""LevelId"" = 2 AND loser.""Id"" = claim.""PortfoliosId""
JOIN ""Units"" holder ON holder.""LevelId"" = 2 AND holder.""Id"" = item.""HolderUnitId""
LEFT JOIN ""Deliveries"" delivery ON delivery.""PortfolioId"" = claim.""PortfoliosId"" AND delivery.""ArchivedOn"" IS NULL
    AND EXISTS (SELECT 1 FROM ""DeliveryFeature"" link WHERE link.""DeliveryId"" = delivery.""Id"" AND link.""FeaturesId"" = item.""Id"");");

        migrationBuilder.Sql(@"DELETE FROM ""DeliveryFeature"" WHERE EXISTS (
    SELECT 1 FROM ""Deliveries"" delivery
    JOIN ""Features"" item ON item.""Id"" = ""DeliveryFeature"".""FeaturesId""
    JOIN ""FeaturePortfolio"" claim ON claim.""FeaturesId"" = item.""Id"" AND claim.""PortfoliosId"" = delivery.""PortfolioId""
    WHERE delivery.""Id"" = ""DeliveryFeature"".""DeliveryId"" AND delivery.""ArchivedOn"" IS NULL AND delivery.""PortfolioId"" <> item.""HolderUnitId"");");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Features_Units_HolderLevelId_HolderUnitId",
            table: "Features");

        migrationBuilder.DropTable(
            name: "ItemsMovedAtUpgrade");

        migrationBuilder.DropIndex(
            name: "IX_Features_HolderLevelId_HolderUnitId",
            table: "Features");

        migrationBuilder.DropCheckConstraint(
            name: "CK_Features_HolderLevelId",
            table: "Features");

        migrationBuilder.DropColumn(
            name: "HolderLevelId",
            table: "Features");

        migrationBuilder.DropColumn(
            name: "HolderUnitId",
            table: "Features");
    }
}
