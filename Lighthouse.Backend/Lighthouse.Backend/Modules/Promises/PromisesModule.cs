using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Promises.Adapters.Persistence;
using Lighthouse.Backend.Modules.Promises.Application;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.Promises
{
    public static class PromisesModule
    {
        public static IServiceCollection AddPromises(this IServiceCollection serviceCollection)
        {
            serviceCollection.AddScoped<DeliveryRepository>();
            serviceCollection.AddScoped<IDeliveryRepository>(services => services.GetRequiredService<DeliveryRepository>());
            serviceCollection.AddScoped<IRepository<Delivery>>(services => services.GetRequiredService<DeliveryRepository>());
            serviceCollection.AddScoped<IDeliveryRuleService, DeliveryRuleService>();
            serviceCollection.AddScoped<IDeliverySourceResolver, DeliverySourceResolver>();
            serviceCollection.AddScoped<IDeliverySourceSyncService, DeliverySourceSyncService>();
            serviceCollection.AddScoped<IDeliveryForecastBlockRenderer, DeliveryForecastBlockRenderer>();
            serviceCollection.AddScoped<IDeliveryForecastPublishingService, DeliveryForecastPublishingService>();
            serviceCollection.AddScoped<DeliveryMetricValuesProjector>();
            serviceCollection.AddScoped<DeliveryContentsReader>();
            serviceCollection.AddScoped<IDeliveryNoteStore, DeliveryNoteStore>();
            serviceCollection.AddScoped<DeliveryNoteQueries>();
            serviceCollection.AddScoped<DeliveryNoteCommands>();

            return serviceCollection;
        }
    }
}
