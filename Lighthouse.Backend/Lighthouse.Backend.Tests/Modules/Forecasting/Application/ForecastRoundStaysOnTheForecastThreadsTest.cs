using System.Data.Common;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Domain;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.OptionalFeatures;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces.Repositories;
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
    /// A forecast round started on Lighthouse's own forecast threads simulates there to the end, although it waits
    /// for the database several times before the first run, so a long round never takes the threads that answer pages.
    /// </summary>
    [TestFixture]
    public class ForecastRoundStaysOnTheForecastThreadsTest
    {
        private const string TheNameEveryForecastThreadCarries = "Lighthouse forecast";

        private static readonly TimeSpan TheLongestTheRunsMayTakeToBegin = TimeSpan.FromSeconds(20);

        private static readonly DateTimeOffset Now = TestToday.FrozenNow;

        private CountedDrawStream draws = null!;

        private ThreadsAForecastRoundRanOn round = null!;

        private ForecastSimulationLimits limits = null!;

        private ServicePortHarness harness = null!;

        [TearDown]
        public void RemoveTheScenariosDatabase()
        {
            harness.Dispose();
            draws.Dispose();
        }

        // With one thread, no read can be answered before the round waits for it, so losing the thread there always shows.
        // With four, the runs spread, and a spread that leaves the forecast threads shows, which one thread would hide.
        [TestCase(2, 1)]
        [TestCase(8, 4)]
        public async Task A_round_over_several_leaf_units_started_on_the_forecast_threads_draws_every_run_on_them(int cores, int forecastThreads)
        {
            GivenAnInstanceWith(cores);
            var (upperUnitId, leafUnitIds) = await GivenAnUpperUnitWhoseItemsAreWorkedOnByThreeLeafUnits();

            var outcome = await WhenARoundIsStartedOnTheForecastThreads(upperUnitId, forecastThreads);

            Assert.That(outcome, Is.TypeOf<ForecastRunOutcome.Computed>(), "The round computed no forecast, so where it ran proves nothing.");
            ThenEveryLeafUnitWasForecast(leafUnitIds);
            ThenEveryRunWasDrawnOnTheForecastThreads(forecastThreads);
        }

        private void GivenAnInstanceWith(int cores)
        {
            limits = new ForecastSimulationLimits(40, 60) { CoresSeen = cores };
            draws = new CountedDrawStream();
            round = new ThreadsAForecastRoundRanOn(draws);
            harness = new ServicePortHarness(RegisterForecastingOverADatabaseThatAnswersLater);
        }

        private async Task<(int UpperUnitId, List<int> LeafUnitIds)> GivenAnUpperUnitWhoseItemsAreWorkedOnByThreeLeafUnits()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

            var atlas = ALeafUnit("Atlas");
            var borealis = ALeafUnit("Borealis");
            var cascade = ALeafUnit("Cascade");
            context.Teams.AddRange(atlas, borealis, cascade);
            await context.SaveChangesAsync();

            var payments = new Portfolio { Name = "Payments", StoredOn = AConnection("Payments") };
            context.Portfolios.Add(payments);
            await context.SaveChangesAsync();

            var checkout = new Feature([(atlas, 3, 3), (borealis, 2, 2)]) { Name = "Checkout", ReferenceId = "CHECKOUT-1", Order = "1" };
            var refunds = new Feature([(cascade, 4, 4)]) { Name = "Refunds", ReferenceId = "REFUNDS-1", Order = "2" };
            checkout.UpperUnits.Add(payments);
            refunds.UpperUnits.Add(payments);
            context.Features.AddRange(checkout, refunds);
            await context.SaveChangesAsync();
            await StoredItemHolders.GiveEachClaimedItemItsHolder(context);

            return (payments.Id, [atlas.Id, borealis.Id, cascade.Id]);
        }

        private async Task<ForecastRunOutcome> WhenARoundIsStartedOnTheForecastThreads(int upperUnitId, int runsAtOnce)
        {
            using var scope = harness.NewScope();
            var services = scope.ServiceProvider;
            var upperUnit = services.GetRequiredService<IUnitReader>().FindUpperUnit(upperUnitId)!;
            var forecasts = services.GetRequiredService<IForecastService>();
            var lane = services.GetRequiredService<ForecastLane>();

            // Every run waits until as many are under way as may be, so each thread the round may use has drawn.
            draws.HoldOnceRunsHaveBegun(0);
            var running = Task.Factory.StartNew(
                () => forecasts.UpdateForecastsForPortfolio(upperUnit, DateOnly.FromDateTime(Now.UtcDateTime)),
                CancellationToken.None,
                TaskCreationOptions.DenyChildAttach,
                lane.Scheduler).Unwrap();
            var allBegan = draws.IsHoldingWithin(runsAtOnce, TheLongestTheRunsMayTakeToBegin);
            draws.LetItCarryOn();
            var outcome = await running;

            Assert.That(allBegan, Is.True, $"The round never had {runsAtOnce} runs under way at once, so not every thread it may use was seen.");
            return outcome;
        }

        private void ThenEveryLeafUnitWasForecast(List<int> leafUnitIds)
        {
            using var scope = harness.NewScope();
            var forecastFor = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Set<WhenForecast>().AsNoTracking()
                .Select(row => row.TeamId)
                .ToList();

            Assert.That(forecastFor, Is.EquivalentTo(leafUnitIds), "The round did not store one completion forecast for each leaf unit, so it did not simulate them all.");
        }

        private void ThenEveryRunWasDrawnOnTheForecastThreads(int forecastThreads)
        {
            var threads = round.TheThreadsItDrewOn;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(threads, Has.All.Matches<ThreadsAForecastRoundRanOn.SeenThread>(IsAForecastThread),
                    "A run drew off the forecast threads, on the threads that answer pages: " + string.Join("; ", threads));
                Assert.That(threads, Has.Count.EqualTo(forecastThreads),
                    $"The round may use {forecastThreads} forecast thread(s) and must draw on each of them and no other: " + string.Join("; ", threads));
            }
        }

        private static bool IsAForecastThread(ThreadsAForecastRoundRanOn.SeenThread thread)
            => !thread.OnTheSharedPool && thread.Name?.StartsWith(TheNameEveryForecastThreadCarries, StringComparison.Ordinal) == true;

        private static Team ALeafUnit(string name) => new() { Name = name, FeatureWIP = 1, StoredOn = AConnection(name) };

        private static WorkTrackingSystemConnection AConnection(string owner)
            => new() { Name = $"{owner} Connection", WorkTrackingSystem = WorkTrackingSystems.Jira, AuthenticationMethodKey = "pat" };

        private void RegisterForecastingOverADatabaseThatAnswersLater(IServiceCollection services)
        {
            var oneItemADay = new Mock<IForecastThroughput>();
            oneItemADay
                .Setup(throughput => throughput.StatusOf(It.IsAny<Team>(), It.IsAny<Func<DateOnly, ForecastWindow>>(), It.IsAny<ThroughputFilterMode>()))
                .Returns(new ForecastThroughputStatus(RunChartDataGenerator.GenerateThroughput([1]), false, null));

            services.AddForecasting();
            services.AddLeafCapacity();
            services.AddForecastFingerprint();

            services.AddSingleton(limits);
            services.AddSingleton<IDrawStreamFactory>(round);
            services.AddSingleton<TimeProvider>(new FakeTimeProvider(Now));
            services.AddScoped(_ => oneItemADay.Object);
            services.AddScoped(_ => Mock.Of<ILeafUnitCreatedItems>());
            services.AddScoped<IWhatTheForecastWaitsFor, NothingWaitsForAnything>();
            services.AddScoped<IFeatureRepository, FeatureRepository>();
            services.AddScoped<IFeatureOrdering, FeatureOrdering>();
            services.AddScoped<IFeatureOrderingPolicyProvider, FeatureOrderingPolicyProvider>();
            services.AddScoped<IOptionalFeatureReader, OptionalFeatureReader>();
            services.AddScoped<IOptionalFeatureStore, OptionalFeatureStore>();
            services.ConfigureDbContext<LighthouseAppContext>((_, options) => options.AddInterceptors(new ReadsThatAnswerLater()));
        }

        /// <summary>
        /// SQLite answers an asynchronous read before it returns, so a round over it never really waits and could not
        /// lose its threads. A database on a server makes it wait, and so does this.
        /// </summary>
        private sealed class ReadsThatAnswerLater : DbCommandInterceptor
        {
            public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
                DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
            {
                await Task.Yield();
                return result;
            }
        }
    }
}
