using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.WorkItems.Adapters.Persistence;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.Forecasting.Application
{
    /// <summary>
    /// Finding the Teams of an opened upper unit reads that unit's own items and what lies below them, never the rest of
    /// the level. The Initiatives Checkout and Platform both hold the Epic Login, worked on by Atlas; Platform also holds
    /// Search, worked on by Borealis. The Program Digital holds the Change Portal, the parent of Login. The counts are what
    /// the database hands back while the Teams are found, the unit and its items being loaded already.
    /// </summary>
    [TestFixture]
    public class UpperUnitTeamsReadScopeTest
    {
        private static readonly LevelId Initiatives = LevelId.Portfolio;

        private static readonly LevelId Programs = LevelId.FromNumber(3);

        // The split read of an item's holders hands each holder back twice in this harness, so Login's two Initiatives count 4.
        private const int ReadsOfLoginsTwoInitiatives = 4;

        private readonly CapturedMaterialisations materialised = new();

        private ServicePortHarness harness = null!;

        private Dictionary<string, int> teamIds = [];

        [SetUp]
        public async Task GiveTheScenarioItsInstallation()
        {
            harness = new ServicePortHarness(services => CapturedMaterialisations.CountInto(services, materialised));
            await GivenCheckoutPlatformAndDigital();
        }

        [TearDown]
        public void RemoveTheScenariosDatabase() => harness.Dispose();

        [Test]
        public async Task An_Initiative_finds_its_Teams_in_its_own_Epics_and_reads_no_other_unit_or_item()
        {
            var teams = await WhenTheTeamsAreFound("Checkout", "EP-1");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(teams, Is.EqualTo(new[] { teamIds["Atlas"] }));
                Assert.That(
                    (materialised.Of<Portfolio>(), materialised.Of<Feature>()),
                    Is.EqualTo((0, 0)),
                    $"WHAT: finding the Teams of Checkout read units or items. Read: {materialised.Describe()}. WHY: on the level right above the Teams the unit's own Epics, already loaded, carry their Teams. HOW: take the Teams from the loaded items and walk nothing.");
            }
        }

        [Test]
        public async Task A_Program_reads_only_the_items_below_its_Changes_and_the_units_holding_them()
        {
            var teams = await WhenTheTeamsAreFound("Digital", "CH-1");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(teams, Is.EqualTo(new[] { teamIds["Atlas"] }));
                Assert.That(
                    (materialised.Of<Portfolio>(), materialised.Of<Feature>()),
                    Is.EqualTo((ReadsOfLoginsTwoInitiatives, 1)),
                    $"WHAT: finding the Teams of Digital read more than Login and its two Initiatives. Read: {materialised.Describe()}. WHY: a unit above the level right above the Teams reads only what lies below its own items. HOW: walk down from the loaded items without reading them again.");
            }
        }

        private async Task<IReadOnlyCollection<int>> WhenTheTeamsAreFound(string unitName, string itemOfTheUnit)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var unit = await context.Portfolios.AsNoTracking().SingleAsync(candidate => candidate.Name == unitName);
            var items = await context.Features.AsNoTracking().Include(item => item.FeatureWork).Where(item => item.ReferenceId == itemOfTheUnit).ToListAsync();
            var reader = new UpperItemOutlooks(new FeatureWorkReader(context), Mock.Of<IItemForecastReader>(), TheStructure());

            materialised.StartListening();
            try
            {
                return [.. (await reader.LeafUnitsWorkingOnTheItemsOf(unit, items)).Order()];
            }
            finally
            {
                materialised.StopListening();
            }
        }

        private static IOrganisationStructureQuery TheStructure()
        {
            var levels = new OrganisationStructureView([
                new LevelView(LevelId.Team, 1, "Team", "Teams", "Work Item", "Work Items"),
                new LevelView(Initiatives, 2, "Initiative", "Initiatives", "Epic", "Epics"),
                new LevelView(Programs, 3, "Program", "Programs", "Change", "Changes"),
            ]);
            var structure = new Mock<IOrganisationStructureQuery>();
            structure.Setup(query => query.Structure(It.IsAny<CancellationToken>())).ReturnsAsync(new StructureRead.Migrated(levels));
            return structure.Object;
        }

        private async Task GivenCheckoutPlatformAndDigital()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = new WorkTrackingSystemFactory(NullLogger<WorkTrackingSystemFactory>.Instance)
                .CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.Jira);
            context.WorkTrackingSystemConnections.Add(connection);
            await context.SaveChangesAsync();

            var atlas = ATeam("Atlas", connection.Id);
            var borealis = ATeam("Borealis", connection.Id);
            var checkout = AUnitOn(Initiatives, "Checkout", connection.Id);
            var platform = AUnitOn(Initiatives, "Platform", connection.Id);
            var digital = AUnitOn(Programs, "Digital", connection.Id);
            context.Teams.AddRange(atlas, borealis);
            context.Portfolios.AddRange(checkout, platform, digital);
            await context.SaveChangesAsync();

            context.Features.AddRange(
                AnItem("EP-1", "CH-1", [checkout, platform], (atlas, 3)),
                AnItem("EP-2", string.Empty, [platform], (borealis, 2)),
                AnItem("CH-1", string.Empty, [digital]));
            await context.SaveChangesAsync();
            teamIds = new Dictionary<string, int> { ["Atlas"] = atlas.Id, ["Borealis"] = borealis.Id };
        }

        private static Team ATeam(string name, int connection) => new()
        {
            Name = name,
            WorkTrackingSystemConnectionId = connection,
            DataRetrievalValue = $"team = {name}",
            WorkItemTypes = ["User Story"],
            ToDoStates = ["To Do"],
            DoingStates = ["In Progress"],
            DoneStates = ["Done"],
        };

        private static Portfolio AUnitOn(LevelId level, string name, int connection)
        {
            var unit = new Portfolio { Name = name, WorkTrackingSystemConnectionId = connection, DataRetrievalValue = $"unit = {name}" };
            if (level != Initiatives)
            {
                unit.PlaceOnUpperLevel(level);
            }

            return unit;
        }

        private static Feature AnItem(string reference, string parent, Portfolio[] holders, params (Team Team, int Total)[] work)
        {
            var item = new Feature(new WorkItemBase
            {
                ReferenceId = reference,
                Name = $"Item {reference}",
                Type = "Epic",
                ParentReferenceId = parent,
                State = "In Progress",
                StateCategory = StateCategories.Doing,
                Order = reference,
            }, []);
            foreach (var (team, total) in work)
            {
                item.AddOrUpdateWorkForTeam(team, total, total);
            }

            item.UpperUnits.AddRange(holders);
            return item;
        }
    }
}
