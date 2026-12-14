using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Services.Implementation.Seeding;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.Acceptance.OneStructure;
using Lighthouse.Backend.Tests.Architecture;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.UnitsOnAnyLevel
{
    /// <summary>
    /// A System Admin with a Premium licence adds a level anywhere above the Teams: on top, or between two levels. The
    /// new level is named while it is added, gets the highest id held plus one, sits directly above the level it was
    /// added above, and starts with no item types ticked. The upper units above an inserted level keep their key,
    /// their settings and their items; the items of every upper unit that is no longer right above the Teams lose
    /// their per-Team work and forecast rows, through the add or through their unit's next refresh. Without Premium no
    /// third level is added, and a refused or overtaken add changes nothing and announces nothing.
    ///
    /// The installation is the upgrade fixture's: Teams called Squads (Payments among them), Portfolios called
    /// Initiatives (Checkout and Roadmap), and Jira ticking Epic and Initiative for the Initiatives.
    /// </summary>
    [TestFixture]
    public class AddLevelAnywhereTest
    {
        private const string Jira = "letpeoplework.atlassian.net";

        private const string Checkout = "Checkout";

        private const string Payments = "Payments";

        private static readonly DateOnly Today = new(2026, 12, 1);

        private static readonly LevelId TheLeaf = LevelId.Team;

        private static readonly LevelId Initiatives = LevelId.Portfolio;

        private static readonly LevelId TheSeventhLevel = LevelId.FromNumber(7);

        private static readonly LevelNames Programs = new("Program", "Programs", "Change", "Changes");

        private static readonly LevelNames ValueStreams = new("Value Stream", "Value Streams", "Capability", "Capabilities");

        private static readonly LevelNames Solutions = new("Solution", "Solutions", "Outcome", "Outcomes");

        private static readonly string[] TypesTickedForInitiatives = ["Epic", "Initiative"];

        private static readonly Lazy<IReadOnlyList<ServiceDescriptor>> ReactionsToAnIntroducedLevel =
            new(() => StartUpDomainEventHandlers.RegistrationsOf(typeof(LevelIntroduced)));

        private ServicePortHarness harness = null!;

        private LevelsIntroducedSeen introduced = null!;

        private SomeoneElseWritesInBetween someoneElse = null!;

        private Mock<ILicenseService> licence = null!;

        [SetUp]
        public void SetUp()
        {
            introduced = new LevelsIntroducedSeen();
            someoneElse = new SomeoneElseWritesInBetween();
            licence = new Mock<ILicenseService>();
            licence.Setup(service => service.CanUsePremiumFeatures()).Returns(true);
            var queue = new QueueThatRunsAtOnce();
            var seen = introduced;
            var inBetween = someoneElse;
            var theLicence = licence.Object;
            harness = new ServicePortHarness(services =>
            {
                UnitServicesAsTheProductBuildsThem.Register(services, [], queue, new UnitEventsSeen(), new ForecastsAskedFor());
                services.AddLeafCapacity();
                services.AddDefaultSizeGuess();
                services.AddForecastFingerprint();
                UpgradeFixture.RegisterTheForecastingInstallation(services, Today);
                services.AddScoped(_ => theLicence);
                foreach (var reaction in ReactionsToAnIntroducedLevel.Value)
                {
                    services.Add(reaction);
                }

                services.AddSingleton<IDomainEventHandler<LevelIntroduced>>(seen);
                services.AddScoped<IOrganisationStructureStore>(provider => new StoreWhereSomeoneElseWritesInBetween(
                    new OrganisationStructureStore(provider.GetRequiredService<LighthouseAppContext>()),
                    provider.GetRequiredService<IServiceScopeFactory>(),
                    inBetween));
            });
            queue.RunIn(harness.NewScope);
        }

        [TearDown]
        public void TearDown() => harness.Dispose();

        [Test]
        public async Task A_Premium_admin_adds_a_level_on_top_of_the_Initiatives_and_it_gets_id_three_with_no_types_ticked()
        {
            await GivenTheUpgradedInstallationHasStarted();
            await GivenJiraTicksEpicAndInitiativeForTheInitiatives();

            var outcome = await WhenALevelIsAddedAbove(Initiatives, Programs);

            using var _ = Assert.EnterMultipleScope();
            ThenTheAddIsDone(outcome);
            ThenTheLevelsAre(await LevelsRead(),
                Squads(),
                InitiativesAt(2),
                new LevelView(LevelId.FromNumber(3), 3, "Program", "Programs", "Change", "Changes"));
            ThenTheLevelsAnnouncedAsIntroducedAre(new LevelIntroduced(LevelId.FromNumber(3), Initiatives));
            await ThenJiraTicksTypesOnlyForTheInitiatives();
        }

        [Test]
        public async Task A_level_inserted_above_the_Teams_gets_the_next_id_and_the_Initiatives_keep_their_id_and_settings_one_place_higher()
        {
            await GivenTheUpgradedInstallationHasStarted();
            await GivenALevelWasAddedAbove(Initiatives, Programs);
            var checkoutBefore = SettingsOf(Checkout);

            var outcome = await WhenALevelIsAddedAbove(TheLeaf, ValueStreams);

            using var _ = Assert.EnterMultipleScope();
            ThenTheAddIsDone(outcome);
            ThenTheLevelsAre(await LevelsRead(),
                Squads(),
                new LevelView(LevelId.FromNumber(4), 2, "Value Stream", "Value Streams", "Capability", "Capabilities"),
                InitiativesAt(3),
                new LevelView(LevelId.FromNumber(3), 4, "Program", "Programs", "Change", "Changes"));
            ThenTheLevelsAnnouncedAsIntroducedAre(
                new LevelIntroduced(LevelId.FromNumber(3), Initiatives),
                new LevelIntroduced(LevelId.FromNumber(4), LevelId.FromNumber(4)));
            Assert.That(SettingsOf(Checkout), Is.EqualTo(checkoutBefore),
                $"WHAT: Checkout reads [{SettingsOf(Checkout)}] after a level was inserted below its level, before [{checkoutBefore}]. WHY: a unit is keyed by its "
                + "level's id, which never follows the position, so moving up a place changes neither its key nor its settings. HOW: renumber positions only.");
        }

        [Test]
        public async Task Adding_a_level_on_top_keeps_the_per_Team_work_and_forecast_of_the_Initiatives_items()
        {
            await GivenTheUpgradedInstallationHasStarted();
            var before = await GivenCheckoutsItemsHaveWorkOfPaymentsAndAForecast();

            var outcome = await WhenALevelIsAddedAbove(Initiatives, Programs);

            using var _ = Assert.EnterMultipleScope();
            ThenTheAddIsDone(outcome);
            ThenTheWorkOfTheItemsIs(await WorkOf(Checkout), before,
                "the Initiatives are still right above the Teams, so their items keep the work of each Team and its forecast");
        }

        [Test]
        public async Task The_items_of_Initiatives_that_are_no_longer_right_above_the_Teams_lose_their_per_Team_work_and_forecast()
        {
            await GivenTheUpgradedInstallationHasStarted();
            var before = await GivenCheckoutsItemsHaveWorkOfPaymentsAndAForecast();

            var outcome = await WhenALevelIsAddedAbove(TheLeaf, ValueStreams);

            using var _ = Assert.EnterMultipleScope();
            ThenTheAddIsDone(outcome);
            ThenTheWorkOfTheItemsIs(await WorkOf(Checkout), ItemsWithoutWork(before),
                "the Initiatives are now on the third place, and every reader per Team would go on counting work and forecasts of items that left the second place");
            ThenCheckoutHoldsTheSameItems(before);
        }

        [Test]
        public async Task A_refresh_of_an_Initiative_that_left_the_second_place_writes_no_per_Team_work_for_its_items()
        {
            await GivenTheUpgradedInstallationHasStarted();
            var before = await GivenCheckoutsItemsHaveWorkOfPaymentsAndAForecast();
            await GivenALevelWasAddedAbove(TheLeaf, ValueStreams);

            await WhenTheUpperUnitIsRefreshed(Checkout);

            using var _ = Assert.EnterMultipleScope();
            ThenTheWorkOfTheItemsIs(await WorkOf(Checkout), ItemsWithoutWork(before),
                "a refresh that ran while the level was inserted would otherwise leave work behind, so every refresh of a unit off the second place clears it");
            ThenCheckoutHoldsTheSameItems(before);
        }

        [Test]
        public async Task A_level_added_after_the_top_level_was_removed_gets_a_new_id_never_one_still_held()
        {
            await GivenTheUpgradedInstallationHasStarted();
            await GivenALevelWasAddedAbove(Initiatives, Programs);
            await GivenALevelWasAddedAbove(TheLeaf, ValueStreams);
            await GivenTheTopLevelIsRemoved();

            var outcome = await WhenALevelIsAddedAbove(Initiatives, Solutions);

            using var _ = Assert.EnterMultipleScope();
            ThenTheAddIsDone(outcome);
            ThenTheLevelsAre(await LevelsRead(),
                Squads(),
                new LevelView(LevelId.FromNumber(4), 2, "Value Stream", "Value Streams", "Capability", "Capabilities"),
                InitiativesAt(3),
                new LevelView(LevelId.FromNumber(5), 4, "Solution", "Solutions", "Outcome", "Outcomes"));
        }

        [Test]
        public async Task Without_Premium_a_third_level_is_refused_naming_Premium_and_nothing_changes()
        {
            await GivenTheUpgradedInstallationHasStarted();
            GivenTheLicenceIsNotPremium();
            var before = await LevelsRead();

            var outcome = await WhenALevelIsAddedAbove(Initiatives, Programs);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(outcome, Is.InstanceOf<LevelWriteOutcome.NeedsPremium>(),
                $"WHAT: adding a third level without Premium answered {outcome}. WHY: more than two levels need a Premium licence, and the admin must learn that "
                + "Premium is what is missing. HOW: read the licence, and refuse with NeedsPremium when the add would leave more than two levels.");
            ThenTheLevelsAre(await LevelsRead(), [.. before]);
            ThenTheLevelsAnnouncedAsIntroducedAre();
        }

        [Test]
        public async Task Without_Premium_a_second_level_is_still_added_with_its_words_and_takes_id_two_again()
        {
            await GivenTheUpgradedInstallationHasStarted();
            await GivenPortfoliosAreDeletedUntilThereAreLeft(0);
            await GivenTheTopLevelIsRemoved();
            GivenTheLicenceIsNotPremium();

            var outcome = await WhenALevelIsAddedAbove(TheLeaf, Programs);

            using var _ = Assert.EnterMultipleScope();
            ThenTheAddIsDone(outcome);
            ThenTheLevelsAre(await LevelsRead(), Squads(), new LevelView(Initiatives, 2, "Program", "Programs", "Change", "Changes"));
            ThenTheLevelsAnnouncedAsIntroducedAre(new LevelIntroduced(Initiatives, Initiatives));
        }

        [Test]
        public async Task Adding_above_a_level_the_organization_does_not_have_is_refused_as_not_found_and_nothing_changes()
        {
            await GivenTheUpgradedInstallationHasStarted();
            var before = await LevelsRead();

            var outcome = await WhenALevelIsAddedAbove(TheSeventhLevel, Programs);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(outcome, Is.InstanceOf<LevelWriteOutcome.NotFound>(),
                $"WHAT: adding a level above level 7, which nobody created, answered {outcome}. WHY: a level goes directly above a level the organization has. "
                + "HOW: answer NotFound when the structure does not hold the level below.");
            ThenTheLevelsAre(await LevelsRead(), [.. before]);
            ThenTheLevelsAnnouncedAsIntroducedAre();
        }

        [Test]
        public async Task A_level_with_a_blank_name_is_refused_naming_the_blank_field_and_nothing_changes()
        {
            await GivenTheUpgradedInstallationHasStarted();
            var before = await LevelsRead();

            var outcome = await WhenALevelIsAddedAbove(Initiatives, Programs with { ItemPlural = "  " });

            using var _ = Assert.EnterMultipleScope();
            Assert.That(outcome is LevelWriteOutcome.NameMissing missing ? string.Join(", ", missing.Fields) : outcome.ToString(), Is.EqualTo("ItemPlural"),
                $"WHAT: adding a level whose item plural is blank answered {outcome}. WHY: a level is named while it is added and never shows a placeholder. "
                + "HOW: answer NameMissing naming every blank field, as a rename does.");
            ThenTheLevelsAre(await LevelsRead(), [.. before]);
            ThenTheLevelsAnnouncedAsIntroducedAre();
        }

        [Test]
        public async Task Of_two_admins_adding_a_level_at_once_one_is_saved_and_the_other_is_told_the_levels_changed_meanwhile()
        {
            await GivenTheUpgradedInstallationHasStarted();
            someoneElse.WillAddALevelAbove(Initiatives, ValueStreams);

            var outcome = await WhenALevelIsAddedAbove(Initiatives, Programs);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(outcome, Is.InstanceOf<LevelWriteOutcome.ChangedMeanwhile>(),
                $"WHAT: an add saved after another admin added a level since it was read answered {outcome}. WHY: the admin decided on a structure that is "
                + "no longer there and must see the new one first. HOW: save the add by compare-and-set and answer ChangedMeanwhile when it was lost.");
            ThenTheLevelsAre(await LevelsRead(),
                Squads(),
                InitiativesAt(2),
                new LevelView(LevelId.FromNumber(3), 3, "Value Stream", "Value Streams", "Capability", "Capabilities"));
            ThenTheLevelsAnnouncedAsIntroducedAre(new LevelIntroduced(LevelId.FromNumber(3), Initiatives));
        }

        // --- Given ---

        private async Task GivenTheUpgradedInstallationHasStarted()
        {
            using (var scope = harness.NewScope())
            {
                UpgradeFixture.WriteTheInstallation(scope.ServiceProvider, Today);
            }

            using var starting = harness.NewScope();
            await starting.ServiceProvider.GetRequiredService<TerminologySeeder>().Seed();
            foreach (var seeder in starting.ServiceProvider.GetServices<ISeeder>())
            {
                await seeder.Seed();
            }
        }

        private void GivenTheLicenceIsNotPremium()
            => licence.Setup(service => service.CanUsePremiumFeatures()).Returns(false);

        private async Task GivenJiraTicksEpicAndInitiativeForTheInitiatives()
        {
            using var scope = harness.NewScope();
            await scope.ServiceProvider.GetRequiredService<IConnectionMappingStore>().Save(ConnectionMapping.From(ConnectionNamed(Jira), new Dictionary<LevelId, IReadOnlyList<string>>
            {
                [TheLeaf] = ["User Story", "Bug"],
                [Initiatives] = TypesTickedForInitiatives,
            }), CancellationToken.None);
        }

        private async Task GivenALevelWasAddedAbove(LevelId below, LevelNames names)
        {
            var outcome = await WhenALevelIsAddedAbove(below, names);
            Assert.That(outcome, Is.InstanceOf<LevelWriteOutcome.Done>(), $"a level must be added above {below} before the scenario's step; the add answered {outcome}");
        }

        private async Task GivenTheTopLevelIsRemoved()
        {
            using var scope = harness.NewScope();
            var outcome = await scope.ServiceProvider.GetRequiredService<ILevelAdministration>().RemoveLevelAbove();
            Assert.That(outcome, Is.InstanceOf<LevelWriteOutcome.Done>(), $"the empty top level must be removed before the scenario's step; the removal answered {outcome}");
        }

        private async Task GivenPortfoliosAreDeletedUntilThereAreLeft(int left)
        {
            List<int> toDelete;
            using (var scope = harness.NewScope())
            {
                toDelete = [.. scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Portfolios.Select(portfolio => portfolio.Id).OrderBy(id => id).Skip(left)];
            }

            foreach (var id in toDelete)
            {
                using var scope = harness.NewScope();
                await scope.ServiceProvider.GetRequiredService<IUnitLifecycle>().Delete(UnitId.ForPortfolio(id), CancellationToken.None);
            }
        }

        /// <summary>Payments' Work Items name Checkout's items as their parents, so after both refreshes and a forecast those items hold work of Payments and forecast rows.</summary>
        private async Task<IReadOnlyList<ItemWork>> GivenCheckoutsItemsHaveWorkOfPaymentsAndAForecast()
        {
            using (var scope = harness.NewScope())
            {
                var team = scope.ServiceProvider.GetRequiredService<IRepository<Team>>().GetAll().Single(candidate => candidate.Name == Payments);
                await scope.ServiceProvider.GetRequiredService<ITeamDataService>().UpdateTeamData(team.OnItsConnection());
            }

            await WhenTheUpperUnitIsRefreshed(Checkout);

            using (var scope = harness.NewScope())
            {
                var checkout = scope.ServiceProvider.GetRequiredService<IRepository<Portfolio>>().GetAll().Single(candidate => candidate.Name == Checkout);
                await scope.ServiceProvider.GetRequiredService<IForecastService>().UpdateForecastsForPortfolio(checkout, Today, CancellationToken.None);
            }

            var work = await WorkOf(Checkout);
            Assert.That(work.Where(item => item.TeamsWorkingOnIt.Count > 0 && item.TeamsWithAForecastRow.Count > 0), Is.Not.Empty,
                $"Checkout's items must hold work of Payments and forecast rows before the scenario's step; they read [{string.Join("; ", work)}]");
            return work;
        }

        // --- When ---

        private async Task<LevelWriteOutcome> WhenALevelIsAddedAbove(LevelId below, LevelNames names)
        {
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<ILevelAdministration>().AddLevelAbove(below, names);
        }

        private async Task WhenTheUpperUnitIsRefreshed(string name)
        {
            using var scope = harness.NewScope();
            var upperUnits = scope.ServiceProvider.GetRequiredService<IRepository<Portfolio>>();
            await scope.ServiceProvider.GetRequiredService<IUpperUnitRefresh>().UpdateFeaturesForPortfolio(upperUnits.GetAll().Single(candidate => candidate.Name == name).OnItsConnection());
            await upperUnits.Save();
        }

        // --- Then ---

        private static void ThenTheAddIsDone(LevelWriteOutcome outcome)
            => Assert.That(outcome, Is.InstanceOf<LevelWriteOutcome.Done>(),
                $"WHAT: adding the level answered {outcome}. WHY: a Premium System Admin adds a level directly above any level the organization has, and nobody "
                + "overtook the add. HOW: insert the level above the given one, renumber the positions in the same save and answer Done.");

        private static void ThenTheLevelsAre(IReadOnlyList<LevelView> levels, params LevelView[] expected)
            => Assert.That(levels, Is.EqualTo(expected),
                $"WHAT: the levels read [{string.Join("; ", levels)}], expected [{string.Join("; ", expected)}]. WHY: each level keeps the id it was given once, the "
                + "highest id held plus one, and sits where it was added, with the words it was added with. HOW: give the new level the next id, place it directly "
                + "above the given level and move every level above it up one place.");

        private void ThenTheLevelsAnnouncedAsIntroducedAre(params LevelIntroduced[] expected)
            => Assert.That(introduced.Announcements, Is.EqualTo(expected),
                $"WHAT: the levels announced as introduced are [{string.Join("; ", introduced.Announcements)}], expected [{string.Join("; ", expected)}]. WHY: the "
                + "clean-up of work and forecasts reacts once per saved add and needs the level now right above the Teams; a refused add announces nothing. "
                + "HOW: publish LevelIntroduced(added level, level on the second place) once, after the add is saved.");

        private async Task ThenJiraTicksTypesOnlyForTheInitiatives()
        {
            using var scope = harness.NewScope();
            var jira = ConnectionNamed(Jira);
            var mappings = await scope.ServiceProvider.GetRequiredService<IOrganisationStructureQuery>().Mappings(CancellationToken.None);
            var ticked = mappings.Where(mapping => mapping.ConnectionId == jira)
                .SelectMany(mapping => mapping.TypesByLevel.Where(level => level.Value.Count > 0).Select(level => $"{level.Key}: {string.Join(", ", level.Value)}"))
                .Where(line => !line.StartsWith($"{TheLeaf}:", StringComparison.Ordinal))
                .ToList();
            Assert.That(ticked, Is.EqualTo(new[] { $"{Initiatives}: {string.Join(", ", TypesTickedForInitiatives)}" }),
                $"WHAT: above the Teams Jira ticks [{string.Join("; ", ticked)}]. WHY: a new level starts with no types ticked, and the level below it keeps its own. "
                + "HOW: add the level without copying any mapping row.");
        }

        private static void ThenTheWorkOfTheItemsIs(IReadOnlyList<ItemWork> work, IReadOnlyList<ItemWork> expected, string why)
            => Assert.That(work, Is.EqualTo(expected),
                $"WHAT: Checkout's items read [{string.Join("; ", work)}], expected [{string.Join("; ", expected)}]. WHY: {why}. "
                + "HOW: delete the per-Team work and forecast rows of every item held by a unit off the second place, on the add and on that unit's refresh, and of no other item.");

        private void ThenCheckoutHoldsTheSameItems(IReadOnlyList<ItemWork> before)
        {
            using var scope = harness.NewScope();
            var checkout = scope.ServiceProvider.GetRequiredService<IRepository<Portfolio>>().GetAll().Single(candidate => candidate.Name == Checkout);
            var held = scope.ServiceProvider.GetRequiredService<IFeatureRepository>().EveryFeatureOfPortfolio(checkout.Id)
                .Select(item => item.ReferenceId).Order(StringComparer.Ordinal).ToList();
            var expected = before.Select(item => item.ReferenceId).ToList();
            Assert.That(held, Is.EqualTo(expected),
                $"WHAT: Checkout holds [{string.Join(", ", held)}] after a level was inserted below it, before [{string.Join(", ", expected)}]. WHY: a unit that moves up a "
                + "place keeps its items and their history. HOW: delete only the per-Team work and forecast rows, never the items.");
        }

        // --- Reading ---

        private static LevelView Squads() => new(TheLeaf, 1, "Squad", "Squads", "Work Item", "Work Items") { UnitCount = 5 };

        private static LevelView InitiativesAt(int place) => new(Initiatives, place, "Initiative", "Initiatives", "Feature", "Features") { UnitCount = 2 };

        private static List<ItemWork> ItemsWithoutWork(IReadOnlyList<ItemWork> before)
            => [.. before.Select(item => item with { TeamsWorkingOnIt = [], TeamsWithAForecastRow = [] })];

        private async Task<IReadOnlyList<LevelView>> LevelsRead()
        {
            using var scope = harness.NewScope();
            var read = await scope.ServiceProvider.GetRequiredService<IOrganisationStructureQuery>().Structure(CancellationToken.None);
            return read is StructureRead.Migrated migrated
                ? migrated.Structure.Levels
                : throw new InvalidOperationException($"The levels read answers {read} after the start-up step.");
        }

        private string SettingsOf(string name)
        {
            using var scope = harness.NewScope();
            var unit = scope.ServiceProvider.GetRequiredService<IRepository<Portfolio>>().GetAll().Single(candidate => candidate.Name == name);
            return $"key ({unit.LevelId}, {unit.Id}), query {unit.DataRetrievalValue}, types {string.Join(",", unit.WorkItemTypes)}, "
                + $"states {string.Join(",", unit.ToDoStates)}/{string.Join(",", unit.DoingStates)}/{string.Join(",", unit.DoneStates)}, connection {unit.WorkTrackingSystemConnectionId}";
        }

        /// <summary>Each item of the unit with the Teams that hold work on it and the Teams it has a completion forecast row for, as the two readers answer.</summary>
        private async Task<IReadOnlyList<ItemWork>> WorkOf(string name)
        {
            using var scope = harness.NewScope();
            var services = scope.ServiceProvider;
            var unit = services.GetRequiredService<IRepository<Portfolio>>().GetAll().Single(candidate => candidate.Name == name);
            var teamNames = services.GetRequiredService<IRepository<Team>>().GetAll().ToDictionary(team => team.Id, team => team.Name);
            var ids = services.GetRequiredService<IFeatureRepository>().EveryFeatureOfPortfolio(unit.Id).Select(item => item.Id).ToList();
            var items = await services.GetRequiredService<IFeatureWorkReader>().FeaturesWithTheirWork(ids);
            var forecasts = await services.GetRequiredService<IItemForecastReader>().ForecastsOf(ids, ForecastParts.CompletionAndStarts);
            return [.. items
                .Select(item => new ItemWork(
                    item.ReferenceId,
                    [.. item.FeatureWork.Select(work => teamNames[work.TeamId]).Order(StringComparer.Ordinal)],
                    [.. teamNames.Where(team => ItemForecast.Of(forecasts, item.Id).CompletionRowOf(team.Key) is not null).Select(team => team.Value).Order(StringComparer.Ordinal)]))
                .OrderBy(item => item.ReferenceId, StringComparer.Ordinal)];
        }

        private int ConnectionNamed(string name)
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().WorkTrackingSystemConnections.Single(connection => connection.Name == name).Id;
        }
    }

    /// <summary>One item as the per-Team readers see it: the Teams with work on it and the Teams with a completion forecast row for it.</summary>
    internal sealed record ItemWork(string ReferenceId, IReadOnlyList<string> TeamsWorkingOnIt, IReadOnlyList<string> TeamsWithAForecastRow)
    {
        public bool Equals(ItemWork? other)
            => other is not null && ReferenceId == other.ReferenceId
                && TeamsWorkingOnIt.SequenceEqual(other.TeamsWorkingOnIt) && TeamsWithAForecastRow.SequenceEqual(other.TeamsWithAForecastRow);

        public override int GetHashCode() => ReferenceId.GetHashCode(StringComparison.Ordinal);

        public override string ToString()
            => $"{ReferenceId} worked on by [{string.Join(", ", TeamsWorkingOnIt)}], forecast for [{string.Join(", ", TeamsWithAForecastRow)}]";
    }

    /// <summary>Every level announced as introduced, in the order it was announced.</summary>
    internal sealed class LevelsIntroducedSeen : IDomainEventHandler<LevelIntroduced>
    {
        private readonly List<LevelIntroduced> announcements = [];

        private readonly Lock guard = new();

        public IReadOnlyList<LevelIntroduced> Announcements
        {
            get
            {
                lock (guard)
                {
                    return [.. announcements];
                }
            }
        }

        public Task HandleAsync(LevelIntroduced domainEvent, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(domainEvent);
            lock (guard)
            {
                announcements.Add(domainEvent);
            }

            return Task.CompletedTask;
        }
    }
}
