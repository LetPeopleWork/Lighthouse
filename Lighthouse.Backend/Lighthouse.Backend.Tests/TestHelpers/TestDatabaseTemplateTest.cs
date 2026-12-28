using Lighthouse.Backend.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using System.Security.Cryptography;

namespace Lighthouse.Backend.Tests.TestHelpers
{
    /// <summary>The database a test copies is the one the migrations make, and it never outlives the migrations it was built from.</summary>
    [TestFixture]
    public class TestDatabaseTemplateTest
    {
        private string directory = null!;

        [SetUp]
        public void SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), $"lighthouse-template-{Guid.NewGuid():N}");
            Directory.CreateDirectory(directory);
        }

        [TearDown]
        public void TearDown() => Directory.Delete(directory, recursive: true);

        [Test]
        public void A_copied_database_has_no_pending_migration()
        {
            var copy = Path.Combine(directory, "copy.db");

            TestDatabaseTemplate.CopyTo(copy);

            ThenNoMigrationIsPendingIn(copy);
        }

        [Test]
        public void A_newly_built_template_has_no_pending_migration()
        {
            var template = TestDatabaseTemplate.EnsureBuilt(directory);

            ThenNoMigrationIsPendingIn(template);
        }

        [Test]
        public void The_template_is_named_after_the_content_of_the_migrations_file()
        {
            var migrations = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Lighthouse.Migrations.Sqlite.dll"));
            var hash = Convert.ToHexString(SHA256.HashData(migrations))[..16].ToLowerInvariant();

            var template = TestDatabaseTemplate.EnsureBuilt(directory);

            Assert.That(Path.GetFileName(template), Is.EqualTo($"template_{hash}.db"),
                "The name of the template does not follow the migrations file. A changed migration would then meet the template of an earlier build. "
                + "Take the first 16 hex characters of the SHA-256 of Lighthouse.Migrations.Sqlite.dll.");
        }

        [Test]
        public void A_build_removes_only_the_templates_that_are_older_than_a_day()
        {
            var oldTemplate = AFileLastWritten("template_1111111111111111.db", TimeSpan.FromHours(25));
            var youngTemplate = AFileLastWritten("template_2222222222222222.db", TimeSpan.FromHours(23));
            var oldFileOfAnotherKind = AFileLastWritten("Lighthouse.db", TimeSpan.FromHours(25));

            var built = TestDatabaseTemplate.EnsureBuilt(directory);

            Assert.That(Directory.GetFiles(directory), Is.EquivalentTo(new[] { built, youngTemplate, oldFileOfAnotherKind }),
                $"After a build the folder must hold the new template, the one from 23 hours ago and the file that is no template, but not '{oldTemplate}' from 25 hours ago. "
                + "Every build adds a template, so the old ones pile up, while a younger one may still be in use by another run. Delete only template files older than one day.");
        }

        private string AFileLastWritten(string name, TimeSpan ago)
        {
            var path = Path.Combine(directory, name);
            File.WriteAllText(path, "from an earlier build");
            File.SetLastWriteTimeUtc(path, DateTime.UtcNow - ago);
            return path;
        }

        private static void ThenNoMigrationIsPendingIn(string path)
        {
            var options = new DbContextOptionsBuilder<LighthouseAppContext>()
                .UseSqlite($"DataSource={path};Pooling=False", DatabaseConfigurator.ConfigureSqlite)
                .Options;
            using var context = new LighthouseAppContext(options, new FakeCryptoService(), NullLogger<LighthouseAppContext>.Instance);

            var pending = context.Database.GetPendingMigrations().ToList();

            Assert.That(pending, Is.Empty,
                $"{pending.Count} migrations are pending, so the database was not built by them and can differ from the one users have. Build the template by running the migrations.");
        }
    }
}
