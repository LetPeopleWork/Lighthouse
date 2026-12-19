using System.Reflection;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;
using Lighthouse.Backend.Modules.WorkItems.Application.Refresh;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Services.Implementation.Seeding;
using Lighthouse.Backend.Tests.Acceptance.OneStructure;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.UnitsOnAnyLevel
{
    /// <summary>
    /// Without Premium the free tier freezes by where a level sits: the leaf level keeps its three units, the level right
    /// above the Teams keeps one free unit, and every unit on a level higher up is frozen. A frozen unit is read and
    /// deleted as before, but it is not refreshed, cannot be changed, and no level is added. The empty top level stays
    /// removable. The installation is the upgrade fixture's with one Initiative left and a level of Programs on top that
    /// holds one Program.
    /// </summary>
    [TestFixture]
    public class FreeTierByPositionTest
    {
        private const string Jira = "letpeoplework.atlassian.net";

        private const string Digital = "Digital";

        private static readonly DateOnly Today = new(2026, 12, 1);

        private static readonly LevelId TheLeaf = LevelId.Team;

        private static readonly LevelId Initiatives = LevelId.Portfolio;

        private static readonly LevelId Programs = LevelId.FromNumber(3);

        private static readonly LevelNames ProgramNames = new("Program", "Programs", "Change", "Changes");

        private ServicePortHarness harness = null!;

        private Mock<ILicenseService> licence = null!;

        [SetUp]
        public void SetUp()
        {
            licence = new Mock<ILicenseService>();
            licence.Setup(service => service.CanUsePremiumFeatures()).Returns(true);
            var queue = new QueueThatRunsAtOnce();
            var theLicence = licence.Object;
            harness = new ServicePortHarness(services =>
            {
                UnitServicesAsTheProductBuildsThem.Register(services, [], queue, new UnitEventsSeen(), new ForecastsAskedFor());
                services.AddLeafCapacity();
                services.AddDefaultSizeGuess();
                services.AddForecastFingerprint();
                UpgradeFixture.RegisterTheForecastingInstallation(services, Today);
                services.AddScoped(_ => theLicence);
            });
            queue.RunIn(harness.NewScope);
        }

        [TearDown]
        public void TearDown() => harness.Dispose();

        /// <summary>
        /// Law L6, cases F174 to F177 and the leaf's own limit: without Premium no unit above the place right above the
        /// Teams refreshes or changes, and a lone unit right above the Teams does. The whole finite domain of places,
        /// both licences and the counts at and just above each limit.
        /// </summary>
        [TestCase(1, false, 3, "Refresh", "May")]
        [TestCase(1, false, 4, "Skip(FreeTierExceeded)", "Refused(FreeTierExceeded)")]
        [TestCase(2, false, 1, "Refresh", "May")]
        [TestCase(2, false, 2, "Skip(FreeTierExceeded)", "Refused(FreeTierExceeded)")]
        [TestCase(3, false, 1, "Skip(FreeTierExceeded)", "Refused(FreeTierExceeded)")]
        [TestCase(4, true, 1, "Refresh", "May")]
        public void A_unit_refreshes_and_changes_without_Premium_only_while_its_place_and_the_count_on_its_level_allow(
            int place, bool premium, int unitsOnItsLevel, string refresh, string change)
        {
            var position = LevelPosition.At(place);

            var asked = Ask(new UnitView(new UnitId(LevelId.FromNumber(place), 9), "Any", 1), position, premium, unitsOnItsLevel);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(asked.Refresh, Is.EqualTo(refresh),
                $"WHAT: refreshing a unit on {position} with {unitsOnItsLevel} on its level and {(premium ? "a" : "no")} Premium licence answered {asked.Refresh}, expected {refresh}. "
                + "WHY: the free tier keeps three leaf units and one unit right above the Teams, and freezes every unit higher up. HOW: decide refresh from the level's position and the count of its own level.");
            Assert.That(asked.Change, Is.EqualTo(change),
                $"WHAT: changing a unit on {position} with {unitsOnItsLevel} on its level and {(premium ? "a" : "no")} Premium licence answered {asked.Change}, expected {change}. "
                + "WHY: the free tier freezes by position, so a lone unit above the level right above the Teams cannot be changed. HOW: answer May or Refused(FreeTierExceeded) from the position and the count of its own level.");
        }

        [Test]
        public async Task A_Program_is_frozen_without_Premium_while_the_one_Initiative_still_refreshes_and_changes()
        {
            var units = await GivenOneInitiativeAndOneProgram();
            GivenPremiumHasLapsed();

            var asked = await WhenEveryUnitIsAskedWhetherItRefreshesAndChanges(units);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(asked.For(units.Initiative.Name), Is.EqualTo(("Refresh", "May")),
                $"WHAT: the one Initiative, with the Program above it, is answered {asked.For(units.Initiative.Name)}. WHY: the free tier keeps one unit right above the Teams, and a unit on a higher level must not use it up. "
                + "HOW: count the units of each level on its own and ask refresh and change per unit with its position.");
            Assert.That(asked.For(Digital), Is.EqualTo(("Skip(FreeTierExceeded)", "Refused(FreeTierExceeded)")),
                $"WHAT: the Program, one level above the Initiatives, is answered {asked.For(Digital)}. WHY: without Premium every unit above the level right above the Teams is frozen. "
                + "HOW: refuse refresh and change by the unit's position, and give the refusal the free-tier reason.");
        }

        [Test]
        public async Task A_frozen_Program_is_still_read_and_deleted_without_Premium()
        {
            var units = await GivenOneInitiativeAndOneProgram();
            GivenPremiumHasLapsed();

            var readBefore = WhenTheProgramIsRead(units.ProgramNumber);
            var outcome = await WhenTheProgramIsDeleted(units.Program);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(readBefore?.Name, Is.EqualTo(Digital),
                $"WHAT: reading the frozen Program answered {readBefore?.Name ?? "nothing"}. WHY: a frozen unit stays readable. HOW: do not ask the free-tier rule when a unit is read.");
            Assert.That(outcome, Is.InstanceOf<DeletionOutcome.Deleted>(),
                $"WHAT: deleting the frozen Program answered {outcome}. WHY: a frozen unit can be deleted, so the way back under the limit is open. HOW: do not ask the free-tier rule when a unit is deleted.");
            Assert.That(WhenTheProgramIsRead(units.ProgramNumber), Is.Null,
                "WHAT: the deleted Program is still read. WHY: a delete removes the unit. HOW: delete the frozen unit as an unfrozen one.");
        }

        [Test]
        public async Task No_level_is_added_on_top_without_Premium_while_Programs_are_frozen()
        {
            await GivenOneInitiativeAndOneProgram();
            GivenPremiumHasLapsed();
            var levelsBefore = await LevelCount();

            var outcome = await WhenALevelIsAddedOnTop(new LevelNames("Value Stream", "Value Streams", "Capability", "Capabilities"));

            using var _ = Assert.EnterMultipleScope();
            Assert.That(outcome, Is.InstanceOf<LevelWriteOutcome.NeedsPremium>(),
                $"WHAT: adding a level without Premium answered {outcome}. WHY: more than two levels need Premium. HOW: refuse the add and name Premium.");
            Assert.That(await LevelCount(), Is.EqualTo(levelsBefore),
                "WHAT: a refused add changed the levels. WHY: a refusal changes nothing. HOW: save nothing when the add is refused.");
        }

        [Test]
        public async Task The_emptied_top_level_is_removed_without_Premium_after_its_last_Program_is_deleted()
        {
            var units = await GivenOneInitiativeAndOneProgram();
            GivenPremiumHasLapsed();
            await WhenTheProgramIsDeleted(units.Program);

            var outcome = await WhenTheTopLevelIsRemoved();

            using var _ = Assert.EnterMultipleScope();
            Assert.That(outcome, Is.InstanceOf<LevelWriteOutcome.Done>(),
                $"WHAT: removing the emptied top level without Premium answered {outcome}. WHY: an empty top level is always removable, and removal is not a Premium feature. HOW: refuse a removal only while the level holds units.");
            Assert.That(await LevelCount(), Is.EqualTo(2),
                "WHAT: the levels after the removal are not the Teams and the Initiatives. WHY: the removed level is the top one. HOW: remove only the top level.");
        }

        // --- Given ---

        private async Task<FrozenUnits> GivenOneInitiativeAndOneProgram()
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

            var initiative = await KeepOnlyTheFirstInitiative();
            using (var scope = harness.NewScope())
            {
                var added = await scope.ServiceProvider.GetRequiredService<ILevelAdministration>().AddLevelOnTop(ProgramNames);
                Assert.That(added, Is.InstanceOf<LevelWriteOutcome.Done>(), $"a level of Programs must be added on top before the scenario's step; the add answered {added}");
                await scope.ServiceProvider.GetRequiredService<IConnectionMappingStore>().Save(ConnectionMapping.From(ConnectionNamed(Jira), new Dictionary<LevelId, IReadOnlyList<string>>
                {
                    [TheLeaf] = ["User Story", "Bug"],
                    [Initiatives] = ["Epic"],
                    [Programs] = ["Change"],
                }), CancellationToken.None);
            }

            var program = await CreateTheProgram();
            return new FrozenUnits(initiative, program);
        }

        private async Task<UnitView> KeepOnlyTheFirstInitiative()
        {
            List<int> ids;
            using (var scope = harness.NewScope())
            {
                ids = [.. scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Portfolios.Select(portfolio => portfolio.Id).OrderBy(id => id)];
            }

            foreach (var id in ids.Skip(1))
            {
                using var scope = harness.NewScope();
                await scope.ServiceProvider.GetRequiredService<IUnitLifecycle>().Delete(UnitId.ForPortfolio(id), CancellationToken.None);
            }

            using var reading = harness.NewScope();
            var kept = reading.ServiceProvider.GetRequiredService<LighthouseAppContext>().Portfolios.Single();
            return new UnitView(UnitId.ForPortfolio(kept.Id), kept.Name, kept.WorkTrackingSystemConnectionId);
        }

        private async Task<UnitView> CreateTheProgram()
        {
            var unit = new Portfolio
            {
                Name = Digital,
                WorkTrackingSystemConnectionId = ConnectionNamed(Jira),
                DataRetrievalValue = TrackerRecords.CheckoutQuery,
                WorkItemTypes = ["Change"],
                ToDoStates = ["To Do"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
            };
            using var scope = harness.NewScope();
            var outcome = await scope.ServiceProvider.GetRequiredService<IUnitLifecycle>().CreateUpperUnit(Programs, unit, CancellationToken.None);
            Assert.That(outcome, Is.InstanceOf<UnitSaveOutcome.UnitSaved>(), $"a Program must be created before the scenario's step; the create answered {outcome}");
            return new UnitView(((UnitSaveOutcome.UnitSaved)outcome).Unit, Digital, ConnectionNamed(Jira));
        }

        private void GivenPremiumHasLapsed()
            => licence.Setup(service => service.CanUsePremiumFeatures()).Returns(false);

        // --- When ---

        private async Task<AskedOfEveryUnit> WhenEveryUnitIsAskedWhetherItRefreshesAndChanges(FrozenUnits units)
        {
            using var scope = harness.NewScope();
            var read = await scope.ServiceProvider.GetRequiredService<IOrganisationStructureQuery>().Structure(CancellationToken.None);
            var levels = ((StructureRead.Migrated)read).Structure.Levels;
            var premium = scope.ServiceProvider.GetRequiredService<ILicenseService>().CanUsePremiumFeatures();
            var answers = new Dictionary<string, (string Refresh, string Change)>();
            foreach (var unit in new[] { units.Initiative, units.Program })
            {
                var level = levels.Single(candidate => candidate.Level == unit.Id.Level);
                var asked = Ask(unit, level.Position, premium, level.UnitCount);
                answers[unit.Name] = (asked.Refresh, asked.Change);
            }

            return new AskedOfEveryUnit(answers);
        }

        private Portfolio? WhenTheProgramIsRead(int number)
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<IUnitReader>().FindUpperUnit(number);
        }

        private async Task<DeletionOutcome> WhenTheProgramIsDeleted(UnitView program)
        {
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<IUnitLifecycle>().Delete(program.Id, CancellationToken.None);
        }

        private async Task<LevelWriteOutcome> WhenALevelIsAddedOnTop(LevelNames names)
        {
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<ILevelAdministration>().AddLevelOnTop(names);
        }

        private async Task<LevelWriteOutcome> WhenTheTopLevelIsRemoved()
        {
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<ILevelAdministration>().RemoveLevelAbove();
        }

        // --- Reading ---

        private async Task<int> LevelCount()
        {
            using var scope = harness.NewScope();
            var read = await scope.ServiceProvider.GetRequiredService<IOrganisationStructureQuery>().Structure(CancellationToken.None);
            return ((StructureRead.Migrated)read).Structure.Levels.Count;
        }

        private int ConnectionNamed(string name)
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().WorkTrackingSystemConnections.Single(connection => connection.Name == name).Id;
        }

        /// <summary>
        /// Asks the refresh rule and the change rule the way the product does: with the unit's position, the licence and the
        /// count of the unit's own level. An owner that is not there yet answers "missing", so the scenario fails on its
        /// assertion and not on the build.
        /// </summary>
        private static AskedOfOneUnit Ask(UnitView unit, LevelPosition position, bool premium, int unitsOnItsLevel)
            => new(
                Describe(AskByPosition(typeof(UnitRefreshEligibility), unit, position, premium, unitsOnItsLevel)),
                Describe(AskByPosition(ChangeEligibilityOwner(), unit, position, premium, unitsOnItsLevel)));

        private static Type? ChangeEligibilityOwner()
            => typeof(ILicenseService).Assembly.GetType("Lighthouse.Backend.Modules.Licensing.Application.UnitChangeEligibility");

        private static object? AskByPosition(Type? owner, UnitView unit, LevelPosition position, bool premium, int unitsOnItsLevel)
        {
            var rule = owner?.GetMethods(BindingFlags.Public | BindingFlags.Static)
                .FirstOrDefault(method => method.Name == "For" && method.GetParameters().Any(parameter => parameter.ParameterType == typeof(LevelPosition)));
            if (rule is null)
            {
                return null;
            }

            var licenceAnswered = false;
            var arguments = rule.GetParameters().Select(parameter =>
            {
                if (parameter.ParameterType == typeof(UnitView))
                {
                    return unit;
                }

                if (parameter.ParameterType == typeof(LevelPosition))
                {
                    return position;
                }

                if (parameter.ParameterType == typeof(int))
                {
                    return unitsOnItsLevel;
                }

                if (parameter.ParameterType == typeof(bool) && !licenceAnswered)
                {
                    licenceAnswered = true;
                    return premium;
                }

                return parameter.HasDefaultValue ? parameter.DefaultValue : Type.Missing;
            }).ToArray();
            return rule.Invoke(null, arguments);
        }

        private static string Describe(object? answer) => answer switch
        {
            null => "missing: no rule answers by position",
            RefreshEligibility.Skip skip => $"Skip({skip.Reason})",
            RefreshEligibility.Refresh => "Refresh",
            _ when answer.GetType().Name == "May" => "May",
            _ => $"{answer.GetType().Name}({answer.GetType().GetProperty("Reason")?.GetValue(answer)})",
        };

        private sealed record FrozenUnits(UnitView Initiative, UnitView Program)
        {
            public int ProgramNumber => Program.Id.Number;
        }

        private sealed record AskedOfOneUnit(string Refresh, string Change);

        private sealed record AskedOfEveryUnit(IReadOnlyDictionary<string, (string Refresh, string Change)> ByName)
        {
            public (string Refresh, string Change) For(string unit) => ByName[unit];
        }
    }
}
