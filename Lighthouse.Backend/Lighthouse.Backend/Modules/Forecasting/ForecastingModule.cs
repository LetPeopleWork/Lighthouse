using HotChocolate.Execution.Configuration;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Forecasting.Adapters.Background;
using Lighthouse.Backend.Modules.Forecasting.Adapters.GraphQl;
using Lighthouse.Backend.Modules.Forecasting.Adapters.Persistence;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Forecasting.Application.WriteBack;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Domain;
using Lighthouse.Backend.Platform.Seeding;

namespace Lighthouse.Backend.Modules.Forecasting
{
    public static class ForecastingModule
    {
        public static IServiceCollection AddForecasting(this IServiceCollection serviceCollection)
        {
            serviceCollection.AddForecastService();
            serviceCollection.AddScoped<ManualForecasts>();
            serviceCollection.AddScoped<NewItemForecasts>();
            serviceCollection.AddScoped<Backtests>();
            serviceCollection.AddScoped<ForecastRequests>();
            serviceCollection.AddScoped<IForecastRealityCheckService, ForecastRealityCheckService>();
            serviceCollection.AddScoped<ItemForecastStore>();
            serviceCollection.AddScoped<IItemForecastReader>(sp => sp.GetRequiredService<ItemForecastStore>());
            serviceCollection.AddScoped<IItemForecastStore>(sp => sp.GetRequiredService<ItemForecastStore>());
            serviceCollection.AddScoped<IFeatureForecastContext, FeatureForecastContextReader>();
            serviceCollection.AddScoped<ForecastFilterRuleService>();
            serviceCollection.AddScoped<IForecastFilterRuleService>(sp => sp.GetRequiredService<ForecastFilterRuleService>());
            serviceCollection.AddScoped<IForecastThroughput, ForecastThroughput>();
            serviceCollection.AddScoped<IUpperItemOutlookReader, UpperItemOutlooks>();
            serviceCollection.AddScoped<ForecastingAnswersToFlowMetrics>();
            serviceCollection.AddScoped<IWriteBackService, WriteBackService>();
            serviceCollection.AddScoped<IWriteBackTriggerService, WriteBackTriggerService>();
            serviceCollection.AddScoped<WriteBackValueCalculator>();
            // One instance for the whole application: it is how the update queue tells the collector in a
            // scope which refresh round that scope is working for, and the queue itself lives that long.
            serviceCollection.AddSingleton<WriteBackRoundContext>();
            serviceCollection.AddScoped<IWriteBackCollector, WriteBackCollector>();
            serviceCollection.AddScoped<ISeeder, ForecastInputsForgottenAtStartSeeder>();
            serviceCollection.AddSingleton<IForecastUpdater, ForecastUpdater>();
            serviceCollection.AddSingleton<IDrawStreamFactory, DrawStreamFactory>();
            serviceCollection.AddSingleton(ForecastSimulationLimits.Default);
            serviceCollection.AddSingleton<ForecastSimulation>();
            // Built from the limits the container holds, so the lane has as many threads as a forecast may use runs at
            // once. The container builds it, so it also disposes it, after the hosted services have stopped.
            serviceCollection.AddSingleton(services => new ForecastLane(services.GetRequiredService<ForecastSimulationLimits>())
                .ReportingThreadsThatDidNotFinishTo(services.GetRequiredService<ILogger<ForecastLane>>()));

            return serviceCollection;
        }

        public static IServiceCollection AddForecastService(this IServiceCollection services)
        {
            services.AddScoped<IForecastService, ForecastService>();
            services.AddScoped<IHowManySimulation, HowManySimulation>();
            services.AddScoped<ForecastInputGatherer>();
            services.AddScoped<SimulationRuns>();

            return services;
        }

        public static IRequestExecutorBuilder AddForecastingToSchema(this IRequestExecutorBuilder schema)
            => schema
                .AddDataLoader<FlowItemForecastLoader>()
                .AddTypeExtension<FlowItemForecastField>()
                .AddTypeExtension<UnitManualForecastField>()
                .AddTypeExtension<UnitNewItemForecastField>()
                .AddTypeExtension<UnitBacktestField>()
                .AddTypeExtension<UnitRealityCheckField>()
                .AddTypeExtension<UpdateForecastsField>();

        public static IServiceCollection AddLeafCapacity(this IServiceCollection services)
        {
            services.AddScoped<ILeafCapacityStore, LeafCapacityStore>();

            return services;
        }

        public static IServiceCollection AddForecastFingerprint(this IServiceCollection services)
        {
            services.AddScoped<IForecastInputFingerprintStore, ForecastInputFingerprintStore>();

            return services;
        }
    }
}
