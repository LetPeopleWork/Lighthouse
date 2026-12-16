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
    public class PortfolioCreateChecksSettingsTest
    {
        private const string StalenessText = "Staleness threshold must be between 0 and 365 days.";

        private const string BlockedStalenessText = "Blocked staleness threshold must be between 0 and 365 days.";

        private const string BlockedRuleSetText = "Blocked rule set is invalid: unknown field key, unsupported operator, value exceeds maximum length, or rule count exceeds the allowed maximum.";

        private const int StoredConnectionId = 1;

        private const int UnknownConnectionId = 99;

        public enum Spoiled
        {
            StalenessOutsideTheRange,
            BlockedStalenessOutsideTheRange,
            BlockedRuleSetRefused,
            StateMappingsRepeatingAName,
            ParentFieldTheConnectionLacks,
            BaselineTooShort,
        }

        private Mock<IUnitReader> unitReaderMock = null!;
        private Mock<IConnectionReader> connectionReaderMock = null!;
        private Mock<IUnitLifecycle> unitLifecycleMock = null!;
        private Mock<IBlockedItemService> blockedItemServiceMock = null!;
        private PortfoliosController newPortfolios = null!;
        private PortfolioController storedPortfolios = null!;

        [SetUp]
        public void Setup()
        {
            var connection = new WorkTrackingSystemConnection { Id = StoredConnectionId };

            unitReaderMock = new Mock<IUnitReader>();
            unitReaderMock.Setup(x => x.AllPortfolios()).Returns([]);
            unitReaderMock.Setup(x => x.FindUpperUnit(1)).Returns(new Portfolio { Id = 1, DoneItemsCutoffDays = 180, WorkTrackingSystemConnectionId = StoredConnectionId });
            connectionReaderMock = new Mock<IConnectionReader>();
            connectionReaderMock.Setup(x => x.All()).Returns([]);
            connectionReaderMock.Setup(x => x.Find(StoredConnectionId)).Returns(connection);
            unitLifecycleMock = new Mock<IUnitLifecycle>();
            unitLifecycleMock
                .Setup(x => x.CreateUpperUnit(LevelId.Portfolio, It.IsAny<Unit>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((LevelId _, Unit upperUnit, CancellationToken _) => new UnitSaveOutcome.UnitSaved(UnitId.ForPortfolio(upperUnit.Id)));
            blockedItemServiceMock = new Mock<IBlockedItemService>();
            blockedItemServiceMock
                .Setup(x => x.ValidateRuleSet(It.IsAny<WorkItemRuleSet>(), It.IsAny<Unit>(), It.IsAny<WorkTrackingSystemConnection>()))
                .Returns(true);

            var services = new ServiceCollection();
            services.AddSingleton(unitReaderMock.Object);
            services.AddSingleton(connectionReaderMock.Object);
            services.AddSingleton(unitLifecycleMock.Object);
            services.AddSingleton(blockedItemServiceMock.Object);
            services.AddSingleton(FeatureOrderingTestHelper.FollowingTheTracker());
            services.AddSingleton(Mock.Of<IUnitStore>());
            services.AddSingleton(Mock.Of<IUnitSettings>());
            services.AddSingleton(Mock.Of<IUnitRefresh>());
            services.AddSingleton(Mock.Of<IUnitItemTypes>());
            services.AddSingleton(Mock.Of<IPortfolioRepository>());
            services.AddSingleton(Mock.Of<Lighthouse.Backend.Modules.WorkItems.Contracts.IFeatureWorkReader>());
            services.AddSingleton<Lighthouse.Backend.Modules.Refinement.Application.IRefinementSettingsStore>(new Lighthouse.Backend.Tests.TestDoubles.RefinementSettingsHeldInMemory());
            services.AddSingleton(Mock.Of<IFeatureRepository>());
            services.AddSingleton(Mock.Of<Lighthouse.Backend.Modules.WorkItems.Contracts.IUpperUnitStartsOver>());
            services.AddSingleton(Mock.Of<IDefaultSizeGuessStore>());
            services.AddSingleton(Mock.Of<IWorkTrackingConnectorFactory>());
            services.AddSingleton(Mock.Of<IRbacAdministrationService>());
            services.AddSingleton(Mock.Of<IForecastInputFingerprintStore>());
            services.AddSingleton(Mock.Of<ITerminologyService>());
            services.AddSingleton<ILighthouseClock>(new FakeLighthouseClock(TestToday.FrozenNow));
            services.AddSingleton<IFeatureListReader>(new FeaturesHeldByTheUpperUnits(_ => []));
            services.AddSingleton<OwnerSettingRefusals>();

            using var provider = services.BuildServiceProvider();
            newPortfolios = UnitControllers.Of<PortfoliosController>(provider).AnsweringWithProblemDetails();
            storedPortfolios = UnitControllers.Of<PortfolioController>(provider).AnsweringWithProblemDetails();
        }

        [Test]
        public async Task RefuseANewPortfolioInTheWordsOfTheEdit_WhenItsBlockedRuleSetIsOneTheEditRefuses()
        {
            var editAnswer = await storedPortfolios.UpdatePortfolio(1, APortfolioWith(Spoiled.BlockedRuleSetRefused));

            var created = await newPortfolios.CreatePortfolio(APortfolioWith(Spoiled.BlockedRuleSetRefused));

            ThenTheEditRefusesIt(editAnswer);
            ThenCreateRefusesItInTheWordsOfTheEdit(created, editAnswer, BlockedRuleSetText);
            ThenNoPortfolioWasCreated();
        }

        [TestCase(-1, 0, StalenessText)]
        [TestCase(366, 0, StalenessText)]
        [TestCase(0, -1, BlockedStalenessText)]
        [TestCase(0, 366, BlockedStalenessText)]
        public async Task RefuseANewPortfolioInTheWordsOfTheEdit_WhenAStalenessThresholdIsOutsideZeroTo365Days(int staleness, int blockedStaleness, string expectedWords)
        {
            var editAnswer = await AnsweredThroughTheRefusalFilter(() => storedPortfolios.UpdatePortfolio(1, APortfolioWithStaleness(staleness, blockedStaleness)));

            var created = await AnsweredThroughTheRefusalFilter(() => newPortfolios.CreatePortfolio(APortfolioWithStaleness(staleness, blockedStaleness)));

            ThenTheEditRefusesIt(editAnswer);
            ThenCreateRefusesItInTheWordsOfTheEdit(created, editAnswer, expectedWords);
            ThenNoPortfolioWasCreated();
        }

        [TestCase(new[] { Spoiled.StalenessOutsideTheRange, Spoiled.BlockedStalenessOutsideTheRange }, StalenessText)]
        [TestCase(new[] { Spoiled.StalenessOutsideTheRange, Spoiled.BlockedRuleSetRefused }, StalenessText)]
        [TestCase(new[] { Spoiled.BlockedStalenessOutsideTheRange, Spoiled.BlockedRuleSetRefused }, BlockedStalenessText)]
        [TestCase(new[] { Spoiled.BlockedRuleSetRefused, Spoiled.ParentFieldTheConnectionLacks }, BlockedRuleSetText)]
        [TestCase(new[] { Spoiled.StalenessOutsideTheRange, Spoiled.ParentFieldTheConnectionLacks }, StalenessText)]
        [TestCase(new[] { Spoiled.BaselineTooShort, Spoiled.StalenessOutsideTheRange }, "Baseline must be at least 14 days. Current: 9 days.")]
        [TestCase(new[] { Spoiled.StateMappingsRepeatingAName, Spoiled.BaselineTooShort }, "Baseline must be at least 14 days. Current: 9 days.")]
        [TestCase(new[] { Spoiled.StateMappingsRepeatingAName, Spoiled.StalenessOutsideTheRange }, "Duplicate state mapping name 'Group A'.")]
        public async Task AnswerTheFirstRefusalOfTheEditsOrder_WhenSeveralSettingsAreRefused(Spoiled[] spoiled, string expectedWords)
        {
            var editAnswer = await AnsweredThroughTheRefusalFilter(() => storedPortfolios.UpdatePortfolio(1, APortfolioWith(spoiled)));

            var created = await AnsweredThroughTheRefusalFilter(() => newPortfolios.CreatePortfolio(APortfolioWith(spoiled)));

            ThenTheEditRefusesIt(editAnswer);
            ThenCreateRefusesItInTheWordsOfTheEdit(created, editAnswer, expectedWords);
            ThenNoPortfolioWasCreated();
        }

        [TestCase(0, 365)]
        [TestCase(365, 0)]
        public async Task CreateThePortfolio_WhenAStalenessThresholdIsAtAnEndOfTheRange(int staleness, int blockedStaleness)
        {
            var created = await newPortfolios.CreatePortfolio(APortfolioWithStaleness(staleness, blockedStaleness));

            ThenThePortfolioWasCreated(created);
        }

        [Test]
        public async Task CreateThePortfolio_WhenItsBlockedRuleSetIsOneTheBlockedServiceAccepts()
        {
            var settings = APortfolioToCreate();
            settings.BlockedRuleSetJson = ARuleSetJson("waiting");

            var created = await newPortfolios.CreatePortfolio(settings);

            ThenThePortfolioWasCreated(created);
        }

        [Test]
        public async Task CreateThePortfolio_WhenItsConnectionIsNotStoredAndItOwnsAFieldNoStoredConnectionHolds()
        {
            var settings = APortfolioToCreate(UnknownConnectionId);
            settings.ParentOverrideSource = SettingSource.Own;
            settings.ParentOverrideAdditionalFieldDefinitionId = 5;

            var created = await newPortfolios.CreatePortfolio(settings);

            ThenThePortfolioWasCreated(created);
        }

        [Test]
        public async Task RefuseANewPortfolioWithoutFailing_WhenItsConnectionIsNotStoredAndItsBlockedRuleSetIsRefused()
        {
            var settings = APortfolioToCreate(UnknownConnectionId);
            Spoil(settings, Spoiled.BlockedRuleSetRefused);

            var created = await newPortfolios.CreatePortfolio(settings);

            ThenCreateRefusesIt(created, BlockedRuleSetText);
            ThenNoPortfolioWasCreated();
        }

        private PortfolioSettingDto APortfolioWith(params Spoiled[] spoiled)
        {
            var settings = APortfolioToCreate();
            foreach (var each in spoiled)
            {
                Spoil(settings, each);
            }

            return settings;
        }

        private static PortfolioSettingDto APortfolioWithStaleness(int staleness, int blockedStaleness)
        {
            var settings = APortfolioToCreate();
            settings.StalenessThresholdDays = staleness;
            settings.BlockedStalenessThresholdDays = blockedStaleness;
            return settings;
        }

        private static PortfolioSettingDto APortfolioToCreate(int connectionId = StoredConnectionId)
            => new()
            {
                Name = "Releases",
                WorkTrackingSystemConnectionId = connectionId,
                DoneItemsCutoffDays = 180,
                ToDoStates = ["New"],
                DoingStates = ["Active"],
                DoneStates = ["Done"],
            };

        private void Spoil(PortfolioSettingDto settings, Spoiled spoiled)
        {
            switch (spoiled)
            {
                case Spoiled.StalenessOutsideTheRange:
                    settings.StalenessThresholdDays = 400;
                    break;
                case Spoiled.BlockedStalenessOutsideTheRange:
                    settings.BlockedStalenessThresholdDays = -1;
                    break;
                case Spoiled.BlockedRuleSetRefused:
                    settings.BlockedRuleSetJson = ARuleSetJson("waiting");
                    blockedItemServiceMock
                        .Setup(x => x.ValidateRuleSet(It.IsAny<WorkItemRuleSet>(), It.IsAny<Unit>(), It.IsAny<WorkTrackingSystemConnection>()))
                        .Returns(false);
                    break;
                case Spoiled.ParentFieldTheConnectionLacks:
                    settings.ParentOverrideSource = SettingSource.Own;
                    settings.ParentOverrideAdditionalFieldDefinitionId = 9;
                    break;
                case Spoiled.BaselineTooShort:
                    settings.ProcessBehaviourChartBaselineStartDate = TestToday.FrozenNow.UtcDateTime.Date.AddDays(-10);
                    settings.ProcessBehaviourChartBaselineEndDate = TestToday.FrozenNow.UtcDateTime.Date.AddDays(-1);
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
            => WorkItemRuleSetJson.Serialize(new WorkItemRuleSet
            {
                Mode = WorkItemRuleSet.ModeOr,
                Conditions = [new WorkItemRuleCondition { FieldKey = "workitem.tags", Operator = "contains", Value = tag }],
            });

        private static void ThenTheEditRefusesIt(ActionResult<PortfolioSettingDto> editAnswer)
            => Assert.That((editAnswer.Result as ObjectResult)?.StatusCode, Is.EqualTo(400),
                "WHAT: the edit does not refuse this Portfolio. WHY: the row compares create with an edit refusal. HOW: spoil a setting the edit refuses.");

        private static void ThenCreateRefusesItInTheWordsOfTheEdit(ActionResult<PortfolioSettingDto> created, ActionResult<PortfolioSettingDto> editAnswer, string expectedWords)
        {
            var refusal = created.Result as ObjectResult;
            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusal?.StatusCode, Is.EqualTo(400),
                    "WHAT: create did not answer 400 for a setting the edit refuses. WHY: a Portfolio the edit would refuse must not be stored. HOW: create runs the edit's checks before it stores.");
                Assert.That(ShapeOf(refusal?.Value), Is.EqualTo(ShapeOf((editAnswer.Result as ObjectResult)?.Value)),
                    "WHAT: create refused in other words than the edit. WHY: the user sees one rule, one text. HOW: create answers what the edit's checks answer.");
                Assert.That(WordsOf(refusal?.Value), Is.EqualTo(expectedWords),
                    "WHAT: the refusal text differs from the promised one. WHY: the text is what the user reads. HOW: keep the edit's text unchanged.");
            }
        }

        private static void ThenCreateRefusesIt(ActionResult<PortfolioSettingDto> created, string expectedWords)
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

        private void ThenNoPortfolioWasCreated()
            => unitLifecycleMock.Verify(x => x.CreateUpperUnit(LevelId.Portfolio, It.IsAny<Unit>(), It.IsAny<CancellationToken>()), Times.Never,
                "WHAT: a refused Portfolio was stored. WHY: a refusal stores nothing. HOW: refuse before the lifecycle creates the Portfolio.");

        private void ThenThePortfolioWasCreated(ActionResult<PortfolioSettingDto> created)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(created.Result, Is.InstanceOf<OkObjectResult>(),
                    "WHAT: create refused or failed on settings the edit accepts. WHY: a valid Portfolio is created as before. HOW: refuse only what the edit refuses.");
                unitLifecycleMock.Verify(x => x.CreateUpperUnit(LevelId.Portfolio, It.IsAny<Unit>(), It.IsAny<CancellationToken>()), Times.Once);
            }
        }
    }
}
