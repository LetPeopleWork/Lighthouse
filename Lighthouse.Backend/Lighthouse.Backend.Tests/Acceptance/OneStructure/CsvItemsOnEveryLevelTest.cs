using Lighthouse.Backend.Modules.Promises;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Adapters.Persistence;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.AzureDevOps;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Csv;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Application.ConnectionHealth;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Modules.WorkItems.Application.Dependencies;
using Lighthouse.Backend.Modules.WorkItems.Application.Refresh;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Domain.Dependencies;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Services.Implementation;
using Lighthouse.Backend.Services.Implementation.BackgroundServices.Update;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Startup;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Services.Interfaces.Update;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Microsoft.TeamFoundation.WorkItemTracking.WebApi;
using Microsoft.TeamFoundation.WorkItemTracking.WebApi.Models;
using Microsoft.VisualStudio.Services.WebApi;
using Moq;
using System.Collections.Concurrent;
using System.Globalization;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Security.Claims;
using System.Text.Json;

namespace Lighthouse.Backend.Tests.Acceptance.OneStructure
{
    /// <summary>
    /// A CSV upload carries items of any level. The installation holds three levels: Squads, Initiatives and Programs.
    /// One CSV connection maps Work Item to the Squads level, Feature to the Initiatives level and Release to the
    /// Programs level. One file holds two Work Items under the Feature Billing, a second Feature, Reporting, under no
    /// Release, and two Releases, the first of which holds Billing. Each unit reads the same file and keeps the rows
    /// of its own level.
    /// </summary>
    [TestFixture]
    public class CsvItemsOnEveryLevelTest
    {
        private const string Connection = "Weekly upload";

        private static readonly LevelId Initiatives = LevelId.Portfolio;

        private static readonly LevelId Programs = LevelId.FromNumber(3);

        private static readonly string Upload = string.Join('\n',
            "ID,Name,State,Type,Started Date,Closed Date,Created Date,Parent Reference Id,Tags",
            "WI-1,Draft the invoice,Done,Work Item,2026-11-02,2026-11-04,2026-11-01,FT-1,",
            "WI-2,Send the reminders,In Progress,Work Item,2026-11-05,,2026-11-01,FT-1,",
            "FT-1,Billing,In Progress,Feature,2026-11-02,,2026-11-01,RL-1,",
            "FT-2,Reporting,To Do,Feature,,,2026-11-01,,",
            "RL-1,Autumn release,In Progress,Release,2026-11-02,,2026-11-01,,",
            "RL-2,Winter release,To Do,Release,,,2026-11-01,,");

        private static readonly string[] TheReleases = ["RL-1", "RL-2"];

        private static readonly string[] TheFeatureOfTheFirstRelease = ["FT-1"];

        private static readonly string[] TheWorkItemsOfTheFeature = ["WI-1", "WI-2"];

        private ServicePortHarness? harness;

        [TearDown]
        public void RemoveTheScenariosDatabase()
        {
            harness?.Dispose();
            harness = null;
        }

        [Test]
        public async Task A_third_level_unit_reads_only_the_rows_of_its_level_and_every_row_rolls_up_what_names_it_as_parent()
        {
            await GivenTheUploadIsLoadedIntoOneUnitOnEachLevelAndRefreshed();

            var rows = await WhenTheItemsOfTheThirdLevelUnitAreListed();
            var releaseChildren = await WhenTheChildrenOfTheItemAreRead("RL-1");
            var featureChildren = await WhenTheChildrenOfTheItemAreRead("FT-1");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    rows.Select(row => row.ReferenceId).Order().ToList(),
                    Is.EqualTo(TheReleases),
                    "WHAT: the third level unit holds other items than the two Releases of the file. WHY: a CSV unit keeps the rows whose type its level maps, on every level, and no rows of another level. HOW: read the rows of the level's mapped type for a unit on any level.");
                Assert.That(
                    releaseChildren.Select(child => child.ReferenceId).ToList(),
                    Is.EqualTo(TheFeatureOfTheFirstRelease),
                    "WHAT: the Release RL-1 does not list the Feature that names it through Parent Reference Id. WHY: the items of the level below roll up into the row their Parent Reference Id names. HOW: join the items below to the row by its reference on every level.");
                Assert.That(
                    featureChildren.Select(child => child.ReferenceId).Order().ToList(),
                    Is.EqualTo(TheWorkItemsOfTheFeature),
                    "WHAT: the Feature below the Release does not carry the Work Items of the Squad level that name it. WHY: the roll-up reaches the Squad level from any level above. HOW: join the Work Items to the Feature by its reference.");
            }
        }

        // --- Given ---

        private async Task GivenTheUploadIsLoadedIntoOneUnitOnEachLevelAndRefreshed()
        {
            var queue = new QueueThatRunsAtOnce();
            harness = new ServicePortHarness(services => Register(services, queue));
            queue.RunIn(harness.NewScope);

            using (var starting = harness.NewScope())
            {
                await starting.ServiceProvider.GetRequiredService<TerminologySeeder>().Seed();
                foreach (var seeder in starting.ServiceProvider.GetServices<ISeeder>())
                {
                    await seeder.Seed();
                }
            }

            using (var scope = harness.NewScope())
            {
                var outcome = await scope.ServiceProvider.GetRequiredService<ILevelAdministration>().AddLevelOnTop(new LevelNames("Program", "Programs", "Release", "Releases"));
                Assert.That(outcome, Is.InstanceOf<LevelWriteOutcome.Done>(), $"the third level must be added before the scenario's steps; the add answered {outcome}");
            }

            using (var scope = harness.NewScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                var connection = new WorkTrackingSystemFactory(Microsoft.Extensions.Logging.Abstractions.NullLogger<WorkTrackingSystemFactory>.Instance)
                    .CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.Csv);
                connection.Name = Connection;
                connection.Options.Single(option => option.Key == CsvWorkTrackingOptionNames.DateTimeFormat).Value = "yyyy-MM-dd";
                context.WorkTrackingSystemConnections.Add(connection);
                context.SaveChanges();

                await scope.ServiceProvider.GetRequiredService<IConnectionMappingStore>().Save(
                    ConnectionMapping.From(connection.Id, new Dictionary<LevelId, IReadOnlyList<string>>
                    {
                        [LevelId.Team] = ["Work Item"],
                        [Initiatives] = ["Feature"],
                        [Programs] = ["Release"],
                    }),
                    CancellationToken.None);

                context.Teams.Add(new Team
                {
                    Name = "Atlas",
                    WorkTrackingSystemConnectionId = connection.Id,
                    DataRetrievalValue = Upload,
                    WorkItemTypes = ["Work Item"],
                    ToDoStates = ["To Do"],
                    DoingStates = ["In Progress"],
                    DoneStates = ["Done"],
                    ThroughputHistory = 30,
                });
                context.Portfolios.Add(AUpperUnit(null, "Billing line", connection.Id, "Feature"));
                context.Portfolios.Add(AUpperUnit(Programs, "Roadmap", connection.Id, "Release"));
                context.SaveChanges();
            }

            Refresh(UnitId.ForTeam(UnitNumber(context => context.Teams.Single(team => team.Name == "Atlas").Id)));
            Refresh(UnitId.ForPortfolio(UnitNumber(context => context.Portfolios.Single(unit => unit.Name == "Billing line").Id)));
            Refresh(UnitId.ForPortfolio(UnitNumber(context => context.Portfolios.Single(unit => unit.Name == "Roadmap").Id)));
        }

        // --- When ---

        private async Task<List<FeatureListRowDto>> WhenTheItemsOfTheThirdLevelUnitAreListed()
        {
            using var scope = harness!.NewScope();
            var unitId = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Portfolios.Single(unit => unit.Name == "Roadmap").Id;
            var answer = await TheUnitService(scope.ServiceProvider).Items(Programs.ToNumber(), unitId);

            return [.. ((FeatureListDto)((OkObjectResult)answer.Result!).Value!).Features];
        }

        private async Task<IReadOnlyList<WorkItemDto>> WhenTheChildrenOfTheItemAreRead(string reference)
        {
            using var scope = harness!.NewScope();
            var services = scope.ServiceProvider;
            var itemId = services.GetRequiredService<LighthouseAppContext>().Features.Single(item => item.ReferenceId == reference).Id;
            var details = BuiltAsTheHostBuildsIt<FeaturesController>(services);
            details.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal() } };

            var answer = await details.GetFeatureWorkItems(itemId);

            return ((ItemChildrenDto)((OkObjectResult)answer.Result!).Value!).Items;
        }

        // --- Fixture builders ---

        private static Portfolio AUpperUnit(LevelId? level, string name, int connection, string type)
        {
            var unit = new Portfolio
            {
                Name = name,
                WorkTrackingSystemConnectionId = connection,
                DataRetrievalValue = Upload,
                WorkItemTypes = [type],
                ToDoStates = ["To Do"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
            };
            if (level is { } place)
            {
                unit.PlaceOnUpperLevel(place);
            }

            return unit;
        }

        private int UnitNumber(Func<LighthouseAppContext, int> find)
        {
            using var scope = harness!.NewScope();
            return find(scope.ServiceProvider.GetRequiredService<LighthouseAppContext>());
        }

        private void Refresh(UnitId unit)
        {
            using var scope = harness!.NewScope();
            scope.ServiceProvider.GetRequiredService<IUnitRefresh>().TriggerUpdate(unit);
        }

        // --- The installation as the product composes it ---

        private static void Register(IServiceCollection services, QueueThatRunsAtOnce queue)
        {
            UnitServicesAsTheProductBuildsThem.Register(services, [], queue, new UnitEventsSeen(), new ForecastsAskedFor());

            services.AddWorkItems();
            services.AddForecasting();
            services.AddPromises();
            services.AddLeafCapacity();
            services.AddDefaultSizeGuess();
            services.AddForecastFingerprint();
            UpgradeFixture.RegisterTheForecastingInstallation(services, new DateOnly(2026, 12, 1));
            services.AddScoped(_ => PortDoubles.PremiumLicence());
            services.AddScoped<IUnitDirectory, UnitDirectory>();
            services.AddScoped<IRuleEvaluator<Feature>, RuleEvaluator<Feature>>();
            services.AddScoped<IRuleFieldProvider<Feature>, FeatureFieldProvider>();
            services.AddScoped(_ => TheReadersRights());
            services.AddScoped(_ => NoItemHasAPlace());
            services.AddScoped(_ => EveryMoveIsAllowed());
            services.AddSingleton<IUpdateStatusStore>(provider => new InProcessUpdateStatusStore(new ConcurrentDictionary<UpdateKey, UpdateStatus>(), provider.GetRequiredService<ILighthouseClock>()));
            services.AddScoped(_ => new Mock<IOAuthCredentialReader>().Object);
            services.AddScoped(_ => new Mock<IConnectionHealthService>().Object);
            services.AddSingleton<TeamUpdater>();
            services.AddSingleton<UpperUnitUpdater>();
        }

        // The unit service of the product, its endpoints built from what the container holds; what a read does not use is a double.
        private static UnitController TheUnitService(IServiceProvider services)
            => new(
                null!,
                BuiltAsTheHostBuildsIt<UpperUnitEndpoints>(services),
                services.GetRequiredService<IUnitReader>(),
                new SettingBodies(Options.Create(new JsonOptions())),
                TheFeatureListService(services),
                ActivatorUtilities.CreateInstance<FeatureListRows>(services))
            {
                ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal() } },
            };

        private static T BuiltAsTheHostBuildsIt<T>(IServiceProvider services)
        {
            var constructor = typeof(T).GetConstructors().Single();
            var arguments = constructor.GetParameters()
                .Select(parameter => WhatTheContainerBuilds(services, parameter.ParameterType) ?? ADoubleOf(parameter.ParameterType, services))
                .ToArray();

            return (T)constructor.Invoke(arguments);
        }

        // A service the installation registers without all it needs is one a read does not use, so it becomes a double too.
        private static object? WhatTheContainerBuilds(IServiceProvider services, Type type)
        {
            try
            {
                return services.GetService(type);
            }
            catch (InvalidOperationException)
            {
                return null;
            }
        }

        private static object ADoubleOf(Type type, IServiceProvider services)
            => type.IsInterface || type.IsAbstract
                ? ((Mock)Activator.CreateInstance(typeof(Mock<>).MakeGenericType(type))!).Object
                : ActivatorUtilities.CreateInstance(services, type);

        private static FeatureListService TheFeatureListService(IServiceProvider services)
        {
            var listReader = services.GetRequiredService<IFeatureListReader>();
            var rights = services.GetRequiredService<IRbacAdministrationService>();
            var decision = new DependencyDecision(new DependencyHonourPolicy(), Mock.Of<ILicenseService>(licence => licence.CanUsePremiumFeatures()));
            var units = services.GetRequiredService<IUnitReader>();
            var metrics = new Mock<ITeamMetricsService>();
            metrics.Setup(service => service.GetInProgressFeatureReferences(It.IsAny<Team>(), It.IsAny<DateTime>())).Returns([]);

            return ActivatorUtilities.CreateInstance<FeatureListService>(
                services,
                listReader,
                rights,
                NoItemHasAPlace(),
                EveryMoveIsAllowed(),
                new FeatureDependencyRendering(listReader, rights, decision, services.GetRequiredService<IItemForecastReader>()),
                new FeatureListActiveWork(metrics.Object, rights, services.GetRequiredService<ILighthouseClock>(), units),
                new FeatureListOwners(units));
        }

        private static IFeaturePositionMap NoItemHasAPlace()
        {
            var positions = new Mock<IFeaturePositionMap>();
            positions.Setup(map => map.GetAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new Dictionary<int, int>());
            return positions.Object;
        }

        private static IFeatureMoveAuthorization EveryMoveIsAllowed()
        {
            var moves = new Mock<IFeatureMoveAuthorization>();
            moves.Setup(authorization => authorization.GetVerdictsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IReadOnlyCollection<Feature>>(), It.IsAny<ISet<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IReadOnlyCollection<Feature> requested, ISet<int> _, CancellationToken _) => requested.ToDictionary(feature => feature.Id, _ => FeatureMoveVerdict.Allowed));
            return moves.Object;
        }

        private static IRbacAdministrationService TheReadersRights()
        {
            var rights = new Mock<IRbacAdministrationService>();
            rights.Setup(service => service.GetReadableTeamIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IEnumerable<int> ids, CancellationToken _) => (IReadOnlyList<int>)[.. ids]);
            rights.Setup(service => service.GetReadableUpperUnitIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IEnumerable<int> ids, CancellationToken _) => (IReadOnlyList<int>)[.. ids]);
            return rights.Object;
        }
    }
}
