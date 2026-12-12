using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.WorkItemRules;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Services.Interfaces.Update;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using static Lighthouse.Backend.Tests.TestHelpers.RefusalFilterTestHelper;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.API
{
    public class TeamCreateChecksSettingsTest
    {
        private const string StalenessText = "Staleness threshold must be between 0 and 365 days.";

        private const string BlockedStalenessText = "Blocked staleness threshold must be between 0 and 365 days.";

        private const string ForecastFilterText = "Forecast filter rule set is invalid: unknown field key, unsupported operator, value exceeds maximum length, or rule count exceeds the allowed maximum.";

        private const string BlockedRuleSetText = "Blocked rule set is invalid: unknown field key, unsupported operator, value exceeds maximum length, or rule count exceeds the allowed maximum.";

        private const string ReadyStageText = "'Ready when' rule is invalid: unknown field key, unsupported operator, value exceeds maximum length, or rule count exceeds the allowed maximum.";

        private const string ParentFieldText = "One of the Parent sources is not an Additional Field of this Team's connection. Nothing was saved.";

        private const string CycleTimeText = "End state must come after the start state in the workflow";

        private const int StoredConnectionId = 1;

        private const int UnknownConnectionId = 99;

        public enum Spoiled
        {
            StalenessOutsideTheRange,
            BlockedStalenessOutsideTheRange,
            ForecastFilterRefused,
            BlockedRuleSetRefused,
            ReadyStageRuleRefused,
            CycleTimeEndingBeforeItStarts,
            StateMappingsRepeatingAName,
            ParentFieldTheConnectionLacks,
            BaselineTooShort,
            RefinementCadenceRefused,
        }

        private Mock<IUnitReader> unitReaderMock = null!;
        private Mock<IConnectionReader> connectionReaderMock = null!;
        private Mock<IUnitLifecycle> unitLifecycleMock = null!;
        private Mock<ILicenseService> licenseServiceMock = null!;
        private Mock<IForecastFilterRuleService> forecastFilterRuleServiceMock = null!;
        private Mock<IBlockedItemService> blockedItemServiceMock = null!;
        private TeamsController newTeams = null!;
        private TeamController storedTeams = null!;

        [SetUp]
        public void Setup()
        {
            var connection = new WorkTrackingSystemConnection { Id = StoredConnectionId };

            unitReaderMock = new Mock<IUnitReader>();
            unitReaderMock.Setup(x => x.AllTeams()).Returns([]);
            unitReaderMock.Setup(x => x.FindTeam(1)).Returns(new Team { Id = 1, DoneItemsCutoffDays = 180, WorkTrackingSystemConnectionId = StoredConnectionId, StoredOn = connection });
            connectionReaderMock = new Mock<IConnectionReader>();
            connectionReaderMock.Setup(x => x.All()).Returns([]);
            connectionReaderMock.Setup(x => x.Find(StoredConnectionId)).Returns(connection);
            unitLifecycleMock = new Mock<IUnitLifecycle>();
            unitLifecycleMock
                .Setup(x => x.CreateTeam(It.IsAny<Team>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((Team team, CancellationToken _) => new UnitSaveOutcome.UnitSaved(UnitId.ForTeam(team.Id)));
            licenseServiceMock = new Mock<ILicenseService>();
            licenseServiceMock.Setup(x => x.CanUsePremiumFeatures()).Returns(true);
            forecastFilterRuleServiceMock = new Mock<IForecastFilterRuleService>();
            forecastFilterRuleServiceMock
                .Setup(x => x.ValidateRuleSet(It.IsAny<WorkItemRuleSet>(), It.IsAny<WorkTrackingSystemConnection>()))
                .Returns(true);
            blockedItemServiceMock = new Mock<IBlockedItemService>();
            blockedItemServiceMock
                .Setup(x => x.ValidateRuleSet(It.IsAny<WorkItemRuleSet>(), It.IsAny<WorkTrackingSystemOptionsOwner>(), It.IsAny<WorkTrackingSystemConnection>()))
                .Returns(true);

            var services = new ServiceCollection();
            services.AddSingleton(unitReaderMock.Object);
            services.AddSingleton(connectionReaderMock.Object);
            services.AddSingleton(unitLifecycleMock.Object);
            services.AddSingleton(licenseServiceMock.Object);
            services.AddSingleton(forecastFilterRuleServiceMock.Object);
            services.AddSingleton(blockedItemServiceMock.Object);
            services.AddSingleton(Mock.Of<IUnitStore>());
            services.AddSingleton(Mock.Of<IUnitSettings>());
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
            newTeams = ActivatorUtilities.CreateInstance<TeamsController>(provider).AnsweringWithProblemDetails();
            storedTeams = ActivatorUtilities.CreateInstance<TeamController>(provider).AnsweringWithProblemDetails();
        }

        [TestCase(Spoiled.ForecastFilterRefused, ForecastFilterText)]
        [TestCase(Spoiled.BlockedRuleSetRefused, BlockedRuleSetText)]
        [TestCase(Spoiled.ReadyStageRuleRefused, ReadyStageText)]
        [TestCase(Spoiled.CycleTimeEndingBeforeItStarts, CycleTimeText)]
        public async Task RefuseANewTeamInTheWordsOfTheEdit_WhenOneSettingIsOneTheEditRefuses(Spoiled spoiled, string expectedWords)
        {
            var editAnswer = await AnsweredThroughTheRefusalFilter(() => storedTeams.UpdateTeam(1, ATeamWith(spoiled)));

            var created = await AnsweredThroughTheRefusalFilter(() => newTeams.CreateTeam(ATeamWith(spoiled)));

            ThenTheEditRefusesIt(editAnswer);
            ThenCreateRefusesItInTheWordsOfTheEdit(created, editAnswer, expectedWords);
            ThenNoTeamWasCreated();
        }

        [TestCase(-1, 0, StalenessText)]
        [TestCase(366, 0, StalenessText)]
        [TestCase(0, -1, BlockedStalenessText)]
        [TestCase(0, 366, BlockedStalenessText)]
        public async Task RefuseANewTeamInTheWordsOfTheEdit_WhenAStalenessThresholdIsOutsideZeroTo365Days(int staleness, int blockedStaleness, string expectedWords)
        {
            var editAnswer = await AnsweredThroughTheRefusalFilter(() => storedTeams.UpdateTeam(1, ATeamWithStaleness(staleness, blockedStaleness)));

            var created = await AnsweredThroughTheRefusalFilter(() => newTeams.CreateTeam(ATeamWithStaleness(staleness, blockedStaleness)));

            ThenTheEditRefusesIt(editAnswer);
            ThenCreateRefusesItInTheWordsOfTheEdit(created, editAnswer, expectedWords);
            ThenNoTeamWasCreated();
        }

        [TestCase(new[] { Spoiled.StalenessOutsideTheRange, Spoiled.BlockedStalenessOutsideTheRange }, StalenessText)]
        [TestCase(new[] { Spoiled.BlockedStalenessOutsideTheRange, Spoiled.ForecastFilterRefused }, BlockedStalenessText)]
        [TestCase(new[] { Spoiled.BlockedRuleSetRefused, Spoiled.ForecastFilterRefused }, ForecastFilterText)]
        [TestCase(new[] { Spoiled.CycleTimeEndingBeforeItStarts, Spoiled.BlockedRuleSetRefused }, BlockedRuleSetText)]
        [TestCase(new[] { Spoiled.ReadyStageRuleRefused, Spoiled.ParentFieldTheConnectionLacks }, ParentFieldText)]
        [TestCase(new[] { Spoiled.ReadyStageRuleRefused, Spoiled.ForecastFilterRefused }, ForecastFilterText)]
        [TestCase(new[] { Spoiled.BaselineTooShort, Spoiled.StalenessOutsideTheRange }, "Baseline must be at least 14 days. Current: 9 days.")]
        [TestCase(new[] { Spoiled.RefinementCadenceRefused, Spoiled.StalenessOutsideTheRange }, "'Funday' cannot be a Refinement day: only a weekday such as Monday can be chosen.")]
        public async Task AnswerTheFirstRefusalOfTheEditsOrder_WhenSeveralSettingsAreRefused(Spoiled[] spoiled, string expectedWords)
        {
            var editAnswer = await AnsweredThroughTheRefusalFilter(() => storedTeams.UpdateTeam(1, ATeamWith(spoiled)));

            var created = await AnsweredThroughTheRefusalFilter(() => newTeams.CreateTeam(ATeamWith(spoiled)));

            ThenTheEditRefusesIt(editAnswer);
            ThenCreateRefusesItInTheWordsOfTheEdit(created, editAnswer, expectedWords);
            ThenNoTeamWasCreated();
        }

        [Test]
        public async Task AnswerTheEarlierRefusalOfTheEdit_WhenStateMappingsAndStalenessAreBothRefused()
        {
            var editAnswer = await AnsweredThroughTheRefusalFilter(() => storedTeams.UpdateTeam(1, ATeamWith(Spoiled.StateMappingsRepeatingAName, Spoiled.StalenessOutsideTheRange)));

            var created = await AnsweredThroughTheRefusalFilter(() => newTeams.CreateTeam(ATeamWith(Spoiled.StateMappingsRepeatingAName, Spoiled.StalenessOutsideTheRange)));

            ThenTheEditRefusesIt(editAnswer);
            ThenCreateRefusesItInTheWordsOfTheEdit(created, editAnswer, "Duplicate state mapping name 'Group A'.");
            ThenNoTeamWasCreated();
        }

        [TestCase(0, 365)]
        [TestCase(365, 0)]
        public async Task CreateTheTeam_WhenAStalenessThresholdIsAtAnEndOfTheRange(int staleness, int blockedStaleness)
        {
            var settings = ATeamWithStaleness(staleness, blockedStaleness);

            var created = await newTeams.CreateTeam(settings);

            ThenTheTeamWasCreated(created);
        }

        [Test]
        public async Task CreateTheTeam_WhenTheRuleSetsAreOnesTheRuleServicesAccept()
        {
            var settings = ATeamToCreate();
            settings.ForecastFilterRuleSetJson = ARuleSetJson("urgent");
            settings.BlockedRuleSetJson = ARuleSetJson("waiting");

            var created = await newTeams.CreateTeam(settings);

            ThenTheTeamWasCreated(created);
        }

        [Test]
        public async Task CreateTheTeam_WhenACycleTimeEndsBeforeItStartsWithoutAPremiumLicense()
        {
            licenseServiceMock.Setup(x => x.CanUsePremiumFeatures()).Returns(false);
            var settings = ATeamWith(Spoiled.CycleTimeEndingBeforeItStarts);

            var created = await newTeams.CreateTeam(settings);

            ThenTheTeamWasCreated(created);
        }

        [Test]
        public async Task CreateTheTeam_WhenItsConnectionIsNotStoredAndItOwnsAFieldNoStoredConnectionHolds()
        {
            var settings = ATeamToCreate(UnknownConnectionId);
            settings.ParentOverrideSource = SettingSource.Own;
            settings.ParentOverrideAdditionalFieldDefinitionId = 5;

            var created = await newTeams.CreateTeam(settings);

            ThenTheTeamWasCreated(created);
        }

        [Test]
        public async Task RefuseANewTeamWithoutFailing_WhenItsConnectionIsNotStoredAndItsBlockedRuleSetIsRefused()
        {
            var settings = ATeamToCreate(UnknownConnectionId);
            Spoil(settings, Spoiled.BlockedRuleSetRefused);

            var created = await newTeams.CreateTeam(settings);

            ThenCreateRefusesIt(created, BlockedRuleSetText);
            ThenNoTeamWasCreated();
        }

        private TeamSettingDto ATeamWith(params Spoiled[] spoiled)
        {
            var settings = ATeamToCreate();
            foreach (var each in spoiled)
            {
                Spoil(settings, each);
            }

            return settings;
        }

        private static TeamSettingDto ATeamWithStaleness(int staleness, int blockedStaleness)
        {
            var settings = ATeamToCreate();
            settings.StalenessThresholdDays = staleness;
            settings.BlockedStalenessThresholdDays = blockedStaleness;
            return settings;
        }

        private static TeamSettingDto ATeamToCreate(int connectionId = StoredConnectionId)
            => new()
            {
                Name = "Shipping",
                WorkTrackingSystemConnectionId = connectionId,
                DoneItemsCutoffDays = 180,
                ThroughputHistory = 30,
                ToDoStates = ["New"],
                DoingStates = ["Active"],
                DoneStates = ["Done"],
            };

        private void Spoil(TeamSettingDto settings, Spoiled spoiled)
        {
            switch (spoiled)
            {
                case Spoiled.StalenessOutsideTheRange:
                    settings.StalenessThresholdDays = 400;
                    break;
                case Spoiled.BlockedStalenessOutsideTheRange:
                    settings.BlockedStalenessThresholdDays = -1;
                    break;
                case Spoiled.ForecastFilterRefused:
                    settings.ForecastFilterRuleSetJson = ARuleSetJson("urgent");
                    forecastFilterRuleServiceMock
                        .Setup(x => x.ValidateRuleSet(It.IsAny<WorkItemRuleSet>(), It.IsAny<WorkTrackingSystemConnection>()))
                        .Returns(false);
                    break;
                case Spoiled.BlockedRuleSetRefused:
                    settings.BlockedRuleSetJson = ARuleSetJson("waiting");
                    blockedItemServiceMock
                        .Setup(x => x.ValidateRuleSet(It.IsAny<WorkItemRuleSet>(), It.IsAny<WorkTrackingSystemOptionsOwner>(), It.IsAny<WorkTrackingSystemConnection>()))
                        .Returns(false);
                    break;
                case Spoiled.ReadyStageRuleRefused:
                    settings.Refinement = new RefinementSettingsDto
                    {
                        StageRules = new StageRulesDto { Ready = new StageRuleDto { Mode = WorkItemRuleSet.ModeOr, Conditions = [ACondition("ready")] } },
                    };
                    forecastFilterRuleServiceMock
                        .Setup(x => x.ValidateRuleSet(It.IsAny<WorkItemRuleSet>(), It.IsAny<WorkTrackingSystemConnection>()))
                        .Returns(false);
                    break;
                case Spoiled.CycleTimeEndingBeforeItStarts:
                    settings.CycleTimeDefinitions = [new CycleTimeDefinitionDto { Name = "Lead", StartState = "Done", EndState = "New" }];
                    break;
                case Spoiled.ParentFieldTheConnectionLacks:
                    settings.ParentOverrideSource = SettingSource.Own;
                    settings.ParentOverrideAdditionalFieldDefinitionId = 9;
                    break;
                case Spoiled.BaselineTooShort:
                    settings.ProcessBehaviourChartBaselineStartDate = TestToday.FrozenNow.UtcDateTime.Date.AddDays(-10);
                    settings.ProcessBehaviourChartBaselineEndDate = TestToday.FrozenNow.UtcDateTime.Date.AddDays(-1);
                    break;
                case Spoiled.RefinementCadenceRefused:
                    settings.Refinement = new RefinementSettingsDto { Cadence = new RefinementCadenceDto { Weekdays = ["Funday"] } };
                    break;
                case Spoiled.StateMappingsRepeatingAName:
                    settings.StateMappings =
                    [
                        new StateMappingDto { Name = "Group A", States = ["Active"] },
                        new StateMappingDto { Name = "Group A", States = ["Done"] },
                    ];
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(spoiled), spoiled, "A setting this table does not know");
            }
        }

        private static string ARuleSetJson(string tag)
            => WorkItemRuleSetJson.Serialize(new WorkItemRuleSet { Mode = WorkItemRuleSet.ModeOr, Conditions = [ACondition(tag)] });

        private static WorkItemRuleCondition ACondition(string tag)
            => new() { FieldKey = "workitem.tags", Operator = "contains", Value = tag };

        private static void ThenTheEditRefusesIt(ActionResult<TeamSettingDto> editAnswer)
            => Assert.That((editAnswer.Result as ObjectResult)?.StatusCode, Is.EqualTo(400),
                "WHAT: the edit does not refuse this Team. WHY: the row compares create with an edit refusal. HOW: spoil a setting the edit refuses.");

        private static void ThenCreateRefusesItInTheWordsOfTheEdit(ActionResult<TeamSettingDto> created, ActionResult<TeamSettingDto> editAnswer, string expectedWords)
        {
            var refusal = created.Result as ObjectResult;
            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusal?.StatusCode, Is.EqualTo(400),
                    "WHAT: create did not answer 400 for a setting the edit refuses. WHY: a Team the edit would refuse must not be stored. HOW: create runs the edit's checks before it stores.");
                Assert.That(ShapeOf(refusal?.Value), Is.EqualTo(ShapeOf((editAnswer.Result as ObjectResult)?.Value)),
                    "WHAT: create refused in other words than the edit. WHY: the user sees one rule, one text. HOW: create answers what the edit's checks answer.");
                Assert.That(WordsOf(refusal?.Value), Is.EqualTo(expectedWords),
                    "WHAT: the refusal text differs from the promised one. WHY: the text is what the user reads. HOW: keep the edit's text unchanged.");
            }
        }

        private static void ThenCreateRefusesIt(ActionResult<TeamSettingDto> created, string expectedWords)
        {
            var refusal = created.Result as ObjectResult;
            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusal?.StatusCode, Is.EqualTo(400),
                    "WHAT: create did not answer 400. WHY: a refused setting must not be stored. HOW: run the checks before the store.");
                Assert.That(WordsOf(refusal?.Value), Is.EqualTo(expectedWords),
                    "WHAT: the refusal text differs from the promised one. WHY: the text is what the user reads. HOW: keep the edit's text unchanged.");
            }
        }

        private static string ShapeOf(object? refusalValue) => $"{refusalValue?.GetType().Name}: {WordsOf(refusalValue)}";

        private static string WordsOf(object? refusalValue)
            => refusalValue switch
            {
                string words => words,
                ProblemDetails problem => problem.Detail ?? string.Empty,
                IEnumerable<string> lines => string.Join(" | ", lines),
                _ => string.Empty,
            };

        private void ThenNoTeamWasCreated()
            => unitLifecycleMock.Verify(x => x.CreateTeam(It.IsAny<Team>(), It.IsAny<CancellationToken>()), Times.Never,
                "WHAT: a refused Team was stored. WHY: a refusal stores nothing. HOW: refuse before the lifecycle creates the Team.");

        private void ThenTheTeamWasCreated(ActionResult<TeamSettingDto> created)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(created.Result, Is.InstanceOf<OkObjectResult>(),
                    "WHAT: create refused or failed on settings the edit accepts. WHY: a valid Team is created as before. HOW: refuse only what the edit refuses.");
                unitLifecycleMock.Verify(x => x.CreateTeam(It.IsAny<Team>(), It.IsAny<CancellationToken>()), Times.Once);
            }
        }
    }
}
