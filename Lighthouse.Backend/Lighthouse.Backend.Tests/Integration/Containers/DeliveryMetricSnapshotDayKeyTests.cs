using Lighthouse.Backend.Data;
using Lighthouse.Backend.Data.Converters;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Lighthouse.Backend.Tests.Integration.Containers
{
    /// <summary>
    /// A Delivery snapshot is stored under its calendar day, a DateOnly, so no conversion of times to UTC can move it to
    /// another day. A second write on the same day updates the row, and the check for two snapshots on one day only looks
    /// before the day column exists. What an upgrade makes of older rows is checked by
    /// <c>UpgradeFromAnOlderReleaseOnPostgresTests</c> and its twin on SQLite.
    /// </summary>
    [TestFixture]
    [Category("bug-5567-utc-today-anchor")]
    public class DeliveryMetricSnapshotDayKeyTests : IntegrationFixture
    {
        private static readonly DateTime[] InstantsOnOneDay =
        [
            new DateTime(2026, 5, 25, 6, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 5, 25, 18, 0, 0, DateTimeKind.Utc),
        ];

        [Test]
        public async Task RecordedDay_IsADateOnlyKey_AndTheSameDayWriteUpsertsInPlace()
        {
            await WithSqliteAsync(async provider =>
            {
                await AssertNoMigrationIsPendingAsync(provider);

                using var scope = provider.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                var deliveryId = await GivenPersistedDeliveryAsync(context);

                var day = new DateOnly(2026, 5, 25);
                context.DeliveryMetricSnapshots.Add(new DeliveryMetricSnapshot
                {
                    DeliveryId = deliveryId,
                    RecordedDay = day,
                    RecordedAt = day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
                    TotalWork = 10,
                });
                await context.SaveChangesAsync();

                var sameDayRow = await context.DeliveryMetricSnapshots
                    .SingleAsync(snapshot => snapshot.DeliveryId == deliveryId && snapshot.RecordedDay == day);
                sameDayRow.TotalWork = 25;
                await context.SaveChangesAsync();

                var rows = await context.DeliveryMetricSnapshots
                    .Where(snapshot => snapshot.DeliveryId == deliveryId)
                    .ToListAsync();

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(rows, Has.Count.EqualTo(1),
                        "a second write for the same delivery-day must update in place, not append");
                    Assert.That(rows[0].TotalWork, Is.EqualTo(25),
                        "the in-place update must be the one that survived");
                    Assert.That(rows[0].RecordedDay, Is.EqualTo(day),
                        "the day key must be the DateOnly that was written");
                }
            });
        }

        /// <summary>
        /// The guard is a PRE-check for one pending migration, not a standing invariant. Once the
        /// day key is in place the legacy instant column no longer decides anything, and two rows
        /// that share a legacy calendar day but hold different day keys are a perfectly legal
        /// population. A guard that kept firing on them would refuse startup on every restart, for
        /// ever, over data the schema now permits - the one failure mode worse than the collision
        /// it exists to report.
        /// </summary>
        [Test]
        public async Task LegacyInstantsSharingACalendarDay_AfterTheMigrationApplied_NoLongerBlockStartup()
        {
            await WithSqliteAsync(async provider =>
            {
                await AssertNoMigrationIsPendingAsync(provider);

                using var scope = provider.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                var deliveryId = await GivenPersistedDeliveryAsync(context);

                context.DeliveryMetricSnapshots.AddRange(
                    new DeliveryMetricSnapshot
                    {
                        DeliveryId = deliveryId,
                        RecordedDay = new DateOnly(2026, 5, 25),
                        RecordedAt = InstantsOnOneDay[0],
                    },
                    new DeliveryMetricSnapshot
                    {
                        DeliveryId = deliveryId,
                        RecordedDay = new DateOnly(2026, 5, 26),
                        RecordedAt = InstantsOnOneDay[1],
                    });
                await context.SaveChangesAsync();

                Assert.DoesNotThrow(
                    () => DeliveryMetricSnapshotDayCollisionGuard.EnsureNoCollisions(context),
                    "nothing is pending, so the guard must not even look at the legacy column");
            });
        }

        /// <summary>
        /// The point of the day key: the global convention attaches
        /// UtcDateTimeConverter to Properties&lt;DateTime&gt;() only, so the day key cannot be
        /// shifted by a zone conversion - not on write, not on a query parameter. Asserted
        /// structurally (no converter on the property) AND behaviourally (a Kind=Local instant on
        /// the sibling DateTime column goes through the converter while the DateOnly does not).
        /// </summary>
        [Test]
        public async Task RecordedDay_IsExemptFromTheGlobalUtcDateTimeConverter()
        {
            await WithSqliteAsync(async provider =>
            {
                await AssertNoMigrationIsPendingAsync(provider);

                int deliveryId;
                var day = new DateOnly(2026, 5, 25);
                var localInstant = DateTime.SpecifyKind(new DateTime(2026, 5, 25, 0, 30, 0), DateTimeKind.Local);

                using (var writeScope = provider.CreateScope())
                {
                    var writeContext = writeScope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                    deliveryId = await GivenPersistedDeliveryAsync(writeContext);

                    var entityType = writeContext.Model.FindEntityType(typeof(DeliveryMetricSnapshot))!;

                    using (Assert.EnterMultipleScope())
                    {
                        Assert.That(
                            entityType.FindProperty(nameof(DeliveryMetricSnapshot.RecordedDay))!.GetValueConverter(),
                            Is.Null,
                            "the DateOnly day key must carry no value converter - that exemption is the point of the step");
                        Assert.That(
                            entityType.FindProperty(nameof(DeliveryMetricSnapshot.RecordedAt))!.GetValueConverter(),
                            Is.TypeOf<UtcDateTimeConverter>(),
                            "the legacy DateTime column must still be converted, which is what the day key escapes");
                    }

                    writeContext.DeliveryMetricSnapshots.Add(new DeliveryMetricSnapshot
                    {
                        DeliveryId = deliveryId,
                        RecordedDay = day,
                        RecordedAt = localInstant,
                    });
                    await writeContext.SaveChangesAsync();
                }

                using var readScope = provider.CreateScope();
                var readContext = readScope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                var reloaded = await readContext.DeliveryMetricSnapshots
                    .AsNoTracking()
                    .SingleAsync(snapshot => snapshot.DeliveryId == deliveryId);

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(reloaded.RecordedDay, Is.EqualTo(day),
                        "the DateOnly day key must round-trip byte-identically even when the sibling instant is Kind=Local");
                    Assert.That(reloaded.RecordedAt, Is.EqualTo(localInstant.ToUniversalTime()),
                        "the sibling DateTime went through UtcDateTimeConverter - proof the converter is live on this entity");
                }
            });
        }

        private static async Task<int> GivenPersistedDeliveryAsync(LighthouseAppContext context)
        {
            var portfolio = new Portfolio
            {
                Name = $"Portfolio {Guid.NewGuid():N}",
                StoredOn = new WorkTrackingSystemConnection
                {
                    Name = "Connection",
                    WorkTrackingSystem = WorkTrackingSystems.Jira,
                },
            };

            context.Portfolios.Add(portfolio);
            await context.SaveChangesAsync();

            var delivery = new Delivery("Release 1", TestToday.AFutureDate, portfolio.Id);
            context.Deliveries.Add(delivery);
            await context.SaveChangesAsync();

            return delivery.Id;
        }

        private static async Task AssertNoMigrationIsPendingAsync(ServiceProvider provider)
        {
            using var scope = provider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

            var pending = await context.Database.GetPendingMigrationsAsync();
            Assert.That(pending, Is.Empty,
                "the generated AddDeliveryMetricSnapshotRecordedDay migration must apply cleanly on a real provider");
        }

        private static async Task WithSqliteAsync(Func<ServiceProvider, Task> assertion)
        {
            var databaseFile = Path.Combine(Path.GetTempPath(), $"lighthouse-delivery-metric-day-key-{Guid.NewGuid():N}.db");
            try
            {
                TestDatabaseTemplate.CopyTo(databaseFile);
                await using var provider = BuildSqliteProvider($"Data Source={databaseFile};Pooling=False");
                await assertion(provider);
            }
            finally
            {
                if (File.Exists(databaseFile))
                {
                    File.Delete(databaseFile);
                }
            }
        }

        private static ServiceProvider BuildSqliteProvider(string connectionString)
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton<ICryptoService, FakeCryptoService>();
            services.AddDbContext<LighthouseAppContext>(options =>
                options.UseSqlite(connectionString, sqlite => sqlite.MigrationsAssembly("Lighthouse.Migrations.Sqlite")).AddInterceptors(ConnectionsOfUnitsAreStoredFirst.Instance));

            return services.BuildServiceProvider();
        }
    }
}
