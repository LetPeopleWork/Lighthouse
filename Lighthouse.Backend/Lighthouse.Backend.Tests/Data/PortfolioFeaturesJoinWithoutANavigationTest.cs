using System.Reflection;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Platform.Encryption;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.StoredData
{
    /// <summary>
    /// The Features a Portfolio holds belong to Work Items, so a Portfolio has no way to load them: the link between the
    /// two is kept only on the Feature, which lists the Portfolios holding it. The link is still stored in today's
    /// FeaturePortfolio table, with the Feature column and the Portfolio's level and number columns, each going with its row when that row is deleted, on both
    /// database providers. This is checked on the model EF builds from the mapping code, not against the migrations, so
    /// a new migration that renames a column cannot make it pass. Nothing is connected to.
    /// </summary>
    [TestFixture]
    public class PortfolioFeaturesJoinWithoutANavigationTest
    {
        private const string JoinTable = "FeaturePortfolio";
        private const string TheFeaturesListOfAFeature = "Portfolios";
        private const string FeatureColumn = "FeaturesId";
        private const string PortfolioColumn = "PortfoliosLevelId, PortfoliosId";

        private static readonly string[] Providers = ["SQLite", "PostgreSQL"];

        private readonly Dictionary<string, IModel> modelByProvider = [];

        [OneTimeSetUp]
        public void BuildTheMappedModelOfEachProvider()
        {
            modelByProvider["SQLite"] = MappedModel(new DbContextOptionsBuilder<LighthouseAppContext>()
                .UseSqlite("Data Source=not-opened.db").Options);
            modelByProvider["PostgreSQL"] = MappedModel(new DbContextOptionsBuilder<LighthouseAppContext>()
                .UseNpgsql("Host=not-opened;Database=not-opened").Options);
        }

        // EF gives every many-to-many list an inverse on the other side. Without a Portfolio member that inverse is a
        // shadow entry in the model only, and no member on Portfolio would hold Features loaded through it, so it is left out.
        [TestCaseSource(nameof(Providers))]
        public void APortfolioHasNoWayToLoadTheFeaturesItHolds(string provider)
        {
            var portfolio = EntityIn(provider, typeof(Portfolio));

            var reachingTheFeatures = portfolio.GetNavigations().Where(n => n.TargetEntityType.ClrType == typeof(Feature))
                .Select(n => $"Portfolio.{n.Name}")
                .Concat(portfolio.GetSkipNavigations().Where(n => n.TargetEntityType.ClrType == typeof(Feature) && !n.IsShadowProperty())
                    .Select(n => $"Portfolio.{n.Name}"))
                .Concat(MembersReachingAFeature(typeof(Portfolio)))
                .Distinct();

            Assert.That(reachingTheFeatures, Is.Empty,
                $"On {provider} a Portfolio still reaches the Features it holds through the members named here, each a navigation or member a caller can load or read through. "
                + "Loading a Portfolio then loads the Feature graph that belongs to Work Items. "
                + "Remove the members, keep the link on the Feature's list of Portfolios, and read a Portfolio's Features through Work Items.");
        }

        [TestCaseSource(nameof(Providers))]
        public void AFeatureStillListsThePortfoliosHoldingItThroughTodaysJoinColumns(string provider)
        {
            var portfoliosOfAFeature = EntityIn(provider, typeof(Feature)).FindSkipNavigation(TheFeaturesListOfAFeature);

            Assert.That(portfoliosOfAFeature, Is.Not.Null,
                $"On {provider} a Feature no longer lists the Portfolios holding it, so nothing links a Feature to its Portfolios. "
                + $"Keep the many-to-many list {TheFeaturesListOfAFeature} on Feature.");
            var join = portfoliosOfAFeature!.JoinEntityType;
            using (Assert.EnterMultipleScope())
            {
                Assert.That(portfoliosOfAFeature.TargetEntityType.ClrType, Is.EqualTo(typeof(Portfolio)),
                    $"On {provider} a Feature's list {TheFeaturesListOfAFeature} holds {portfoliosOfAFeature.TargetEntityType.ClrType.Name}, not Portfolio. Point it at Portfolio.");
                Assert.That(join.GetTableName(), Is.EqualTo(JoinTable),
                    $"On {provider} the link between a Feature and its Portfolios is stored in table {join.GetTableName()}. A different table is a schema change. Keep {JoinTable}.");
            }
            ThenTheColumnGoesWithItsRowWhenTheRowIsDeleted(provider, join, FeatureColumn, typeof(Feature));
            ThenTheColumnGoesWithItsRowWhenTheRowIsDeleted(provider, join, PortfolioColumn, typeof(Portfolio));
        }

        private static IModel MappedModel(DbContextOptions<LighthouseAppContext> options)
        {
            using var context = new LighthouseAppContext(options, Mock.Of<ICryptoService>(), Mock.Of<ILogger<LighthouseAppContext>>());
            return context.GetService<IDesignTimeModel>().Model;
        }

        private IEntityType EntityIn(string provider, Type type)
        {
            var entity = modelByProvider[provider].FindEntityType(type);
            Assert.That(entity, Is.Not.Null,
                $"The {provider} model no longer maps {type.Name}, so its table would be dropped. Keep {type.Name} mapped.");
            return entity!;
        }

        private static void ThenTheColumnGoesWithItsRowWhenTheRowIsDeleted(string provider, IEntityType join, string column, Type owner)
        {
            var table = StoreObjectIdentifier.Table(JoinTable);
            var foreignKey = join.GetForeignKeys()
                .SingleOrDefault(fk => string.Join(", ", fk.Properties.Select(p => p.GetColumnName(table))) == column);

            Assert.That(foreignKey, Is.Not.Null,
                $"On {provider} the link of a Feature to its Portfolios has no foreign key in column {column}. The column is today's schema, "
                + $"and EF names it after a navigation unless the mapping states it. Map {JoinTable}.{column} as the foreign key to {owner.Name}.");
            using (Assert.EnterMultipleScope())
            {
                Assert.That(foreignKey!.PrincipalEntityType.ClrType, Is.EqualTo(owner),
                    $"On {provider} {JoinTable}.{column} points at {foreignKey.PrincipalEntityType.ClrType.Name}, not {owner.Name}. Point it at {owner.Name}.");
                Assert.That(foreignKey.DeleteBehavior, Is.EqualTo(DeleteBehavior.Cascade),
                    $"On {provider} deleting a {owner.Name} no longer deletes its links in {JoinTable}. Keep the cascade on {JoinTable}.{column}.");
            }
        }

        private static IEnumerable<string> MembersReachingAFeature(Type owner)
            => owner.GetMembers(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                .Where(m => !m.IsDefined(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute)) && ReachesAFeature(MemberType(m)))
                .Select(m => $"{owner.Name}.{m.Name}");

        private static bool ReachesAFeature(Type? type)
            => type != null
               && (typeof(Feature).IsAssignableFrom(type)
                   || (type != typeof(string) && type.GetInterfaces().Append(type)
                       .Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IEnumerable<>)
                                 && typeof(Feature).IsAssignableFrom(i.GetGenericArguments()[0]))));

        private static Type? MemberType(MemberInfo member) => member switch
        {
            PropertyInfo property => property.PropertyType,
            FieldInfo field => field.FieldType,
            _ => null,
        };
    }
}
