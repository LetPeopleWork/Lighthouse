using System.Text.RegularExpressions;

namespace Lighthouse.Backend.Tests.Architecture
{
    [TestFixture]
    public partial class WebHostStartsFromTheTemplateGuardTest
    {
        private const string PendingMigrations = "needs a database that still has pending migrations";
        private const string TestsTheFactory = "tests the web host factory itself, also with the copy switched off";
        private const string BeingMovedOffTheWebHost = "is being moved off the web host or deleted in Story 6380";

        private static readonly Dictionary<string, string> AllowedFileReasons = new Dictionary<string, string>
        {
            ["HealthCheckTestHost.cs"] = PendingMigrations,
            ["TestWebApplicationFactoryTest.cs"] = TestsTheFactory,
            ["Slice00OneForecastPerBatchScenarios.cs"] = BeingMovedOffTheWebHost,
            ["QuietWriteBackAcceptanceTest.cs"] = BeingMovedOffTheWebHost,
        };

        [Test]
        public void NoTestWithAWebHostBuildsItsDatabaseFromTheModelWithoutAReason()
        {
            var offenders = FilesThatBuildFromTheModel()
                .Where(name => !AllowedFileReasons.ContainsKey(name))
                .OrderBy(name => name)
                .ToList();

            Assert.That(
                offenders,
                Is.Empty,
                "These files use the web host factory and build the database from the model, which misses the defaults, tables " +
                "and rows that only the migrations make. TestWebApplicationFactory hands out a copy of an already migrated " +
                "database, so the set-up needs no line for the schema: remove EnsureCreated, and remove an EnsureDeleted before " +
                "it as well, because a delete in the set-up throws the copy away and leaves that context without a database. " +
                "An EnsureDeleted in the tear-down stays. A context made outside the factory takes " +
                "TestDatabaseTemplate.CopyTo(path) before the first connection to that path. " +
                $"{offenders.Count} offenders: " + string.Join(", ", offenders));
        }

        [Test]
        public void EveryFileWithAReasonToBuildFromTheModelStillDoes()
        {
            var building = FilesThatBuildFromTheModel().ToHashSet();

            var stale = AllowedFileReasons
                .Where(entry => !building.Contains(entry.Key))
                .Select(entry => $"{entry.Key} ({entry.Value})")
                .OrderBy(entry => entry)
                .ToList();

            Assert.That(
                stale,
                Is.Empty,
                "These files are on the list of files with a web host that may build the database from the model, but no longer " +
                "do. A line that stays would let the file start doing it again unseen. Remove them from the list. " +
                "Stale entries: " + string.Join(", ", stale));
        }

        [TestCase("private WebApplicationFactory<Program> host; await context.Database\n    .EnsureCreatedAsync(token);")]
        [TestCase("new TestWebApplicationFactory<Program>(); Open(\"http://localhost\"); context.Database.EnsureCreated();")]
        public void AWebHostWithADatabaseFromTheModelIsFound(string source)
        {
            Assert.That(BuildsFromTheModel(source), Is.True);
        }

        [TestCase("new TestWebApplicationFactory<Program>(); // context.Database.EnsureCreated() is not needed")]
        [TestCase("new TestWebApplicationFactory<Program>(); Assert.Fail(\"context.Database.EnsureCreated() threw\");")]
        [TestCase("/* no WebApplicationFactory here */ context.Database.EnsureCreated();")]
        public void AMentionOrADatabaseWithoutAWebHostIsNotFound(string source)
        {
            Assert.That(BuildsFromTheModel(source), Is.False);
        }

        private static IEnumerable<string> FilesThatBuildFromTheModel()
        {
            var testProjectDirectory = Path.Combine(FindSolutionDirectory(), "Lighthouse.Backend.Tests");
            var separator = Path.DirectorySeparatorChar;

            return Directory.EnumerateFiles(testProjectDirectory, "*.cs", SearchOption.AllDirectories)
                .Where(file => !file.Contains($"{separator}obj{separator}", StringComparison.Ordinal)
                    && !file.Contains($"{separator}bin{separator}", StringComparison.Ordinal))
                .Where(file => BuildsFromTheModel(File.ReadAllText(file)))
                .Select(file => Path.GetFileName(file));
        }

        // Comments and the text between quotes are taken out first, so only code counts, also for this file.
        private static bool BuildsFromTheModel(string source)
        {
            if (!UsesAWebHostAndBuilds(source))
            {
                return false;
            }

            return UsesAWebHostAndBuilds(TextBetweenQuotes().Replace(ProductionSource.WithoutComments(source), "\"\""));
        }

        private static bool UsesAWebHostAndBuilds(string code) =>
            code.Contains("WebApplicationFactory", StringComparison.Ordinal) && BuildingFromTheModel().IsMatch(code);

        [GeneratedRegex(@"""(\\.|[^""\\\n])*""", RegexOptions.None, 1000)]
        private static partial Regex TextBetweenQuotes();

        [GeneratedRegex(@"\.EnsureCreated(Async)?\s*\(", RegexOptions.None, 1000)]
        private static partial Regex BuildingFromTheModel();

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
