using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Dependencies;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Licensing;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup;
using Lighthouse.Backend.Modules.Refinement;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Services.Implementation;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using Moq;
using Serilog;
using Serilog.Extensions.Logging;

namespace Lighthouse.Backend.Tests.Acceptance.FastWithManyFeatures
{
    /// <summary>
    /// What the Features tab reads, asked of the Features list and the leaf unit metrics of the product with no web
    /// host, over a database of the scenario's own. What the database hands back is counted by type, so "this read no
    /// longer loads every forecast of the instance" is an assertion that holds however the reads are rewritten; the
    /// approved bodies hold the answers, withheld blockers included, to what they are today.
    ///
    /// Northwind Platform holds Checkout redesign, Search revamp and Legacy cleanup (done); Northwind Payments holds
    /// Payment provider switch and Refunds; Northwind Strategy holds Platform 2027, the parent of Checkout redesign;
    /// Northwind Archive holds twenty older Features that stand for the rest of a large instance. Atlas and Cobalt work on
    /// Checkout redesign, Borealis on Payment provider switch, and Checkout redesign waits on Payment provider switch.
    /// </summary>
    [TestFixture]
    public class FeaturesListReadsTest
    {
        private static readonly DateTimeOffset Now = new(2026, 10, 24, 9, 0, 0, TimeSpan.Zero);

        private const string ApprovedBodiesFolder = "Acceptance/FastWithManyFeatures/Approved";

        private const string AConcurrencyToken = "concurrencyToken";

        private const int HistogramRowsOfACompletionForecast = 3;

        private const int HistogramRowsOfAStartForecast = 2;

        private const int TotalItemsOfEveryFeature = 8;

        private const int ItemsLeftOnAnOpenFeature = 5;

        private const int FeaturesInTheArchive = 20;

        private const int TeamsOnCheckoutRedesign = 2;

        private const int TeamsOnSearchRevamp = 1;

        private const string CheckoutRedesign = "NW-1";
        private const string SearchRevamp = "NW-2";
        private const string LegacyCleanup = "NW-3";
        private const string PaymentProviderSwitch = "NP-1";
        private const string Refunds = "NP-2";
        private const string Platform2027 = "ST-1";

        private const string CheckoutRedesignsName = "Checkout redesign";

        private const string AnOlderCopyOfCheckoutRedesign = "Checkout redesign, an older copy";

        private const string InProgress = "In Progress";
        private const string Done = "Done";

        private static readonly JsonSerializerOptions AsTheControllersWriteIt = new(JsonSerializerDefaults.Web) { Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() } };

        private static readonly Dictionary<int, int> ACompletionHistogram = new() { [10] = 30, [20] = 40, [30] = 30 };

        private static readonly Dictionary<int, int> AStartHistogram = new() { [2] = 60, [6] = 40 };

        private static readonly string[] TheTwoOpenFeaturesOfNorthwindPlatform = [CheckoutRedesignsName, "Search revamp"];

        private static readonly string[] OnlyCheckoutRedesign = [CheckoutRedesignsName];

        private readonly CapturedLogMessages capturedLogs = new();

        private readonly CapturedMaterialisations materialised = new();

        private readonly HashSet<int> upperUnitsTheReaderMayNotRead = [];

        private ServicePortHarness harness = null!;

        private int nextOrder;

        public enum WhatIsRead
        {
            TheFeaturesOfNorthwindPlatform,
            TheParentsOfNorthwindPlatform,
            WhatAtlasWorksOn,
        }

        [SetUp]
        public void GiveTheScenarioItsOwnDatabase()
        {
            nextOrder = 0;
            upperUnitsTheReaderMayNotRead.Clear();
            capturedLogs.Clear();
            harness = new ServicePortHarness(RegisterWhatTheFeaturesTabReads);
        }

        [TearDown]
        public void RemoveTheScenariosDatabase() => harness.Dispose();

        [TestCase(WhatIsRead.TheFeaturesOfNorthwindPlatform, "features-by-id-northwind-platform")]
        [TestCase(WhatIsRead.TheParentsOfNorthwindPlatform, "features-by-reference-parents")]
        [TestCase(WhatIsRead.WhatAtlasWorksOn, "features-in-progress-atlas")]
        public async Task Every_row_dependency_and_Team_the_Features_tab_reads_is_exactly_as_before(WhatIsRead whatIsRead, string approvedName)
        {
            var northwind = GivenTheNorthwindInstance();

            var answer = await WhenRead(whatIsRead, northwind);

            ApprovedBodies.Verify(JsonSerializer.Serialize(answer, answer.GetType(), AsTheControllersWriteIt), ApprovedBodiesFolder, $"slice03-{approvedName}", AConcurrencyToken);
        }

        /// <summary>
        /// A row leaves out the forecasts per leaf unit, which the grid never reads, and the level, which a reader of one unit's
        /// list already knows.
        /// </summary>
        [Test]
        public async Task Every_row_of_the_list_reads_exactly_as_the_same_Feature_read_on_its_own()
        {
            var northwind = GivenTheNorthwindInstance();

            var rows = await WhenTheListIsRead(northwind.Platform);
            var alone = await WhenTheFeaturesAreReadById(CheckoutRedesign, SearchRevamp, LegacyCleanup);

            Assert.That(ByReference(rows), Is.EqualTo(ByReference(alone, "teamForecasts", "level")));
        }

        [Test]
        public async Task Northwind_Platforms_list_reads_the_forecast_histograms_of_the_Features_it_shows_and_no_others()
        {
            GivenTheNorthwindInstance();

            var answer = await CountingWhatTheDatabaseHandsBack(() => WhenTheFeaturesAreReadById(CheckoutRedesign, SearchRevamp));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(TheNamesIn(answer), Is.EquivalentTo(TheTwoOpenFeaturesOfNorthwindPlatform));
                Assert.That(materialised.Of<IndividualSimulationResult>(),
                    Is.EqualTo(TheHistogramRowsOfAFeatureWorkedOnBy(TeamsOnCheckoutRedesign) + TheHistogramRowsOfAFeatureWorkedOnBy(TeamsOnSearchRevamp)),
                    $"Working out what two Features wait on read the forecast histograms of the whole instance. Read: {materialised.Describe()}");
            }
        }

        [Test]
        public async Task Asking_what_Atlas_works_on_reads_the_Feature_Atlas_works_on_and_no_others()
        {
            var northwind = GivenTheNorthwindInstance();

            var answer = await CountingWhatTheDatabaseHandsBack(() => WhenTheFeaturesInProgressAreRead(northwind.Atlas));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(TheNamesIn(answer), Is.EqualTo(OnlyCheckoutRedesign));
                Assert.That(materialised.Of<Feature>(), Is.EqualTo(1),
                    $"Finding the one Feature Atlas works on read other Features too. Read: {materialised.Describe()}");
            }
        }

        /// <summary>
        /// A tracker can hand Lighthouse two Features under one id, and a Team's page must still open. The copy in
        /// Northwind Archive is later in forecast order than the one in Northwind Platform, so its name tells the two
        /// apart. The warning is remembered alongside the Team's cached metrics, so a second read with nothing recomputed
        /// in between must not warn again: the operator hears about the id once each time the Team's metrics are worked
        /// out again, not once per page view.
        /// </summary>
        [Test]
        public async Task A_Feature_stored_twice_under_one_id_answers_once_with_the_first_in_forecast_order_and_the_operator_is_warned_once_per_refresh()
        {
            var northwind = GivenTheNorthwindInstance();
            GivenThePortfolioHolds(northwind.Archive, new HeldFeature(CheckoutRedesign, AnOlderCopyOfCheckoutRedesign, [northwind.Atlas]));
            capturedLogs.Clear();

            await WhenTheFeaturesInProgressAreRead(northwind.Atlas);
            var answer = await WhenTheFeaturesInProgressAreRead(northwind.Atlas);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(TheNamesIn(answer), Is.EqualTo(OnlyCheckoutRedesign),
                    "The Feature first in forecast order answers for the id, and only once.");
                Assert.That(TheWarningsNaming(CheckoutRedesign), Is.EqualTo(1),
                    "Two reads without a refresh between them warn once, naming the id. Warnings: " + string.Join(" | ", capturedLogs.Warnings));
            }
        }

        /// <summary>
        /// A Team's refresh ends by recomputing its metrics, which throws away the remembered warning along with the cached
        /// figures, so the next read finds the id twice again and warns again. The refresh is run as that last step only,
        /// because a full refresh would ask the tracker for the Team's work items.
        /// </summary>
        [Test]
        public async Task After_the_Team_is_refreshed_a_Feature_stored_twice_under_one_id_is_warned_about_once_more()
        {
            var northwind = GivenTheNorthwindInstance();
            GivenThePortfolioHolds(northwind.Archive, new HeldFeature(CheckoutRedesign, AnOlderCopyOfCheckoutRedesign, [northwind.Atlas]));
            capturedLogs.Clear();
            await WhenTheFeaturesInProgressAreRead(northwind.Atlas);

            await WhenTheTeamIsRefreshed(northwind.Atlas);
            var afterTheRefresh = await WhenTheFeaturesInProgressAreRead(northwind.Atlas);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(TheNamesIn(afterTheRefresh), Is.EqualTo(OnlyCheckoutRedesign),
                    "After the refresh the Feature first in forecast order still answers for the id, and only once.");
                Assert.That(TheWarningsNaming(CheckoutRedesign), Is.EqualTo(2),
                    "One warning before the refresh and one after it. Warnings: " + string.Join(" | ", capturedLogs.Warnings));
            }
        }

        [Test]
        public async Task A_blocker_in_a_Portfolio_the_reader_may_not_read_stays_withheld()
        {
            var northwind = GivenTheNorthwindInstance();
            GivenTheReaderMayReadOnly(northwind.Platform, northwind);

            var answer = await WhenTheFeaturesAreReadById(CheckoutRedesign);

            var waitsOn = answer.Single(feature => feature.Name == CheckoutRedesignsName).DependsOn;
            Assert.That(waitsOn, Has.Count.EqualTo(1), "Checkout redesign still waits on one Feature.");
            var theBlocker = JsonSerializer.Serialize(waitsOn.Single(), AsTheControllersWriteIt);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(waitsOn.Single().IsWithheld, Is.True,
                    $"Payment provider switch sits in Northwind Payments, which this reader may not read: {theBlocker}");
                Assert.That(theBlocker, Does.Not.Contain("Payment provider switch"));
            }
        }

        [Test]
        public async Task A_Feature_held_by_a_Portfolio_the_reader_may_not_read_is_left_out_of_the_list()
        {
            var northwind = GivenTheNorthwindInstance();
            GivenTheReaderMayReadOnly(northwind.Platform, northwind);

            var answer = await WhenTheFeaturesAreReadById(CheckoutRedesign, PaymentProviderSwitch, Refunds);

            Assert.That(TheNamesIn(answer), Is.EqualTo(OnlyCheckoutRedesign),
                "Payment provider switch and Refunds sit in Northwind Payments, which this reader may not read.");
        }

        // --- When ---

        private async Task<IReadOnlyList<FeatureDto>> WhenRead(WhatIsRead whatIsRead, Northwind northwind) => whatIsRead switch
        {
            WhatIsRead.TheFeaturesOfNorthwindPlatform => await WhenTheFeaturesAreReadById(CheckoutRedesign, SearchRevamp, LegacyCleanup),
            WhatIsRead.TheParentsOfNorthwindPlatform => await WhenTheFeaturesAreReadByReference(Platform2027),
            WhatIsRead.WhatAtlasWorksOn => await WhenTheFeaturesInProgressAreRead(northwind.Atlas),
            _ => throw new ArgumentOutOfRangeException(nameof(whatIsRead), whatIsRead, "Not a read of the Features tab."),
        };

        private async Task<IReadOnlyList<FeatureDto>> WhenTheFeaturesAreReadById(params string[] references)
        {
            var ids = references.Select(TheFeatureIdOf).ToList();
            using var scope = harness.NewScope();
            var answer = await TheFeaturesService(scope.ServiceProvider).GetFeatureDetailsById(ids);

            return (List<FeatureDto>)((OkObjectResult)answer.Result!).Value!;
        }

        private async Task<IReadOnlyList<FeatureListRowDto>> WhenTheListIsRead(int upperUnitId)
        {
            using var scope = harness.NewScope();
            var read = await BuiltAsTheHostBuildsIt<FeatureListService>(scope.ServiceProvider).ForUpperUnitAsync(new ClaimsPrincipal(), upperUnitId, CancellationToken.None);

            return (await ActivatorUtilities.CreateInstance<FeatureListRows>(scope.ServiceProvider).Of(read)).Features;
        }

        private async Task<IReadOnlyList<FeatureDto>> WhenTheFeaturesAreReadByReference(params string[] references)
        {
            using var scope = harness.NewScope();
            var answer = await TheFeaturesService(scope.ServiceProvider).GetFeatureDetailsByReference([.. references]);

            return (List<FeatureDto>)((OkObjectResult)answer.Result!).Value!;
        }

        private async Task<IReadOnlyList<FeatureDto>> WhenTheFeaturesInProgressAreRead(int teamId)
        {
            using var scope = harness.NewScope();
            var answer = await TheTeamMetricsController(scope.ServiceProvider).GetFeaturesInProgress(teamId, Now.UtcDateTime.Date);

            return ((TeamFeaturesDto)((OkObjectResult)answer.Result!).Value!).Items;
        }

        private async Task WhenTheTeamIsRefreshed(int teamId)
        {
            using var scope = harness.NewScope();
            await scope.ServiceProvider.UpdateTheMetricsOfTheRefreshedLeafUnit(teamId);
        }

        private async Task<IReadOnlyList<FeatureDto>> CountingWhatTheDatabaseHandsBack(Func<Task<IReadOnlyList<FeatureDto>>> read)
        {
            materialised.StartListening();
            try
            {
                return await read();
            }
            finally
            {
                materialised.StopListening();
            }
        }

        // --- The services of the product, with no host ---

        private void RegisterWhatTheFeaturesTabReads(IServiceCollection services)
        {
            services.AddScoped<FeatureRepository>();
            services.AddScoped<IFeatureRepository>(provider => provider.GetRequiredService<FeatureRepository>());
            services.AddScoped<IRepository<Feature>>(provider => provider.GetRequiredService<FeatureRepository>());
            services.AddScoped<IFeatureListReader>(provider => provider.GetRequiredService<FeatureRepository>());
            services.AddScoped<IRepository<Team>>(provider => provider.GetRequiredService<TeamRepository>());
            services.AddScoped<IPortfolioRepository>(provider => provider.GetRequiredService<PortfolioRepository>());
            services.AddScoped<IRepository<Portfolio>>(provider => provider.GetRequiredService<PortfolioRepository>());
            services.AddScoped<IWorkItemRepository, WorkItemRepository>();
            services.AddScoped<IWorkItemStateTransitionRepository, WorkItemStateTransitionRepository>();
            services.AddScoped<IFeatureStateTransitionRepository, FeatureStateTransitionRepository>();
            services.AddScoped<WorkItemBlockedTransitionRepository>();
            services.AddScoped<IWorkItemBlockedTransitionRepository>(provider => provider.GetRequiredService<WorkItemBlockedTransitionRepository>());
            services.AddScoped<IRepository<WorkItemBlockedTransition>>(provider => provider.GetRequiredService<WorkItemBlockedTransitionRepository>());
            services.AddScoped<IFeatureBlockedTransitionRepository, FeatureBlockedTransitionRepository>();
            services.AddSingleton<Lighthouse.Backend.Cache.Cache<string, object>>();
            services.AddSingleton<Lighthouse.Backend.Platform.DomainEvents.IDomainEventDispatcher, Lighthouse.Backend.Platform.DomainEvents.DomainEventDispatcher>();
            services.AddScoped<IFeaturePositionMap, FeaturePositionMap>();
            services.AddFlowMetrics();
            services.AddSingleton<Lighthouse.Backend.Modules.FlowMetrics.Application.ReconstructionMemo>();
            services.AddOrganisationSetup();
            services.AddRefinement();
            services.AddWorkItems();
            services.AddLicensing();
            services.AddForecasting();
            services.AddLeafCapacity();
            services.AddDefaultSizeGuess();
            services.AddForecastFingerprint();
            services.AddScoped<IThroughputFilter>(provider => provider.GetRequiredService<Lighthouse.Backend.Modules.Forecasting.Application.ForecastFilterRuleService>());
            services.AddScoped<ITeamForecastWindow>(provider => provider.GetRequiredService<Lighthouse.Backend.Modules.Forecasting.Application.ForecastingAnswersToFlowMetrics>());
            services.AddScoped<IHowManyForecaster>(provider => provider.GetRequiredService<Lighthouse.Backend.Modules.Forecasting.Application.ForecastingAnswersToFlowMetrics>());

            services.RemoveAll<ILicenseService>();
            services.AddSingleton(Mock.Of<ILicenseService>(licence => licence.CanUsePremiumFeatures()));
            services.RemoveAll<IForecastService>();
            services.AddScoped(_ => ForecastServiceDoubles.AnsweringComputed().Object);
            services.RemoveAll<IRbacAdministrationService>();
            services.AddScoped(_ => TheReadersRights());
            services.RemoveAll<IFeatureMoveAuthorization>();
            services.AddScoped(_ => EveryMoveIsAllowed());
            services.AddSingleton<TimeProvider>(new FakeTimeProvider(Now));
            services.AddSingleton<ILighthouseClock>(new FakeLighthouseClock(Now));

            CapturedMaterialisations.CountInto(services, materialised);
            services.RemoveAll<ILoggerFactory>();
            services.AddSingleton<ILoggerFactory>(_ => new SerilogLoggerFactory(
                new LoggerConfiguration().MinimumLevel.Verbose().WriteTo.Sink(capturedLogs).CreateLogger(),
                dispose: true));
        }

        private static FeaturesController TheFeaturesService(IServiceProvider services)
        {
            var controller = BuiltAsTheHostBuildsIt<FeaturesController>(services);
            controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal() } };
            return controller;
        }

        private static TeamMetricsController TheTeamMetricsController(IServiceProvider services)
        {
            var controller = BuiltAsTheHostBuildsIt<TeamMetricsController>(services);
            controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal() } };
            return controller;
        }

        private static T BuiltAsTheHostBuildsIt<T>(IServiceProvider services)
        {
            var constructor = typeof(T).GetConstructors().Single();
            var arguments = constructor.GetParameters()
                .Select(parameter => services.GetService(parameter.ParameterType) ?? ActivatorUtilities.CreateInstance(services, parameter.ParameterType))
                .ToArray();

            return (T)constructor.Invoke(arguments);
        }

        // The reader may read every Portfolio except those the scenario keeps from them, and every Team.
        private IRbacAdministrationService TheReadersRights()
        {
            var rights = new Mock<IRbacAdministrationService>();
            rights.Setup(service => service.GetReadableTeamIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IEnumerable<int> ids, CancellationToken _) => (IReadOnlyList<int>)[.. ids]);
            rights.Setup(service => service.GetReadableUpperUnitIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IEnumerable<int> ids, CancellationToken _) => (IReadOnlyList<int>)[.. ids.Where(id => !upperUnitsTheReaderMayNotRead.Contains(id))]);
            return rights.Object;
        }

        private static IFeatureMoveAuthorization EveryMoveIsAllowed()
        {
            var moves = new Mock<IFeatureMoveAuthorization>();
            moves.Setup(authorization => authorization.GetVerdictsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IReadOnlyCollection<Feature>>(), It.IsAny<ISet<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IReadOnlyCollection<Feature> requested, ISet<int> _, CancellationToken _) => requested.ToDictionary(feature => feature.Id, _ => FeatureMoveVerdict.Allowed));
            return moves.Object;
        }

        // --- Then ---

        private static Dictionary<string, string> ByReference<TRow>(IEnumerable<TRow> rows, params string[] leftOut)
            => JsonSerializer.SerializeToElement(rows, AsTheControllersWriteIt).EnumerateArray().ToDictionary(
                row => row.GetProperty("referenceId").GetString() ?? string.Empty,
                row => string.Join("\n", row.EnumerateObject()
                    .Where(property => !leftOut.Contains(property.Name))
                    .OrderBy(property => property.Name, StringComparer.Ordinal)
                    .Select(property => $"{property.Name}={property.Value.GetRawText()}")));

        private static List<string> TheNamesIn(IEnumerable<FeatureDto> features) => [.. features.Select(feature => feature.Name)];

        private int TheWarningsNaming(string referenceId)
            => capturedLogs.Warnings.Count(warning => warning.Contains(referenceId, StringComparison.Ordinal));

        private static int TheHistogramRowsOfAFeatureWorkedOnBy(int teams)
            => (teams * (HistogramRowsOfACompletionForecast + HistogramRowsOfAStartForecast)) + HistogramRowsOfAStartForecast;

        // --- The Northwind instance (preconditions only, never the expected output) ---

        private readonly record struct Northwind(int Platform, int Payments, int Strategy, int Archive, int Mobile, int Atlas, int Borealis, int Cobalt);

        private readonly record struct HeldFeature(
            string ReferenceId,
            string Name,
            int[] WorkedOnBy,
            bool Completed = false,
            string[]? WaitsOn = null,
            string ParentReferenceId = "");

        private void GivenTheReaderMayReadOnly(int portfolio, Northwind northwind)
            => upperUnitsTheReaderMayNotRead.UnionWith(new[] { northwind.Platform, northwind.Payments, northwind.Strategy, northwind.Archive, northwind.Mobile }.Where(id => id != portfolio));

        private Northwind GivenTheNorthwindInstance()
        {
            var atlas = GivenATeam("Atlas");
            var borealis = GivenATeam("Borealis");
            var cobalt = GivenATeam("Cobalt");

            var strategy = GivenAPortfolio("Northwind Strategy");
            var platform = GivenAPortfolio("Northwind Platform", infersDefaultFeatureSize: true);
            var payments = GivenAPortfolio("Northwind Payments");
            var archive = GivenAPortfolio("Northwind Archive");
            var mobile = GivenAPortfolio("Northwind Mobile");

            GivenThePortfolioHolds(strategy, new HeldFeature(Platform2027, "Platform 2027", [atlas]));
            GivenThePortfolioHolds(payments,
                new HeldFeature(PaymentProviderSwitch, "Payment provider switch", [borealis]),
                new HeldFeature(Refunds, "Refunds", [cobalt]));
            GivenThePortfolioHolds(platform,
                new HeldFeature(CheckoutRedesign, CheckoutRedesignsName, [atlas, cobalt], WaitsOn: [PaymentProviderSwitch], ParentReferenceId: Platform2027),
                new HeldFeature(SearchRevamp, "Search revamp", [borealis]),
                new HeldFeature(LegacyCleanup, "Legacy cleanup", [atlas], Completed: true));
            GivenThePortfolioHolds(archive, [.. Enumerable.Range(1, FeaturesInTheArchive)
                .Select(index => new HeldFeature($"AR-{index}", $"Archived Feature {index}", [cobalt]))]);

            GivenTheTeamIsWorkingOn(atlas, CheckoutRedesign);
            GivenTheTeamIsWorkingOn(cobalt, CheckoutRedesign);
            GivenTheTeamIsWorkingOn(borealis, PaymentProviderSwitch);
            GivenEachFeatureHasItsHolder();

            return new Northwind(platform, payments, strategy, archive, mobile, atlas, borealis, cobalt);
        }

        private void GivenEachFeatureHasItsHolder()
        {
            using var scope = harness.NewScope();
            StoredItemHolders.GiveEachClaimedItemItsHolderNow(scope.ServiceProvider.GetRequiredService<LighthouseAppContext>());
        }

        private int GivenATeam(string name)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

            var team = new Team
            {
                Name = name,
                StoredOn = TheTracker(context),
                DataRetrievalValue = "project = NORTHWIND",
                WorkItemTypes = ["Story"],
                ToDoStates = ["New"],
                DoingStates = [InProgress],
                DoneStates = [Done],
                ThroughputHistory = 30,
                UpdateTime = Now.UtcDateTime,
            };

            context.Teams.Add(team);
            context.SaveChanges();

            return team.Id;
        }

        private int GivenAPortfolio(string name, bool infersDefaultFeatureSize = false)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

            var portfolio = new Portfolio
            {
                Name = name,
                StoredOn = TheTracker(context),
                DataRetrievalValue = "project = NORTHWIND AND type = Epic",
                WorkItemTypes = ["Epic"],
                ToDoStates = ["New"],
                DoingStates = [InProgress],
                DoneStates = [Done],
                UpdateTime = Now.UtcDateTime,
                InfersDefaultFeatureSize = infersDefaultFeatureSize,
            };

            context.Portfolios.Add(portfolio);
            context.SaveChanges();

            return portfolio.Id;
        }

        // Stores the Features as a finished update would have left them: a completion forecast per Team working on each,
        // a start forecast per Team and one across every Team, every forecast with its histogram rows.
        private void GivenThePortfolioHolds(int portfolioId, params HeldFeature[] features)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var portfolio = context.Portfolios.Single(p => p.Id == portfolioId);

            var stored = features.Select(held => (Held: held, Feature: AStoredFeature(context, held))).ToList();
            Feature[] heldFeatures = [.. stored.Select(entry => entry.Feature)];
            foreach (var held in heldFeatures)
            {
                held.IsHeldBy(portfolio);
            }
            context.Features.AddRange(heldFeatures);
            context.SaveChanges();

            foreach (var (held, feature) in stored.Where(entry => !entry.Held.Completed))
            {
                var teams = held.WorkedOnBy.Select(id => context.Teams.Single(team => team.Id == id)).ToList();
                var completion = teams.Select(ACompletionForecastFor).ToList();
                var starts = teams.Select(team => new StartForecast(AStartHistogram, team, Now.UtcDateTime)).Append(new StartForecast(AStartHistogram, null, Now.UtcDateTime)).ToList();
                completion.ForEach(row => row.FeatureId = feature.Id);
                starts.ForEach(row => row.FeatureId = feature.Id);
                context.Set<WhenForecast>().AddRange(completion);
                context.Set<StartForecast>().AddRange(starts);
            }

            context.SaveChanges();
        }

        private void GivenTheTeamIsWorkingOn(int teamId, string featureReferenceId)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var team = context.Teams.Single(t => t.Id == teamId);

            context.WorkItems.Add(new WorkItem(new WorkItemBase
            {
                ReferenceId = $"{featureReferenceId}-{team.Name}",
                Name = $"Work on {featureReferenceId} by {team.Name}",
                Type = "Story",
                State = InProgress,
                StateCategory = StateCategories.Doing,
                ParentReferenceId = featureReferenceId,
                StartedDate = Now.UtcDateTime.AddDays(-3),
                CreatedDate = Now.UtcDateTime.AddDays(-5),
                Order = "1",
            }, team));

            context.SaveChanges();
        }

        private Feature AStoredFeature(LighthouseAppContext context, HeldFeature held)
        {
            var dependsOn = (held.WaitsOn ?? []).Select(reference => new FeatureDependencyReference(0, reference, DependencySource.TrackerLink));

            var feature = new Feature(new WorkItemBase
            {
                ReferenceId = held.ReferenceId,
                Name = held.Name,
                Type = "Epic",
                State = held.Completed ? Done : InProgress,
                StateCategory = held.Completed ? StateCategories.Done : StateCategories.Doing,
                ParentReferenceId = held.ParentReferenceId,
                Url = $"https://tracker.northwind.example/browse/{held.ReferenceId}",
                Order = (nextOrder++).ToString("D4", CultureInfo.InvariantCulture),
                CreatedDate = Now.UtcDateTime.AddDays(-40),
                StartedDate = held.Completed ? Now.UtcDateTime.AddDays(-30) : Now.UtcDateTime.AddDays(-10),
                ClosedDate = held.Completed ? Now.UtcDateTime.AddDays(-2) : null,
            }, dependsOn);

            foreach (var team in held.WorkedOnBy.Select(id => context.Teams.Single(team => team.Id == id)))
            {
                feature.AddOrUpdateWorkForTeam(team, held.Completed ? 0 : ItemsLeftOnAnOpenFeature, TotalItemsOfEveryFeature);
            }

            return feature;
        }

        private static WhenForecast ACompletionForecastFor(Team team)
            => new(ACompletionHistogram)
            {
                TeamId = team.Id,
                NumberOfItems = ItemsLeftOnAnOpenFeature,
                HasSufficientData = true,
                CreationTime = Now.UtcDateTime,
            };

        private static WorkTrackingSystemConnection TheTracker(LighthouseAppContext context)
        {
            var existing = context.WorkTrackingSystemConnections.OrderBy(connection => connection.Id).FirstOrDefault();
            if (existing is not null)
            {
                return existing;
            }

            var connection = new WorkTrackingSystemConnection { Name = "Northwind tracker", WorkTrackingSystem = WorkTrackingSystems.Jira };
            context.WorkTrackingSystemConnections.Add(connection);
            context.SaveChanges();

            return connection;
        }

        private int TheFeatureIdOf(string featureReferenceId)
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Features
                .Where(feature => feature.ReferenceId == featureReferenceId)
                .Select(feature => feature.Id)
                .First();
        }
    }
}
