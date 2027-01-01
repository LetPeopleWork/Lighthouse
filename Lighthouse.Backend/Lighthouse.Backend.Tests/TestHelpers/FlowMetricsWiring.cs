using Moq;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Cache;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Application.Policies;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Adapters.Persistence;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Services.Implementation;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Lighthouse.Backend.Tests.TestHelpers
{
    /// <summary>
    /// Registers Flow metrics for a scenario at the service port, with the collaborators the product builds
    /// them from. What the fixture registered before stays, so a fixture registers its stand-ins first. It always
    /// registers what differs from one scenario to the next itself: the settings, the licence and the repository of
    /// Features.
    /// </summary>
    internal static class FlowMetricsWiring
    {
        public static IServiceCollection AddMetricsServices(this IServiceCollection services)
        {
            services.TryAddSingleton<Cache<string, object>>();
            services.TryAddScoped<UnitMetricsCaches>();
            services.TryAddScoped<LeafUnitItems>();
            services.TryAddScoped<ILeafUnitItems>(provider => provider.GetRequiredService<LeafUnitItems>());
            services.TryAddScoped<UpperUnitItems>();
            services.TryAddScoped<IUpperUnitItems>(provider => provider.GetRequiredService<UpperUnitItems>());
            services.TryAddScoped<UnitItems>();
            services.TryAddScoped<IUnitThroughput, UnitThroughput>();
            services.TryAddScoped<IUnitMetrics, UnitMetrics>();
            services.TryAddScoped<IUnitSizeMetrics, UnitSizeMetrics>();
            services.TryAddScoped<ISleRisk, SleRisk>();
            services.TryAddScoped<IWorkOnFeatures, WorkOnFeatures>();
            services.TryAddScoped<ILeafUnitCreatedItems, LeafUnitCreatedItems>();
            services.TryAddScoped<ILeafUnitThroughputMetrics, LeafUnitThroughputMetrics>();
            services.TryAddScoped<IWithinSleInfoQuery, WithinSleInfoQuery>();
            services.TryAddScoped<IThroughputViewQuery, ThroughputViewQuery>();
            services.TryAddScoped<IBlockedItemService, BlockedItemService>();
            services.TryAddScoped<IOverTimeHistory, OverTimeHistory>();
            services.TryAddScoped<LeafUnitBlockedHistory>();
            services.TryAddScoped<UpperUnitBlockedHistory>();
            services.TryAddScoped<IBlockedHistoryQuery, BlockedHistoryQuery>();
            services.AddTheItemsPerDayOfAUnit();

            AddTheItemsAndTheCalendar(services);
            AddTheAnswersOfForecasting(services);

            return services;
        }

        /// <summary>What answers the items per day of a unit, for a scenario that asks a metrics controller.</summary>
        public static IServiceCollection AddTheItemsPerDayOfAUnit(this IServiceCollection services)
        {
            services.TryAddScoped<ItemSizes>();
            services.TryAddScoped<FlowItemReader>();
            services.TryAddScoped<MeasuredUnits>();
            services.TryAddScoped<ItemsPerDayReader>();
            services.TryAddScoped<ItemListReader>();
            services.TryAddScoped<FeatureSizeReader>();
            services.TryAddScoped<WorkedOnFeatureReader>();
            services.TryAddScoped<ProcessBehaviourReader>();

            return services;
        }

        /// <summary>What Flow metrics does once the items of a leaf unit were refreshed, without the other reactions to it.</summary>
        public static Task UpdateTheMetricsOfTheRefreshedLeafUnit(this IServiceProvider services, int leafUnit)
            => ActivatorUtilities.CreateInstance<LeafUnitRefreshedMetricsUpdateHandler>(services).HandleAsync(new TeamDataRefreshed(leafUnit), CancellationToken.None);

        private static void AddTheItemsAndTheCalendar(IServiceCollection services)
        {
            services.TryAddScoped<IWorkItemRepository, WorkItemRepository>();
            services.TryAddScoped<IWorkItemStateTransitionRepository, WorkItemStateTransitionRepository>();
            services.TryAddScoped<IFeatureStateTransitionRepository, FeatureStateTransitionRepository>();
            services.TryAddScoped<IBlackoutPeriodStore, BlackoutPeriodStore>();
            services.TryAddScoped<IRecurringBlackoutRuleStore, RecurringBlackoutRuleStore>();
            services.TryAddScoped<IBlackoutPeriodService, BlackoutPeriodService>();
            services.TryAddScoped<SetUpLicence>();
            services.TryAddScoped(_ => Mock.Of<ILicenseService>());
        }

        private static void AddTheAnswersOfForecasting(IServiceCollection services)
        {
            services.TryAddScoped<IRuleEvaluator<WorkItem>, RuleEvaluator<WorkItem>>();
            services.TryAddScoped<IRuleFieldProvider<WorkItem>, WorkItemFieldProvider>();
            services.TryAddScoped<ForecastFilterRuleService>();
            services.TryAddScoped<IForecastFilterRuleService>(provider => provider.GetRequiredService<ForecastFilterRuleService>());
            services.TryAddScoped<IThroughputFilter>(provider => provider.GetRequiredService<ForecastFilterRuleService>());
            services.TryAddScoped<ILeafCapacityStore, LeafCapacityStore>();
            services.TryAddScoped<ItemForecastStore>();
            services.TryAddScoped<IItemForecastReader>(provider => provider.GetRequiredService<ItemForecastStore>());
            services.TryAddScoped<ForecastingAnswersToFlowMetrics>();
            services.TryAddScoped<ITeamForecastWindow>(provider => provider.GetRequiredService<ForecastingAnswersToFlowMetrics>());
            services.TryAddScoped<IHowManyForecaster>(provider => provider.GetRequiredService<ForecastingAnswersToFlowMetrics>());
        }
    }
}
