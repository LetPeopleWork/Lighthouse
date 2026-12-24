using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Persistence;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.FlowMetrics;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Tests.Integration.Containers;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.Acceptance.OneStructure;
using Microsoft.Extensions.Time.Testing;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.OrganisationSetup;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Adapters.Persistence;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Services.Implementation;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Startup;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Services.Interfaces.Update;
using Lighthouse.Backend.Services.Implementation.BackgroundServices.Update;
using Lighthouse.Backend.Tests.Architecture;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.OneStructure
{
    /// <summary>
    /// Organisation set-up as the product builds it, with the reactions to a deleted unit as the start-up code
    /// registers them. The update queue, the forecast trigger, the licence and the signed-in person are doubles.
    /// </summary>
    internal static class UnitServicesAsTheProductBuildsThem
    {
        private static readonly DateTimeOffset Now = new(2026, 11, 28, 9, 0, 0, TimeSpan.Zero);

        public static void Register(IServiceCollection services, IReadOnlyList<ServiceDescriptor> reactionsToADeletedUnit, QueueThatRunsAtOnce queue, UnitEventsSeen seen, ForecastsAskedFor forecastsAskedFor)
        {
            services.AddOptions();
            services.AddSingleton<TimeProvider>(new FakeTimeProvider(Now));

            services.AddScoped<TeamRepository>();

            services.AddScoped<IRepository<Team>>(provider => provider.GetRequiredService<TeamRepository>());
            services.AddScoped<PortfolioRepository>();
            services.AddScoped<IPortfolioRepository>(provider => provider.GetRequiredService<PortfolioRepository>());
            services.AddScoped<Lighthouse.Backend.Modules.WorkItems.Contracts.IFeatureWorkReader, Lighthouse.Backend.Modules.WorkItems.Adapters.Persistence.FeatureWorkReader>();
            services.AddScoped<Lighthouse.Backend.Modules.Refinement.Application.IRefinementSettingsStore, Lighthouse.Backend.Modules.Refinement.Adapters.Persistence.RefinementSettingsStore>();
            services.AddScoped<IRepository<Portfolio>>(provider => provider.GetRequiredService<PortfolioRepository>());
            services.AddScoped<ITerminologyStore, TerminologyStore>();
            services.AddScoped<IRefreshLogStore, RefreshLogStore>();
            services.AddScoped<IRepository<WorkTrackingSystemConnection>, WorkTrackingSystemConnectionRepository>();
            services.AddScoped<IConnectionReader, ConnectionReader>();
            services.AddScoped<IConnectionCheck, Lighthouse.Backend.Modules.TrackerIntegration.Application.ConnectionCheck>();
            services.AddScoped<IConnectionCredentials, Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.ConnectionCredentials>();
            services.AddScoped<IConnectionStore, ConnectionStore>();
            services.AddScoped<Lighthouse.Backend.Modules.TrackerIntegration.Application.OAuth.IOAuthCredentialStore, OAuthCredentialStore>();
            services.AddScoped<IApiKeyRepository, ApiKeyRepository>();
            services.AddScoped<TerminologySeeder>();
            services.AddScoped<Lighthouse.Backend.API.Helpers.OwnerSettingRefusals>();

            services.AddOrganisationSetup();
            services.AddOrganisationStructure();
            services.AddAccess();
            services.AddFlowMetrics();

            services.AddScoped(_ => new Mock<IAppSettingService>().Object);
            services.AddScoped(_ => new Mock<ILicenseService>().Object);
            services.AddScoped(_ => new Mock<ICurrentUserProfileService>().Object);
            services.AddScoped<IRefreshLogService, RefreshLogService>();
            services.AddSingleton<IOrphanedFeatureCleanupService, OrphanedFeatureCleanupService>();
            services.AddSingleton<IUnitRefresh>(forecastsAskedFor);
            services.AddSingleton<IUpdateQueueService>(queue);
            services.AddSingleton<IDomainEventDispatcher, DomainEventDispatcher>();

            foreach (var reaction in reactionsToADeletedUnit)
            {
                services.Add(reaction);
            }

            services.AddSingleton<IDomainEventHandler<UnitCreated>>(seen);
            services.AddSingleton<IDomainEventHandler<UnitDeleted>>(seen);
        }
    }
}
