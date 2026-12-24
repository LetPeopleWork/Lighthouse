using Lighthouse.Backend.Data;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Startup;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Lighthouse.Backend.Tests.Acceptance.OneStructure
{
    /// <summary>
    /// A System Admin edits the item types of a connection on a level above the unit that reads them. Only the units
    /// of the edited level change what they read: a unit on another level keeps its types, is never listed as reading
    /// none and is never named as a reader of a type it does not read.
    ///
    /// The installation is an upgraded one: a Jira connection with the Team Payments reading Story and the unit
    /// Checkout on the second level reading Epic, and a level of Strategies, whose items are Initiatives, added on top
    /// with Jira listing Initiative for it.
    /// </summary>
    [TestFixture]
    public class UpgradeKeepsPortfolioTypesTest
    {
        private const string Jira = "letpeoplework.atlassian.net";

        private const string SourceJira = "source.atlassian.net";

        private const string Payments = "Payments";

        private const string Checkout = "Checkout";

        private const string Digital = "Digital";

        private static readonly DateOnly Today = new(2026, 12, 1);

        private static readonly LevelId TheLeaf = LevelId.Team;

        private static readonly LevelId LevelTwo = LevelId.Portfolio;

        private static readonly LevelId Strategies = LevelId.FromNumber(3);

        private static readonly LevelNames StrategyNames = new("Strategy", "Strategies", "Initiative", "Initiatives");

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

        /// <summary>L2: an edit on level L changes what only the units of level L read, and ReadersOf(L, type) names only units of level L.</summary>
        [Test]
        public async Task A_unit_on_the_second_level_keeps_its_types_when_a_type_is_removed_from_the_third_level()
        {
            await GivenTheUpgradedInstallationHasAThirdLevelListing("Initiative");

            var outcome = await WhenAnAdminRemovesATypeAfterSeeingItsReaders(Strategies, "Initiative");

            using var _ = Assert.EnterMultipleScope();
            ThenTheRemovalIsDone(outcome.Write);
            ThenCheckoutStillReadsEpic();
            ThenTheUpgradeNotesListNoUnitNeedingTypes();
        }

        [Test]
        public async Task The_readers_of_a_type_on_the_third_level_name_no_unit_of_the_second_level()
        {
            await GivenTheUpgradedInstallationHasAThirdLevelListing("Initiative");

            var readers = await WhenTheAdminAsksWhoReads(Strategies, "Initiative");

            ThenNoOneIsNamed(readers);
        }

        [Test]
        public async Task A_unit_on_the_second_level_keeps_its_types_when_a_type_is_added_to_the_third_level()
        {
            await GivenTheUpgradedInstallationHasAThirdLevelListing();

            var outcome = await WhenAnAdminAddsATypeToTheThirdLevel("Initiative");
            var readers = await WhenTheAdminAsksWhoReads(Strategies, "Initiative");

            using var _ = Assert.EnterMultipleScope();
            ThenTheAddIsDone(outcome);
            ThenCheckoutStillReadsEpic();
            ThenTheUpgradeNotesListNoUnitNeedingTypes();
            ThenNoOneIsNamed(readers);
        }

        [Test]
        public async Task A_copy_onto_a_connection_with_second_and_third_level_units_leaves_the_second_level_unit_reading_its_types()
        {
            await GivenTheUpgradedInstallationHasAThirdLevelListing("Initiative", "Task");
            await GivenAUnitOnTheThirdLevelReads("Initiative");
            await GivenAnotherJiraConnectionListsOnTheThirdLevel("Initiative");

            var copy = await WhenAnAdminCopiesTheOtherMappingAfterSeeingWhoStopsReading();

            using var _ = Assert.EnterMultipleScope();
            ThenNoUnitIsShownAsStoppingToRead(copy.Preview);
            ThenTheCopyIsDone(copy.Write);
            ThenCheckoutStillReadsEpic();
            ThenDigitalStillReadsInitiative();
        }

        [Test]
        public async Task A_type_removed_from_the_third_level_narrows_the_unit_that_reads_it_on_that_level_alone()
        {
            await GivenTheUpgradedInstallationHasAThirdLevelListing("Initiative");
            await GivenAUnitOnTheThirdLevelReads("Initiative");

            var outcome = await WhenAnAdminRemovesATypeAfterSeeingItsReaders(Strategies, "Initiative");

            using var _ = Assert.EnterMultipleScope();
            ThenOnlyTheThirdLevelUnitWasShownAsAReader(outcome.Shown);
            ThenTheRemovalIsDone(outcome.Write);
            ThenDigitalReadsNoTypes();
            ThenCheckoutStillReadsEpic();
        }

        // --- Given ---

        private async Task GivenTheUpgradedInstallationHasAThirdLevelListing(params string[] types)
        {
            using (var scope = harness.NewScope())
            {
                await scope.ServiceProvider.GetRequiredService<TerminologySeeder>().Seed();
                var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                var jira = AJiraConnection(Jira);
                dbContext.WorkTrackingSystemConnections.Add(jira);
                await dbContext.SaveChangesAsync();

                dbContext.Teams.Add(new Team
                {
                    Name = Payments,
                    WorkTrackingSystemConnectionId = jira.Id,
                    DataRetrievalValue = "project = PAY",
                    WorkItemTypes = ["Story"],
                    ToDoStates = ["To Do"],
                    DoingStates = ["In Progress"],
                    DoneStates = ["Done"],
                    ThroughputHistory = 30,
                });
                dbContext.Portfolios.Add(new Portfolio
                {
                    Name = Checkout,
                    WorkTrackingSystemConnectionId = jira.Id,
                    DataRetrievalValue = "project = CHK",
                    WorkItemTypes = ["Epic"],
                    ToDoStates = ["To Do"],
                    DoingStates = ["In Progress"],
                    DoneStates = ["Done"],
                });
                await dbContext.SaveChangesAsync();
            }

            using (var starting = harness.NewScope())
            {
                foreach (var seeder in starting.ServiceProvider.GetServices<ISeeder>())
                {
                    await seeder.Seed();
                }
            }

            using (var scope = harness.NewScope())
            {
                var outcome = await scope.ServiceProvider.GetRequiredService<ILevelAdministration>().AddLevelOnTop(StrategyNames);
                Assert.That(outcome, Is.InstanceOf<LevelWriteOutcome.Done>(), $"Setting up the scenario: adding a level of Strategies on top answered {outcome}.");
            }

            await GivenTheMappingOf(Jira, types);
        }

        private async Task GivenAnotherJiraConnectionListsOnTheThirdLevel(params string[] types)
        {
            using (var scope = harness.NewScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                dbContext.WorkTrackingSystemConnections.Add(AJiraConnection(SourceJira));
                await dbContext.SaveChangesAsync();
            }

            await GivenTheMappingOf(SourceJira, types);
        }

        private async Task GivenTheMappingOf(string connection, string[] thirdLevelTypes)
        {
            using var scope = harness.NewScope();
            await scope.ServiceProvider.GetRequiredService<IConnectionMappingStore>().Save(
                ConnectionMapping.From(ConnectionNamed(connection), new Dictionary<LevelId, IReadOnlyList<string>>
                {
                    [TheLeaf] = ["Story"],
                    [LevelTwo] = ["Epic"],
                    [Strategies] = thirdLevelTypes,
                }),
                CancellationToken.None);
        }

        private async Task GivenAUnitOnTheThirdLevelReads(string type)
        {
            var unit = new Portfolio
            {
                Name = Digital,
                WorkTrackingSystemConnectionId = ConnectionNamed(Jira),
                DataRetrievalValue = "project = DIG",
                WorkItemTypes = [type],
                ToDoStates = ["To Do"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
            };
            using var scope = harness.NewScope();
            var outcome = await scope.ServiceProvider.GetRequiredService<IUnitLifecycle>().CreateUpperUnit(Strategies, unit, CancellationToken.None);
            Assert.That(outcome, Is.InstanceOf<UnitSaveOutcome.UnitSaved>(), $"Setting up the scenario: creating {Digital} on the third level answered {outcome}.");
        }

        // --- When ---

        private async Task<RemovalAfterSeeingReaders> WhenAnAdminRemovesATypeAfterSeeingItsReaders(LevelId level, string type)
        {
            var id = ConnectionNamed(Jira);
            using var scope = harness.NewScope();
            var admin = scope.ServiceProvider.GetRequiredService<IConnectionMappingAdministration>();
            var mapping = ((MappingRead.Found)await admin.Read(id)).Mapping;
            var shown = ((ReadersRead.Found)await admin.ReadersOf(id, level, type)).Units;
            var write = await admin.Remove(id, level, type, mapping.Version, [.. shown.Select(reading => reading.Unit)]);
            return new RemovalAfterSeeingReaders(shown, write);
        }

        private async Task<MappingWriteOutcome> WhenAnAdminAddsATypeToTheThirdLevel(string type)
        {
            var id = ConnectionNamed(Jira);
            using var scope = harness.NewScope();
            var admin = scope.ServiceProvider.GetRequiredService<IConnectionMappingAdministration>();
            var mapping = ((MappingRead.Found)await admin.Read(id)).Mapping;
            return await admin.Add(id, Strategies, type, mapping.Version);
        }

        private async Task<ReadersRead> WhenTheAdminAsksWhoReads(LevelId level, string type)
        {
            var id = ConnectionNamed(Jira);
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<IConnectionMappingAdministration>().ReadersOf(id, level, type);
        }

        private async Task<CopyAfterSeeingThePreview> WhenAnAdminCopiesTheOtherMappingAfterSeeingWhoStopsReading()
        {
            var target = ConnectionNamed(Jira);
            var source = ConnectionNamed(SourceJira);
            using var scope = harness.NewScope();
            var admin = scope.ServiceProvider.GetRequiredService<IConnectionMappingAdministration>();
            var preview = ((CopyPreviewRead.Found)await admin.CopyPreview(target, source)).Preview;
            var write = await admin.Copy(target, source, preview.TargetVersion, preview.SourceVersion, [.. preview.StopReading.Select(reading => reading.Unit)]);
            return new CopyAfterSeeingThePreview(preview, write);
        }

        // --- Then ---

        private static void ThenTheRemovalIsDone(MappingWriteOutcome outcome)
            => Assert.That(outcome, Is.InstanceOf<MappingWriteOutcome.Done>(),
                $"WHAT: the removal answered {outcome}. WHY: the admin confirmed exactly the units shown as reading the type, so the write must go through. HOW: compare the confirmed units with the units of the edited level only.");

        private static void ThenTheAddIsDone(MappingWriteOutcome outcome)
            => Assert.That(outcome, Is.InstanceOf<MappingWriteOutcome.Done>(),
                $"WHAT: adding a type to the third level answered {outcome}. WHY: the admin decided on the version they read. HOW: write the level and answer Done.");

        private static void ThenTheCopyIsDone(MappingWriteOutcome outcome)
            => Assert.That(outcome, Is.InstanceOf<MappingWriteOutcome.Done>(),
                $"WHAT: the copy answered {outcome}. WHY: the admin confirmed every unit the preview showed as stopping to read a type. HOW: compare the confirmed units with the units of each copied level only.");

        private static void ThenNoOneIsNamed(ReadersRead readers)
            => Assert.That(readers is ReadersRead.Found found ? found.Units.Select(reading => reading.Name) : [$"not a list: {readers}"], Is.Empty,
                "WHAT: the readers of a type on the third level name a unit. WHY: nobody on the third level reads it, and a unit of the second level reads its own list. "
                + "HOW: name only the units of the edited level.");

        private static void ThenNoUnitIsShownAsStoppingToRead(MappingCopyPreview preview)
            => Assert.That(preview.StopReading.Select(reading => reading.Name), Is.Empty,
                "WHAT: the copy preview shows units that would stop reading a type. WHY: the copy only removes a type from the third level, which no unit reads. "
                + "HOW: narrow only the units of each level the copy changes.");

        private static void ThenOnlyTheThirdLevelUnitWasShownAsAReader(IReadOnlyList<UnitReading> shown)
            => Assert.That(shown.Select(reading => reading.Name), Is.EqualTo([Digital]),
                $"WHAT: the readers of Initiative on the third level are [{string.Join(", ", shown.Select(reading => reading.Name))}]. WHY: only {Digital} reads it there; {Checkout} reads Epic on the second level. "
                + "HOW: name the units whose own level is the edited one.");

        private void ThenCheckoutStillReadsEpic()
        {
            var (types, needsTypes) = TypesOf(Checkout);
            using var _ = Assert.EnterMultipleScope();
            Assert.That(types, Is.EqualTo(["Epic"]),
                $"WHAT: {Checkout} on the second level reads [{string.Join(", ", types)}]. WHY: an edit on the third level never changes what a unit of another level reads. HOW: narrow only the units of the edited level.");
            Assert.That(needsTypes, Is.False,
                $"WHAT: {Checkout} is marked as reading no types. WHY: it still reads Epic, and a unit marked so is no longer refreshed. HOW: leave the units of other levels as they are.");
        }

        private void ThenDigitalStillReadsInitiative()
        {
            var (types, needsTypes) = TypesOf(Digital);
            using var _ = Assert.EnterMultipleScope();
            Assert.That(types, Is.EqualTo(["Initiative"]), $"WHAT: {Digital} on the third level reads [{string.Join(", ", types)}] after the copy. WHY: the copy keeps Initiative on that level. HOW: narrow a unit only against its own level.");
            Assert.That(needsTypes, Is.False, $"WHAT: {Digital} is marked as reading no types. WHY: it still reads Initiative. HOW: leave units that keep their types as they are.");
        }

        private void ThenDigitalReadsNoTypes()
        {
            var (types, needsTypes) = TypesOf(Digital);
            using var _ = Assert.EnterMultipleScope();
            Assert.That(types, Is.Empty, $"WHAT: {Digital} reads [{string.Join(", ", types)}] after Initiative left its level. WHY: it read only that type. HOW: narrow the units of the edited level.");
            Assert.That(needsTypes, Is.True, $"WHAT: {Digital} is not marked as reading no types. WHY: Jira refreshes by types, so a unit with none must be flagged. HOW: flag it as the narrowing does.");
        }

        private void ThenTheUpgradeNotesListNoUnitNeedingTypes()
        {
            using var scope = harness.NewScope();
            var notes = scope.ServiceProvider.GetRequiredService<IOrganisationStructureQuery>().UpgradeNotes(CancellationToken.None).GetAwaiter().GetResult();
            Assert.That(notes.NeedsItemTypes.Select(line => line.UnitName), Is.Empty,
                "WHAT: the upgrade notes list units that read no types. WHY: no unit lost a type, so the notes have nothing to tell the admin. HOW: narrow only the units of the edited level.");
        }

        // --- Reading ---

        private (List<string> Types, bool NeedsTypes) TypesOf(string unitName)
        {
            using var scope = harness.NewScope();
            var unit = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Portfolios.Single(candidate => candidate.Name == unitName);
            return ([.. unit.WorkItemTypes], unit.NeedsItemTypes);
        }

        private int ConnectionNamed(string name)
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().WorkTrackingSystemConnections.Single(connection => connection.Name == name).Id;
        }

        private static WorkTrackingSystemConnection AJiraConnection(string name)
        {
            var connection = new WorkTrackingSystemFactory(NullLogger<WorkTrackingSystemFactory>.Instance).CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.Jira);
            connection.Name = name;
            return connection;
        }

        private sealed record RemovalAfterSeeingReaders(IReadOnlyList<UnitReading> Shown, MappingWriteOutcome Write);

        private sealed record CopyAfterSeeingThePreview(MappingCopyPreview Preview, MappingWriteOutcome Write);
    }
}
