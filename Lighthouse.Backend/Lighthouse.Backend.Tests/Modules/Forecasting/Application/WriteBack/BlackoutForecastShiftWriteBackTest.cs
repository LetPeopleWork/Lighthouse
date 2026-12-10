using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.WriteBack;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Implementation;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.Forecasting.Application.WriteBack;

namespace Lighthouse.Backend.Tests.Modules.Forecasting.Application.WriteBack
{
    [TestFixture]
    public class BlackoutForecastShiftWriteBackTest
    {
        private readonly List<Feature> arrangedFeatures = [];

        private void Hold(Portfolio portfolio, Feature feature)
        {
            feature.IsHeldBy(portfolio);
            arrangedFeatures.Add(feature);
        }

        private List<Feature> FeaturesHeldBy(Portfolio portfolio) => [.. arrangedFeatures.Where(feature => feature.Portfolios.Contains(portfolio))];

        private readonly ForecastsOfTheFeaturesItIsShown forecastsTheReaderIsShown = new();

        private Task<IReadOnlyList<WriteBackFieldUpdate>> ForecastWriteBackOf(WriteBackTriggerService service, Portfolio portfolio)
        {
            forecastsTheReaderIsShown.Show(FeaturesHeldBy(portfolio));
            return service.ResolveForecastWriteBackForPortfolio(portfolio, portfolio.WorkTrackingSystemConnection, FeaturesHeldBy(portfolio));
        }

        private const int WorkingDaysToCompletion = 10;
        private const string FieldReference = "customfield_forecast";

        private Mock<ILicenseService> licenseServiceMock;
        private Mock<IWorkItemRepository> workItemRepositoryMock;
        private Mock<IBlackoutPeriodService> blackoutPeriodServiceMock;
        private List<WriteBackFieldUpdate> capturedUpdates;
        private WriteBackTriggerService subject;

        // Bug #5567 root cause D - this used to be `DateTime.UtcNow.Date`, which agreed with the
        // subject's clock by construction and so passed for every possible value of "today".
        // The anchor is now a fixed day the subject is handed, and every expectation below is a
        // literal built from it.
        private static readonly DateTimeOffset FixedInstant = new(2026, 3, 10, 9, 0, 0, TimeSpan.Zero);

        private static readonly DateTime Today = new(2026, 3, 10, 0, 0, 0, DateTimeKind.Utc);

        [SetUp]
        public void SetUp()
        {
            arrangedFeatures.Clear();
            licenseServiceMock = new Mock<ILicenseService>();
            workItemRepositoryMock = new Mock<IWorkItemRepository>();
            blackoutPeriodServiceMock = new Mock<IBlackoutPeriodService>();

            licenseServiceMock.Setup(s => s.CanUsePremiumFeatures()).Returns(true);
            blackoutPeriodServiceMock
                .Setup(s => s.GetEffectiveBlackoutDays(It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                .Returns([]);

            capturedUpdates = [];

            subject = new WriteBackTriggerService(
                licenseServiceMock.Object,
                workItemRepositoryMock.Object,
                blackoutPeriodServiceMock.Object,
                new Lighthouse.Backend.Tests.TestDoubles.FakeLighthouseClock(FixedInstant),
                Mock.Of<ITeamMetricsService>(),
                forecastsTheReaderIsShown,
                Mock.Of<ILogger<WriteBackTriggerService>>());
        }

        private void ConfigureBlackoutPeriod(DateOnly start, DateOnly end)
        {
            blackoutPeriodServiceMock
                .Setup(s => s.GetEffectiveBlackoutDays(It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                .Returns([new BlackoutPeriod { Start = start, End = end, Description = "Company shutdown" }]);
        }

        [Test]
        public async Task ForecastWriteBackPlan_FeatureWithFutureBlackoutDays_WritesTheShiftedDate()
        {
            ConfigureBlackoutPeriod(DateOnly.FromDateTime(Today.AddDays(3)), DateOnly.FromDateTime(Today.AddDays(4)));
            var portfolio = PortfolioWithForecastedFeature(WorkingDaysToCompletion);

            capturedUpdates = [.. await ForecastWriteBackOf(subject, portfolio)];

            var written = capturedUpdates.Single().Value;
            Assert.That(written, Is.EqualTo("2026-03-22"));
        }

        [Test]
        public async Task ForecastWriteBackPlan_FeatureWithNoBlackoutPeriods_WritesTheUnchangedDate()
        {
            var portfolio = PortfolioWithForecastedFeature(WorkingDaysToCompletion);

            capturedUpdates = [.. await ForecastWriteBackOf(subject, portfolio)];

            var written = capturedUpdates.Single().Value;
            Assert.That(written, Is.EqualTo("2026-03-20"));
        }

        [Test]
        public async Task ForecastWriteBackPlan_ForecastCompletesInZeroDays_WritesTodayDespiteFutureBlackout()
        {
            ConfigureBlackoutPeriod(DateOnly.FromDateTime(Today.AddDays(1)), DateOnly.FromDateTime(Today.AddDays(2)));
            var portfolio = PortfolioWithForecastedFeature(0);

            capturedUpdates = [.. await ForecastWriteBackOf(subject, portfolio)];

            var written = capturedUpdates.Single().Value;
            Assert.That(written, Is.EqualTo("2026-03-10"));
        }

        [Test]
        public async Task ForecastWriteBackPlan_HistoricalAndFutureBlackoutBothConfigured_DaysValueUnchangedAndDateShiftedExactlyOnce()
        {
            ConfigureBlackoutPeriod(DateOnly.FromDateTime(Today.AddDays(3)), DateOnly.FromDateTime(Today.AddDays(4)));
            var portfolio = PortfolioWithForecastedFeature(WorkingDaysToCompletion);
            var feature = FeaturesHeldBy(portfolio).Single();

            capturedUpdates = [.. await ForecastWriteBackOf(subject, portfolio)];

            var written = capturedUpdates.Single().Value;
            using (Assert.EnterMultipleScope())
            {
                Assert.That(ForecastsArrangedForTheFeatures.Of(feature).Completion().GetProbability(85), Is.EqualTo(WorkingDaysToCompletion));
                Assert.That(written, Is.EqualTo("2026-03-22"));
            }
        }

        [Test]
        public async Task ForecastWriteBackPlan_WeekendRule_WritesTodayPlusWorkingDaysSkippingEveryWeekend()
        {
            var rules = new List<RecurringBlackoutRule>
            {
                new()
                {
                    Weekdays = [DayOfWeek.Saturday, DayOfWeek.Sunday],
                    IntervalWeeks = 1,
                    Start = new DateOnly(2026, 1, 5),
                    End = null,
                    Description = "Weekends",
                },
            };
            var oneOffRepository = new Mock<IBlackoutPeriodStore>();
            oneOffRepository.Setup(r => r.GetAll()).Returns(new List<BlackoutPeriod>().AsQueryable());
            var ruleRepository = new Mock<IRecurringBlackoutRuleStore>();
            ruleRepository.Setup(r => r.GetAll()).Returns(rules.AsQueryable());
            var realBlackouts = new BlackoutPeriodService(
                oneOffRepository.Object, ruleRepository.Object, Mock.Of<IDomainEventDispatcher>());
            var weekendAwareSubject = new WriteBackTriggerService(
                licenseServiceMock.Object,
                workItemRepositoryMock.Object,
                realBlackouts,
                new Lighthouse.Backend.Tests.TestDoubles.FakeLighthouseClock(FixedInstant),
                Mock.Of<ITeamMetricsService>(),
                forecastsTheReaderIsShown,
                Mock.Of<ILogger<WriteBackTriggerService>>());
            var portfolio = PortfolioWithForecastedFeature(WorkingDaysToCompletion);

            capturedUpdates = [.. await ForecastWriteBackOf(weekendAwareSubject, portfolio)];

            Assert.That(capturedUpdates.Single().Value, Is.EqualTo("2026-03-24"));
        }

        [Test]
        public async Task ForecastWriteBackPlan_50thWrittenWhile95thIsBeyondTheHorizon_ReadsBlackoutsOnlyAsFarAsTheDayBeingWritten()
        {
            var requestedWindows = new List<(DateTime Start, DateTime End)>();
            blackoutPeriodServiceMock
                .Setup(s => s.GetEffectiveBlackoutDays(It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                .Callback<DateTime, DateTime>((start, end) => requestedWindows.Add((start, end)))
                .Returns([]);
            var portfolio = PortfolioWithForecastedFeature(
                new WhenForecast(new Dictionary<int, int> { [WorkingDaysToCompletion] = 60 }) { TotalTrials = 100, HasSufficientData = true },
                WriteBackValueSource.ForecastPercentile50);

            capturedUpdates = [.. await ForecastWriteBackOf(subject, portfolio)];

            using (Assert.EnterMultipleScope())
            {
                Assert.That(capturedUpdates.Single().Value, Is.EqualTo("2026-03-20"));
                Assert.That(requestedWindows.Single(), Is.EqualTo((Today, new DateTime(2026, 3, 10, 0, 0, 0, DateTimeKind.Utc).AddDays(34))),
                    "10 working days away: 10 * 2 + 14 calendar days from today, not the 5 years the 95th stands for");
            }
        }

        private static WhenForecast DeterministicForecast(int workingDays)
        {
            var simulation = new SimulationResult();
            simulation.SimulationResults[workingDays] = 100;
            return new WhenForecast(simulation, DateTime.UtcNow) { HasSufficientData = true };
        }

        private Portfolio PortfolioWithForecastedFeature(int workingDays)
        {
            return PortfolioWithForecastedFeature(DeterministicForecast(workingDays), WriteBackValueSource.ForecastPercentile85);
        }

        private Portfolio PortfolioWithForecastedFeature(WhenForecast forecast, WriteBackValueSource valueSource)
        {
            var connection = new WorkTrackingSystemConnection { Name = "Connection" };
            var additionalField = new AdditionalFieldDefinition { Reference = FieldReference, DisplayName = "Forecast" };
            connection.AdditionalFieldDefinitions.Add(additionalField);
            connection.WriteBackMappingDefinitions.Add(new WriteBackMappingDefinition
            {
                ValueSource = valueSource,
                AppliesTo = WriteBackAppliesTo.Portfolio,
                AdditionalFieldDefinition = additionalField,
                TargetValueType = WriteBackTargetValueType.Date,
            });

            var team = new Team { Name = "Test Team", StoredOn = connection };
            var feature = new Feature(team, 5)
            {
                Name = "Feature",
                Order = "12",
                ReferenceId = "FEAT-1",
                StateCategory = StateCategories.Doing,
            };
            ForecastsArrangedForTheFeatures.Of(feature).ReplaceCompletion([forecast]);

            var portfolio = new Portfolio { Name = "Test Portfolio", StoredOn = connection };
            Hold(portfolio, feature);

            return portfolio;
        }
    }
}
