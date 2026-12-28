namespace Lighthouse.Backend.Tests.Architecture
{
    [TestFixture]
    public class PostgresContainerSharingGuardTest
    {
        // One Postgres server serves the whole test run, and every test gets a database of its own on it.
        private static readonly Dictionary<string, string> AllowedFileReasons = new Dictionary<string, string>
        {
            ["SharedPostgresContainer.cs"] = "the owner of the one server, which it starts when a test first asks for a database",
        };

        // Split so that this file does not match its own scan.
        private static readonly string[] WaysToStartAServer =
        [
            "new PostgreSql" + "Builder(",
            "PostgresContainerFixture" + ".StartFreshAsync(",
            "SharedPostgresContainer" + ".StartAsync(",
        ];

        [Test]
        public void NoTestFileStartsItsOwnPostgresContainerWithoutBeingOnTheAllowlist()
        {
            var offenders = FilesStartingAContainer()
                .Where(name => !AllowedFileReasons.ContainsKey(name))
                .OrderBy(name => name)
                .ToList();

            Assert.That(
                offenders,
                Is.Empty,
                "These files start a Postgres server of their own, which costs seconds each time, and one server serves " +
                "the whole test run. Ask SharedPostgresContainer for a new database instead: it starts the server at the " +
                "first request and stops it after the run, so a test starts and disposes nothing. A lock, a second writer " +
                "or an older schema needs a database of its own, not a server. Offenders: " + string.Join(", ", offenders));
        }

        [Test]
        public void EveryAllowlistedFileStillStartsItsOwnPostgresContainer()
        {
            var starting = FilesStartingAContainer().ToHashSet();

            var stale = AllowedFileReasons.Keys
                .Where(name => !starting.Contains(name))
                .OrderBy(name => name)
                .ToList();

            Assert.That(
                stale,
                Is.Empty,
                "These files no longer start a Postgres server themselves. Remove them from the allowlist. If the owner " +
                "of the shared server is named, it starts the server in a way this guard does not look for: add that way. " +
                "Stale entries: " + string.Join(", ", stale));
        }

        private static IEnumerable<string> FilesStartingAContainer()
        {
            var testProjectDirectory = Path.Combine(FindSolutionDirectory(), "Lighthouse.Backend.Tests");
            var separator = Path.DirectorySeparatorChar;

            return Directory.EnumerateFiles(testProjectDirectory, "*.cs", SearchOption.AllDirectories)
                .Where(file => !file.Contains($"{separator}obj{separator}", StringComparison.Ordinal)
                    && !file.Contains($"{separator}bin{separator}", StringComparison.Ordinal))
                .Where(StartsAServer)
                .Select(file => Path.GetFileName(file));
        }

        private static bool StartsAServer(string file)
        {
            var source = File.ReadAllText(file);
            return Array.Exists(WaysToStartAServer, way => source.Contains(way, StringComparison.Ordinal));
        }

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
