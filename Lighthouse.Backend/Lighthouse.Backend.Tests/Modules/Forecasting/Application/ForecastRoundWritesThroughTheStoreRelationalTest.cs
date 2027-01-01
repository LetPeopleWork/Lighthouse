using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Collections.Concurrent;
using System.Reflection;
using System.Runtime.ExceptionServices;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Models.WriteBack;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.Forecasting.Adapters.Background;
using Lighthouse.Backend.Modules.Forecasting.Adapters.Persistence;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Forecasting.Application.WriteBack;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Domain;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.OptionalFeatures;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.Promises.Application;
using Lighthouse.Backend.Modules.Promises.Application.Policies;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Adapters.Persistence;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Services.Interfaces.Update;
using Lighthouse.Backend.Tests.API;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.Forecasting.Application
{
    /// <summary>
    /// A forecast round writes the forecasts of a Portfolio's Features through the forecast store, and nothing a
    /// reader sees may change because of it: the round still saves once, after it marked its inputs as running,
    /// announces the new forecasts and then its end only once that save is committed, confirms unchanged
    /// forecasts as current, and leaves the snapshots recorded on earlier days as they were.
    ///
    /// The round runs as the product composes it, over a relational database of the scenario's own and with no
    /// web host. The store, the record of the round's inputs, the event dispatcher and every save are watched on
    /// one timeline, so the order the round does things in is read off what actually happened.
    /// </summary>
    [TestFixture]
    public class ForecastRoundWritesThroughTheStoreRelationalTest
    {
        private const string InputsMarkedRunning = "the round's inputs were marked as running";

        private const string ForecastRowsSaved = "forecast rows were saved and committed";

        private const string ForecastsUpdatedAnnounced = "the Portfolio's new forecasts were announced";

        private const string RoundEndAnnounced = "the end of the round was announced";

        private const string StoreAskedPrefix = "the forecast store was asked to ";

        private const string ConfirmTheForecasts = "ConfirmForecastsAsOf";

        private const int RunsPerForecast = 20;

        private static readonly DateTimeOffset FirstRoundStartsAt = new(2026, 11, 24, 6, 0, 0, TimeSpan.Zero);

        private static readonly DateTimeOffset SecondRoundStartsAt = FirstRoundStartsAt.AddHours(3);

        private static readonly DateOnly Today = DateOnly.FromDateTime(FirstRoundStartsAt.UtcDateTime);

        private static readonly DateOnly Yesterday = Today.AddDays(-1);

        /// <summary>Work Items the Team finished on each of the last ten days, oldest first.</summary>
        private static readonly int[] AStableTenDays = [2, 1, 3, 0, 2, 1, 2, 3, 1, 2];

        private ServicePortHarness harness = null!;

        private RoundTimeline timeline = null!;

        private FakeTimeProvider time = null!;

        private RoundRunner rounds = null!;

        private Mock<IForecastThroughput> forecastThroughput = null!;

        private SeededPortfolio seeded = null!;

        [SetUp]
        public async Task GiveTheScenarioItsOwnDatabaseAndAPortfolioToForecast()
        {
            timeline = new RoundTimeline();
            time = new FakeTimeProvider(FirstRoundStartsAt);
            rounds = new RoundRunner();
            forecastThroughput = new Mock<IForecastThroughput>();
            forecastThroughput
                .Setup(service => service.StatusOf(It.IsAny<Team>(), It.IsAny<Func<DateOnly, ForecastWindow>>(), It.IsAny<ThroughputFilterMode>()))
                .Returns(new ForecastThroughputStatus(RunChartDataGenerator.GenerateThroughput(AStableTenDays), false, null));

            harness = new ServicePortHarness(RegisterTheRoundAsTheProductBuildsIt);
            rounds.RunIn(harness);

            seeded = await GivenAPortfolioWithTwoFeaturesInOneDeliveryAndSnapshotsFromYesterday();
        }

        [TearDown]
        public void RemoveTheScenariosDatabase() => harness.Dispose();

        [Test]
        public void A_computed_round_writes_the_forecasts_through_the_forecast_store_in_one_save_announced_after_it_commits()
        {
            GivenNothingWasForecastYet();

            WhenTheRoundRunsAt(FirstRoundStartsAt);

            ThenTheRoundSucceeded();
            ThenTheForecastStoreWasAskedBeforeTheForecastsWereSaved();
            ThenTheRoundMarkedItsInputsThenSavedOnceThenAnnouncedTheForecastsThenItsEnd();
            ThenEveryFeatureHasACompletionForecastWrittenAt(FirstRoundStartsAt);
        }

        [Test]
        public void A_round_that_finds_its_inputs_unchanged_confirms_the_forecasts_through_the_forecast_store()
        {
            GivenTheRoundRanOnceAt(FirstRoundStartsAt);

            WhenTheRoundRunsAt(SecondRoundStartsAt);

            ThenTheRoundSucceeded();
            ThenTheForecastStoreWasAskedToConfirmTheForecasts();
            ThenNoForecastRowWasSaved();
            ThenEveryForecastRowOfEveryFeatureReadsAsCurrentAt(SecondRoundStartsAt);
        }

        [Test]
        public void A_computed_round_leaves_the_snapshots_recorded_yesterday_as_they_were_and_records_today()
        {
            GivenNothingWasForecastYet();

            WhenTheRoundRunsAt(FirstRoundStartsAt);

            ThenTheRoundSucceeded();
            ThenYesterdaysDeliverySnapshotReadsAsSeeded();
            ThenYesterdaysBlockedCountSnapshotReadsAsSeeded();
            ThenTodaysDeliverySnapshotHoldsALikelihood();
        }

        // --- Given ---

        private async Task<SeededPortfolio> GivenAPortfolioWithTwoFeaturesInOneDeliveryAndSnapshotsFromYesterday()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

            var team = new Team { Name = "Atlas", StoredOn = AConnection("Atlas") };
            context.Teams.Add(team);
            await context.SaveChangesAsync();
            var portfolio = new Portfolio { Name = "Payments", StoredOn = AConnection("Payments") };
            context.Portfolios.Add(portfolio);
            await context.SaveChangesAsync();

            var checkout = AFeature("Checkout", "CHECKOUT-1", "1", team, remaining: 4);
            var refunds = AFeature("Refunds", "REFUNDS-1", "2", team, remaining: 6);
            checkout.UpperUnits.Add(portfolio);
            refunds.UpperUnits.Add(portfolio);

            context.Features.AddRange(checkout, refunds);
            await context.SaveChangesAsync();
            await StoredItemHolders.GiveEachClaimedItemItsHolder(context);

            var delivery = new Delivery("Spring release", FirstRoundStartsAt.UtcDateTime.AddDays(45), portfolio.Id);
            delivery.ReplaceFeatures([checkout.Id, refunds.Id]);

            context.Deliveries.Add(delivery);
            await context.SaveChangesAsync();

            context.DeliveryMetricSnapshots.Add(YesterdaysDeliverySnapshot(delivery.Id));
            context.BlockedCountSnapshots.Add(YesterdaysBlockedCountSnapshot(portfolio.Id));
            await context.SaveChangesAsync();

            return new SeededPortfolio(portfolio.Id, delivery.Id, [checkout.Id, refunds.Id]);
        }

        private void GivenNothingWasForecastYet()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

            Assert.That(context.Set<WhenForecast>().Count(row => seeded.FeatureIds.Contains(row.FeatureId)), Is.Zero,
                "The Features already held forecasts before the round, so the scenario could not tell the round's write from the seed. The set-up must store no forecast.");
        }

        private void GivenTheRoundRanOnceAt(DateTimeOffset instant)
        {
            WhenTheRoundRunsAt(instant);
            ThenTheRoundSucceeded();
            timeline.Clear();
        }

        // --- When ---

        private void WhenTheRoundRunsAt(DateTimeOffset instant)
        {
            time.SetUtcNow(instant);
            using var scope = harness.NewScope();
            scope.ServiceProvider.GetRequiredService<IForecastUpdater>().TriggerImmediateUpdate(seeded.PortfolioId);
        }

        // --- Then ---

        private void ThenTheRoundSucceeded()
            => Assert.That(rounds.WhatTheLastRoundThrew, Is.Null,
                $"The forecast round failed with {rounds.WhatTheLastRoundThrew}. A round over a Portfolio with Features and a Team that delivers must forecast; fix what broke it before reading what it wrote.");

        private void ThenTheForecastStoreWasAskedBeforeTheForecastsWereSaved()
        {
            var seen = timeline.Entries;
            var firstSave = seen.IndexOf(ForecastRowsSaved);
            var storeAsked = seen.FindIndex(entry => entry.StartsWith(StoreAskedPrefix, StringComparison.Ordinal));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(firstSave, Is.GreaterThanOrEqualTo(0),
                    $"The round saved no forecast row. Timeline: {timeline}. A computed round must write the forecasts it drew; make it save them.");
                Assert.That(storeAsked, Is.InRange(0, firstSave),
                    $"The forecast store was not asked for the forecasts before they were saved. Timeline: {timeline}. The forecasts of an item belong to Forecasting and are written only through its store, not through the Feature; make the round load and replace them through the forecast store.");
            }
        }

        private void ThenTheRoundMarkedItsInputsThenSavedOnceThenAnnouncedTheForecastsThenItsEnd()
        {
            string[] expected = [InputsMarkedRunning, ForecastRowsSaved, ForecastsUpdatedAnnounced, RoundEndAnnounced];
            var observed = timeline.Entries.Where(entry => expected.Contains(entry)).ToList();

            Assert.That(observed, Is.EqualTo(expected),
                $"The round did [{string.Join(" | ", observed)}], not [{string.Join(" | ", expected)}]. The round must save every forecast in one transaction, after it marked its inputs as running, and announce the new forecasts and then its end only once that save is committed; a save per Feature, an announcement before the commit or the two announcements swapped break that. Restore one save at that point and the announcements after it.");
        }

        private void ThenEveryFeatureHasACompletionForecastWrittenAt(DateTimeOffset instant)
        {
            var written = CreationTimesOfTheCompletionRows();

            using (Assert.EnterMultipleScope())
            {
                foreach (var featureId in seeded.FeatureIds)
                {
                    Assert.That(written.Where(row => row.FeatureId == featureId).Select(row => row.CreationTime), Is.Not.Empty.And.All.EqualTo(instant.UtcDateTime),
                        $"Feature {featureId} has no completion forecast written by the round at {instant:u}. Every Feature the round gathered must hold the forecast it drew.");
                }
            }
        }

        private void ThenTheForecastStoreWasAskedToConfirmTheForecasts()
            => Assert.That(timeline.Entries, Does.Contain(StoreAskedPrefix + ConfirmTheForecasts),
                $"The unchanged round did not confirm the forecasts through the forecast store. Timeline: {timeline}. Confirming that forecasts are current writes forecast rows, which only Forecasting's store does; make the round confirm them through the store.");

        private void ThenNoForecastRowWasSaved()
            => Assert.That(timeline.Entries, Does.Not.Contain(ForecastRowsSaved),
                $"A round whose inputs had not changed saved forecast rows. Timeline: {timeline}. Unchanged inputs give the forecasts already stored, so the round must only confirm them.");

        private void ThenEveryForecastRowOfEveryFeatureReadsAsCurrentAt(DateTimeOffset instant)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var completion = context.Set<WhenForecast>().AsNoTracking().Where(row => seeded.FeatureIds.Contains(row.FeatureId)).Select(row => row.CreationTime).ToList();
            var start = context.Set<StartForecast>().AsNoTracking().Where(row => seeded.FeatureIds.Contains(row.FeatureId)).Select(row => row.CreationTime).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(completion, Is.Not.Empty.And.All.EqualTo(instant.UtcDateTime),
                    $"The completion forecasts read as computed at [{string.Join(", ", completion)}], not as confirmed at {instant:u}. A round that finds its inputs unchanged must mark every stored forecast of its Features as current now.");
                Assert.That(start, Is.Not.Empty.And.All.EqualTo(instant.UtcDateTime),
                    $"The start forecasts read as computed at [{string.Join(", ", start)}], not as confirmed at {instant:u}. A round that finds its inputs unchanged must mark every stored forecast of its Features as current now.");
            }
        }

        private void ThenYesterdaysDeliverySnapshotReadsAsSeeded()
        {
            using var scope = harness.NewScope();
            var stored = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().DeliveryMetricSnapshots.AsNoTracking()
                .Single(snapshot => snapshot.DeliveryId == seeded.DeliveryId && snapshot.RecordedDay == Yesterday);
            var expected = YesterdaysDeliverySnapshot(seeded.DeliveryId);

            Assert.That(ValuesOf(stored), Is.EqualTo(ValuesOf(expected)),
                "The Delivery's snapshot of yesterday changed during today's round. A snapshot records what was known on its day and is written once; the round may only record today's.");
        }

        private void ThenYesterdaysBlockedCountSnapshotReadsAsSeeded()
        {
            using var scope = harness.NewScope();
            var stored = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().BlockedCountSnapshots.AsNoTracking()
                .Single(snapshot => snapshot.OwnerId == seeded.PortfolioId && snapshot.OwnerType == OwnerType.Portfolio);

            Assert.That((stored.RecordedAt, stored.BlockedCount), Is.EqualTo((Yesterday, 3)),
                "The Portfolio's blocked count snapshot of yesterday changed during the forecast round. A Flow metrics snapshot is not the round's to write.");
        }

        private void ThenTodaysDeliverySnapshotHoldsALikelihood()
        {
            using var scope = harness.NewScope();
            var today = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().DeliveryMetricSnapshots.AsNoTracking()
                .SingleOrDefault(snapshot => snapshot.DeliveryId == seeded.DeliveryId && snapshot.RecordedDay == Today);

            Assert.That(today?.LikelihoodPercentage, Is.Not.Null,
                "The round recorded no snapshot of the Delivery for today, or one without a likelihood. Without it the unchanged snapshot of yesterday proves nothing: the snapshot recording must read the forecasts the round wrote and record today's.");
        }

        // --- Seeded values ---

        private static DeliveryMetricSnapshot YesterdaysDeliverySnapshot(int deliveryId)
            => new()
            {
                DeliveryId = deliveryId,
                RecordedAt = FirstRoundStartsAt.UtcDateTime.AddDays(-1),
                RecordedDay = Yesterday,
                TargetDateAtSnapshot = FirstRoundStartsAt.UtcDateTime.AddDays(45),
                TotalWork = 10,
                DoneWork = 2,
                RemainingWork = 8,
                EstimatedItemCount = 10,
                LikelihoodPercentage = 61.5,
                WhenDistributionJson = """{"50":12,"70":15,"85":18,"95":22}""",
                FeatureBreakdownJson = """[{"name":"Checkout","likelihood":70}]""",
            };

        private static BlockedCountSnapshot YesterdaysBlockedCountSnapshot(int portfolioId)
            => new() { OwnerId = portfolioId, OwnerType = OwnerType.Portfolio, RecordedAt = Yesterday, BlockedCount = 3 };

        private static object ValuesOf(DeliveryMetricSnapshot snapshot)
            => (snapshot.RecordedAt, snapshot.RecordedDay, snapshot.TargetDateAtSnapshot, snapshot.TotalWork, snapshot.DoneWork, snapshot.RemainingWork,
                snapshot.EstimatedItemCount, snapshot.LikelihoodPercentage, snapshot.WhenDistributionJson, snapshot.FeatureBreakdownJson);

        private List<(int FeatureId, DateTime CreationTime)> CreationTimesOfTheCompletionRows()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

            return [.. context.Set<WhenForecast>().AsNoTracking()
                .Where(row => seeded.FeatureIds.Contains(row.FeatureId))
                .Select(row => new { row.FeatureId, row.CreationTime })
                .AsEnumerable()
                .Select(row => (row.FeatureId, row.CreationTime))];
        }

        private static Feature AFeature(string name, string referenceId, string order, Team team, int remaining)
            => new([(team, remaining, remaining)]) { Name = name, ReferenceId = referenceId, Order = order };

        private static WorkTrackingSystemConnection AConnection(string owner)
            => new() { Name = $"{owner} Connection", WorkTrackingSystem = WorkTrackingSystems.Jira, AuthenticationMethodKey = "pat" };

        // --- The round as the product composes it, watched on one timeline ---

        private void RegisterTheRoundAsTheProductBuildsIt(IServiceCollection services)
        {
            services.AddSingleton<ILighthouseClock>(new FakeLighthouseClock(FirstRoundStartsAt));
            services.AddSingleton<TimeProvider>(time);
            services.AddSingleton(PortDoubles.PremiumLicence());
            services.AddSingleton(new UpdateCancellationContext());
            services.AddSingleton<IUpdateStatusStore>(provider => new InProcessUpdateStatusStore(new ConcurrentDictionary<UpdateKey, UpdateStatus>(), provider.GetRequiredService<ILighthouseClock>()));
            services.AddSingleton<IUpdateQueueService>(rounds);
            services.AddSingleton(new ForecastSimulationLimits(RunsPerForecast, ForecastSimulationLimits.Default.MostDaysOneSimulatedRunMayCover) { CoresSeen = 4 });
            services.AddSingleton(provider => new ForecastLane(provider.GetRequiredService<ForecastSimulationLimits>()));
            services.AddSingleton<IDrawStreamFactory>(new DrawsFromAPinnedStartingNumber(4_202_611_240));
            services.AddSingleton<ForecastSimulation>();
            services.AddSingleton<DomainEventDispatcher>();
            services.AddSingleton<IDomainEventDispatcher>(provider => new AnnouncementsOnTheTimeline(provider.GetRequiredService<DomainEventDispatcher>(), timeline));
            services.AddSingleton<IForecastUpdater, ForecastUpdater>();
            services.ConfigureDbContext<LighthouseAppContext>((_, options) => options.AddInterceptors(new ForecastSavesOnTheTimeline(timeline)));

            services.AddScoped(_ => Mock.Of<IUnitThroughput>());
            services.AddScoped(_ => Mock.Of<ILeafUnitCreatedItems>());
            services.AddScoped(_ => forecastThroughput.Object);
            services.AddScoped<IWhatTheForecastWaitsFor, NothingWaitsForAnything>();
            services.AddForecastService();
            services.AddLeafCapacity();
            services.AddForecastFingerprint();
            services.AddScoped<ForecastInputFingerprintStore>();
            services.AddScoped(provider => Watched<IForecastInputFingerprintStore>.On(provider.GetRequiredService<ForecastInputFingerprintStore>(), timeline, called => called == "TryMarkRunning" ? InputsMarkedRunning : null));
            services.AddScoped<ItemForecastStore>();
            services.AddScoped<IItemForecastReader>(provider => provider.GetRequiredService<ItemForecastStore>());
            services.AddScoped(provider => Watched<IItemForecastStore>.On(provider.GetRequiredService<ItemForecastStore>(), timeline, called => StoreAskedPrefix + called));
            services.AddScoped<IWriteBackCollector, NothingToWriteBack>();
            services.AddScoped(_ => Mock.Of<IConnectionReader>());

            services.AddScoped<PortfolioRepository>();
            services.AddScoped<IPortfolioRepository>(provider => provider.GetRequiredService<PortfolioRepository>());
            services.AddScoped<IFeatureRepository, FeatureRepository>();
            services.AddScoped<IFeatureOrdering, FeatureOrdering>();
            services.AddScoped<IFeatureOrderingPolicyProvider, FeatureOrderingPolicyProvider>();
            services.AddScoped<IOptionalFeatureReader, OptionalFeatureReader>();
            services.AddScoped<IOptionalFeatureStore, OptionalFeatureStore>();

            services.AddScoped<DeliveryRepository>();
            services.AddScoped<IDeliveryRepository>(provider => provider.GetRequiredService<DeliveryRepository>());
            services.AddScoped<IDeliveryMetricSnapshotRepository, DeliveryMetricSnapshotRepository>();
            services.AddScoped<IBlackoutPeriodStore, BlackoutPeriodStore>();
            services.AddScoped<IRecurringBlackoutRuleStore, RecurringBlackoutRuleStore>();
            services.AddScoped<IBlackoutPeriodService, BlackoutPeriodService>();
            services.TryAddScoped<SetUpLicence>();
            services.TryAddScoped(_ => Mock.Of<ILicenseService>());
            services.AddScoped<DeliveryMetricValuesProjector>();
            services.AddScoped<IFeatureWorkReader, FeatureWorkReader>();
            services.AddScoped(_ => ContentsOfADelivery.NoUpperItemOutlooks());
            services.AddScoped<DeliveryContentsReader>();
            services.AddScoped<IDomainEventHandler<PortfolioForecastsUpdated>, DeliveryMetricSnapshotRecordingHandler>();
        }

        private sealed record SeededPortfolio(int PortfolioId, int DeliveryId, IReadOnlyList<int> FeatureIds);

        /// <summary>What the round did, in the order it did it, as the watched collaborators saw it.</summary>
        private sealed class RoundTimeline
        {
            private readonly ConcurrentQueue<string> entries = new();

            public List<string> Entries => [.. entries];

            public void Note(string entry) => entries.Enqueue(entry);

            public void Clear() => entries.Clear();

            public override string ToString() => $"[{string.Join(" | ", entries)}]";
        }

        /// <summary>
        /// Notes a call on the timeline and passes it on to the real collaborator unchanged. It stands in for the
        /// port by its interface alone, so it keeps working whatever operations the port gains.
        /// </summary>
        private class Watched<TPort> : DispatchProxy where TPort : class
        {
            private TPort inner = null!;

            private RoundTimeline notes = null!;

            private Func<string, string?> entryFor = null!;

            public static TPort On(TPort real, RoundTimeline timeline, Func<string, string?> entryFor)
            {
                var proxy = Create<TPort, Watched<TPort>>();
                var watched = (Watched<TPort>)(object)proxy;
                (watched.inner, watched.notes, watched.entryFor) = (real, timeline, entryFor);

                return proxy;
            }

            protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
            {
                ArgumentNullException.ThrowIfNull(targetMethod);

                if (entryFor(targetMethod.Name) is { } entry)
                {
                    notes.Note(entry);
                }

                try
                {
                    return targetMethod.Invoke(inner, args);
                }
                catch (TargetInvocationException failed) when (failed.InnerException is not null)
                {
                    ExceptionDispatchInfo.Capture(failed.InnerException).Throw();
                    throw;
                }
            }
        }

        /// <summary>Notes each announcement as it is published, then publishes it to the real handlers.</summary>
        private sealed class AnnouncementsOnTheTimeline(DomainEventDispatcher dispatcher, RoundTimeline timeline) : IDomainEventDispatcher
        {
            public Task PublishAsync<TEvent>(TEvent domainEvent, CancellationToken cancellationToken = default) where TEvent : Lighthouse.Backend.Models.Events.IDomainEvent
            {
                switch (domainEvent)
                {
                    case PortfolioForecastsUpdated:
                        timeline.Note(ForecastsUpdatedAnnounced);
                        break;
                    case ForecastRoundFinished:
                        timeline.Note(RoundEndAnnounced);
                        break;
                }

                return dispatcher.PublishAsync(domainEvent, cancellationToken);
            }
        }

        /// <summary>Notes a save once it has committed, and only when it wrote forecast rows.</summary>
        private sealed class ForecastSavesOnTheTimeline(RoundTimeline timeline) : SaveChangesInterceptor
        {
            private readonly ConcurrentDictionary<DbContext, bool> writesForecasts = new();

            public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
            {
                NoteWhetherItWritesForecasts(eventData.Context);
                return ValueTask.FromResult(result);
            }

            public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
            {
                NoteWhetherItWritesForecasts(eventData.Context);
                return result;
            }

            public override ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
            {
                NoteTheCommit(eventData.Context);
                return ValueTask.FromResult(result);
            }

            public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
            {
                NoteTheCommit(eventData.Context);
                return result;
            }

            private void NoteWhetherItWritesForecasts(DbContext? context)
            {
                if (context is null)
                {
                    return;
                }

                writesForecasts[context] = context.ChangeTracker.Entries<ForecastBase>()
                    .Any(entry => entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted);
            }

            private void NoteTheCommit(DbContext? context)
            {
                if (context is not null && writesForecasts.TryRemove(context, out var wroteForecasts) && wroteForecasts)
                {
                    timeline.Note(ForecastRowsSaved);
                }
            }
        }

        /// <summary>
        /// Runs each round at once on the caller's thread, on a scope of its own, and keeps what it threw, as the
        /// update queue does. The container is built after the queue is registered, so it is handed over once it exists.
        /// </summary>
        private sealed class RoundRunner : IUpdateQueueService
        {
            private ServicePortHarness? harness;

            public Exception? WhatTheLastRoundThrew { get; private set; }

            public void RunIn(ServicePortHarness scenarioHarness) => harness = scenarioHarness;

            public void EnqueueUpdate(UpdateType updateType, int id, Func<IServiceProvider, Task> updateTask)
            {
                ArgumentNullException.ThrowIfNull(updateTask);
                var scenarioHarness = harness ?? throw new InvalidOperationException("The round was asked for before the scenario's container existed.");

                WhatTheLastRoundThrew = null;
                using var scope = scenarioHarness.NewScope();
                try
                {
                    updateTask(scope.ServiceProvider).GetAwaiter().GetResult();
                }
#pragma warning disable CA1031 // the queue keeps whatever a round throws, and the scenario reads it from there
                catch (Exception exception)
#pragma warning restore CA1031
                {
                    WhatTheLastRoundThrew = exception;
                }
            }

            public Task EnqueueAndAwaitAsync(UpdateType updateType, int id, Func<IServiceProvider, Task> updateTask, CancellationToken cancellationToken = default)
            {
                EnqueueUpdate(updateType, id, updateTask);
                return Task.CompletedTask;
            }

            public void HoldUntilQueuedWorkClears(UpdateKey heldFor, IReadOnlyCollection<UpdateKey> waitingOn, Action onQueuedWorkCleared)
                => throw new InvalidOperationException("A forecast asked for by a person never waits for queued work.");

            public bool IsHeld(UpdateKey heldFor) => false;

            public Task CancelAsync(UpdateKey key) => Task.CompletedTask;

            public Task CancelAllAsync() => Task.CompletedTask;

            public Task DrainAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        }

        /// <summary>The Portfolio maps no forecast to a tracker field, so the round stages nothing to write back.</summary>
        private sealed class NothingToWriteBack : IWriteBackCollector
        {
            public void Stage(WorkTrackingSystemConnection connection, IReadOnlyList<WriteBackFieldUpdate> updates)
                => ArgumentNullException.ThrowIfNull(updates);

            public Task<IReadOnlyList<WriteBackResult>> FlushAsync() => Task.FromResult<IReadOnlyList<WriteBackResult>>([]);
        }
    }
}
