using Lighthouse.Backend.Data;
using Lighthouse.Backend.Modules.WorkItems.Domain;
using Lighthouse.Backend.Platform.Encryption;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.WorkItems.Adapters.Persistence
{
    /// <summary>
    /// The test databases are built from the model in code, so a guess mapped to another table than the one the
    /// migrations create would pass every database test and fail only on an upgraded instance. The model is compared
    /// with the migrations' snapshot without opening a database.
    /// </summary>
    [TestFixture]
    public class DefaultSizeGuessConfigurationTest
    {
        [Test]
        public void TheGuessIsMappedToTheTableTheMigrationsCreate()
        {
            using var context = new LighthouseAppContext(
                new DbContextOptionsBuilder<LighthouseAppContext>()
                    .UseSqlite("Data Source=not-opened.db", sqlite => sqlite.MigrationsAssembly("Lighthouse.Migrations.Sqlite"))
                    .Options,
                Mock.Of<ICryptoService>(),
                Mock.Of<ILogger<LighthouseAppContext>>());

            var mapped = context.Model.FindEntityType(typeof(DefaultSizeGuess))!.GetTableName();
            var migrated = context.GetService<IMigrationsAssembly>().ModelSnapshot!.Model.FindEntityType(typeof(DefaultSizeGuess).FullName!)!.GetTableName();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(migrated, Is.EqualTo("DefaultSizeGuesses"));
                Assert.That(mapped, Is.EqualTo(migrated));
            }
        }
    }
}
