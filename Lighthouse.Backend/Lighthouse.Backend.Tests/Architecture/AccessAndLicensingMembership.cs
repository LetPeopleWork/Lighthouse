namespace Lighthouse.Backend.Tests.Architecture
{
    /// <summary>
    /// The types that make up Access and Licensing, measured from the compiled code, by name without their namespace so the
    /// same lists hold before and after the move into Modules/Access and Modules/Licensing. Each list is the layer the type
    /// goes to: Domain reaches only the shared Models and the base library, Adapters.GraphQl holds what guards the GraphQL schema, Adapters.Http holds the ASP.NET pieces, Adapters.Persistence holds the readers and stores over the database context, Adapters.Startup holds the seeders, and
    /// Application holds the rest, the interfaces included. ModelsTypesThatMoveIntoAccess holds the shared Models types Access
    /// may take with it. A name the code holds twice is written with its namespace. The embed-session file declares
    /// EmbedHandshakeOutcome as a second top-level type, so Access lists one type more than it has files.
    /// </summary>
    internal static class AccessAndLicensingMembership
    {
        public static IReadOnlyList<string> AccessDomain { get; } =
        [
            "ApiKeyOwner",
            "ApiKeyPrincipalFactory",
            "ApiKeyRightsVerdict",
            "ApiKeyText",
            "ApiKeyWithPermissions",
            "AskedScope",
            "BlockedModeRefusal",
            "BootstrapPolicy",
            "CurrentUserProfileStatus",
            "EmbedHandshakeOutcome",
            "EmbedSessionTokenRedemption",
            "GroupClaimParser",
            "GroupRuleUniquenessPolicy",
            "LastSystemAdminPolicy",
            "PermissionRowChange",
            "RoleInScope",
            "UserWithPermissions",
        ];

        public static IReadOnlyList<string> AccessApplication { get; } =
        [
            "ApiKeyCheck",
            "ApiKeyManagement",
            "AuthConfigurationValidator",
            "AuthModeResolver",
            "CallerApiKeyRights",
            "CurrentUserProfileService",
            "EmbedSessionTokenService",
            "FeatureMoveAuthorization",
            "IApiKeyCheck",
            "IApiKeyManagement",
            "IApiKeyPermissionStore",
            "IAuthConfigurationValidator",
            "ICurrentUserProfileService",
            "IEmbedSessionTokenRepository",
            "IEmbedSessionTokenService",
            "IFeatureMoveAuthorization",
            "IOidcGroupSnapshotWriter",
            "IUserProfileReader",
            "OidcGroupSnapshotWriter",
            "RbacAdministrationService",
            "SlowKeyCheckLimit",
            "UnitDeletedMembershipCleanupHandler",
            "UnitsOpenToReaderLookup",
        ];

        public static IReadOnlyList<string> AccessContracts { get; } =
        [
            "ChecksAccessItselfAttribute",
            "FeatureReadability",
            "IAuthModeResolver",
            "IRbacAdministrationService",
            "IUnitsOpenToReaderQuery",
            "NeedsRightAttribute",
            "RequestCaller",
            "RightOnLevel",
            "UnitKey",
            "UnitReadAttribute",
            "UnitRefusalCodes",
            "UnitsOpenToReader",
            "UnitWriteAttribute",
        ];

        public static IReadOnlyList<string> AccessAdaptersGraphQl { get; } =
        [
            "GraphQlBlockedMode",
            "UnitAccessCheck",
        ];

        public static IReadOnlyList<string> AccessAdaptersHttp { get; } =
        [
            "AccessMarkerAttribute",
            "ApiKeyAuthenticationHandler",
            "BlockedModeFilter",
            "CheckedInHandlerAttribute",
            "DisabledAuthenticationHandler",
            "RbacGuardAttribute",
            "SignedInOnlyAttribute",
            "SmartAuthSchemeSelector",
        ];

        public static IReadOnlyList<string> AccessAdaptersPersistence { get; } =
        [
            "ApiKeyPermissionStore",
            "EmbedSessionTokenRepository",
            "UserProfileReader",
        ];

        public static IReadOnlyList<string> AccessAdaptersStartup { get; } =
        [
            "ApiKeyOwnerReconciliationSeeder",
            "EveryoneSignedInSeeder",
        ];

        public static IReadOnlyList<string> AccessModuleRoot { get; } =
        [
            "AccessModule",
        ];

        public static IReadOnlyList<string> LicensingDomain { get; } =
        [
            "ChangeRefusal",
            "FreeTierLimit",
            "FreeTierLimits",
        ];

        public static IReadOnlyList<string> LicensingApplication { get; } =
        [
            "ChangeEligibility",
            "ILicenseStore",
            "ILicenseVerifier",
            "LicenseService",
            "LicenseVerifier",
            "UnitChangeEligibility",
        ];

        public static IReadOnlyList<string> LicensingContracts { get; } =
        [
            "DefaultFreeTierLimit",
            "FreeTierAdditionalFields",
            "ILicenseService",
        ];

        public static IReadOnlyList<string> LicensingAdaptersPersistence { get; } =
        [
            "LicenseStore",
        ];

        public static IReadOnlyList<string> LicensingAdaptersHttp { get; } =
        [
            "LicenseGuardAttribute",
        ];

        public static IReadOnlyList<string> LicensingModuleRoot { get; } =
        [
            "LicensingModule",
        ];

        public static IReadOnlyList<string> ModelsTypesThatMoveIntoAccess { get; } =
        [
            "ApiKeyOwnerResolutionState",
            "ApiKeyValidationResult",
            "AuthConfigurationValidationResult",
            "EffectiveAccess",
        ];
    }
}
