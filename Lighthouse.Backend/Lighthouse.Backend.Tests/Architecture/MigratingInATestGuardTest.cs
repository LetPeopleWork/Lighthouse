using System.Text.RegularExpressions;

namespace Lighthouse.Backend.Tests.Architecture
{
    [TestFixture]
    public partial class MigratingInATestGuardTest
    {
        private const string OlderSchema = "goes through an older schema";
        private const string StartUp = "tests the start-up";
        private const string PendingMigrations = "tells a migrated database from one with pending migrations";
        private const string BuildsTheTemplate = "builds the template the other tests copy";
        private const string ChecksTheTemplate = "checks the template against a schema that the migrations build without it";

        private static readonly Dictionary<string, string> AllowedFileReasons = new Dictionary<string, string>
        {
            ["BlockedRuleSetMigrationTests.cs"] = OlderSchema,
            ["ConnectionDefaultsUpgradeMigrationTests.cs"] = OlderSchema,
            ["DeliveryMetricSnapshotDayKeyMigrationTests.cs"] = OlderSchema,
            ["FeatureWipUpgradeMigrationTests.cs"] = OlderSchema,
            ["OneHolderPerItemTest.cs"] = OlderSchema,
            ["ParentSourcesUpgradeMigrationTests.cs"] = OlderSchema,
            ["RolesAndReportsOnAnyLevelTest.cs"] = OlderSchema,
            ["RowsSayTheLevelOfTheirUnitTest.cs"] = OlderSchema,
            ["UnitsTableUpgradeTest.cs"] = OlderSchema,
            ["ConcurrentStartupMigrationTests.cs"] = StartUp,
            ["HealthCheckTestHost.cs"] = PendingMigrations,
            ["MigrationsAppliedHealthCheckTest.cs"] = PendingMigrations,
            ["SharedPostgresContainer.cs"] = BuildsTheTemplate,
            ["TestDatabaseTemplate.cs"] = BuildsTheTemplate,
            ["TestWebApplicationFactoryTest.cs"] = ChecksTheTemplate,
        };

        [Test]
        public void NoTestFileMigratesADatabaseWithoutAReason()
        {
            var offenders = FilesThatMigrate()
                .Where(name => !AllowedFileReasons.ContainsKey(name))
                .OrderBy(name => name)
                .ToList();

            Assert.That(
                offenders,
                Is.Empty,
                "These files run the migrations themselves, which costs seconds for each database, and a copy of an already " +
                "migrated database has the same tables, defaults and rows. Start from a copy instead. On SQLite: " +
                "TestDatabaseTemplate.CopyTo(path), before the first connection to that path. On Postgres: ask " +
                "SharedPostgresContainer for a new migrated database. Do not build the database from the model: that misses " +
                "what only the migrations make. A file may migrate by itself, with its reason on the list in this test, if it " +
                "goes through an older schema, tests the start-up or pending migrations, or builds or checks the template. " +
                $"{offenders.Count} offenders: " + string.Join(", ", offenders));
        }

        [Test]
        public void EveryFileWithAReasonToMigrateStillMigrates()
        {
            var migrating = FilesThatMigrate().ToHashSet();

            var stale = AllowedFileReasons
                .Where(entry => !migrating.Contains(entry.Key))
                .Select(entry => $"{entry.Key} ({entry.Value})")
                .OrderBy(entry => entry)
                .ToList();

            Assert.That(
                stale,
                Is.Empty,
                "These files are on the list of files that may migrate, but do not migrate a database themselves. Remove them " +
                "from the list. If one still migrates, it does so in a way this guard does not look for: add that way. " +
                "Stale entries: " + string.Join(", ", stale));
        }

        [TestCase("await context.Database.MigrateAsync();")]
        [TestCase("context.Database\n    .Migrate();")]
        [TestCase("await context.GetService<IMigrator>().MigrateAsync(earlier);")]
        [TestCase("DatabaseConfigurator.ApplyMigrations(services);")]
        [TestCase("Open(\"http://localhost\"); context.Database.Migrate();")]
        public void ACallThatMigratesIsFound(string source)
        {
            Assert.That(Migrates(source), Is.True);
        }

        [TestCase("// context.Database.Migrate() ran before")]
        [TestCase("Assert.Fail(\"Database.Migrate() threw, so ApplyMigrations and IMigrator did too\");")]
        [TestCase("await MigrateAsync(settings); keys.Migrate();")]
        public void AMentionOrAnUnrelatedNameIsNotTakenForACall(string source)
        {
            Assert.That(Migrates(source), Is.False);
        }

        private static IEnumerable<string> FilesThatMigrate()
        {
            var testProjectDirectory = Path.Combine(FindSolutionDirectory(), "Lighthouse.Backend.Tests");
            var separator = Path.DirectorySeparatorChar;

            return Directory.EnumerateFiles(testProjectDirectory, "*.cs", SearchOption.AllDirectories)
                .Where(file => !file.Contains($"{separator}obj{separator}", StringComparison.Ordinal)
                    && !file.Contains($"{separator}bin{separator}", StringComparison.Ordinal))
                .Where(file => Migrates(File.ReadAllText(file)))
                .Select(file => Path.GetFileName(file));
        }

        // Comments and the text between quotes are taken out first, so only code counts, also for this file.
        private static bool Migrates(string source)
        {
            if (!WaysToMigrate().IsMatch(source))
            {
                return false;
            }

            var code = TextBetweenQuotes().Replace(ProductionSource.WithoutComments(source), "\"\"");
            return WaysToMigrate().IsMatch(code);
        }

        [GeneratedRegex(@"""(\\.|[^""\\\n])*""", RegexOptions.None, 1000)]
        private static partial Regex TextBetweenQuotes();

        [GeneratedRegex(@"Database\w*\s*\.\s*Migrate(Async)?\b|\bApplyMigrations\s*\(|\bIMigrator\b", RegexOptions.IgnoreCase, 1000)]
        private static partial Regex WaysToMigrate();

        private static string FindSolutionDirectory()
        {
            var directory = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Lighthouse.sln")))
            {
                directory = directory.Parent;
            }

            Assert.That(directory, Is.Not.Null, "Could not locate Lighthouse.sln to anchor the source scan.");
            return directory!.FullName;
        }
    }
}
