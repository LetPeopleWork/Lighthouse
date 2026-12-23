using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.WorkItems.Adapters.Background;
using Lighthouse.Backend.Modules.WorkItems.Adapters.Persistence;
using Lighthouse.Backend.Modules.WorkItems.Application.Dependencies;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Modules.WorkItems.Application.Refresh;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Domain.Dependencies;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Services.Implementation.BackgroundServices.Update;

namespace Lighthouse.Backend.Modules.WorkItems
{
    public static class WorkItemsModule
    {
        public static IServiceCollection AddWorkItems(this IServiceCollection serviceCollection)
        {
            serviceCollection.AddScoped<IDependencyReconciler, DependencyReconciler>();
            serviceCollection.AddScoped<IDependencyHonourPolicy, DependencyHonourPolicy>();
            serviceCollection.AddScoped<IDependencyDecision, DependencyDecision>();
            serviceCollection.AddScoped<IWhatTheForecastWaitsFor, WhatTheForecastWaitsFor>();
            serviceCollection.AddScoped<IDependencyRefreshReporter, DependencyRefreshReporter>();
            serviceCollection.AddScoped<FeatureDependencyRendering>();
            serviceCollection.AddScoped<ITeamDataService, TeamDataService>();
            serviceCollection.AddScoped<ITrackedWorkItemCount, TrackedWorkItemCount>();
            serviceCollection.AddScoped<IFeatureWorkReader, FeatureWorkReader>();
            serviceCollection.AddWorkItemRefresh();
            serviceCollection.AddScoped<IManualFeatureOrder, ManualFeatureOrder>();
            serviceCollection.AddSingleton<Lighthouse.Backend.Services.Interfaces.IOrphanedFeatureCleanupService, OrphanedFeatureCleanupService>();
            serviceCollection.AddScoped<IBackdatedBlockedSpells, BackdatedBlockedSpells>();
            serviceCollection.AddScoped<IRefreshLogStore, RefreshLogStore>();
            serviceCollection.AddScoped<IRefreshLogService, RefreshLogService>();
            serviceCollection.AddScoped<IRuleEvaluator<WorkItem>, RuleEvaluator<WorkItem>>();
            serviceCollection.AddScoped<IRuleFieldProvider<WorkItem>, WorkItemFieldProvider>();
            serviceCollection.AddScoped<IBlockedItemService, BlockedItemService>();
            serviceCollection.AddSingleton<IUnitRefreshSteps>(services => services.GetRequiredService<TeamUpdater>());
            serviceCollection.AddSingleton<IUnitRefreshSteps>(services => services.GetRequiredService<UpperUnitUpdater>());
            serviceCollection.AddSingleton<RefreshLoopWakeUp>();
            serviceCollection.AddSingleton<IRefreshLoopWakeUp>(services => services.GetRequiredService<RefreshLoopWakeUp>());
            serviceCollection.AddSingleton(services => RefreshStartDelay.From(services.GetService<IConfiguration>()));
            serviceCollection.AddSingleton<UnitUpdater>();
            serviceCollection.AddSingleton<IUnitRefresh>(services => services.GetRequiredService<UnitUpdater>());
            serviceCollection.AddHostedService(services => services.GetRequiredService<UnitUpdater>());

            return serviceCollection;
        }

        public static IServiceCollection AddWorkItemRefresh(this IServiceCollection services)
        {
            services.AddScoped<RemainingWorkRefresh>();
            services.AddScoped<DefaultFeatureSize>();
            services.AddScoped<PortfoliosFedByTeam>();
            services.AddScoped<IUpperUnitRefresh, UpperUnitRefresh>();
            services.AddScoped<FeatureSync>();
            services.AddScoped<UpperUnitHolding>();
            services.AddScoped<IUpperUnitStartsOver, UpperUnitStartsOver>();
            services.AddScoped<IItemHolders, Adapters.Persistence.ItemHolderStore>();
            services.AddScoped<FeatureDownload>();
            services.AddScoped<FeatureTransitionWriter>();
            services.AddScoped<FeatureBlockedEvents>();
            services.AddScoped<StoredFeatureUpdate>();
            services.AddScoped<ParentFeatureRefresh>();
            services.AddScoped<ParentPlacementPolicy>();
            services.AddScoped<RefreshFindingsReporter>();
            services.AddScoped<FetchShapeStore>();
            services.AddScoped<ILeafUnitRefresh, LeafUnitRefresh>();
            services.AddScoped<LeafItemSync>();
            services.AddScoped<LeafItemDownload>();
            services.AddScoped<WorkItemTransitionWriter>();
            services.AddScoped<WorkItemRefreshEvents>();

            return services;
        }

        public static IServiceCollection AddDefaultSizeGuess(this IServiceCollection services)
        {
            services.AddScoped<IDefaultSizeGuessStore, DefaultSizeGuessStore>();
            services.AddScoped<IUnitFetchStateStore, UnitFetchStateStore>();

            return services;
        }
    }
}
