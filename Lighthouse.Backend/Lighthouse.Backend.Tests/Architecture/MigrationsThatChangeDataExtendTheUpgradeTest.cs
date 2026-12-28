using System.Text.RegularExpressions;

namespace Lighthouse.Backend.Tests.Architecture
{
    /// <summary>
    /// A reminder for whoever adds a migration that changes stored data. The upgrade test only sees what its seeded
    /// installation holds, so it stays green when a migration fills or moves something the installation does not have.
    /// </summary>
    [TestFixture]
    public partial class MigrationsThatChangeDataExtendTheUpgradeTest
    {
        /// <summary>The time stamp in the file name of the newest migration the upgrade test was extended for.</summary>
        private const long TheUpgradeTestCoversMigrationsUpTo = 20261223185314;

        [Test]
        public void EveryNewMigrationThatChangesStoredDataIsCoveredByTheUpgradeTest()
        {
            var notCovered = MigrationsNewerThan(TheUpgradeTestCoversMigrationsUpTo)
                .Select(file => (Name: Path.GetFileName(file), Changes: ChangesToStoredData(File.ReadAllText(file))))
                .Where(migration => migration.Changes.Count > 0)
                .Select(migration => $"{migration.Name} ({string.Join(", ", migration.Changes)})")
                .Order(StringComparer.Ordinal)
                .ToList();

            Assert.That(
                notCovered,
                Is.Empty,
                $"WHAT: these migrations change, move or drop stored data, and nobody has said yet that the upgrade test covers them: {string.Join(", ", notCovered)}. " +
                "WHY: the upgrade test only finds a mistake in rows it holds, and a mistake in a shipped migration cannot be undone without a backup. " +
                "HOW: 1. In Data/InstallationOfAnOlderRelease.cs, insert rows that the migration touches; when it changes or drops a stored column, or adds or removes rows, on purpose, add a line to ChangedOnPurpose. " +
                "If the table or the column is newer than release 26.11.28.7, no row there can hold it: add a stop at the last release before your migration first. The comment at the top of that file lists the lines to copy and to change. " +
                "2. In Data/ChecksAfterTheUpgrade.cs, add a check for each column or table the migration fills. " +
                "3. Run UpgradeFromAnOlderReleaseTest (SQLite) and UpgradeFromAnOlderReleaseOnPostgresTests. " +
                $"4. Then raise {nameof(TheUpgradeTestCoversMigrationsUpTo)} in this test to the time stamp in the name of the newest migration, the higher one of the two databases. " +
                "If the migration changes no stored value, for example because its SQL only creates an index, do step 4 only.");
        }

        [TestCase("migrationBuilder.Sql(\"UPDATE Units SET FeatureWIP = 1\");", "Sql")]
        [TestCase("migrationBuilder\n    .Sql(FillTheLevel);", "Sql")]
        [TestCase("migrationBuilder.UpdateData(table: \"Units\", keyColumn: \"Id\", keyValue: 1, column: \"Name\", value: \"\");", "UpdateData")]
        [TestCase("migrationBuilder.InsertData(table: \"Units\", column: \"Id\", value: 1);", "InsertData")]
        [TestCase("migrationBuilder.DeleteData(table: \"Units\", keyColumn: \"Id\", keyValue: 1);", "DeleteData")]
        [TestCase("migrationBuilder.DropColumn(name: \"Name\", table: \"Units\");", "DropColumn")]
        [TestCase("migrationBuilder.DropTable(name: \"Units\");", "DropTable")]
        [TestCase("migrationBuilder.RenameColumn(name: \"Name\", table: \"Units\", newName: \"Title\");", "RenameColumn")]
        [TestCase("migrationBuilder.RenameTable(name: \"Units\", newName: \"Groups\");", "RenameTable")]
        [TestCase("migrationBuilder.AlterColumn<int>(name: \"Name\", table: \"Units\", nullable: false, defaultValue: 0, oldClrType: typeof(string), oldNullable: true);", "AlterColumn")]
        public void AMigrationThatChangesStoredDataIsFound(string up, string change)
        {
            Assert.That(ChangesToStoredData(MigrationWith(up, down: string.Empty)), Is.EqualTo(new[] { change }));
        }

        [TestCase("migrationBuilder.AddColumn<string>(name: \"Note\", table: \"Units\", nullable: true);", "migrationBuilder.DropColumn(name: \"Note\", table: \"Units\");")]
        [TestCase("// No migrationBuilder.Sql(...) is needed: the default fits every row.", "")]
        public void AMigrationThatOnlyAddsAColumnIsLeftAlone(string up, string down)
        {
            Assert.That(ChangesToStoredData(MigrationWith(up, down)), Is.Empty);
        }

        private static List<string> ChangesToStoredData(string migrationSource)
        {
            var up = ExpandOnlyMigrationGuard.ExtractUpMethodBody(ProductionSource.WithoutComments(migrationSource));
            return [.. WaysToChangeStoredData().Matches(up).Select(match => match.Groups["operation"].Value).Distinct()];
        }

        private static List<string> MigrationsNewerThan(long timeStamp)
        {
            var solution = SolutionDirectory();
            string[] projects = ["Lighthouse.Migrations.Postgres", "Lighthouse.Migrations.Sqlite"];
            return [.. projects
                .SelectMany(project => Directory.EnumerateFiles(Path.Combine(solution, project, "Migrations"), "*.cs"))
                .Where(file => !file.EndsWith(".Designer.cs", StringComparison.Ordinal))
                .Where(file => ExpandOnlyMigrationGuard.TimestampOf(file) > timeStamp)];
        }

        private static string SolutionDirectory()
        {
            var directory = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Lighthouse.sln")))
            {
                directory = directory.Parent;
            }

            Assert.That(directory, Is.Not.Null, "Could not locate Lighthouse.sln to find the migrations.");
            return directory!.FullName;
        }

        private static string MigrationWith(string up, string down) =>
            $"protected override void Up(MigrationBuilder migrationBuilder)\n{{\n{up}\n}}\n" +
            $"protected override void Down(MigrationBuilder migrationBuilder)\n{{\n{down}\n}}\n";

        [GeneratedRegex(@"\.\s*(?<operation>Sql|UpdateData|InsertData|DeleteData|DropColumn|DropTable|RenameColumn|RenameTable|AlterColumn)\s*(<[^(]*>\s*)?\(", RegexOptions.None, 1000)]
        private static partial Regex WaysToChangeStoredData();
    }
}
