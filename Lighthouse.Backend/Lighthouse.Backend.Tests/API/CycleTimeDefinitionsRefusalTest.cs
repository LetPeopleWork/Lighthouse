using System.Reflection;
using System.Runtime.ExceptionServices;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.Filters;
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
    /// Cycle times the rules refuse are refused by the value itself, when it is built: one refusal carries every text,
    /// in the order the save always answered them, and what the stored Team already holds is forgiven. Only a Premium
    /// license checks them. Definitions already stored keep loading, whatever they break. Members of this change are
    /// reached by name, so a missing one fails an assertion that says what is missing.
    /// </summary>
    [TestFixture]
    public class CycleTimeDefinitionsRefusalTest
    {
        private const int StoredConnectionId = 1;

        private const string EndAfterStart = "End state must come after the start state in the workflow";
        private const string NameRequired = "A cycle time name is required.";
        private const string DuplicateLeadTime = "Duplicate cycle time name 'Lead Time'.";
        private const string ParentSourceRefused = "One of the Parent sources is not an Additional Field of this Team's connection. Nothing was saved.";
        private const string StalenessRefused = "Staleness threshold must be between 0 and 365 days.";
        private const string DuplicateGroupA = "Duplicate state mapping name 'Group A'.";

        private static readonly List<string> EveryRuleBrokenAtOnce = [EndAfterStart, NameRequired, EndAfterStart, DuplicateLeadTime];

        public enum EarlierRefusal
        {
            TwoMappingsWithOneName,
            StalenessOutsideTheRange,
            ParentSourceTheConnectionLacks,
        }

        [Test]
        public void RefuseWithEveryTextInTheOrderOfTheSave_WhenEveryRuleIsBrokenAtOnce()
        {
            var refusal = CycleTimes.RefusalOfTaking(EveryRuleBroken(), Lists(), stored: null);

            ThenTheRefusalIsTheListOfTexts(refusal, EveryRuleBrokenAtOnce);
        }

        [Test]
        public void TakeTheDefinitions_WhenTheStoredTeamHoldsTheSameUnorderedDefinitionAndItComesBackUnchanged()
        {
            var stored = new List<CycleTimeDefinition> { AStoredDefinition(7, "Reversed", "Done", "Implementation") };
            var sent = new List<CycleTimeDefinitionDto> { ASentDefinition(7, "Reversed", " done ", "IMPLEMENTATION") };

            var refusal = CycleTimes.RefusalOfTaking(sent, Lists(), stored);

            Assert.That(refusal, Is.Null,
                "WHAT: a definition the stored Team already held, sent back unchanged, was refused. WHY: an old Team would then block every unrelated save. HOW: judge the order only of a definition this save adds or changes.");
        }

        [Test]
        public void RefuseTheDefinition_WhenTheSaveMovesAStoredDefinitionSoItsEndComesBeforeItsStart()
        {
            var stored = new List<CycleTimeDefinition> { AStoredDefinition(7, "Lead", "Implementation", "Done") };
            var sent = new List<CycleTimeDefinitionDto> { ASentDefinition(7, "Lead", "Done", "Implementation") };

            var refusal = CycleTimes.RefusalOfTaking(sent, Lists(), stored);

            ThenTheRefusalIsTheListOfTexts(refusal, [EndAfterStart]);
        }

        [Test]
        public void RefuseTheDefinition_WhenNoStoredTeamHoldsIt()
        {
            var sent = new List<CycleTimeDefinitionDto> { ASentDefinition(7, "Reversed", "Done", "Implementation") };

            var refusal = CycleTimes.RefusalOfTaking(sent, Lists(), stored: null);

            ThenTheRefusalIsTheListOfTexts(refusal, [EndAfterStart]);
        }

        [Test]
        public void RefuseTheRepeatedName_WhenTheStoredTeamHoldsBothDefinitionsAndTheyComeBackUnchanged()
        {
            var stored = new List<CycleTimeDefinition>
            {
                AStoredDefinition(1, "Lead Time", "Implementation", "Done"),
                AStoredDefinition(2, "lead time", "Backlog", "Done"),
            };
            var sent = new List<CycleTimeDefinitionDto>
            {
                ASentDefinition(1, "Lead Time", "Implementation", "Done"),
                ASentDefinition(2, "lead time", "Backlog", "Done"),
            };

            var refusal = CycleTimes.RefusalOfTaking(sent, Lists(), stored);

            ThenTheRefusalIsTheListOfTexts(refusal, [DuplicateLeadTime]);
        }

        [Test]
        public void KeepStoredDefinitionsThatBreakTheRules_WhenTheyAreReadFromARow()
        {
            var stored = new List<CycleTimeDefinition>
            {
                AStoredDefinition(1, "Reversed", "Done", "Implementation"),
                AStoredDefinition(2, "", "Review", "Review"),
                AStoredDefinition(3, "Reversed", "Backlog", "Done"),
            };
            var team = new Team();

            CycleTimes.GiveTo(team, CycleTimes.Stored(stored));

            Assert.That(Describe(team.CycleTimeDefinitions), Is.EqualTo(Describe(stored)),
                "WHAT: stored definitions that break a rule were changed or refused when read. WHY: a stored Team must still load and list. HOW: Stored never refuses.");
        }

        [Test]
        public void ListAStoredUnorderedDefinitionAsUsable_WhenTheTeamIsLoaded()
        {
            var team = AStoredTeam(1, AStoredDefinition(5, "Reversed", "Done", "Implementation"));

            var settings = UnitSettingsForms.TeamSetting(new TeamOnItsConnection(team, new WorkTrackingSystemConnection { Id = StoredConnectionId }), new DateOnly(2026, 1, 15));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(settings.CycleTimeDefinitions.Select(d => $"{d.Id}:{d.Name}:{d.StartState}>{d.EndState}"), Is.EqualTo(new List<string> { "5:Reversed:Done>Implementation" }),
                    "WHAT: a stored unordered definition is not listed as stored. WHY: a stored Team must keep loading and listing. HOW: reading never judges the order.");
                Assert.That(settings.CycleTimeDefinitions.Single().IsValid, Is.True,
                    "WHAT: a stored unordered definition is shown as unusable. WHY: both of its boundaries still name states, so it still charts. HOW: only a missing boundary state makes a definition unusable.");
            }
        }

        [Test]
        public void TakeCheckedDefinitionsIntoATeam_WhenTheyAreBuiltFromAValidBody()
        {
            var sent = new List<CycleTimeDefinitionDto>
            {
                ASentDefinition(0, "Lead Time", "Implementation", "Done"),
                ASentDefinition(0, "Review Time", "Review", "Done"),
            };
            var team = new Team();

            CycleTimes.GiveTo(team, CycleTimes.Taking(sent, Lists(), stored: null));

            Assert.That(team.CycleTimeDefinitions.Select(d => $"{d.Name}:{d.StartState}>{d.EndState}"),
                Is.EqualTo(new List<string> { "Lead Time:Implementation>Done", "Review Time:Review>Done" }),
                "WHAT: the Team did not take the definitions it was handed. WHY: a valid save must store what was sent. HOW: TakeCycleTimes copies the built definitions into the Team.");
        }

        [Test]
        public void OfferNoWayToBuildCycleTimeDefinitions_ExceptByTakingOrByReadingARow()
        {
            var type = CycleTimes.ModelType();
            var ways = type.GetConstructors().Select(c => $"public constructor {c}")
                .Concat(type.GetProperties().Where(p => p.SetMethod is { IsPublic: true }).Select(p => $"public setter or init of {p.Name}"))
                .Concat(type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
                    .Where(m => m.ReturnType == type && m.Name is not ("Taking" or "Stored")).Select(m => $"public static method {m.Name}"))
                .Concat(type.GetProperties(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
                    .Where(p => p.PropertyType == type).Select(p => $"public static property {p.Name}"))
                .ToList();

            Assert.That(ways, Is.Empty,
                $"WHAT: CycleTimeDefinitions can be built or changed through: {string.Join("; ", ways)}. WHY: any outside caller could then skip the cycle time rules. HOW: only Taking and Stored build one, and it is immutable.");
        }

        [Test]
        public async Task AnswerTheWholeListOfTexts_WhenATeamIsEditedOrCreatedWithSeveralBrokenCycleTimesOnAPremiumLicense()
        {
            var host = ATeamHost(premium: true);
            var heldBefore = Describe(host.Stored.CycleTimeDefinitions);

            var edited = await AnsweredThroughTheRefusalFilter(() => host.StoredTeams.UpdateTeam(1, ATeamSending(EveryRuleBroken())));
            var created = await AnsweredThroughTheRefusalFilter(() => host.NewTeams.CreateTeam(ATeamSending(EveryRuleBroken())));

            using (Assert.EnterMultipleScope())
            {
                ThenTheAnswerIsBadRequestWithTheTexts(edited.Result, EveryRuleBrokenAtOnce);
                ThenTheAnswerIsBadRequestWithTheTexts(created.Result, EveryRuleBrokenAtOnce);
                Assert.That(Describe(host.Stored.CycleTimeDefinitions), Is.EqualTo(heldBefore),
                    "WHAT: a refused edit changed the stored definitions. WHY: a refusal saves nothing. HOW: refuse before the Team takes anything.");
                Assert.That(host.CreatedTeams, Is.Empty,
                    "WHAT: a refused create stored a Team. WHY: a refusal stores nothing. HOW: refuse before the lifecycle creates the Team.");
            }
        }

        [TestCase(EarlierRefusal.TwoMappingsWithOneName, DuplicateGroupA)]
        [TestCase(EarlierRefusal.StalenessOutsideTheRange, StalenessRefused)]
        [TestCase(EarlierRefusal.ParentSourceTheConnectionLacks, ParentSourceRefused)]
        public async Task AnswerTheEarlierRefusalAndNotTheCycleTimes_WhenASettingBeforeThemIsRefusedToo(EarlierRefusal earlier, string expectedText)
        {
            var host = ATeamHost(premium: true);

            var edited = await AnsweredThroughTheRefusalFilter(() => host.StoredTeams.UpdateTeam(1, ATeamSending(EveryRuleBroken(), body => Spoil(body, earlier))));
            var created = await AnsweredThroughTheRefusalFilter(() => host.NewTeams.CreateTeam(ATeamSending(EveryRuleBroken(), body => Spoil(body, earlier))));

            using (Assert.EnterMultipleScope())
            {
                ThenTheAnswerIsBadRequestWithTheTexts(edited.Result, [expectedText]);
                ThenTheAnswerIsBadRequestWithTheTexts(created.Result, [expectedText]);
            }
        }

        [Test]
        public async Task SaveTheEditAndKeepTheDefinition_WhenTheStoredTeamHoldsTheUnorderedDefinitionAndItComesBackUnchanged()
        {
            var host = ATeamHost(premium: true, AStoredDefinition(7, "Reversed", "Done", "Implementation"));

            var answer = await AnsweredThroughTheRefusalFilter(() => host.StoredTeams.UpdateTeam(1,
                ATeamSending([ASentDefinition(7, "Reversed", "Done", "Implementation")])));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer.Result, Is.InstanceOf<OkObjectResult>(),
                    "WHAT: a definition the stored Team already held was not saved when it came back unchanged. WHY: an old Team must keep saving. HOW: hand the stored Team's own definitions to the check.");
                Assert.That(Describe(host.Stored.CycleTimeDefinitions), Is.EqualTo("7:Reversed:Done>Implementation"));
            }
        }

        [Test]
        public async Task IgnoreTheSentListAndKeepTheStoredDefinitions_WhenATeamIsEditedWithBrokenCycleTimesWithoutAPremiumLicense()
        {
            var host = ATeamHost(premium: false, AStoredDefinition(1, "Stored Lead", "Implementation", "Done"));

            var answer = await AnsweredThroughTheRefusalFilter(() => host.StoredTeams.UpdateTeam(1, ATeamSending(EveryRuleBroken())));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer.Result, Is.InstanceOf<OkObjectResult>(),
                    "WHAT: the edit was refused for cycle times although the license is not Premium. WHY: cycle times are a Premium setting and are not checked without it. HOW: build the cycle times only on a Premium license.");
                Assert.That(Describe(host.Stored.CycleTimeDefinitions), Is.EqualTo("1:Stored Lead:Implementation>Done"),
                    "WHAT: the sent cycle times replaced the stored ones. WHY: without a Premium license the stored list is kept. HOW: ignore the sent list.");
            }
        }

        private static List<CycleTimeDefinitionDto> EveryRuleBroken() =>
        [
            ASentDefinition(0, "Lead Time", "Implementation", "Done"),
            ASentDefinition(0, "lead time", "Done", "Review"),
            ASentDefinition(0, "", "Review", "Review"),
            ASentDefinition(0, "Phantom", "Nowhere", "Done"),
        ];

        private static StateCategoryLists Lists() => new(["Backlog"], ["Implementation", "Review"], ["Done"], []);

        private static CycleTimeDefinitionDto ASentDefinition(int id, string name, string start, string end)
            => new() { Id = id, Name = name, StartState = start, EndState = end };

        private static CycleTimeDefinition AStoredDefinition(int id, string name, string start, string end)
            => new() { Id = id, Name = name, StartState = start, EndState = end };

        private static Team AStoredTeam(int id, params CycleTimeDefinition[] definitions)
        {
            var team = new Team
            {
                Id = id,
                DoneItemsCutoffDays = 180,
                WorkTrackingSystemConnectionId = StoredConnectionId,
                ToDoStates = ["Backlog"],
                DoingStates = ["Implementation", "Review"],
                DoneStates = ["Done"],
                CycleTimeDefinitions = [.. definitions],
            };
            team.StoredOn = new WorkTrackingSystemConnection { Id = StoredConnectionId };
            return team;
        }

        private static string Describe(IEnumerable<CycleTimeDefinition> definitions)
            => string.Join(" | ", definitions.Select(d => $"{d.Id}:{d.Name}:{d.StartState}>{d.EndState}"));

        private static TeamSettingDto ATeamSending(List<CycleTimeDefinitionDto> definitions, Action<TeamSettingDto>? spoil = null)
        {
            var body = new TeamSettingDto
            {
                Name = "Shipping",
                WorkTrackingSystemConnectionId = StoredConnectionId,
                DoneItemsCutoffDays = 180,
                ThroughputHistory = 30,
                ToDoStates = ["Backlog"],
                DoingStates = ["Implementation", "Review"],
                DoneStates = ["Done"],
                CycleTimeDefinitions = definitions,
            };
            spoil?.Invoke(body);
            return body;
        }

        private static void Spoil(TeamSettingDto body, EarlierRefusal earlier)
        {
            switch (earlier)
            {
                case EarlierRefusal.TwoMappingsWithOneName:
                    body.StateMappings =
                    [
                        new StateMappingDto { Name = "Group A", States = ["Implementation"] },
                        new StateMappingDto { Name = "Group A", States = ["Review"] },
                    ];
                    break;
                case EarlierRefusal.StalenessOutsideTheRange:
                    body.StalenessThresholdDays = 400;
                    break;
                case EarlierRefusal.ParentSourceTheConnectionLacks:
                    body.ParentOverrideSource = SettingSource.Own;
                    body.ParentOverrideAdditionalFieldDefinitionId = 9;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(earlier), earlier, "A refusal this table does not know");
            }
        }

        private static void ThenTheRefusalIsTheListOfTexts(Exception? refusal, List<string> expected)
        {
            Assert.That(refusal, Is.Not.Null,
                "WHAT: the definitions were taken although they break the rules. WHY: a refused save must not reach the Team. HOW: Taking throws one refusal with every text.");
            var answer = AnswerOfTheFilterTo(refusal!);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusal!.GetType(), Is.EqualTo(typeof(InvalidValuesException)),
                    "WHAT: the refusal does not carry a list of texts. WHY: the caller's 400 shows every text. HOW: Taking throws InvalidValuesException.");
                Assert.That(answer?.StatusCode, Is.EqualTo(StatusCodes.Status400BadRequest));
                Assert.That((answer?.Value as IEnumerable<string>)?.ToList(), Is.EqualTo(expected),
                    "WHAT: the texts differ from today's answer in content or order. WHY: the user reads them as the save always gave them. HOW: collect the name and order errors of each changed definition, then one text per repeated name, then throw once.");
            }
        }

        private static void ThenTheAnswerIsBadRequestWithTheTexts(IActionResult? answer, List<string> expected)
        {
            var refusal = answer as ObjectResult;
            var texts = refusal?.Value switch
            {
                string text => [text],
                ProblemDetails problem => [problem.Detail ?? string.Empty],
                IEnumerable<string> lines => lines.ToList(),
                _ => new List<string>(),
            };

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusal?.StatusCode, Is.EqualTo(StatusCodes.Status400BadRequest));
                Assert.That(texts, Is.EqualTo(expected),
                    "WHAT: the 400 does not carry the texts of today's answer in today's order. WHY: the settings page shows every line. HOW: answer the first refusal of the save's order, and for cycle times the whole list.");
            }
        }

        private static ObjectResult? AnswerOfTheFilterTo(Exception refusal)
        {
            var actionContext = new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor());
            var context = new ExceptionContext(actionContext, []) { Exception = refusal };
            new InvalidValueExceptionFilter().OnException(context);
            return context.Result as ObjectResult;
        }

        private sealed record TeamHost(TeamsController NewTeams, TeamController StoredTeams, Team Stored, Mock<IUnitReader> UnitReader, List<Team> CreatedTeams);

        private static TeamHost ATeamHost(bool premium, params CycleTimeDefinition[] heldDefinitions)
        {
            var stored = AStoredTeam(1, heldDefinitions);
            var connection = stored.StoredOn;
            var unitReader = new Mock<IUnitReader>();
            unitReader.Setup(x => x.AllTeams()).Returns([]);
            unitReader.Setup(x => x.FindTeam(1)).Returns(stored);
            var connectionReader = new Mock<IConnectionReader>();
            connectionReader.Setup(x => x.All()).Returns([]);
            connectionReader.Setup(x => x.Find(StoredConnectionId)).Returns(connection);
            var licenseService = new Mock<ILicenseService>();
            licenseService.Setup(x => x.CanUsePremiumFeatures()).Returns(premium);

            var unitSettings = new Mock<IUnitSettings>();
            unitSettings.Setup(x => x.SaveTeam(1, It.IsAny<Action<Team>>(), It.IsAny<CancellationToken>()))
                .Returns((int _, Action<Team> apply, CancellationToken _) =>
                {
                    apply(stored);
                    return Task.FromResult<UnitSaveOutcome>(new UnitSaveOutcome.UnitSaved(UnitId.ForTeam(1)));
                });
            var createdTeams = new List<Team>();
            var unitLifecycle = new Mock<IUnitLifecycle>();
            unitLifecycle.Setup(x => x.CreateTeam(It.IsAny<Team>(), It.IsAny<CancellationToken>()))
                .Returns((Team team, CancellationToken _) =>
                {
                    createdTeams.Add(team);
                    return Task.FromResult<UnitSaveOutcome>(new UnitSaveOutcome.UnitSaved(UnitId.ForTeam(team.Id)));
                });

            var services = new ServiceCollection();
            services.AddSingleton(unitReader.Object);
            services.AddSingleton(connectionReader.Object);
            services.AddSingleton(unitLifecycle.Object);
            services.AddSingleton(licenseService.Object);
            services.AddSingleton(Mock.Of<IForecastFilterRuleService>());
            services.AddSingleton(Mock.Of<IBlockedItemService>());
            services.AddSingleton(Mock.Of<IUnitStore>());
            services.AddSingleton(unitSettings.Object);
            services.AddSingleton(Mock.Of<IUnitRefresh>());
            services.AddSingleton(Mock.Of<IUnitItemTypes>());
            services.AddSingleton(Mock.Of<IPortfolioRepository>());
            services.AddSingleton(Mock.Of<Lighthouse.Backend.Modules.WorkItems.Contracts.IFeatureWorkReader>());
            services.AddSingleton<Lighthouse.Backend.Modules.Refinement.Application.IRefinementSettingsStore>(new Lighthouse.Backend.Tests.TestDoubles.RefinementSettingsHeldInMemory());
            services.AddSingleton(Mock.Of<IWorkItemRepository>());
            services.AddSingleton(Mock.Of<IWorkTrackingConnectorFactory>());
            services.AddSingleton(Mock.Of<IBlackoutPeriodService>());
            services.AddSingleton(Mock.Of<IRbacAdministrationService>());
            services.AddSingleton(Mock.Of<IForecastInputFingerprintStore>());
            services.AddSingleton(Mock.Of<ITerminologyService>());
            services.AddSingleton<ILighthouseClock>(new FakeLighthouseClock(TestToday.FrozenNow));
            services.AddSingleton<ILeafCapacityStore>(LeafCapacityFromTheTeam.OfNoTeam);
            services.AddSingleton<IFeatureListReader>(new FeaturesHeldByThePortfolios(_ => []));
            services.AddSingleton<OwnerSettingRefusals>();

            using var provider = services.BuildServiceProvider();
            return new TeamHost(ActivatorUtilities.CreateInstance<TeamsController>(provider).AnsweringWithProblemDetails(),
                ActivatorUtilities.CreateInstance<TeamController>(provider).AnsweringWithProblemDetails(),
                stored,
                unitReader,
                createdTeams);
        }

        // Reaches the members of this change by name, because they do not exist before it.
        private static class CycleTimes
        {
            private static readonly Assembly Production = typeof(Team).Assembly;

            public static Type ModelType()
                => Production.GetType("Lighthouse.Backend.Models.CycleTimeDefinitions")
                   ?? throw new AssertionException("WHAT: Lighthouse.Backend.Models.CycleTimeDefinitions does not exist. WHY: the cycle time rules are meant to live in the model. HOW: create it.");

            public static object Taking(List<CycleTimeDefinitionDto> sent, StateCategoryLists lists, List<CycleTimeDefinition>? stored)
            {
                var method = TakingMethod();
                var heldType = method.GetParameters()[2].ParameterType;
                object? held = stored is null
                    ? null
                    : heldType.IsAssignableFrom(typeof(List<CycleTimeDefinition>))
                        ? stored
                        : heldType.IsAssignableFrom(typeof(Team))
                            ? new Team { CycleTimeDefinitions = stored }
                            : throw new AssertionException($"WHAT: CycleTimeDefinitions.Taking takes its held input as {heldType.Name}. WHY: the check forgives what the stored Team holds. HOW: take the stored definitions, or the stored Team, null on create.");

                try
                {
                    var sentAsModel = sent.Select(d => new CycleTimeDefinition { Id = d.Id, Name = d.Name, StartState = d.StartState, EndState = d.EndState }).ToList();
                    return method.Invoke(null, [sentAsModel, lists, held])!;
                }
                catch (TargetInvocationException failure)
                {
                    ExceptionDispatchInfo.Capture(failure.InnerException!).Throw();
                    throw;
                }
            }

            public static Exception? RefusalOfTaking(List<CycleTimeDefinitionDto> sent, StateCategoryLists lists, List<CycleTimeDefinition>? stored)
            {
                try
                {
                    Taking(sent, lists, stored);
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

            public static object Stored(List<CycleTimeDefinition> stored)
            {
                var method = ModelType().GetMethod("Stored", BindingFlags.Public | BindingFlags.Static)
                             ?? throw new AssertionException("WHAT: CycleTimeDefinitions.Stored does not exist. WHY: stored definitions must still be read without a refusal. HOW: add Stored(IReadOnlyList<CycleTimeDefinition>).");
                return method.Invoke(null, [stored])!;
            }

            public static void GiveTo(Team team, object definitions)
            {
                var take = typeof(WorkTrackingSystemOptionsOwner).GetMethod("TakeCycleTimes", [ModelType()])
                           ?? throw new AssertionException("WHAT: a unit has no TakeCycleTimes(CycleTimeDefinitions). WHY: the Team must take its definitions only as the checked value. HOW: add it.");
                take.Invoke(team, [definitions]);
            }

            private static MethodInfo TakingMethod()
            {
                var method = ModelType().GetMethod("Taking", BindingFlags.Public | BindingFlags.Static);
                if (method is null || method.GetParameters().Length != 3)
                {
                    throw new AssertionException("WHAT: CycleTimeDefinitions.Taking(sent, lists, held) does not exist. WHY: it is the only way to build the value from a save. HOW: add it.");
                }

                var offered = new[] { typeof(List<CycleTimeDefinition>), typeof(StateCategoryLists) };
                var refused = method.GetParameters().Take(2).Where((p, i) => !p.ParameterType.IsAssignableFrom(offered[i])).Select(p => p.Name).ToList();
                if (refused.Count > 0)
                {
                    throw new AssertionException($"WHAT: CycleTimeDefinitions.Taking does not take (definitions sent, lists sent, what is held): {string.Join(", ", refused)} differ. WHY: the check judges the sent definitions against the sent lists. HOW: take them as sent.");
                }

                return method;
            }
        }
    }
}
