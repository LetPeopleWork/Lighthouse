using System.Data.Common;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Lighthouse.Backend.Tests.Services.Implementation.Repositories
{
    /// <summary>
    /// A list of Features takes several statements to read. When a refresh stores a new Feature between two
    /// of them, the list is read again instead of failing the page that asked for it.
    /// </summary>
    [TestFixture]
    public class FeatureListsDuringARefreshTest
    {
        private const int FirstFreeId = 10;
        private static readonly string[] BothFeatures = ["ALREADY-THERE", "ADDED-9"];

        private SqliteConnection connection = null!;
        private LighthouseAppContext refreshing = null!;
        private RefreshBetweenTwoStatements refresh = null!;
        private int platformId;

        [SetUp]
        public async Task SetUp()
        {
            connection = new SqliteConnection("DataSource=:memory:");
            await connection.OpenAsync();
            refresh = new RefreshBetweenTwoStatements(StoreAFeature);

            // Opened before any list is read: SQLite sets a connection up only while no statement is running on it.
            refreshing = AContext();
            await refreshing.Database.EnsureCreatedAsync();
            var platform = new Portfolio { Name = "Platform", StoredOn = AConnection("Platform") };
            refreshing.Teams.Add(new Team { Name = "Atlas", StoredOn = AConnection("Atlas") });
            refreshing.Portfolios.Add(platform);
            await refreshing.SaveChangesAsync();
            platformId = platform.Id;

            StoreAFeature(FirstFreeId, "ALREADY-THERE");
        }

        [TearDown]
        public void TearDown()
        {
            refreshing.Dispose();
            connection.Dispose();
        }

        [Test]
        public void A_Feature_stored_while_the_list_is_read_is_part_of_the_answer()
        {
            refresh.StoresNext(1);

            var read = TheFeaturesOfPlatform();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(read.Select(feature => feature.ReferenceId), Is.EquivalentTo(BothFeatures));
                Assert.That(read.Select(feature => feature.FeatureWork.Count), Is.All.EqualTo(1));
            }
        }

        [Test]
        public void A_list_that_changes_at_every_try_is_given_up_after_the_third()
        {
            refresh.StoresNext(int.MaxValue);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(TheFeaturesOfPlatform, Throws.TypeOf<DbQueryConcurrencyException>());
                Assert.That(refresh.Stored, Is.EqualTo(3));
            }
        }

        private IReadOnlyList<Feature> TheFeaturesOfPlatform()
        {
            var ordering = new Mock<IFeatureOrdering>();
            ordering.Setup(o => o.Order(It.IsAny<IEnumerable<Feature>>())).Returns((IEnumerable<Feature> features) => features);
            using var context = AContext(refresh);

            return new FeatureRepository(context, ordering.Object, NullLogger<FeatureRepository>.Instance).FeaturesOfUpperUnits([platformId])[platformId];
        }

        // A lower id than any Feature read so far, so the statement that is already running has passed its place.
        private void StoreAFeature(int id, string referenceId)
        {
            var feature = new Feature(refreshing.Teams.Local.Single(), 2) { Id = id, Name = referenceId, ReferenceId = referenceId, Order = referenceId };
            feature.UpperUnits.Add(refreshing.Portfolios.Local.Single());
            refreshing.Features.Add(feature).Property(item => item.HolderUnitId).CurrentValue = platformId;
            refreshing.SaveChanges();
        }

        private LighthouseAppContext AContext(params IInterceptor[] interceptors)
        {
            var options = new DbContextOptionsBuilder<LighthouseAppContext>()
                .UseSqlite(connection, sqlite => sqlite.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery))
                .AddInterceptors(ConnectionsOfUnitsAreStoredFirst.Instance)
                .AddInterceptors(interceptors)
                .Options;

            return new LighthouseAppContext(options, new Mock<ICryptoService>().Object, Mock.Of<ILogger<LighthouseAppContext>>());
        }

        private static WorkTrackingSystemConnection AConnection(string owner)
            => new() { Name = $"{owner} Connection", WorkTrackingSystem = WorkTrackingSystems.Jira, AuthenticationMethodKey = "pat" };

        private sealed class RefreshBetweenTwoStatements(Action<int, string> store) : DbCommandInterceptor
        {
            private int left;

            public int Stored { get; private set; }

            public void StoresNext(int times) => left = times;

            public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
            {
                if (left > 0 && command.CommandText.Contains("JOIN \"FeatureWork\"", StringComparison.Ordinal))
                {
                    left--;
                    Stored++;
                    var id = FirstFreeId - Stored;
                    store(id, $"ADDED-{id}");
                }

                return result;
            }
        }
    }
}
