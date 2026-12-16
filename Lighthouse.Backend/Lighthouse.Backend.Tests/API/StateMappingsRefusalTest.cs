using System.Reflection;
using System.Runtime.ExceptionServices;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Services.Interfaces.Update;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using static Lighthouse.Backend.Tests.TestHelpers.RefusalFilterTestHelper;

namespace Lighthouse.Backend.Tests.API
{
    /// <summary>
    /// State mappings the rules refuse are refused by the value itself, when it is built: one refusal carries every
    /// text, in the order the save always answered them, and what the stored unit already holds is forgiven. Mappings
    /// already stored keep loading, whatever they break. Types that are not built yet are reached by name, so a
    /// missing one fails an assertion that says what is missing.
    /// </summary>
    [TestFixture]
    public class StateMappingsRefusalTest
    {
        private const int StoredConnectionId = 1;

        private const string NameRequired = "A state mapping name is required.";
        private const string EmptyMappingRefused = "State mapping 'Empty' must contain at least one state.";
        private const string DuplicateGroupA = "Duplicate state mapping name 'Group A'.";
        private const string CodingInTwoMappings = "Source state 'Coding' appears in multiple mappings: 'Group A', 'group a'.";
        private const string ReviewShadowsDoingState = "Mapping \"Review\" has the same name as the Doing state \"Review\". Add \"Review\" to this mapping to group it, or choose another name.";
        private const string ActiveShadowsDoingState = "Mapping \"Active\" has the same name as the Doing state \"Active\". Add \"Active\" to this mapping to group it, or choose another name.";
        private const string InspectChainsThroughReview = "Mapping \"Inspect\" has the same name as a state grouped by mapping \"Review\". Choose another name.";
        private const string MixedCategories = "Mapping \"Mixed\" groups states from different categories: \"New\" is in To Do and \"Done\" is in Done. Keep a mapping's states in one category.";
        private const string VerifyIsWaitingInsideInspect = "Wait state \"Verify\" is part of the mapping \"Inspect\". Use \"Inspect\" as the wait state instead.";

        private static readonly List<string> EveryRuleBrokenAtOnce =
        [
            NameRequired,
            EmptyMappingRefused,
            DuplicateGroupA,
            CodingInTwoMappings,
            ReviewShadowsDoingState,
            InspectChainsThroughReview,
            MixedCategories,
            VerifyIsWaitingInsideInspect,
        ];

        [Test]
        public void RefuseWithEveryTextInTheOrderOfTheSave_WhenEveryRuleIsBrokenAtOnce()
        {
            var refusal = Mappings.RefusalOfTaking(Brokenly(EveryMappingRule), Lists(), ["Verify"], held: null);

            ThenTheRefusalIsTheListOfTexts(refusal, EveryRuleBrokenAtOnce);
        }

        [Test]
        public void RefuseWithTheRepeatedNameAndTheShadowingTogether_WhenTheBodyBreaksBoth()
        {
            var sent = new List<StateMapping>
            {
                new() { Name = "Group A", States = ["Coding"] },
                new() { Name = "Group A", States = ["Testing"] },
                new() { Name = "Review", States = ["Inspect"] },
            };

            var refusal = Mappings.RefusalOfTaking(sent, Lists(sent), [], held: null);

            ThenTheRefusalIsTheListOfTexts(refusal, [DuplicateGroupA, ReviewShadowsDoingState]);
        }

        [Test]
        public void TakeTheMappings_WhenTheStoredUnitHoldsTheSameMappingThatBreaksTheRules()
        {
            var sent = new List<StateMapping> { new() { Name = "Review", States = ["Inspect"] } };
            var heldBy = AStoredTeamHolding(sent, doingStates: ["Review", "Inspect"]);

            var refusal = Mappings.RefusalOfTaking(sent, Lists(sent, doingStates: ["Review", "Inspect"]), [], heldBy);

            Assert.That(refusal, Is.Null,
                "WHAT: a mapping the stored unit already held, sent back unchanged, was refused. WHY: an old unit would then block every unrelated save. HOW: judge only what this save adds or changes.");
        }

        [Test]
        public void RefuseTheMapping_WhenTheStoredUnitHoldsADifferentMappingOfTheSameName()
        {
            var sent = new List<StateMapping> { new() { Name = "Review", States = ["Inspect"] } };
            var heldBy = AStoredTeamHolding([new StateMapping { Name = "Review", States = ["Look"] }], doingStates: ["Review", "Inspect"]);

            var refusal = Mappings.RefusalOfTaking(sent, Lists(sent, doingStates: ["Review", "Inspect"]), [], heldBy);

            ThenTheRefusalIsTheListOfTexts(refusal, [ReviewShadowsDoingState]);
        }

        [Test]
        public void RefuseTheMapping_WhenNoStoredUnitHoldsIt()
        {
            var sent = new List<StateMapping> { new() { Name = "Review", States = ["Inspect"] } };

            var refusal = Mappings.RefusalOfTaking(sent, Lists(sent, doingStates: ["Review", "Inspect"]), [], held: null);

            ThenTheRefusalIsTheListOfTexts(refusal, [ReviewShadowsDoingState]);
        }

        [Test]
        public void RefuseOnlyTheMappingThisSaveAdds_WhenTheStoredUnitHoldsAnotherBrokenOne()
        {
            var sent = new List<StateMapping>
            {
                new() { Name = "Review", States = ["Inspect"] },
                new() { Name = "Active", States = ["Go"] },
            };
            var heldBy = AStoredTeamHolding([sent[0]], doingStates: ["Review", "Inspect"]);

            var refusal = Mappings.RefusalOfTaking(sent, Lists(sent, doingStates: ["Review", "Inspect", "Active", "Go"]), [], heldBy);

            ThenTheRefusalIsTheListOfTexts(refusal, [ActiveShadowsDoingState]);
        }

        [Test]
        public void KeepStoredMappingsThatBreakTheRules_WhenTheyAreReadFromARow()
        {
            var stored = new List<StateMapping>
            {
                new() { Name = "Group A", States = ["Coding"] },
                new() { Name = "Group A", States = [] },
                new() { Name = "", States = ["Coding"] },
            };
            var unit = new Team();

            Mappings.GiveTo(unit, Mappings.Stored(stored));

            Assert.That(Describe(unit.StateMappings), Is.EqualTo(Describe(stored)),
                "WHAT: stored mappings that break a rule were changed or refused when read. WHY: a stored unit must still load, list and chart. HOW: Stored never refuses.");
        }

        [TestCase(typeof(Team))]
        [TestCase(typeof(Portfolio))]
        public void ChartAStoredUnitByItsMappingsAndKeepThem_WhenTheyBreakTheRules(Type unitType)
        {
            var unit = (Unit)Activator.CreateInstance(unitType)!;
            var stored = new List<StateMapping> { new() { Name = "Group A", States = ["Coding"] }, new() { Name = "Group A", States = ["Testing"] } };
            unit.StateMappings = stored;
            unit.DoingStates = ["Coding", "Testing", "Review"];

            var charted = unit.CategoryLists().DisplayStatesFor(StateCategories.Doing);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(charted, Is.EqualTo(new List<string> { "Group A", "Review" }),
                    "WHAT: a stored unit that breaks a mapping rule is not charted by its mappings as before. WHY: it must keep loading and charting. HOW: reading stored mappings never judges them.");
                Assert.That(Describe(unit.StateMappings), Is.EqualTo("Group A: Coding | Group A: Testing"),
                    "WHAT: the stored mappings changed when the unit was read for its charts. WHY: reading must not alter them. HOW: only a save judges or changes the mappings.");
            }
        }

        [TestCase(typeof(Team))]
        [TestCase(typeof(Portfolio))]
        public void TakeCheckedMappingsIntoAUnit_WhenTheyAreBuiltFromAValidBody(Type unitType)
        {
            var unit = (Unit)Activator.CreateInstance(unitType)!;
            var sent = new List<StateMapping> { new() { Name = "Implementation", States = ["Coding", "Testing"] } };

            Mappings.GiveTo(unit, Mappings.Taking(sent, Lists(sent), [], held: null));

            Assert.That(Describe(unit.StateMappings), Is.EqualTo(Describe(sent)),
                $"WHAT: {unitType.Name} did not take the mappings it was handed. WHY: a valid save must store what was sent. HOW: TakeStateMappings copies the built mappings into the unit.");
        }

        [Test]
        public void OfferNoWayToBuildStateMappings_ExceptByTakingOrByReadingARow()
        {
            var type = Mappings.ModelType("StateMappings");
            var ways = type.GetConstructors().Select(c => $"public constructor {c}")
                .Concat(type.GetProperties().Where(p => p.SetMethod is { IsPublic: true }).Select(p => $"public setter or init of {p.Name}"))
                .Concat(type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
                    .Where(m => m.ReturnType == type && m.Name is not ("Taking" or "Stored")).Select(m => $"public static method {m.Name}"))
                .Concat(type.GetProperties(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
                    .Where(p => p.PropertyType == type).Select(p => $"public static property {p.Name}"))
                .ToList();

            Assert.That(ways, Is.Empty,
                $"WHAT: StateMappings can be built or changed through: {string.Join("; ", ways)}. WHY: any outside caller could then skip the mapping rules. HOW: only Taking and Stored build one, and it is immutable.");
        }

        [Test]
        public async Task AnswerTheWholeListOfTexts_WhenATeamIsEditedOrCreatedWithSeveralBrokenMappings()
        {
            var (newTeams, storedTeams, _, _) = ATeamHost();

            var edited = await AnsweredThroughTheRefusalFilter(() => storedTeams.UpdateTeam(1, ATeamSending(EveryMappingRule, ["Verify"])));
            var created = await AnsweredThroughTheRefusalFilter(() => newTeams.CreateTeam(ATeamSending(EveryMappingRule, ["Verify"])));

            ThenTheAnswerIsBadRequestWithTheTexts(edited.Result, EveryRuleBrokenAtOnce);
            ThenTheAnswerIsBadRequestWithTheTexts(created.Result, EveryRuleBrokenAtOnce);
        }

        [Test]
        public async Task AnswerTheWholeListOfTexts_WhenAPortfolioIsEditedOrCreatedWithSeveralBrokenMappings()
        {
            var (newPortfolios, storedPortfolios, _, _) = APortfolioHost();

            var edited = await AnsweredThroughTheRefusalFilter(() => storedPortfolios.UpdatePortfolio(1, APortfolioSending(EveryMappingRule, ["Verify"])));
            var created = await AnsweredThroughTheRefusalFilter(() => newPortfolios.CreatePortfolio(APortfolioSending(EveryMappingRule, ["Verify"])));

            ThenTheAnswerIsBadRequestWithTheTexts(edited.Result, EveryRuleBrokenAtOnce);
            ThenTheAnswerIsBadRequestWithTheTexts(created.Result, EveryRuleBrokenAtOnce);
        }

        [Test]
        public async Task AnswerTheListOfTextsAndNotNotFound_WhenATeamThatDoesNotExistIsEditedWithBrokenMappings()
        {
            var (_, storedTeams, _, _) = ATeamHost();

            var answer = await AnsweredThroughTheRefusalFilter(() => storedTeams.UpdateTeam(2, ATeamSending(EveryMappingRule, ["Verify"])));

            ThenTheAnswerIsBadRequestWithTheTexts(answer.Result, EveryRuleBrokenAtOnce);
        }

        [Test]
        public async Task AnswerTheListOfTextsAndNotNotFound_WhenAPortfolioThatDoesNotExistIsEditedWithBrokenMappings()
        {
            var (_, storedPortfolios, _, _) = APortfolioHost();

            var answer = await AnsweredThroughTheRefusalFilter(() => storedPortfolios.UpdatePortfolio(2, APortfolioSending(EveryMappingRule, ["Verify"])));

            ThenTheAnswerIsBadRequestWithTheTexts(answer.Result, EveryRuleBrokenAtOnce);
        }

        [Test]
        public async Task SaveTheEditAndKeepTheMappings_WhenTheStoredTeamHoldsTheBrokenMappingAndItComesBackUnchanged()
        {
            var (_, storedTeams, unitReader, unitSettings) = ATeamHost();
            var stored = AStoredTeamOnItsConnection([new StateMapping { Name = "Review", States = ["Inspect"] }], doingStates: ["Review", "Inspect"]);
            unitReader.Setup(x => x.FindTeam(1)).Returns(stored);
            unitSettings.Setup(x => x.SaveTeam(1, It.IsAny<Action<Team>>(), It.IsAny<CancellationToken>()))
                .Returns((int _, Action<Team> apply, CancellationToken _) =>
                {
                    apply(stored);
                    return Task.FromResult<UnitSaveOutcome>(new UnitSaveOutcome.UnitSaved(UnitId.ForTeam(1)));
                });

            var answer = await AnsweredThroughTheRefusalFilter(() => storedTeams.UpdateTeam(1, ATeamSending(_ => [new StateMapping { Name = "Review", States = ["Inspect"] }], [], doingStates: ["Review", "Inspect"])));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer.Result, Is.InstanceOf<OkObjectResult>(),
                    "WHAT: a mapping the stored Team already held was not saved when it came back unchanged. WHY: an old Team must keep saving. HOW: hand the stored Team's own mappings, lists and wait states to the check.");
                Assert.That(Describe(stored.StateMappings), Is.EqualTo("Review: Inspect"));
            }
        }

        [Test]
        public async Task SaveTheEditAndKeepTheMappings_WhenTheStoredPortfolioHoldsTheBrokenMappingAndItComesBackUnchanged()
        {
            var (_, storedPortfolios, unitReader, unitSettings) = APortfolioHost();
            var stored = AStoredPortfolioHolding([new StateMapping { Name = "Review", States = ["Inspect"] }], doingStates: ["Review", "Inspect"]);
            unitReader.Setup(x => x.FindUpperUnit(1)).Returns(stored);
            unitSettings.Setup(x => x.SavePortfolio(1, It.IsAny<Action<Portfolio>>(), It.IsAny<CancellationToken>()))
                .Returns((int _, Action<Portfolio> apply, CancellationToken _) =>
                {
                    apply(stored);
                    return Task.FromResult<UnitSaveOutcome>(new UnitSaveOutcome.UnitSaved(UnitId.ForPortfolio(1)));
                });

            var answer = await AnsweredThroughTheRefusalFilter(() => storedPortfolios.UpdatePortfolio(1,
                APortfolioSending(_ => [new StateMapping { Name = "Review", States = ["Inspect"] }], [], doingStates: ["Review", "Inspect"])));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer.Result, Is.InstanceOf<OkObjectResult>(),
                    "WHAT: a mapping the stored Portfolio already held was not saved when it came back unchanged. WHY: an old Portfolio must keep saving. HOW: hand the stored Portfolio's own mappings, lists and wait states to the check.");
                Assert.That(Describe(stored.StateMappings), Is.EqualTo("Review: Inspect"));
            }
        }

        [Test]
        public async Task RefuseTheMapping_WhenOnlyAnotherTeamThanTheOneEditedHoldsIt()
        {
            var (_, storedTeams, unitReader, _) = ATeamHost();
            unitReader.Setup(x => x.FindTeam(1)).Returns(AStoredTeamOnItsConnection([], doingStates: ["Review", "Inspect"]));
            unitReader.Setup(x => x.FindTeam(2)).Returns(AStoredTeamOnItsConnection([new StateMapping { Name = "Review", States = ["Inspect"] }], doingStates: ["Review", "Inspect"]));

            var answer = await AnsweredThroughTheRefusalFilter(() => storedTeams.UpdateTeam(1,
                ATeamSending(_ => [new StateMapping { Name = "Review", States = ["Inspect"] }], [], doingStates: ["Review", "Inspect"])));

            ThenTheAnswerIsBadRequestWithTheTexts(answer.Result, [ReviewShadowsDoingState]);
        }

        [Test]
        public async Task RefuseTheMapping_WhenOnlyAnotherPortfolioThanTheOneEditedHoldsIt()
        {
            var (_, storedPortfolios, unitReader, _) = APortfolioHost();
            unitReader.Setup(x => x.FindUpperUnit(1)).Returns(AStoredPortfolioHolding([], doingStates: ["Review", "Inspect"]));
            unitReader.Setup(x => x.FindUpperUnit(2)).Returns(AStoredPortfolioHolding([new StateMapping { Name = "Review", States = ["Inspect"] }], doingStates: ["Review", "Inspect"]));

            var answer = await AnsweredThroughTheRefusalFilter(() => storedPortfolios.UpdatePortfolio(1,
                APortfolioSending(_ => [new StateMapping { Name = "Review", States = ["Inspect"] }], [], doingStates: ["Review", "Inspect"])));

            ThenTheAnswerIsBadRequestWithTheTexts(answer.Result, [ReviewShadowsDoingState]);
        }

        private static List<StateMapping> EveryMappingRule(List<string> doing) =>
        [
            new() { Name = "", States = ["Spec"] },
            new() { Name = "Empty", States = [] },
            new() { Name = "Group A", States = ["Coding"] },
            new() { Name = "group a", States = ["Coding"] },
            new() { Name = "Review", States = ["Inspect"] },
            new() { Name = "Inspect", States = ["Verify"] },
            new() { Name = "Mixed", States = ["New", "Done"] },
        ];

        private static List<StateMapping> Brokenly(Func<List<string>, List<StateMapping>> body) => body(["Active", "Review", "Inspect"]);

        private static StateCategoryLists Lists(List<StateMapping>? mappings = null, string[]? doingStates = null)
            => new(["New"], doingStates ?? ["Active", "Review", "Inspect"], ["Done"], mappings ?? Brokenly(EveryMappingRule));

        private static Team AStoredTeamHolding(List<StateMapping> mappings, string[] doingStates)
            => new() { ToDoStates = ["New"], DoingStates = [.. doingStates], DoneStates = ["Done"], StateMappings = mappings };

        private static Team AStoredTeamOnItsConnection(List<StateMapping> mappings, string[] doingStates)
        {
            var team = AStoredTeamHolding(mappings, doingStates);
            team.Id = 1;
            team.DoneItemsCutoffDays = 180;
            team.WorkTrackingSystemConnectionId = StoredConnectionId;
            var connection = new WorkTrackingSystemConnection { Id = StoredConnectionId };
            team.StoredOn = connection;
            return team;
        }

        private static string Describe(IEnumerable<StateMapping> mappings)
            => string.Join(" | ", mappings.Select(m => $"{m.Name}: {string.Join(",", m.States ?? [])}"));

        private static void ThenTheRefusalIsTheListOfTexts(Exception? refusal, List<string> expected)
        {
            Assert.That(refusal, Is.Not.Null,
                "WHAT: the mappings were taken although they break the rules. WHY: a refused save must not reach the unit. HOW: Taking throws one refusal with every text.");
            var answer = Mappings.FilterAnswerTo(refusal!);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusal!.GetType(), Is.EqualTo(Mappings.ModelType("InvalidValuesException")),
                    "WHAT: the refusal does not carry a list of texts. WHY: the caller's 400 shows every text. HOW: Taking throws InvalidValuesException.");
                Assert.That(answer?.StatusCode, Is.EqualTo(StatusCodes.Status400BadRequest));
                Assert.That((answer?.Value as IEnumerable<string>)?.ToList(), Is.EqualTo(expected),
                    "WHAT: the texts differ from today's answer in content or order. WHY: the user reads them as the save always gave them. HOW: collect every error in the order own errors, shadowing, chain, category, wait states, then throw once.");
            }
        }

        private static void ThenTheAnswerIsBadRequestWithTheTexts(IActionResult? answer, List<string> expected)
        {
            var refusal = answer as ObjectResult;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusal?.StatusCode, Is.EqualTo(StatusCodes.Status400BadRequest));
                Assert.That((refusal?.Value as IEnumerable<string>)?.ToList(), Is.EqualTo(expected),
                    "WHAT: the 400 does not carry the whole list of texts in today's order. WHY: the settings page shows every line. HOW: answer the list the mapping rules give.");
            }
        }

        private static Portfolio AStoredPortfolioHolding(List<StateMapping> mappings, string[] doingStates)
            => new()
            {
                Id = 1,
                DoneItemsCutoffDays = 180,
                WorkTrackingSystemConnectionId = StoredConnectionId,
                ToDoStates = ["New"],
                DoingStates = [.. doingStates],
                DoneStates = ["Done"],
                StateMappings = mappings,
            };

        private static TeamSettingDto ATeamSending(Func<List<string>, List<StateMapping>> mappings, List<string> waitStates, string[]? doingStates = null)
        {
            var doing = doingStates ?? ["Active", "Review", "Inspect"];
            return new TeamSettingDto
            {
                Name = "Shipping",
                WorkTrackingSystemConnectionId = StoredConnectionId,
                DoneItemsCutoffDays = 180,
                ThroughputHistory = 30,
                ToDoStates = ["New"],
                DoingStates = [.. doing],
                DoneStates = ["Done"],
                WaitStates = waitStates,
                StateMappings = [.. mappings([.. doing]).Select(m => new StateMappingDto { Name = m.Name, States = m.States })],
            };
        }

        private static PortfolioSettingDto APortfolioSending(Func<List<string>, List<StateMapping>> mappings, List<string> waitStates, string[]? doingStates = null)
            => new()
            {
                Name = "Releases",
                WorkTrackingSystemConnectionId = StoredConnectionId,
                DoneItemsCutoffDays = 180,
                ToDoStates = ["New"],
                DoingStates = [.. doingStates ?? ["Active", "Review", "Inspect"]],
                DoneStates = ["Done"],
                WaitStates = waitStates,
                StateMappings = [.. mappings([.. doingStates ?? ["Active", "Review", "Inspect"]]).Select(m => new StateMappingDto { Name = m.Name, States = m.States })],
            };

        private static (TeamsController NewTeams, TeamController StoredTeams, Mock<IUnitReader> UnitReader, Mock<IUnitSettings> UnitSettings) ATeamHost()
        {
            var connection = new WorkTrackingSystemConnection { Id = StoredConnectionId };
            var unitReader = new Mock<IUnitReader>();
            unitReader.Setup(x => x.AllTeams()).Returns([]);
            unitReader.Setup(x => x.FindTeam(1)).Returns(new Team { Id = 1, DoneItemsCutoffDays = 180, WorkTrackingSystemConnectionId = StoredConnectionId, StoredOn = connection });
            var connectionReader = new Mock<IConnectionReader>();
            connectionReader.Setup(x => x.All()).Returns([]);
            connectionReader.Setup(x => x.Find(StoredConnectionId)).Returns(connection);
            var licenseService = new Mock<ILicenseService>();
            licenseService.Setup(x => x.CanUsePremiumFeatures()).Returns(true);

            var unitSettings = new Mock<IUnitSettings>();
            var services = new ServiceCollection();
            services.AddSingleton(unitReader.Object);
            services.AddSingleton(connectionReader.Object);
            services.AddSingleton(Mock.Of<IUnitLifecycle>());
            services.AddSingleton(licenseService.Object);
            services.AddSingleton(Mock.Of<IForecastFilterRuleService>());
            services.AddSingleton(Mock.Of<IBlockedItemService>());
            services.AddSingleton(Mock.Of<IUnitStore>());
            services.AddSingleton(unitSettings.Object);
            services.AddSingleton(Mock.Of<IUnitRefresh>());
            services.AddSingleton(Mock.Of<IUnitItemTypes>());
            services.AddSingleton(Mock.Of<IPortfolioRepository>());
            services.AddSingleton(Mock.Of<Lighthouse.Backend.Modules.WorkItems.Contracts.IFeatureWorkReader>(reader => reader.FeaturesWithTheirWork(It.IsAny<IReadOnlyCollection<int>>()) == Task.FromResult<IReadOnlyList<Feature>>(new List<Feature>())));
            services.AddSingleton<Lighthouse.Backend.Modules.Refinement.Application.IRefinementSettingsStore>(new Lighthouse.Backend.Tests.TestDoubles.RefinementSettingsHeldInMemory());
            services.AddSingleton(Mock.Of<IWorkItemRepository>());
            services.AddSingleton(Mock.Of<IWorkTrackingConnectorFactory>());
            services.AddSingleton(Mock.Of<IBlackoutPeriodService>());
            services.AddSingleton(Mock.Of<IRbacAdministrationService>());
            services.AddSingleton(Mock.Of<IForecastInputFingerprintStore>());
            services.AddSingleton(Mock.Of<ITerminologyService>());
            services.AddSingleton<ILighthouseClock>(new FakeLighthouseClock(TestToday.FrozenNow));
            services.AddSingleton<ILeafCapacityStore>(LeafCapacityFromTheTeam.OfNoTeam);
            services.AddSingleton<IFeatureListReader>(new FeaturesHeldByTheUpperUnits(_ => []));
            services.AddSingleton<OwnerSettingRefusals>();

            using var provider = services.BuildServiceProvider();
            return (UnitControllers.Of<TeamsController>(provider).AnsweringWithProblemDetails(),
                UnitControllers.Of<TeamController>(provider).AnsweringWithProblemDetails(),
                unitReader,
                unitSettings);
        }

        private static (PortfoliosController NewPortfolios, PortfolioController StoredPortfolios, Mock<IUnitReader> UnitReader, Mock<IUnitSettings> UnitSettings) APortfolioHost()
        {
            var connection = new WorkTrackingSystemConnection { Id = StoredConnectionId };
            var unitReader = new Mock<IUnitReader>();
            unitReader.Setup(x => x.AllPortfolios()).Returns([]);
            unitReader.Setup(x => x.FindUpperUnit(1)).Returns(new Portfolio { Id = 1, DoneItemsCutoffDays = 180, WorkTrackingSystemConnectionId = StoredConnectionId });
            var connectionReader = new Mock<IConnectionReader>();
            connectionReader.Setup(x => x.All()).Returns([]);
            connectionReader.Setup(x => x.Find(StoredConnectionId)).Returns(connection);

            var unitSettings = new Mock<IUnitSettings>();
            var services = new ServiceCollection();
            services.AddSingleton(unitReader.Object);
            services.AddSingleton(connectionReader.Object);
            services.AddSingleton(Mock.Of<IUnitLifecycle>());
            services.AddSingleton(Mock.Of<IBlockedItemService>());
            services.AddSingleton(FeatureOrderingTestHelper.FollowingTheTracker());
            services.AddSingleton(Mock.Of<IUnitStore>());
            services.AddSingleton(unitSettings.Object);
            services.AddSingleton(Mock.Of<IUnitRefresh>());
            services.AddSingleton(Mock.Of<IUnitItemTypes>());
            services.AddSingleton(Mock.Of<IPortfolioRepository>());
            services.AddSingleton(Mock.Of<Lighthouse.Backend.Modules.WorkItems.Contracts.IFeatureWorkReader>(reader => reader.FeaturesWithTheirWork(It.IsAny<IReadOnlyCollection<int>>()) == Task.FromResult<IReadOnlyList<Feature>>(new List<Feature>())));
            services.AddSingleton<Lighthouse.Backend.Modules.Refinement.Application.IRefinementSettingsStore>(new Lighthouse.Backend.Tests.TestDoubles.RefinementSettingsHeldInMemory());
            var featureRepository = new Mock<IFeatureRepository>();
            featureRepository.Setup(x => x.FeaturesOfUpperUnitWithoutTheirUpperUnits(It.IsAny<int>())).Returns([]);
            services.AddSingleton(featureRepository.Object);
            services.AddSingleton(Mock.Of<Lighthouse.Backend.Modules.WorkItems.Contracts.IUpperUnitStartsOver>());
            services.AddSingleton((IDefaultSizeGuessStore)new Lighthouse.Backend.Tests.TestDoubles.SizeGuessFromTheColumns(_ => null));
            services.AddSingleton(Mock.Of<IWorkTrackingConnectorFactory>());
            services.AddSingleton(Mock.Of<IRbacAdministrationService>());
            services.AddSingleton(Mock.Of<IForecastInputFingerprintStore>());
            services.AddSingleton(Mock.Of<ITerminologyService>());
            services.AddSingleton<ILighthouseClock>(new FakeLighthouseClock(TestToday.FrozenNow));
            services.AddSingleton<IFeatureListReader>(new FeaturesHeldByTheUpperUnits(_ => []));
            services.AddSingleton<OwnerSettingRefusals>();

            using var provider = services.BuildServiceProvider();
            return (UnitControllers.Of<PortfoliosController>(provider).AnsweringWithProblemDetails(),
                UnitControllers.Of<PortfolioController>(provider).AnsweringWithProblemDetails(),
                unitReader,
                unitSettings);
        }

        // Reaches the types of this change by name, because they do not exist before it.
        private static class Mappings
        {
            private static readonly Assembly Production = typeof(Team).Assembly;

            public static Type ModelType(string name)
                => Production.GetType($"Lighthouse.Backend.Models.{name}")
                   ?? throw new AssertionException($"WHAT: Lighthouse.Backend.Models.{name} does not exist. WHY: the mapping rules are meant to live in the model. HOW: create it.");

            public static object Taking(List<StateMapping> sent, StateCategoryLists lists, List<string> waitStates, Unit? held)
            {
                try
                {
                    return TakingMethod().Invoke(null, [sent, lists, waitStates, held])!;
                }
                catch (TargetInvocationException failure)
                {
                    ExceptionDispatchInfo.Capture(failure.InnerException!).Throw();
                    throw;
                }
            }

            public static Exception? RefusalOfTaking(List<StateMapping> sent, StateCategoryLists lists, List<string> waitStates, Unit? held)
            {
                try
                {
                    Taking(sent, lists, waitStates, held);
                    return null;
                }
                catch (AssertionException)
                {
                    throw;
                }
                catch (Exception refusal)
                {
                    return refusal;
                }
            }

            public static object Stored(List<StateMapping> stored)
            {
                var method = ModelType("StateMappings").GetMethod("Stored", BindingFlags.Public | BindingFlags.Static)
                             ?? throw new AssertionException("WHAT: StateMappings.Stored does not exist. WHY: a stored row must still be read without a refusal. HOW: add Stored(IReadOnlyList<StateMapping>).");
                return method.Invoke(null, [stored])!;
            }

            public static void GiveTo(Unit unit, object mappings)
            {
                var take = typeof(Unit).GetMethod("TakeStateMappings", [ModelType("StateMappings")])
                           ?? throw new AssertionException("WHAT: a unit has no TakeStateMappings(StateMappings). WHY: the unit must take its mappings only as the checked value. HOW: add it.");
                take.Invoke(unit, [mappings]);
            }

            public static ObjectResult? FilterAnswerTo(Exception refusal)
            {
                var httpContext = new DefaultHttpContext();
                httpContext.Request.Path = new PathString("/api/latest/teams/1");
                var context = new ExceptionContext(new ActionContext(httpContext, new RouteData(), new ActionDescriptor()), []) { Exception = refusal };
                var filterType = Production.GetType("Lighthouse.Backend.API.Filters.InvalidValueExceptionFilter")
                                 ?? throw new AssertionException("WHAT: InvalidValueExceptionFilter does not exist. WHY: a refusal thrown by the model must reach the caller as a 400. HOW: create it in API/Filters.");
                var mockOf = typeof(Mock).GetMethods().First(m => m is { Name: "Of", IsGenericMethodDefinition: true } && m.GetParameters().Length == 0);
                var collaborators = filterType.GetConstructors().Single().GetParameters().Select(p => mockOf.MakeGenericMethod(p.ParameterType).Invoke(null, null)).ToArray();
                ((IExceptionFilter)filterType.GetConstructors().Single().Invoke(collaborators)).OnException(context);
                return context.Result as ObjectResult;
            }

            private static MethodInfo TakingMethod()
            {
                var method = ModelType("StateMappings").GetMethod("Taking", BindingFlags.Public | BindingFlags.Static);
                if (method is null || method.GetParameters().Length != 4)
                {
                    throw new AssertionException("WHAT: StateMappings.Taking(sent, lists, waitStates, held) does not exist. WHY: it is the only way to build the value from a save. HOW: add it.");
                }

                var offered = new[] { typeof(List<StateMapping>), typeof(StateCategoryLists), typeof(List<string>), typeof(Unit) };
                var refused = method.GetParameters().Where((p, i) => !p.ParameterType.IsAssignableFrom(offered[i])).Select(p => p.Name).ToList();
                if (refused.Count > 0)
                {
                    throw new AssertionException($"WHAT: StateMappings.Taking does not take (mappings sent, lists sent, wait states sent, the stored unit): {string.Join(", ", refused)} differ. WHY: the check judges the save against the stored unit. HOW: take the stored unit as held, null on create.");
                }

                return method;
            }
        }
    }
}
