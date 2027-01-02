using HotChocolate.Execution.Configuration;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Startup;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.LevelDefaults;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.OptionalFeatures;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.Seeding;

namespace Lighthouse.Backend.Modules.OrganisationSetup
{
    public static class OrganisationSetupModule
    {
        public static IServiceCollection AddOrganisationSetup(this IServiceCollection serviceCollection)
        {
            serviceCollection.AddScoped<IWorkTrackingSystemConnectionUsage, WorkTrackingSystemConnectionUsage>();
            serviceCollection.AddScoped<IAppSettingService, AppSettingService>();
            serviceCollection.AddScoped<IAppSettingStore, AppSettingStore>();
            serviceCollection.AddScoped<IAllowedFolders, AllowedFolders>();
            serviceCollection.AddScoped<IOptionalFeatureReader, OptionalFeatureReader>();
            serviceCollection.AddScoped<IOptionalFeatureStore, OptionalFeatureStore>();
            serviceCollection.AddScoped<IFeatureOrderingPolicyProvider, FeatureOrderingPolicyProvider>();
            serviceCollection.AddScoped<IFeatureOrdering, FeatureOrdering>();
            serviceCollection.AddScoped<IFeatureRankSeeder, FeatureRankSeeder>();
            serviceCollection.AddScoped<Lighthouse.Backend.Modules.OrganisationSetup.Application.OptionalFeatures.DefaultOptionalFeatureApplier>();
            serviceCollection.AddScoped<Lighthouse.Backend.Modules.OrganisationSetup.Application.OptionalFeatures.IOptionalFeatureApplier, Lighthouse.Backend.Modules.OrganisationSetup.Application.OptionalFeatures.FeatureOrderingApplier>();
            serviceCollection.AddScoped<Lighthouse.Backend.Modules.OrganisationSetup.Application.OptionalFeatures.OptionalFeatureApplierRegistry>();
            serviceCollection.AddScoped<SetUpLicence>();
            serviceCollection.AddScoped<OptionalFeatureSwitching>();
            serviceCollection.AddScoped<EveryUnitRefresh>();
            serviceCollection.AddScoped<IFeatureRankingService, FeatureRankingService>();
            serviceCollection.AddScoped<ITerminologyService, TerminologyService>();
            serviceCollection.AddScoped<ITerminologyStore, TerminologyStore>();
            serviceCollection.AddScoped<IBlackoutPeriodStore, BlackoutPeriodStore>();
            serviceCollection.AddScoped<IRecurringBlackoutRuleStore, RecurringBlackoutRuleStore>();
            serviceCollection.AddScoped<IBlackoutPeriodService, BlackoutPeriodService>();
            serviceCollection.AddScoped<IRecurringBlackoutRuleService, RecurringBlackoutRuleService>();
            serviceCollection.AddScoped<Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections.DefaultsNamingFields>();
            serviceCollection.AddScoped<AdditionalFieldsInASave>();
            serviceCollection.AddScoped<ConnectionLicence>();
            serviceCollection.AddScoped<ConnectionChanges>();
            serviceCollection.AddScoped<IConnectionSaveService, Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections.ConnectionSaveService>();
            serviceCollection.AddScoped<Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections.IAdditionalFieldsAdministration, Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections.AdditionalFieldsAdministrationService>();
            serviceCollection.AddScoped<Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections.IWriteBackMappingsAdministration, Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections.WriteBackMappingsAdministrationService>();
            serviceCollection.AddScoped<IUnitItemTypes, UnitItemTypes>();
            serviceCollection.AddScoped<IUnitLifecycle, UnitLifecycleService>();
            serviceCollection.AddScoped<IUnitSettings, UnitSettingsService>();
            serviceCollection.AddScoped<IUnitDirectory, UnitDirectory>();
            serviceCollection.AddScoped<IUnitReader, UnitReader>();
            serviceCollection.AddScoped<IUnitStore, UnitStore>();

            return serviceCollection;
        }

        public static IRequestExecutorBuilder AddOrganisationSetupToSchema(this IRequestExecutorBuilder schema)
            => schema
                .AddTypeExtension<UnitQuery>()
                .AddTypeExtension<TerminologyFields>()
                .AddTypeExtension<SaveTerminologyField>()
                .AddTypeExtension<OptionalFeatureFields>()
                .AddTypeExtension<SetOptionalFeatureField>()
                .AddTypeExtension<DataFreshnessFields>()
                .AddTypeExtension<SetDataFreshnessField>()
                .AddTypeExtension<RefreshEveryUnitField>()
                .AddTypeExtension<BlackoutCalendarFields>()
                .AddDataLoader<MappedOnLoader>()
                .AddTypeExtension<LevelFields>()
                .AddTypeExtension<LevelMappedOnFields>()
                .AddTypeExtension<ChangeLevelFields>()
                .AddTypeExtension<UpgradeNoteFields>()
                .AddTypeExtension<ConnectionMappingFields>()
                .AddTypeExtension<ConnectionMappingChangeFields>()
                .AddTypeExtension<MappingCopyFields>()
                .AddInputObjectType<StartingTypesInput>(input => input.Name("StartingTypes"))
                .AddInputObjectType<LevelDefaultsEditInput>(input => input.Name("LevelDefaultsEdit"))
                .AddInputObjectType<ParentSourceInput>(input => input.Name("ParentSourceEntry"))
                .AddInputObjectType<EstimationInput>(input => input.Name("EstimationEntry"))
                .AddTypeExtension<DismissUpgradeNoteField>()
                .AddTypeExtension<ChangeBlackoutCalendarFields>()
                .AddType<UnitType>()
                .AddDataLoader<ConnectionUsageLoader>()
                .AddTypeExtension<ConnectionUsageField>()
                .AddTypeExtension<ConnectionChangeFields>()
                .AddDataLoader<AdditionalFieldsLoader>()
                .AddTypeExtension<AdditionalFieldsField>()
                .AddDataLoader<ConnectionDefaultsLoader>()
                .AddTypeExtension<ConnectionDefaultsField>()
                .AddTypeExtension<SaveAdditionalFieldsField>()
                .AddInputObjectType<AdditionalFieldsEditInput>(input => input.Name("AdditionalFieldsEdit"))
                .AddInputObjectType<AdditionalFieldInput>(input => input.Name("AdditionalFieldEntry"))
                .AddDataLoader<WriteBackMappingsLoader>()
                .AddTypeExtension<WriteBackMappingsField>()
                .AddTypeExtension<SaveWriteBackMappingsField>()
                .AddInputObjectType<WriteBackMappingsEditInput>(input => input.Name("WriteBackMappingsEdit"))
                .AddInputObjectType<WriteBackMappingInput>(input => input.Name("WriteBackMappingEntry"))
                .AddInputObjectType<NewConnectionInput>(input => input.Name("NewConnection"))
                .AddInputObjectType<ConnectionEditInput>(input => input.Name("ConnectionEdit"));

        // Seeders run in the order they are registered, so the composition root calls each of these at its turn.
        public static IServiceCollection AddAppSettingSeeding(this IServiceCollection services)
        {
            services.AddScoped<ISeeder, AppSettingSeeder>();

            return services;
        }

        public static IServiceCollection AddOptionalFeatureAndTerminologySeeding(this IServiceCollection services)
        {
            services.AddScoped<ISeeder, OptionalFeatureSeeder>();
            services.AddScoped<ISeeder, TerminologySeeder>();

            return services;
        }

        public static IServiceCollection AddCategoryListNormalisation(this IServiceCollection services)
        {
            services.AddScoped<ISeeder, CategoryListNormalisationSeeder>();

            return services;
        }

        public static IServiceCollection AddOrganisationStructure(this IServiceCollection services)
        {
            services.AddScoped<IOrganisationStructureStore, OrganisationStructureStore>();
            services.AddScoped<IConnectionMappingStore, ConnectionMappingStore>();
            services.AddScoped<IOrganisationStructureQuery, OrganisationStructureQuery>();
            services.AddScoped<ILevelAdministration, LevelAdministrationService>();
            services.AddScoped<LevelChanges>();
            services.AddScoped<LevelRenaming>();
            services.AddScoped<IUpgradeNoteDismissal, UpgradeNoteDismissalService>();
            services.AddScoped<IDemoLevels, DemoLevels>();
            services.AddScoped<IConnectionMappingAdministration, ConnectionMappingAdministrationService>();
            services.AddScoped<ILevelDefaultsAdministration, LevelDefaultsAdministrationService>();
            services.AddScoped<LevelAddBack>();
            services.AddScoped<ConnectionMappingSweep>();
            services.AddScoped<LevelTerminologyRows>();
            services.AddScoped<ITerminologyRows>(provider => provider.GetRequiredService<ITerminologyStore>());
            services.AddScoped<ILevelUnitCount, LevelUnitCount>();
            services.AddScoped<IUpgradeNoteDismissalStore, UpgradeNoteDismissalStore>();
            services.AddScoped<IUpgradeNoteSources, UpgradeNoteSources>();
            services.AddScoped<ISeeder, OrganisationStructureMigrator>();
            services.AddScoped<ISeeder, LevelFreshnessSeeder>();
            services.AddScoped<ISeeder, LevelDefaultsSeeder>();
            services.AddScoped<LevelFreshnessService>();
            services.AddScoped<ILevelFreshnessSettings>(provider => provider.GetRequiredService<LevelFreshnessService>());
            services.AddScoped<IDataFreshnessPolicy>(provider => provider.GetRequiredService<LevelFreshnessService>());

            return services;
        }
    }
}
