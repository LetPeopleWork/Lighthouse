using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using System.Net;
using System.Net.Http.Json;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.WriteBack;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;
using NUnit.Framework;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Modules.Forecasting.Application.WriteBack;

namespace Lighthouse.Backend.Tests.API.Integration
{
    [TestFixture]
    [Category("recurring-blackout-events")]
    public class RecurringBlackoutRulesWriteBackIntegrationTest : IntegrationFixture
    {
        private readonly List<Feature> arrangedFeatures = [];

        private void Hold(Portfolio portfolio, Feature feature)
        {
            feature.IsHeldBy(portfolio);
            arrangedFeatures.Add(feature);
        }

        // The Portfolios here are never stored and all carry id 0, so a Feature is matched to the very Portfolio it was arranged on.
        private List<Feature> FeaturesHeldBy(Portfolio portfolio) => [.. arrangedFeatures.Where(feature => feature.Portfolios.Exists(owner => ReferenceEquals(owner, portfolio)))];

        private const int WorkingDaysToCompletion = 10;
        private const string FieldReference = "customfield_forecast";

        private TestWebApplicationFactory<Program> rootFactory = null!;
        private WebApplicationFactory<Program> factory = null!;
        private HttpClient client = null!;
        private Mock<ILicenseService> licenseServiceMock = null!;
        private List<WriteBackFieldUpdate> capturedUpdates = null!;

        private DateTime Today => factory.Services.GetRequiredService<ILighthouseClock>().TodayAsUtcMidnight;

        [OneTimeSetUp]
        public void StartTheHost()
        {
            using var _ = FixtureSetupTimer.Measure(GetType().Name, FixtureSetupTimer.MeasurementKind.OneTimeSetUp);

            rootFactory = new TestWebApplicationFactory<Program>();

            factory = TestWebApplicationFactory<Program>.WithTestAuthentication(rootFactory)
                .WithWebHostBuilder(builder =>
                {
                    builder.ConfigureServices(services =>
                    {
                        services.RemoveAll<ITeamMetricsService>();
                        services.AddScoped(_ => Mock.Of<ITeamMetricsService>());
                        services.RemoveAll<IPortfolioMetricsService>();
                        services.AddScoped(_ => Mock.Of<IPortfolioMetricsService>());
                        services.RemoveAll<ILicenseService>();
                        services.AddScoped(_ => licenseServiceMock.Object);
                    });
                });
        }

        [SetUp]
        public void PrepareTheHostForTheTest()
        {
            arrangedFeatures.Clear();

            using var _ = FixtureSetupTimer.Measure(GetType().Name, FixtureSetupTimer.MeasurementKind.SetUp);

            capturedUpdates = [];

            licenseServiceMock = new Mock<ILicenseService>();
            licenseServiceMock.Setup(s => s.CanUsePremiumFeatures()).Returns(true);

            rootFactory.Clock.Reset();
            rootFactory.UseFreshDatabase();
            factory.ForgetTheCachedMetrics();

            client = factory.CreateClient();

            using var scope = factory.Services.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            dbContext.Database.EnsureCreated();
        }

        [TearDown]
        public async Task LeaveTheHostIdle()
        {
            using var _ = FixtureSetupTimer.Measure(GetType().Name, FixtureSetupTimer.MeasurementKind.TearDown);

            try
            {
                await SharedHostTearDown.LeaveTheHostIdleOrFail(factory.Services);
            }
            finally
            {
                using (var scope = factory.Services.CreateScope())
                {
                    await scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Database.EnsureDeletedAsync();
                }

                client.Dispose();
            }
        }

        [OneTimeTearDown]
        public void StopTheHost()
        {
            using var _ = FixtureSetupTimer.Measure(GetType().Name, FixtureSetupTimer.MeasurementKind.OneTimeTearDown);

            factory?.Dispose();
            rootFactory?.Dispose();
        }

        [Test]
        public async Task TriggerForecastWriteBack_FeatureWithRecurringRuleDays_WritesTheShiftedDate()
        {
            var firstBlackoutDay = DateOnly.FromDateTime(Today.AddDays(3));
            var secondBlackoutDay = DateOnly.FromDateTime(Today.AddDays(4));
            await ConfigureRecurringRuleCovering(firstBlackoutDay, secondBlackoutDay);

            var portfolio = PortfolioWithForecastedFeature(WorkingDaysToCompletion);
            ResolveWriteBack(portfolio);

            var written = capturedUpdates.Single().Value;
            Assert.That(written, Is.EqualTo(Today.AddDays(12).ToString("yyyy-MM-dd")));
        }

        [Test]
        public async Task TriggerForecastWriteBack_RecurringRuleDays_WritesSameDateAsEquivalentOneOffPeriod()
        {
            var firstBlackoutDay = DateOnly.FromDateTime(Today.AddDays(3));
            var secondBlackoutDay = DateOnly.FromDateTime(Today.AddDays(4));

            ConfigureOneOffBlackoutPeriod(firstBlackoutDay, secondBlackoutDay);
            ResolveWriteBack(PortfolioWithForecastedFeature(WorkingDaysToCompletion));
            var oneOffWritten = capturedUpdates.Single().Value;

            capturedUpdates.Clear();
            RemoveAllOneOffPeriods();
            await ConfigureRecurringRuleCovering(firstBlackoutDay, secondBlackoutDay);
            ResolveWriteBack(PortfolioWithForecastedFeature(WorkingDaysToCompletion));
            var recurringWritten = capturedUpdates.Single().Value;

            Assert.That(recurringWritten, Is.EqualTo(oneOffWritten),
                "Write-back must persist the same blackout-shifted date for a recurring-rule day as for an equivalent one-off period (D4 unified evaluation).");
        }

        [Test]
        public async Task TriggerForecastWriteBack_NoRecurringRulesAndNoOneOffPeriods_WritesTheUnchangedDate()
        {
            ResolveWriteBack(PortfolioWithForecastedFeature(WorkingDaysToCompletion));

            var written = capturedUpdates.Single().Value;
            Assert.That(written, Is.EqualTo(Today.AddDays(WorkingDaysToCompletion).ToString("yyyy-MM-dd")));
        }

        private void ResolveWriteBack(Portfolio portfolio)
        {
            using var scope = factory.Services.CreateScope();
            var subject = ActivatorUtilities.CreateInstance<WriteBackTriggerService>(scope.ServiceProvider, new ForecastsArrangedForTheFeatures([.. FeaturesHeldBy(portfolio)]));
            capturedUpdates.AddRange(subject.ResolveForecastWriteBackForPortfolio(portfolio, portfolio.WorkTrackingSystemConnection, FeaturesHeldBy(portfolio)).GetAwaiter().GetResult());
        }

        private async Task ConfigureRecurringRuleCovering(DateOnly firstDay, DateOnly secondDay)
        {
            client.AsSystemAdmin();
            var rule = new
            {
                weekdays = new[] { firstDay.DayOfWeek.ToString(), secondDay.DayOfWeek.ToString() },
                intervalWeeks = 1,
                start = firstDay.ToString("yyyy-MM-dd"),
                end = secondDay.ToString("yyyy-MM-dd"),
                description = "Equivalent recurring window",
            };

            var response = await client.PostAsJsonAsync("/api/latest/recurring-blackout-rules", rule);
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created),
                await response.Content.ReadAsStringAsync());
        }

        private void ConfigureOneOffBlackoutPeriod(DateOnly start, DateOnly end)
        {
            using var scope = factory.Services.CreateScope();
            var repository = scope.ServiceProvider.GetRequiredService<IBlackoutPeriodStore>();
            repository.Add(new BlackoutPeriod { Start = start, End = end, Description = "Company shutdown" });
            repository.Save().GetAwaiter().GetResult();
        }

        private void RemoveAllOneOffPeriods()
        {
            using var scope = factory.Services.CreateScope();
            var repository = scope.ServiceProvider.GetRequiredService<IBlackoutPeriodStore>();
            foreach (var period in repository.GetAll().ToList())
            {
                repository.Remove(period.Id);
            }
            repository.Save().GetAwaiter().GetResult();
        }

        private static WhenForecast DeterministicForecast(int workingDays)
        {
            var simulation = new SimulationResult();
            simulation.SimulationResults[workingDays] = 100;
            return new WhenForecast(simulation, DateTime.UtcNow) { HasSufficientData = true };
        }

        private Portfolio PortfolioWithForecastedFeature(int workingDays)
        {
            var connection = new WorkTrackingSystemConnection { Name = "Connection" };
            var additionalField = new AdditionalFieldDefinition { Reference = FieldReference, DisplayName = "Forecast" };
            connection.AdditionalFieldDefinitions.Add(additionalField);
            connection.WriteBackMappingDefinitions.Add(new WriteBackMappingDefinition
            {
                ValueSource = WriteBackValueSource.ForecastPercentile85,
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
            ForecastsArrangedForTheFeatures.Of(feature).ReplaceCompletion([DeterministicForecast(workingDays)]);

            var portfolio = new Portfolio { Name = "Test Portfolio", StoredOn = connection };
            Hold(portfolio, feature);

            return portfolio;
        }
    }
}
