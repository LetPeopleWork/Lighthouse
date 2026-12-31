namespace Lighthouse.Backend.Platform.Logging
{
    public static class LogLevelRegistration
    {
        public static IServiceCollection AddLogLevelSetting(this IServiceCollection services)
        {
            services.AddScoped<ILogLevelStore, LogLevelStore>();
            services.AddScoped<ILogLevelSetting, LogLevelSetting>();

            return services;
        }
    }
}
