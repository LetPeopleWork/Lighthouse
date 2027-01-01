using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    public static class CardRepositoryReaderRegistration
    {
        public static IServiceCollection AddCardRepositoryReader(this IServiceCollection services)
        {
            services.TryAddSingleton(TimeProvider.System);
            services.AddSingleton(CardRepositoryReadSettings.Default);
            services.AddSingleton<RecentReads>();
            services.AddSingleton<ICardRepositoryReader, GitCardRepositoryReader>();

            // A redirect is never followed, because the token would go with it. The time limit is that of the whole read. The
            // client writes no log of its own, so no header can end up in one.
            services.AddHttpClient(GitCardRepositoryReader.HttpClientName, client => client.Timeout = Timeout.InfiniteTimeSpan)
                .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = false })
                .RemoveAllLoggers();
            return services;
        }
    }
}
