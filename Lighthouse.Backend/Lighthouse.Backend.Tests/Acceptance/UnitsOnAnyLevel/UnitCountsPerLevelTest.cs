using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Startup;
using Lighthouse.Backend.Tests.Acceptance.OneStructure;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Acceptance.UnitsOnAnyLevel
{
    /// <summary>
    /// Each level counts the units that sit on it, by the level each unit carries: the Levels box shows that count,
    /// the top level is removed only while it holds none, and a connection's mapping shows per level how many units of
    /// that level read from the connection.
    ///
    /// The installation is the upgrade fixture's: five Squads, the Initiatives Checkout on Jira and Roadmap on Azure
    /// DevOps, a level of Programs added on top, and the Programs Digital and Growth, both on Jira.
    /// </summary>
    [TestFixture]
    public class UnitCountsPerLevelTest
    {
        private const string Jira = "letpeoplework.atlassian.net";

        private static readonly DateOnly Today = new(2026, 12, 1);

        private static readonly LevelId TheLeaf = LevelId.Team;

        private static readonly LevelId Initiatives = LevelId.Portfolio;

        private static readonly LevelId Programs = LevelId.FromNumber(3);

        private static readonly LevelNames ProgramNames = new("Program", "Programs", "Change", "Changes");

        private static readonly string[] EachLevelsOwnUnits = ["Squads: 5", "Initiatives: 2", "Programs: 2"];

        private ServicePortHarness harness = null!;

        [SetUp]
        public void SetUp()
        {
            var queue = new QueueThatRunsAtOnce();
            harness = new ServicePortHarness(services =>
            {
                UnitServicesAsTheProductBuildsThem.Register(services, [], queue, new UnitEventsSeen(), new ForecastsAskedFor());
                services.AddLeafCapacity();
                services.AddDefaultSizeGuess();
                services.AddForecastFingerprint();
                UpgradeFixture.RegisterTheForecastingInstallation(services, Today);
            });
            queue.RunIn(harness.NewScope);
        }

        [TearDown]
        public void TearDown() => harness.Dispose();

        [Test]
        public async Task The_levels_read_counts_on_each_upper_level_the_units_of_that_level_only()
        {
            await GivenTwoProgramsOnJiraAboveTheInitiatives();

            var levels = await LevelsRead();

            var counts = levels.Select(level => $"{level.UnitPlural}: {level.UnitCount}").ToList();
            Assert.That(counts, Is.EqualTo(EachLevelsOwnUnits),
                $"WHAT: the levels read counts [{string.Join("; ", counts)}]. WHY: the Levels box shows each level's own units, and a Program is no "
                + "Initiative. HOW: count on each level the units whose own level is that level.");
        }

        [Test]
        public async Task The_top_level_is_not_removed_while_it_holds_units_and_nothing_changes()
        {
            await GivenTwoProgramsOnJiraAboveTheInitiatives();

            LevelWriteOutcome outcome;
            using (var scope = harness.NewScope())
            {
                outcome = await scope.ServiceProvider.GetRequiredService<ILevelAdministration>().RemoveLevelAbove();
            }

            using var _ = Assert.EnterMultipleScope();
            Assert.That(outcome, Is.EqualTo(new LevelWriteOutcome.StillHoldsUnits(2, "Programs")),
                $"WHAT: removing the top level while it holds the Programs Digital and Growth answered {outcome}. WHY: no unit may be left without its "
                + "level, and the admin must learn how many Programs to delete first. HOW: count the units whose own level is the top level.");
            Assert.That((await LevelsRead()).Select(level => level.Level), Is.EqualTo(new[] { TheLeaf, Initiatives, Programs }),
                "WHAT: the top level is gone after a refused removal. WHY: a refusal saves nothing. HOW: decide before writing.");
        }

        [Test]
        public async Task A_connections_mapping_counts_on_each_upper_level_the_units_of_that_level_on_the_connection()
        {
            await GivenTwoProgramsOnJiraAboveTheInitiatives();

            var mapping = await MappingOf(Jira);

            var counts = mapping.Levels.Where(level => level.Level.IsUpper).Select(level => $"{level.Level}: {level.UnitCount}").ToList();
            Assert.That(counts, Is.EqualTo(new[] { $"{Initiatives}: 1", $"{Programs}: 2" }),
                $"WHAT: the Jira mapping counts [{string.Join("; ", counts)}] on the upper levels. WHY: Checkout is the one Initiative on Jira and Digital "
                + "and Growth are its two Programs; each level shows how many of its own units a change of its types touches. HOW: count the units on the "
                + "connection by connection and by each unit's own level.");
        }

        // --- Given ---

        private async Task GivenTwoProgramsOnJiraAboveTheInitiatives()
        {
            using (var scope = harness.NewScope())
            {
                UpgradeFixture.WriteTheInstallation(scope.ServiceProvider, Today);
            }

            using (var starting = harness.NewScope())
            {
                await starting.ServiceProvider.GetRequiredService<TerminologySeeder>().Seed();
                foreach (var seeder in starting.ServiceProvider.GetServices<ISeeder>())
                {
                    await seeder.Seed();
                }
            }

            using (var adding = harness.NewScope())
            {
                var added = await adding.ServiceProvider.GetRequiredService<ILevelAdministration>().AddLevelOnTop(ProgramNames);
                Assert.That(added, Is.InstanceOf<LevelWriteOutcome.Done>(), $"the level of Programs must be added on top before the scenario's step; the add answered {added}");
            }

            using (var ticking = harness.NewScope())
            {
                await ticking.ServiceProvider.GetRequiredService<IConnectionMappingStore>().Save(ConnectionMapping.From(ConnectionNamed(Jira), new Dictionary<LevelId, IReadOnlyList<string>>
                {
                    [TheLeaf] = ["User Story", "Bug"],
                    [Initiatives] = ["Epic"],
                    [Programs] = ["Change"],
                }), CancellationToken.None);
            }

            foreach (var name in new[] { "Digital", "Growth" })
            {
                using var scope = harness.NewScope();
                var outcome = await scope.ServiceProvider.GetRequiredService<IUnitLifecycle>().CreateUpperUnit(Programs, new Portfolio
                {
                    Name = name,
                    WorkTrackingSystemConnectionId = ConnectionNamed(Jira),
                    DataRetrievalValue = TrackerRecords.CheckoutQuery,
                    WorkItemTypes = ["Change"],
                    ToDoStates = ["To Do"],
                    DoingStates = ["In Progress"],
                    DoneStates = ["Done"],
                }, CancellationToken.None);
                Assert.That(outcome, Is.InstanceOf<UnitSaveOutcome.UnitSaved>(), $"the Program {name} must be created before the scenario's step; the create answered {outcome}");
            }
        }

        // --- Reading ---

        private async Task<IReadOnlyList<LevelView>> LevelsRead()
        {
            using var scope = harness.NewScope();
            var read = await scope.ServiceProvider.GetRequiredService<IOrganisationStructureQuery>().Structure(CancellationToken.None);
            return read is StructureRead.Migrated migrated
                ? migrated.Structure.Levels
                : throw new InvalidOperationException($"The levels read answers {read} after the start-up step.");
        }

        private async Task<ConnectionMappingDetail> MappingOf(string connection)
        {
            var id = ConnectionNamed(connection);
            using var scope = harness.NewScope();
            var read = await scope.ServiceProvider.GetRequiredService<IConnectionMappingAdministration>().Read(id);
            Assert.That(read, Is.InstanceOf<MappingRead.Found>(), $"reading the mapping of {connection} answered {read}");
            return ((MappingRead.Found)read).Mapping;
        }

        private int ConnectionNamed(string name)
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().WorkTrackingSystemConnections.Single(connection => connection.Name == name).Id;
        }
    }
}
