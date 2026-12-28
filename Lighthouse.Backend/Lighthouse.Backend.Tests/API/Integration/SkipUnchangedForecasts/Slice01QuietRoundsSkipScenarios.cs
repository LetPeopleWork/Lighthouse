using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Domain;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Services.Implementation.BackgroundServices.Update;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.API.Integration.TaskManager;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;

namespace Lighthouse.Backend.Tests.API.Integration.SkipUnchangedForecasts
{
    /// <summary>
    /// The periodic refresh of Team "FSS" scans its items, downloads none, and finds nothing the forecast of
    /// "Payments Platform" reads has changed since a quarter of an hour ago. The forecast is not computed again: the
    /// round says so, Refresh History records a skipped forecast, and the dates stay as they are.
    ///
    /// The host is the product's. The work tracking system, the licence, the time, the draws of the simulation and the
    /// throughput a Team is forecast from are doubles.
    /// </summary>
    [TestFixture]
    [Category("acceptance")]
    public class Slice01QuietRoundsSkipScenarios : TaskManagerHostPerFixtureAcceptanceTest
    {
        private const string PaymentsPlatform = "Payments Platform";

        private const string Fss = "FSS";

        private const string Atlas = "Atlas";

        private static readonly TimeSpan BetweenTwoRounds = TimeSpan.FromMinutes(15);

        private static readonly TimeSpan TheLongestAScenarioWaits = TimeSpan.FromSeconds(30);

        private static readonly ForecastSimulationLimits AFewShortRuns = new(200, 60) { CoresSeen = 4 };

        // Every run draws the first day, so that day has to be one that delivered something.
        private static readonly int[] DeliveredEachDay = [1, 0, 1];

        private static readonly DateTime TheTrackerLastChangedAt = new(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc);

        private static readonly (string ReferenceId, string Name)[] Features = [("PAY-88", "Card Vault"), ("PAY-90", "Refunds"), ("PAY-97", "Fraud Rules, not broken down yet")];

        private static readonly (string Team, string ReferenceId, string Feature)[] Items =
        [
            (Fss, "FSS-1", "PAY-88"), (Fss, "FSS-2", "PAY-88"), (Fss, "FSS-3", "PAY-88"), (Fss, "FSS-4", "PAY-90"),
            (Atlas, "ATL-1", "PAY-90"), (Atlas, "ATL-2", "PAY-90"),
        ];

        private static readonly Regex ASkippedForecastOnTheLine = new(@" \| forecast=skipped after \d+ms \(inputs unchanged\)( \||$)", RegexOptions.None, TimeSpan.FromSeconds(1));

        private readonly CountedDrawStream draws = new();

        private readonly Mock<IForecastThroughput> throughput = new();

        private int paymentsPlatformId;

        private int fssId;

        private int atlasId;

        protected override void ConfigureAdditionalServices(IServiceCollection services)
        {
            // The harness answers for the forecast; this scenario is about the product's.
            services.RemoveAll<IForecastService>();
            services.AddForecastService();

            services.RemoveAll<IDrawStreamFactory>();
            services.AddSingleton<IDrawStreamFactory>(draws);
            services.RemoveAll<ForecastSimulationLimits>();
            services.AddSingleton(AFewShortRuns);
            services.RemoveAll<IForecastThroughput>();
            services.AddScoped(_ => throughput.Object);
        }

        [OneTimeTearDown]
        public void ReleaseTheDraws() => draws.Dispose();

        [Test]
        public async Task A_background_round_that_changed_nothing_skips_the_forecast_and_says_so()
        {
            GivenPaymentsPlatformInATrackerThatCanBeScanned();
            await GivenPaymentsPlatformWasForecast();
            var datesBefore = await TheForecastValuesOfPaymentsPlatform();
            Assert.That(datesBefore, Is.Not.Empty, "The first forecast left no dates, so they cannot be seen to stay as they are.");
            var rowsBefore = (await TheForecastRowsOfPaymentsPlatform()).Count;

            await WhenFssRefreshesAgainAndNothingChanged();

            var newRows = (await TheForecastRowsOfPaymentsPlatform()).Skip(rowsBefore).ToList();
            var datesAfter = await TheForecastValuesOfPaymentsPlatform();
            var line = TheOperatorVisibleLines.LastOrDefault(written => written.Contains($"Update completed | Team '{Fss}'", StringComparison.Ordinal));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(draws.RunsBegun, Is.Zero, "Nothing the forecast reads changed, yet it was simulated again.");
                Assert.That(newRows, Has.Count.EqualTo(1), "The round did not record exactly one forecast.");
                Assert.That(newRows.Select(row => (Skipped: Bool(row, "skipped"), Success: Bool(row, "success"), Cancelled: Bool(row, "cancelled"))), Is.All.EqualTo((true, true, false)),
                    $"Refresh History does not show a skipped, successful forecast. Rows: {Describe(newRows)}");
                Assert.That(line, Does.Contain(" | mode=Delta | ").And.Contain(" | fetched=0 | "),
                    $"The round is not one that scanned and downloaded nothing. It read: {line ?? "(no line)"}");
                Assert.That(line, Does.Match(ASkippedForecastOnTheLine),
                    $"The round's summary line does not say the forecast was skipped. It read: {line ?? "(no line)"}");
                Assert.That(datesAfter, Is.EqualTo(datesBefore), "A skipped forecast changed the forecasts it confirmed.");
            }

            await ThenTheTaskManagerShowsTheForecastFinished();
        }

        private void GivenPaymentsPlatformInATrackerThatCanBeScanned()
        {
            var connectionId = SeedConnection();
            fssId = SeedTeam(connectionId, Fss);
            atlasId = SeedTeam(connectionId, Atlas);
            paymentsPlatformId = SeedPortfolio(connectionId, PaymentsPlatform);

            throughput
                .Setup(service => service.StatusOf(It.IsAny<Team>(), It.IsAny<Func<DateOnly, ForecastWindow>>(), It.IsAny<ThroughputFilterMode>()))
                .Returns(new ForecastThroughputStatus(RunChartDataGenerator.GenerateThroughput(DeliveredEachDay), false, null));

            ConnectorMock
                .Setup(connector => connector.GetWorkItemsForTeam(It.IsAny<TeamOnItsConnection>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((TeamOnItsConnection asked, CancellationToken _) => ItemsOf(asked.Team));
            ConnectorMock
                .As<IFeatureSource>().Setup(connector => connector.GetFeaturesForPortfolio(It.IsAny<PortfolioOnItsConnection>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => [.. Features.Select((feature, index) => new Feature(AsTheTrackerHoldsIt(feature.ReferenceId, feature.Name, "Epic", order: $"{index + 1}", parent: string.Empty)))]);

            var scans = ConnectorMock.As<IIncrementalSource>();
            scans.Setup(connector => connector.SupportsIncrementalSync(It.IsAny<WorkTrackingSystemConnection>())).Returns(true);
            scans.Setup(connector => connector.SweepWorkItemsForTeam(It.IsAny<TeamOnItsConnection>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((TeamOnItsConnection asked, CancellationToken _) => [.. ItemsOf(asked.Team).Select(item => new RemoteRecordStamp(item.ReferenceId, TheTrackerLastChangedAt))]);
            scans.Setup(connector => connector.GetWorkItemsForTeam(It.IsAny<TeamOnItsConnection>(), It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((TeamOnItsConnection asked, IReadOnlyCollection<string> referenceIds, CancellationToken _) => ItemsOf(asked.Team).Where(item => referenceIds.Contains(item.ReferenceId)));
        }

        /// <summary>The first background cycle of the day: both Teams refresh, then the Portfolio, which forecasts.</summary>
        private async Task GivenPaymentsPlatformWasForecast()
        {
            await TheTeamRefreshRuns(fssId);
            await TheTeamRefreshRuns(atlasId);
            await ThePortfolioRefreshRuns(paymentsPlatformId);

            Assert.That(draws.RunsBegun, Is.GreaterThan(0), "The forecast this scenario starts from never ran, so nothing after it can be told apart.");
        }

        private async Task WhenFssRefreshesAgainAndNothingChanged()
        {
            RootFactory.Clock.Advance(BetweenTwoRounds);
            draws.Reset();

            await TheTeamRefreshRuns(fssId);
        }

        /// <summary>The Task Manager row of the forecast ends the way any finished forecast ends.</summary>
        private async Task ThenTheTaskManagerShowsTheForecastFinished()
        {
            var deadline = DateTime.UtcNow + TheLongestAScenarioWaits;

            while (TheBrowserWasTold.LastStatusOf(UpdateType.Forecasts, paymentsPlatformId) != UpdateProgress.Completed)
            {
                Assert.That(DateTime.UtcNow, Is.LessThan(deadline),
                    $"The Task Manager row of the forecast of {PaymentsPlatform} never read as finished. The browser was told: {TheBrowserWasTold.Describe()}");

                await Task.Delay(20);
            }
        }

        private async Task<List<string>> TheForecastValuesOfPaymentsPlatform()
        {
            using var scope = Factory.Services.CreateScope();
            var features = scope.ServiceProvider.GetRequiredService<IRepository<Feature>>().GetAll().OrderBy(feature => feature.ReferenceId, StringComparer.Ordinal).ToList();
            var forecasts = await scope.ServiceProvider.GetRequiredService<IItemForecastReader>().ForecastsOf([.. features.Select(feature => feature.Id)], ForecastParts.CompletionAndStarts);

            return [.. from feature in features
                       from teamId in new[] { fssId, atlasId }
                       from forecast in new ForecastBase?[] { forecasts[feature.Id].CompletionForecastFor(teamId), forecasts[feature.Id].StartForecastFor(teamId) }
                       where forecast is not null
                       select $"{feature.ReferenceId} {forecast.GetType().Name} of Team {teamId}: {forecast.TotalTrials} runs [{string.Join(", ", forecast.SimulationResults.OrderBy(day => day.Key).Select(day => $"{day.Key}:{day.Value}"))}]"];
        }

        private async Task<IReadOnlyList<JsonElement>> TheForecastRowsOfPaymentsPlatform()
        {
            using var client = Factory.CreateClient();
            using var response = await client.GetAsync(new Uri("/api/latest/systeminfo/refreshlog", UriKind.Relative));

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), "Refresh History reads the refresh log; it could not be read.");

            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

            return [.. document.RootElement.EnumerateArray()
                .Where(row => Text(row, "type") == nameof(RefreshType.Forecast) && Number(row, "entityId") == paymentsPlatformId)
                .OrderBy(row => Number(row, "id"))
                .Select(row => row.Clone())];
        }

        private static List<WorkItem> ItemsOf(Team team)
            => [.. Items.Where(item => item.Team == team.Name).Select(item => new WorkItem(AsTheTrackerHoldsIt(item.ReferenceId, item.ReferenceId, "Story", order: "1", item.Feature), team))];

        private static WorkItemBase AsTheTrackerHoldsIt(string referenceId, string name, string type, string order, string parent) => new()
        {
            ReferenceId = referenceId,
            Name = name,
            Type = type,
            State = "New",
            StateCategory = StateCategories.ToDo,
            Order = order,
            ParentReferenceId = parent,
            CreatedDate = TheTrackerLastChangedAt,
            LastChangedRemote = TheTrackerLastChangedAt,
        };
    }
}
