using System.Reflection;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Forecasting.Domain;
using Lighthouse.Backend.Platform.Encryption;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.StoredData
{
    /// <summary>
    /// EF names the columns of a many-to-many table after the navigations on either side. If such a table is left to
    /// that convention, removing one of its navigations renames a column, which no expand-only migration may do. So each
    /// join table states its own name, columns, key and delete behaviour, and the Forecasting record keeps only the
    /// Portfolio's id. The model read here is the one EF builds from the mapping code; nothing is connected to.
    /// </summary>
    [TestFixture]
    public class JoinTablesArePinnedTest
    {
        private static readonly string[] ThePortfolioIdAlone = ["PortfolioId"];

        private static readonly string[] ThePortfolioLevelAndId = ["PortfolioLevelId", "PortfolioId"];

        private IModel model = null!;

        [OneTimeSetUp]
        public void BuildTheMappedModel()
        {
            var options = new DbContextOptionsBuilder<LighthouseAppContext>()
                .UseSqlite("Data Source=not-opened.db")
                .Options;

            using var context = new LighthouseAppContext(options, Mock.Of<ICryptoService>(), Mock.Of<ILogger<LighthouseAppContext>>());
            model = context.GetService<IDesignTimeModel>().Model;
        }

        [TestCase("FeaturePortfolio", "FeaturesId", typeof(Feature), "PortfoliosLevelId, PortfoliosId", typeof(Portfolio))]
        [TestCase("DeliveryFeature", "DeliveryId", typeof(Delivery), "FeaturesId", typeof(Feature))]
        public void JoinTableKeepsTodaysTableColumnsKeyIndexAndCascade(
            string table, string firstColumn, Type firstOwner, string secondColumn, Type secondOwner)
        {
            var join = JoinEntity(table);

            ThenItIsStoredInTable(join, table);
            ThenItsKeyIs(join, table, firstColumn, secondColumn);
            ThenTheColumnGoesWithItsRowWhenTheRowIsDeleted(join, table, firstColumn, firstOwner);
            ThenTheColumnGoesWithItsRowWhenTheRowIsDeleted(join, table, secondColumn, secondOwner);
            ThenTheSecondKeyColumnIsIndexed(join, table, secondColumn);
        }

        [Test]
        public void AFeatureAndItsPortfoliosStillMeetThroughTheirJoinTable()
        {
            const string table = "FeaturePortfolio";

            ThenAManyToManyNavigationStillGoesThroughIt(JoinEntity(table), table);
        }

        [TestCase("FeaturePortfolio", "FeaturesId", "PortfoliosLevelId, PortfoliosId")]
        [TestCase("DeliveryFeature", "DeliveryId", "FeaturesId")]
        public void JoinTableIsConfiguredExplicitlySoRemovingANavigationCannotRenameItsColumns(
            string table, string firstColumn, string secondColumn)
        {
            var join = (IConventionEntityType)JoinEntity(table);

            using (Assert.EnterMultipleScope())
            {
                ThenTheMappingNamesTheJoinTable(join, table);
                ThenTheMappingNamesTheKey(join, table);
                ThenTheMappingNamesTheColumnAndItsDeleteBehaviour(join, table, firstColumn);
                ThenTheMappingNamesTheColumnAndItsDeleteBehaviour(join, table, secondColumn);
            }
        }

        [Test]
        public void ForecastFingerprintGoesWithItsPortfolioByThePortfolioId()
        {
            var fingerprint = ForecastFingerprintEntity();

            var toPortfolio = fingerprint.GetForeignKeys().SingleOrDefault(fk => fk.PrincipalEntityType.ClrType == typeof(Portfolio));

            Assert.That(toPortfolio, Is.Not.Null,
                "The forecast fingerprint has no foreign key to its Portfolio. Without it a deleted Portfolio leaves its fingerprint behind. Keep the key from (PortfolioLevelId, PortfolioId) to Portfolio.");
            using (Assert.EnterMultipleScope())
            {
                Assert.That(toPortfolio!.Properties.Select(p => p.Name), Is.EqualTo(ThePortfolioLevelAndId),
                    "The forecast fingerprint refers to its Portfolio by columns other than (PortfolioLevelId, PortfolioId). A Portfolio is a unit on its level, so its key is its level and its number. Keep (PortfolioLevelId, PortfolioId) as the foreign key.");
                Assert.That(fingerprint.FindPrimaryKey()!.Properties.Select(p => p.Name), Is.EqualTo(ThePortfolioIdAlone),
                    "The forecast fingerprint is no longer keyed by its Portfolio's id, so a Portfolio could hold more than one. Keep PortfolioId as its key.");
                Assert.That(toPortfolio.IsRequired, Is.True,
                    "The forecast fingerprint may exist without a Portfolio. Today every fingerprint belongs to one. Keep the foreign key required.");
                Assert.That(toPortfolio.DeleteBehavior, Is.EqualTo(DeleteBehavior.Cascade),
                    "Deleting a Portfolio no longer deletes its forecast fingerprint in the database. Keep the cascade on the (PortfolioLevelId, PortfolioId) foreign key.");
            }
        }

        [Test]
        public void ForecastFingerprintHoldsNoNavigationToItsPortfolio()
        {
            var fingerprint = ForecastFingerprintEntity();

            var navigationsInTheModel = fingerprint.GetNavigations().Select(n => $"ForecastFingerprint.{n.Name}")
                .Concat(fingerprint.GetSkipNavigations().Select(n => $"ForecastFingerprint.{n.Name}"));
            var navigationsIntoIt = model.GetEntityTypes()
                .SelectMany(e => e.GetNavigations().Where(n => n.TargetEntityType == fingerprint).Select(n => $"{e.ClrType.Name}.{n.Name}"));
            var portfolioMembers = typeof(ForecastFingerprint)
                .GetMembers(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                .Where(m => MemberType(m) == typeof(Portfolio))
                .Select(m => $"ForecastFingerprint.{m.Name}");

            Assert.That(navigationsInTheModel.Concat(navigationsIntoIt).Concat(portfolioMembers).Distinct(), Is.Empty,
                "Forecasting's fingerprint still reaches into the Portfolio entity, or the Portfolio into it, through the members named here. A navigation across contexts lets one context load and change another's rows. Map the fingerprint to its Portfolio by PortfolioId only and remove the member.");
        }

        private IEntityType JoinEntity(string table)
        {
            var join = model.GetEntityTypes().SingleOrDefault(entity => entity.GetTableName() == table);
            Assert.That(join, Is.Not.Null,
                $"The model has no table {table}. It links two entities today, and losing it drops or renames that table. Map the link as {table}.");
            return join!;
        }

        private IEntityType ForecastFingerprintEntity()
        {
            var fingerprint = model.FindEntityType(typeof(ForecastFingerprint));
            Assert.That(fingerprint, Is.Not.Null,
                "The model no longer maps the forecast fingerprint, so its table would be dropped. Keep ForecastFingerprint mapped.");
            return fingerprint!;
        }

        private static StoreObjectIdentifier Table(string table) => StoreObjectIdentifier.Table(table);

        private static void ThenItIsStoredInTable(IEntityType join, string table)
        {
            Assert.That(join.GetTableName(), Is.EqualTo(table),
                $"The join {table} is stored in table {join.GetTableName()}. A different table name is a schema change. Keep the table {table}.");
        }

        private static void ThenItsKeyIs(IEntityType join, string table, string firstColumn, string secondColumn)
        {
            var key = join.FindPrimaryKey()!.Properties.Select(p => p.GetColumnName(Table(table)));
            Assert.That(string.Join(", ", key), Is.EqualTo($"{firstColumn}, {secondColumn}"),
                $"The key of {table} is ({string.Join(", ", key)}). Another key, or the same columns in another order, is a schema change. Keep the key ({firstColumn}, {secondColumn}).");
        }

        private static void ThenTheColumnGoesWithItsRowWhenTheRowIsDeleted(IEntityType join, string table, string column, Type owner)
        {
            var foreignKey = join.GetForeignKeys().SingleOrDefault(fk => string.Join(", ", fk.Properties.Select(p => p.GetColumnName(Table(table)))) == column);
            Assert.That(foreignKey, Is.Not.Null,
                $"{table} has no foreign key in column {column}. The column is today's schema, and EF names it after a navigation unless the mapping states it. Map {table}.{column} as the foreign key to {owner.Name}.");
            using (Assert.EnterMultipleScope())
            {
                Assert.That(foreignKey!.PrincipalEntityType.ClrType, Is.EqualTo(owner),
                    $"{table}.{column} points at {foreignKey.PrincipalEntityType.ClrType.Name}, not {owner.Name}. Point it at {owner.Name}.");
                Assert.That(foreignKey.IsRequired, Is.True,
                    $"{table}.{column} may be empty. Today every row links two existing rows. Keep the foreign key required.");
                Assert.That(foreignKey.DeleteBehavior, Is.EqualTo(DeleteBehavior.Cascade),
                    $"Deleting a {owner.Name} no longer deletes its {table} rows. Keep the cascade on {table}.{column}.");
            }
        }

        private static void ThenTheSecondKeyColumnIsIndexed(IEntityType join, string table, string column)
        {
            var indexedColumns = join.GetIndexes().Select(i => string.Join(", ", i.Properties.OfType<IProperty>().Select(p => p.GetColumnName(Table(table)))));
            Assert.That(indexedColumns, Does.Contain(column),
                $"{table} has no index on {column} alone. Today's schema has one. Keep the index on {column}.");
        }

        private void ThenAManyToManyNavigationStillGoesThroughIt(IEntityType join, string table)
        {
            var goingThrough = model.GetEntityTypes().SelectMany(e => e.GetSkipNavigations()).Where(n => n.JoinEntityType == join);
            Assert.That(goingThrough, Is.Not.Empty,
                $"No many-to-many navigation goes through {table}, so it is a plain table and no longer links the two sides. Map the many-to-many navigation with {table} as its join.");
        }

        private static void ThenTheMappingNamesTheJoinTable(IConventionEntityType join, string table)
        {
            Assert.That(join.GetTableNameConfigurationSource(), Is.EqualTo(ConfigurationSource.Explicit),
                $"The table name of {table} comes from a convention, not from the mapping. Name the table in the mapping of the many-to-many join.");
        }

        private static void ThenTheMappingNamesTheKey(IConventionEntityType join, string table)
        {
            Assert.That(join.GetPrimaryKeyConfigurationSource(), Is.EqualTo(ConfigurationSource.Explicit),
                $"The key of {table} comes from a convention, not from the mapping. State the key in the mapping of the many-to-many join.");
        }

        private static void ThenTheMappingNamesTheColumnAndItsDeleteBehaviour(IConventionEntityType join, string table, string column)
        {
            var foreignKey = join.GetForeignKeys().Single(fk => string.Join(", ", fk.Properties.Select(p => p.GetColumnName())) == column);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(foreignKey.GetPropertiesConfigurationSource(), Is.EqualTo(ConfigurationSource.Explicit),
                    $"The column {table}.{column} is named by a convention that follows a navigation, so removing that navigation renames it. Name {column} as the foreign key in the mapping.");
                Assert.That(foreignKey.GetDeleteBehaviorConfigurationSource(), Is.EqualTo(ConfigurationSource.Explicit),
                    $"The delete behaviour of {table}.{column} comes from a convention, not from the mapping. State the cascade in the mapping.");
            }
        }

        private static Type? MemberType(MemberInfo member) => member switch
        {
            PropertyInfo property => property.PropertyType,
            FieldInfo field => field.FieldType,
            _ => null,
        };
    }
}
