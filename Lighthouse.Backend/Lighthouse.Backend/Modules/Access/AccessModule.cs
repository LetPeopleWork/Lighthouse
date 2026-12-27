using HotChocolate.Execution.Configuration;
using Lighthouse.Backend.Modules.Access.Adapters.GraphQl;
using Lighthouse.Backend.Modules.Access.Adapters.Persistence;
using Lighthouse.Backend.Modules.Access.Adapters.Startup;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Platform.Seeding;

namespace Lighthouse.Backend.Modules.Access
{
    public static class AccessModule
    {
        public static IServiceCollection AddAccess(this IServiceCollection serviceCollection)
        {
            serviceCollection.AddScoped<IUserProfileReader, UserProfileReader>();
            serviceCollection.AddScoped<IApiKeyPermissionStore, ApiKeyPermissionStore>();
            serviceCollection.AddScoped<IApiKeyManagement, ApiKeyManagement>();
            serviceCollection.AddScoped<IApiKeyCheck, ApiKeyCheck>();
            serviceCollection.AddSingleton<SlowKeyCheckLimit>();
            serviceCollection.AddScoped<IEmbedSessionTokenRepository, EmbedSessionTokenRepository>();
            serviceCollection.AddScoped<IEmbedSessionTokenService, EmbedSessionTokenService>();
            serviceCollection.AddScoped<IFeatureMoveAuthorization, FeatureMoveAuthorization>();
            serviceCollection.AddSingleton<IAuthConfigurationValidator, AuthConfigurationValidator>();
            serviceCollection.AddScoped<IAuthModeResolver, AuthModeResolver>();
            serviceCollection.AddScoped<ICurrentUserProfileService, CurrentUserProfileService>();
            serviceCollection.AddScoped<RequestCaller>();
            serviceCollection.AddScoped<UnitsOpenToReaderLookup>();
            serviceCollection.AddScoped<IUnitsOpenToReaderQuery>(services => services.GetRequiredService<UnitsOpenToReaderLookup>());
            serviceCollection.AddScoped<IRbacAdministrationService, RbacAdministrationService>();
            serviceCollection.AddScoped<IOidcGroupSnapshotWriter, OidcGroupSnapshotWriter>();

            return serviceCollection;
        }

        public static IRequestExecutorBuilder AddAccessToSchema(this IRequestExecutorBuilder schema)
            => schema
                .TryAddTypeInterceptor<UnitAccessCheck>()
                .AddInputObjectType<UnitKey>(unit => unit.Name(nameof(UnitKey)));

        public static RouteHandlerBuilder RefuseInBlockedMode(this RouteHandlerBuilder address)
            => address.AddEndpointFilter<GraphQlBlockedMode>();

        // Seeders run in the order they are registered, so the composition root calls this at this seeder's turn.
        public static IServiceCollection AddApiKeyOwnerReconciliation(this IServiceCollection serviceCollection)
        {
            serviceCollection.AddScoped<ISeeder, ApiKeyOwnerReconciliationSeeder>();

            return serviceCollection;
        }

        // Called apart from the reconciliation above because other seeders run between the two.
        public static IServiceCollection AddEveryoneSignedInSeeding(this IServiceCollection serviceCollection)
        {
            serviceCollection.AddScoped<ISeeder, EveryoneSignedInSeeder>();

            return serviceCollection;
        }
    }
}
