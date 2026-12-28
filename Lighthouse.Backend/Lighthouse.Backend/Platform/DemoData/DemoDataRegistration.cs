namespace Lighthouse.Backend.Platform.DemoData
{
    public static class DemoDataRegistration
    {
        public static IServiceCollection AddDemoData(this IServiceCollection services)
        {
            ArgumentNullException.ThrowIfNull(services);

            services.AddScoped<DemoScenarios>();
            services.AddScoped<DemoDataClearance>();
            services.AddScoped<DemoUnits>();
            services.AddScoped<DemoDeliveries>();
            services.AddScoped<DemoVotes>();
            services.AddScoped<IDemoDataService, DemoDataService>();

            return services;
        }
    }
}
