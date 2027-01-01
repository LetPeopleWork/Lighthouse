using Lighthouse.Backend.Modules.TrackerIntegration.Application;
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
            services.AddSingleton<ICardFolderReader, CardFolderReader>();

            // A redirect is never followed, because the token would go with it. The reader limits the
            // time of each step, so the client does not. It writes no log of its own, so no header can end up in one.
            services.AddHttpClient(GitCardRepositoryReader.HttpClientName, client => client.Timeout = Timeout.InfiniteTimeSpan)
                .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = false })
                .RemoveAllLoggers();
            return services;
        }
    }
}
