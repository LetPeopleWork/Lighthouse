using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Lighthouse.Backend.API;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Adapters.Persistence;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.WorkItems
{
    /// <summary>
    /// Each row of the refresh history says the level of the unit it is about, so the page can name the unit by the
    /// word the organisation gave that level. The rows are logged the way a refresh logs them: every unit above the
    /// second level is stored as the same kind as the second level.
    /// </summary>
    [TestFixture]
    public class RefreshHistorySaysTheLevelTest
    {
        private static readonly JsonSerializerOptions AsTheWireSendsIt = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

        private static readonly LevelId ThirdLevel = LevelId.FromNumber(3);

        private const int SharedNumber = 7;

        private const int OnSecondLevel = 8;

        private const int Gone = 999;

        private ServicePortHarness harness = null!;

        [SetUp]
        public void GiveTheScenarioItsOwnDatabase()
        {
            var appSettings = new Mock<IAppSettingService>();
            appSettings.Setup(settings => settings.GetRefreshLogRetentionRuns()).Returns(30);

            harness = new ServicePortHarness(services =>
            {
                services.AddSingleton(appSettings.Object);
                services.AddScoped<IRefreshLogStore, RefreshLogStore>();
                services.AddScoped<IRefreshLogService, RefreshLogService>();
            });
        }

        [TearDown]
        public void RemoveTheScenariosDatabase() => harness.Dispose();

        [Test]
        public async Task Every_row_says_the_level_of_its_unit_on_any_level()
        {
            GivenUnitsOnThreeLevels();
            await GivenTheyWereRefreshed(
                (RefreshType.Team, SharedNumber),
                (RefreshType.Portfolio, OnSecondLevel),
                (RefreshType.Portfolio, SharedNumber),
                (RefreshType.Forecast, SharedNumber),
                (RefreshType.Forecast, OnSecondLevel));

            var levels = WhenTheHistoryIsRead();

            Assert.That(levels, Is.EquivalentTo(new[]
            {
                $"Team {SharedNumber} on level 1",
                $"Portfolio {OnSecondLevel} on level 2",
                $"Portfolio {SharedNumber} on level 3",
                $"Forecast {SharedNumber} on level 3",
                $"Forecast {OnSecondLevel} on level 2",
            }), "A Team and a unit above it can share a number, and each row must still say its own unit's level.");
        }

        [Test]
        public async Task A_row_whose_unit_is_gone_keeps_the_level_it_was_stored_with()
        {
            await GivenTheyWereRefreshed(
                (RefreshType.Team, Gone),
                (RefreshType.Portfolio, Gone),
                (RefreshType.Forecast, Gone));

            var levels = WhenTheHistoryIsRead();

            Assert.That(levels, Is.EquivalentTo(new[]
            {
                $"Team {Gone} on level 1",
                $"Portfolio {Gone} on level 2",
                $"Forecast {Gone} on level 2",
            }), "With no unit left to ask, the row still answers with a level.");
        }

        private void GivenUnitsOnThreeLevels()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = new WorkTrackingSystemConnection { Name = "Tracker", WorkTrackingSystem = WorkTrackingSystems.Csv };
            context.Teams.Add(new Team { Id = SharedNumber, Name = "Falcon", StoredOn = connection });
            context.Portfolios.Add(new Portfolio { Id = OnSecondLevel, Name = "Checkout", StoredOn = connection });
            var onThirdLevel = new Portfolio { Id = SharedNumber, Name = "Banking", StoredOn = connection };
            onThirdLevel.PlaceOnUpperLevel(ThirdLevel);
            context.Portfolios.Add(onThirdLevel);
            context.SaveChanges();
        }

        private async Task GivenTheyWereRefreshed(params (RefreshType Type, int Number)[] refreshes)
        {
            using var scope = harness.NewScope();
            var history = scope.ServiceProvider.GetRequiredService<IRefreshLogService>();
            foreach (var (type, number) in refreshes)
            {
                await history.LogRefreshAsync(new RefreshLog { Type = type, EntityId = number, EntityName = "A unit", ExecutedAt = TestToday.FrozenNow.UtcDateTime });
            }
        }

        private string[] WhenTheHistoryIsRead()
        {
            using var scope = harness.NewScope();
            var controller = new SystemInfoController(
                Mock.Of<ISystemInfoService>(),
                scope.ServiceProvider.GetRequiredService<IRefreshLogService>(),
                Mock.Of<IRbacAdministrationService>(),
                NullLogger<SystemInfoController>.Instance);

            var answer = (OkObjectResult)controller.GetRefreshLog().Result!;
            var rows = JsonSerializer.SerializeToNode(answer.Value, AsTheWireSendsIt)!.AsArray();

            return [.. rows.Select(row => $"{row!["type"]!.GetValue<string>()} {row["entityId"]!.GetValue<int>()} on level {row["level"]?.GetValue<int>().ToString() ?? "not said"}")];
        }
    }
}
