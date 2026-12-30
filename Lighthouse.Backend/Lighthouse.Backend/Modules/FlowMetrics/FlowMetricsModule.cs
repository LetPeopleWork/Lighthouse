using HotChocolate.Execution.Configuration;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Adapters.Background;
using Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl;
using Lighthouse.Backend.Modules.FlowMetrics.Adapters.Persistence;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.FlowMetrics
{
    public static class FlowMetricsModule
    {
        public static IServiceCollection AddFlowMetrics(this IServiceCollection serviceCollection)
        {
            serviceCollection.AddScoped<IBlockedCountSnapshotRepository, BlockedCountSnapshotRepository>();
            serviceCollection.AddScoped<PercentilesOverTimeSnapshotRepository>();
            serviceCollection.AddScoped<IPercentilesOverTimeSnapshotRepository>(services => services.GetRequiredService<PercentilesOverTimeSnapshotRepository>());
            serviceCollection.AddScoped<IRepository<PercentilesOverTimeSnapshot>>(services => services.GetRequiredService<PercentilesOverTimeSnapshotRepository>());
            serviceCollection.AddScoped<IPercentileSnapshotWriter, PercentileSnapshotWriter>();
            serviceCollection.AddScoped<ProcessBehaviorSnapshotRepository>();
            serviceCollection.AddScoped<IProcessBehaviorSnapshotRepository>(services => services.GetRequiredService<ProcessBehaviorSnapshotRepository>());
            serviceCollection.AddScoped<IRepository<ProcessBehaviorSnapshot>>(services => services.GetRequiredService<ProcessBehaviorSnapshotRepository>());
            serviceCollection.AddScoped<IProcessBehaviorSnapshotWriter, ProcessBehaviorSnapshotWriter>();
            serviceCollection.AddSingleton(ICycleTimeOutlierDefinition.Default);
            serviceCollection.AddScoped<IChartBlackoutDays, ChartBlackoutDays>();
            serviceCollection.AddScoped<IThroughputViewQuery, ThroughputViewQuery>();
            serviceCollection.AddScoped<FlowItemReader>();
            serviceCollection.AddScoped<MeasuredUnits>();
            serviceCollection.AddScoped<ItemsPerDayReader>();
            serviceCollection.AddScoped<ItemListReader>();
            serviceCollection.AddScoped<FeatureSizeReader>();
            serviceCollection.AddScoped<WorkedOnFeatureReader>();
            serviceCollection.AddScoped<ProcessBehaviourReader>();
            serviceCollection.AddScoped<IOverTimeHistory, OverTimeHistory>();
            serviceCollection.AddScoped<DemoBlockedHistory>();
            serviceCollection.AddScoped<LeafUnitBlockedHistory>();
            serviceCollection.AddScoped<UpperUnitBlockedHistory>();
            serviceCollection.AddScoped<IBlockedHistoryQuery, BlockedHistoryQuery>();
            serviceCollection.AddScoped<UnitMetricsCaches>();
            serviceCollection.AddScoped<ItemSizes>();
            serviceCollection.AddScoped<LeafUnitItems>();
            serviceCollection.AddScoped<ILeafUnitItems>(provider => provider.GetRequiredService<LeafUnitItems>());
            serviceCollection.AddScoped<UpperUnitItems>();
            serviceCollection.AddScoped<IUpperUnitItems>(provider => provider.GetRequiredService<UpperUnitItems>());
            serviceCollection.AddScoped<UnitItems>();
            serviceCollection.AddScoped<IUnitThroughput, UnitThroughput>();
            serviceCollection.AddScoped<IUnitMetrics, UnitMetrics>();
            serviceCollection.AddScoped<IUnitSizeMetrics, UnitSizeMetrics>();
            serviceCollection.AddScoped<ISleRisk, SleRisk>();
            serviceCollection.AddScoped<IWorkOnFeatures, WorkOnFeatures>();
            serviceCollection.AddScoped<ILeafUnitCreatedItems, LeafUnitCreatedItems>();
            serviceCollection.AddScoped<ILeafUnitThroughputMetrics, LeafUnitThroughputMetrics>();
            serviceCollection.AddScoped<IWithinSleInfoQuery, WithinSleInfoQuery>();
            serviceCollection.AddScoped<IWithinSleSnapshotRepository, WithinSleSnapshotRepository>();
            serviceCollection.AddScoped<IWithinSleSnapshotWriter, WithinSleSnapshotWriter>();
            serviceCollection.AddScoped<WithinSleOverTimeSeriesQuery>();
            serviceCollection.AddScoped<IWithinSleOverTimeSeriesQuery, GapAskingWithinSleOverTimeSeriesQuery>();
            // The shipped read is registered as itself and wrapped: the interface resolves to the
            // wrapper, so opening a chart both answers from what is stored and mentions which days of
            // the window were missing. Both controllers keep asking for the interface and are unaware.
            serviceCollection.AddScoped<PercentilesOverTimeSeriesQuery>();
            serviceCollection.AddScoped<IOverTimeGapReconciler, OverTimeGapReconciler>();
            serviceCollection.AddScoped<IPercentilesOverTimeSeriesQuery, GapAskingPercentilesOverTimeSeriesQuery>();
            // Registered as itself as well as as the background job, because emptying the queue is
            // something a caller can ask for at a moment of its choosing - which is the only way a
            // test can observe this at all, since a test host runs no background work.
            serviceCollection.AddSingleton<OverTimeHistoryFiller>();
            serviceCollection.AddSingleton<IOverTimeHistoryFiller>(services => services.GetRequiredService<OverTimeHistoryFiller>());
            serviceCollection.AddSingleton<IOverTimeHistoryFillActivity>(services => services.GetRequiredService<OverTimeHistoryFiller>());
            serviceCollection.AddHostedService(services => services.GetRequiredService<OverTimeHistoryFiller>());
            serviceCollection.AddScoped<ProcessBehaviorSeriesQuery>();
            serviceCollection.AddScoped<IProcessBehaviorSeriesQuery, GapAskingProcessBehaviorSeriesQuery>();

            return serviceCollection;
        }

        public static IRequestExecutorBuilder AddFlowMetricsToSchema(this IRequestExecutorBuilder schema)
            => schema
                .AddType<FlowMetricsType>()
                .AddType<FlowMetricsOnDayType>()
                .AddType<CycleTimesType>()
                .AddType<ItemsPerDayType>()
                .AddType<FlowItemType>()
                .AddType<ProcessBehaviourType>()
                .AddType<FeatureSizesType>()
                .AddObjectType<FlowItemEstimate>(estimate => estimate.Name("ItemEstimate"))
                .AddObjectType<EstimationVsCycleTimeDiagnostics>(diagnostics => diagnostics.Name("EstimationDiagnostics"))
                .AddObjectType<EstimationVsCycleTimeDataPoint>(point => point.Name("EstimateDataPoint"))
                .AddObjectType<FeatureEstimationDataPoint>(estimation => estimation.Name("FeatureEstimation"))
                .AddObjectType<SleRiskDto>(risk => risk.Name("SleRisk"))
                .AddObjectType<ForecastInputCandidatesDto>(candidates => candidates.Name("ForecastInputCandidates"))
                .AddObjectType<FeatureCandidateDto>(candidate => candidate.Name("FeatureCandidate"))
                .AddTypeExtension<UnitFlowMetricsField>()
                .AddTypeExtension<ThroughputFields>()
                .AddTypeExtension<ArrivalsFields>()
                .AddTypeExtension<WorkInProgressFields>()
                .AddTypeExtension<PredictabilityFields>()
                .AddTypeExtension<CycleTimeFields>()
                .AddTypeExtension<CycleTimesOfDefinitionFields>()
                .AddTypeExtension<WithinSleFields>()
                .AddTypeExtension<AgePercentileFields>()
                .AddTypeExtension<UnitFlowMetricsOnDayField>()
                .AddTypeExtension<ItemsInProgressFields>()
                .AddTypeExtension<ProcessBehaviourFields>()
                .AddTypeExtension<OverTimeFields>()
                .AddTypeExtension<TimePerStateFields>()
                .AddTypeExtension<FlowEfficiencyFields>()
                .AddTypeExtension<BlockedFields>()
                .AddTypeExtension<BlockedItemsFields>()
                .AddTypeExtension<FeatureSizeFields>()
                .AddTypeExtension<FeatureSizesFields>()
                .AddTypeExtension<EstimationFields>()
                .AddTypeExtension<EstimateItemsFields>()
                .AddTypeExtension<FeaturesInProgressFields>()
                .AddTypeExtension<FeaturesWorkedOnFields>()
                .AddTypeExtension<UnitSleRiskField>()
                .AddTypeExtension<UnitForecastInputField>()
                .AddTypeExtension<UnitItemFieldsField>();
    }
}
