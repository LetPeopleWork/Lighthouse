using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Cache;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Models.OptionalFeatures;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Services.Implementation;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Lighthouse.Backend.Modules.Forecasting.Domain;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.OptionalFeatures;
using Lighthouse.Backend.Modules.WorkItems.Domain.Dependencies;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Modules.WorkItems.Application.Dependencies;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;

namespace Lighthouse.Backend.Tests.API.Integration.ForecastRealityCheck
{
    /// <summary>
    /// Runs the Forecast Reality Check by calling its service, with no web host: each scenario gets a database of
    /// its own, the real services the check reads through, and the scripted forecast. The clock is pinned to the
    /// same day the scenarios on a web host use, and the licence is premium, as it is there.
    ///
    /// What a caller over HTTP receives (the route, the status, the names and formats of the answer) is pinned by
    /// RealityCheckWireContractTest; scenarios here pin what the check works out.
    /// </summary>
    public abstract class RealityCheckAtThePortTest
    {
        protected static readonly DateTimeOffset Today = RealityCheckForecastScript.Today;

        /// <summary>The sampling windows every Team is checked against, whatever its own setting is.</summary>
        protected static readonly int[] StandardWindowDays = RealityCheckForecastScript.StandardWindowDays;

        /// <summary>One, two, four and eight weeks, each ending today.</summary>
        protected static readonly int[] HorizonDays = RealityCheckForecastScript.HorizonDays;

        protected static readonly int[] ConfidenceLevels = [50, 70, 85, 95];

        private ServicePortHarness harness = null!;

        private RealityCheckSeedSteps seed = null!;

        protected RealityCheckForecastScript Forecasts { get; private set; } = null!;

        protected static DateOnly TodayDay => RealityCheckForecastScript.TodayDay;

        /// <summary>
        /// Whether a scenario of this fixture may ask for the shipped engine. Where none does, the engine under
        /// the script refuses to be reached, so a check the script failed to answer cannot pass by simulating.
        /// </summary>
        protected virtual bool AScenarioMayRunTheShippedEngine => false;

        [SetUp]
        public void GiveTheScenarioItsOwnDatabase()
        {
            using var _ = FixtureSetupTimer.Measure(GetType().Name, FixtureSetupTimer.MeasurementKind.SetUp);

            Forecasts = new RealityCheckForecastScript();
            harness = new ServicePortHarness(RegisterWhatTheCheckReads);
            seed = new RealityCheckSeedSteps(harness.NewScope().ServiceProvider, Forecasts, TodayDay);
        }

        [TearDown]
        public void RemoveTheScenariosDatabase()
        {
            using var _ = FixtureSetupTimer.Measure(GetType().Name, FixtureSetupTimer.MeasurementKind.TearDown);

            harness.Dispose();
        }

        // --- Teams and their finished work ---

        protected int GivenATeam(string name, int samplingWindowDays) => seed.GivenATeam(name, samplingWindowDays);

        protected int GivenATeamForecastingFromFixedDates(string name, int inertSamplingWindowDays)
            => seed.GivenATeamForecastingFromFixedDates(name, inertSamplingWindowDays);

        protected void GivenTheTeamFinishedAWorkItemEveryDay(int teamId) => seed.GivenTheTeamFinishedAWorkItemEveryDay(teamId);

        protected void GivenTheTeamFinishedAWorkItemEvery(int teamId, int days) => seed.GivenTheTeamFinishedAWorkItemEvery(teamId, days);

        protected void GivenTheTeamFinishedWorkItemsOn(int teamId, List<DateOnly> days) => seed.GivenTheTeamFinishedWorkItemsOn(teamId, days);

        // --- Asking ---

        /// <summary>The Team's own filter setting decides, as it does when a caller sends no options.</summary>
        protected RealityCheckAnswer TheAnswerTo(int teamId)
        {
            using var scope = harness.NewScope();
            var team = scope.ServiceProvider.GetRequiredService<IRepository<Team>>().GetById(teamId);
            Assert.That(team, Is.Not.Null, $"no Team {teamId} is stored to run the check for");

            var result = scope.ServiceProvider.GetRequiredService<IForecastRealityCheckService>()
                .Run(team!, UnitSettingsForms.CapacityOf(team!), ThroughputFilterMode.RespectTeamSetting);

            return RealityCheckPortAnswer.ReadFrom(result, Forecasts);
        }

        // --- Reading what is stored ---

        protected RealityCheckSeedSteps.TeamAsStored WhatIsStoredFor(int teamId) => seed.WhatIsStoredFor(teamId);

        protected DatabaseWriteWatch DatabaseWrites => harness.Writes;

        /// <summary>What this fixture adds to the harness, read without building or resolving any of it.</summary>
        internal IServiceCollection WhatItRegisters
        {
            get
            {
                var services = new ServiceCollection();
                RegisterWhatTheCheckReads(services);
                return services;
            }
        }

        private void RegisterWhatTheCheckReads(IServiceCollection services)
        {
            var forecasts = Forecasts;

            services.AddSingleton<ILighthouseClock>(new FakeLighthouseClock(Today));
            services.AddLeafCapacity();
            services.AddDefaultSizeGuess();
            services.AddForecastFingerprint();
            services.AddScoped(_ => PortDoubles.PremiumLicence());
            services.AddScoped(_ => PortDoubles.SettingsAsSeeded());
            services.AddSingleton<Cache<string, object>>();
            services.AddSingleton<IDomainEventDispatcher, DomainEventDispatcher>();

            services.AddScoped<TeamRepository>();

            services.AddScoped<IRepository<Team>>(provider => provider.GetRequiredService<TeamRepository>());
            services.AddScoped<IWorkItemRepository, WorkItemRepository>();
            services.AddScoped<IWorkItemStateTransitionRepository, WorkItemStateTransitionRepository>();
            services.AddScoped<FeatureRepository>();
            services.AddScoped<IFeatureRepository>(provider => provider.GetRequiredService<FeatureRepository>());
            services.AddScoped<IFeatureOrdering, FeatureOrdering>();
            services.AddScoped<IFeatureOrderingPolicyProvider, FeatureOrderingPolicyProvider>();
            services.AddScoped<IOptionalFeatureReader, OptionalFeatureReader>();
            services.AddScoped<IOptionalFeatureStore, OptionalFeatureStore>();
            services.AddScoped<IBlackoutPeriodStore, BlackoutPeriodStore>();
            services.AddScoped<IRecurringBlackoutRuleStore, RecurringBlackoutRuleStore>();
            services.AddScoped<IBlackoutPeriodService, BlackoutPeriodService>();
            services.AddScoped<IRuleEvaluator<WorkItem>, RuleEvaluator<WorkItem>>();
            services.AddScoped<IRuleFieldProvider<WorkItem>, WorkItemFieldProvider>();
            services.AddScoped<ForecastFilterRuleService>();
            services.AddScoped<IForecastFilterRuleService>(provider => provider.GetRequiredService<ForecastFilterRuleService>());
            services.AddScoped<IThroughputFilter>(provider => provider.GetRequiredService<ForecastFilterRuleService>());
            services.AddScoped<ForecastingAnswersToFlowMetrics>();
            services.AddScoped<ITeamForecastWindow>(provider => provider.GetRequiredService<ForecastingAnswersToFlowMetrics>());
            services.AddScoped<IForecastThroughput, ForecastThroughput>();
            services.AddScoped<IHowManyForecaster>(provider => provider.GetRequiredService<ForecastingAnswersToFlowMetrics>());
            services.AddScoped<ITeamMetricsService, TeamMetricsService>();

            services.AddScoped<IForecastRealityCheckService, ForecastRealityCheckService>();

            if (!AScenarioMayRunTheShippedEngine)
            {
                services.AddScoped(_ => forecasts.Over(Mock.Of<IForecastService>(MockBehavior.Strict)));
                return;
            }

            RegisterTheShippedEngine(services);
            services.AddScoped(provider => forecasts.Over(ActivatorUtilities.CreateInstance<ForecastService>(provider)));
            services.AddScoped<Lighthouse.Backend.Modules.Forecasting.Adapters.Persistence.ItemForecastStore>();
            services.AddScoped<Lighthouse.Backend.Modules.Forecasting.Application.IItemForecastStore>(provider => provider.GetRequiredService<Lighthouse.Backend.Modules.Forecasting.Adapters.Persistence.ItemForecastStore>());
        }

        /// <summary>The engine as the product builds it, with its starting number pinned and fewer runs.</summary>
        private static void RegisterTheShippedEngine(IServiceCollection services)
        {
            services.AddSingleton(TimeProvider.System);
            services.AddSingleton<IRandomNumberService, RandomNumberService>();
            services.AddSingleton<IDrawStreamFactory>(new DrawsFromAPinnedStartingNumber(RealityCheckForecastScript.PinnedStartingNumber));
            services.AddSingleton(new ForecastSimulationLimits(
                RealityCheckForecastScript.SimulatedRunsWhenTheEngineRuns,
                ForecastSimulationLimits.Default.MostDaysOneSimulatedRunMayCover));
            services.AddSingleton<ForecastSimulation>();
            services.AddScoped<PortfolioRepository>();
            services.AddScoped<IPortfolioRepository>(provider => provider.GetRequiredService<PortfolioRepository>());
            services.AddScoped<IDependencyHonourPolicy, DependencyHonourPolicy>();
            services.AddScoped<IDependencyDecision, DependencyDecision>();
            services.AddScoped<IWhatTheForecastWaitsFor, WhatTheForecastWaitsFor>();
        }
    }
}
