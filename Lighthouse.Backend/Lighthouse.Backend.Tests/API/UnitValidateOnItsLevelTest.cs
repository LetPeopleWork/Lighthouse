using System.Text.Json;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Validation;
using Lighthouse.Backend.Models.WorkItemRules;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Moq;

namespace Lighthouse.Backend.Tests.API
{
    /// <summary>
    /// The check a unit form runs before it saves reads the item types the connection lists for the level the unit is
    /// created on, as the save does. Azure DevOps lists Epic for the second level and Initiatives for the third.
    /// </summary>
    public class UnitValidateOnItsLevelTest
    {
        private const int AzureDevOpsId = 7;

        private const string ConnectionName = "dev.azure.com/letpeoplework";

        private static readonly LevelId ThirdLevel = LevelId.FromNumber(3);

        private static readonly JsonSerializerOptions AsTheFormSendsIt = new(JsonSerializerDefaults.Web);

        private UnitsController units = null!;

        private PortfoliosController portfolios = null!;

        [SetUp]
        public void SetUp()
        {
            var connection = new WorkTrackingSystemConnection { Id = AzureDevOpsId, Name = ConnectionName, WorkTrackingSystem = WorkTrackingSystems.AzureDevOps };
            var connections = new Mock<IConnectionReader>();
            connections.Setup(reader => reader.Find(AzureDevOpsId)).Returns(connection);
            connections.Setup(reader => reader.All()).Returns([connection]);

            var mapping = ConnectionMapping.From(AzureDevOpsId, new Dictionary<LevelId, IReadOnlyList<string>>
            {
                [LevelId.Team] = ["User Story"],
                [LevelId.Portfolio] = ["Epic"],
                [ThirdLevel] = ["Initiatives"],
            });
            var mappings = new Mock<IConnectionMappingStore>();
            mappings.Setup(store => store.Peek(AzureDevOpsId, It.IsAny<CancellationToken>())).ReturnsAsync(mapping);

            var tracker = new Mock<IWorkTrackingConnector>();
            tracker.Setup(connector => connector.ValidatePortfolioSettings(It.IsAny<PortfolioOnItsConnection>())).ReturnsAsync(ConnectionValidationResult.Success());
            var trackers = new Mock<IWorkTrackingConnectorFactory>();
            trackers.Setup(factory => factory.GetWorkTrackingConnector(WorkTrackingSystems.AzureDevOps)).Returns(tracker.Object);

            var blockedItems = new Mock<IBlockedItemService>();
            blockedItems.Setup(service => service.ValidateRuleSet(It.IsAny<WorkItemRuleSet>(), It.IsAny<Unit>(), It.IsAny<WorkTrackingSystemConnection>())).Returns(true);

            var services = new ServiceCollection();
            services.AddSingleton(connections.Object);
            services.AddSingleton(trackers.Object);
            services.AddSingleton(blockedItems.Object);
            services.AddSingleton<IUnitItemTypes>(new UnitItemTypes(mappings.Object, connections.Object, Mock.Of<IOrganisationStructureStore>()));
            services.AddSingleton(Mock.Of<IUnitReader>());
            services.AddSingleton(Mock.Of<IUnitRefresh>());
            services.AddSingleton(Mock.Of<IUnitLifecycle>());
            services.AddSingleton(Mock.Of<IPortfolioRepository>());
            services.AddSingleton(Mock.Of<IDefaultSizeGuessStore>());
            services.AddSingleton(Mock.Of<IRbacAdministrationService>());
            services.AddSingleton(Mock.Of<IForecastInputFingerprintStore>());
            services.AddSingleton(Mock.Of<ITerminologyService>());
            services.AddSingleton(FeatureOrderingTestHelper.FollowingTheTracker());
            services.AddSingleton<ILighthouseClock>(new FakeLighthouseClock(TestToday.FrozenNow));
            services.AddSingleton<IFeatureListReader>(new FeaturesHeldByTheUpperUnits(_ => []));
            services.AddSingleton(Mock.Of<Lighthouse.Backend.Modules.Forecasting.Contracts.IUpperItemOutlookReader>());
            services.AddSingleton<OwnerSettingRefusals>();

            using var provider = services.BuildServiceProvider();
            var upper = ActivatorUtilities.CreateInstance<UpperUnitCollectionEndpoints>(provider, OpenToTheReader.EveryUnitOf(provider));
            units = new UnitsController(null!, upper, new SettingBodies(Options.Create(new JsonOptions()))).AnsweringWithProblemDetails();
            portfolios = new PortfoliosController(new UnitsController(null!, upper, new SettingBodies(Options.Create(new JsonOptions())))).AnsweringWithProblemDetails();
        }

        [Test]
        public async Task A_unit_on_the_third_level_asking_for_a_type_the_connection_lists_for_that_level_is_accepted()
        {
            var answer = await units.Validate(ThirdLevel.ToNumber(), AUnitAskingFor("Initiatives"), CancellationToken.None);

            Assert.That(answer, Is.InstanceOf<OkObjectResult>(),
                $"WHAT: checking a unit on level 3 that asks for Initiatives answered {Described(answer)}. WHY: the connection lists Initiatives for level 3, "
                + "and the save of that unit accepts it, so the check before the save must too. HOW: put the unit on the level of the address before its types are checked.");
        }

        [Test]
        public async Task A_unit_on_the_third_level_asking_for_a_type_the_connection_lists_only_for_the_second_level_is_refused()
        {
            var answer = await units.Validate(ThirdLevel.ToNumber(), AUnitAskingFor("Epic"), CancellationToken.None);

            ThenTheTypeIsRefused(answer, "Epic");
        }

        [Test]
        public async Task The_old_Portfolio_check_still_reads_the_types_of_the_second_level()
        {
            var answer = await portfolios.ValidatePortfolioSettings(ASetting("Initiatives"), CancellationToken.None);

            ThenTheTypeIsRefused(answer.Result, "Initiatives");
        }

        private static void ThenTheTypeIsRefused(IActionResult? answer, string type)
        {
            using var _ = Assert.EnterMultipleScope();
            Assert.That((answer as ObjectResult)?.StatusCode, Is.EqualTo(400), $"WHAT: checking a unit asking for {type} answered {Described(answer)}. WHY: the "
                + $"connection does not list {type} for that unit's level. HOW: check the types against the level the unit is created on.");
            Assert.That((answer as ActionResult).TheProblem()?.Extensions["code"], Is.EqualTo(UnitRefusals.PortfolioItemTypeNotOnLevel));
        }

        private static string Described(IActionResult? answer)
            => answer is ObjectResult objectResult ? $"{objectResult.StatusCode}: {(objectResult.Value as ProblemDetails)?.Detail}" : answer?.GetType().Name ?? "nothing";

        private static PortfolioSettingDto ASetting(string type)
            => new()
            {
                Name = "Strategy",
                WorkTrackingSystemConnectionId = AzureDevOpsId,
                WorkItemTypes = [type],
                DataRetrievalValue = "[System.TeamProject] = 'Lighthouse Demo'",
                DoneItemsCutoffDays = 180,
                ToDoStates = ["New"],
                DoingStates = ["Active"],
                DoneStates = ["Closed"],
            };

        private static JsonElement AUnitAskingFor(string type)
            => JsonSerializer.SerializeToElement(ASetting(type), AsTheFormSendsIt);
    }
}
