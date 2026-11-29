using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lighthouse.Backend.Migrations;

/// <inheritdoc />
public partial class _20261129142526_FeatureWipIsANumber : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Feature WIP is a whole number of at least 1 and the auto-adjust is gone. A stored value below 1 already
        // forecast as 1, so raising it changes no forecast; switching the flag off keeps a rolled-back release from
        // adjusting the Feature WIP again.
        migrationBuilder.Sql("""UPDATE "Teams" SET "FeatureWIP" = 1 WHERE "FeatureWIP" < 1;""");
        migrationBuilder.Sql("""UPDATE "Teams" SET "AutomaticallyAdjustFeatureWIP" = 0;""");
        migrationBuilder.Sql("""UPDATE "LeafCapacities" SET "FeatureWip" = 1 WHERE "FeatureWip" < 1;""");
        migrationBuilder.Sql("""UPDATE "LeafCapacities" SET "AutomaticallyAdjustFeatureWip" = 0;""");
    }

    /// <inheritdoc />
    /// <remarks>Empty on purpose: the values below 1 cannot be recovered, and the previous release reads the new ones correctly.</remarks>
    protected override void Down(MigrationBuilder migrationBuilder)
    {
    }
}
