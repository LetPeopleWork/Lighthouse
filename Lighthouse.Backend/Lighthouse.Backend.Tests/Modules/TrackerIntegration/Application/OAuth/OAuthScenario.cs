using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.OAuth;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.OAuth;
using Lighthouse.Backend.Modules.TrackerIntegration.Application.OAuth;
using Lighthouse.Backend.Platform.Encryption;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Application.OAuth
{
    /// <summary>
    /// One connection that signs in with OAuth: its stored client, the moment the tests run at, and doubles for the
    /// provider and the encryption.
    /// </summary>
    internal static class OAuthScenario
    {
        public const int ConnectionId = 42;
        public const string ProviderKey = "jira.oauth";
        public const string EncryptedClientId = "enc-client-id";
        public const string EncryptedClientSecret = "enc-client-secret";
        public const string PlaintextClientId = "client-id-123";
        public const string PlaintextClientSecret = "client-secret-xyz";

        public static readonly DateTimeOffset Now = new(2026, 5, 14, 12, 0, 0, TimeSpan.Zero);

        private static readonly string[] DefaultProviderScopes = ["read:jira-work"];

        public static Mock<IOAuthProvider> AProvider()
        {
            var provider = new Mock<IOAuthProvider>();
            provider.SetupGet(p => p.ProviderKey).Returns(ProviderKey);
            provider.Setup(p => p.ScopesFor(It.IsAny<WorkItemRights>())).Returns(DefaultProviderScopes);
            return provider;
        }

        public static Mock<IOAuthProviderRegistry> ARegistryHolding(IOAuthProvider provider)
        {
            var registry = new Mock<IOAuthProviderRegistry>();
            registry.Setup(r => r.GetByKey(ProviderKey)).Returns(provider);
            return registry;
        }

        public static Mock<ICryptoService> ACryptoServiceThatReadsTheStoredClient()
        {
            var cryptoService = new Mock<ICryptoService>();
            cryptoService.Setup(c => c.Decrypt(EncryptedClientId)).Returns(PlaintextClientId);
            cryptoService.Setup(c => c.Decrypt(EncryptedClientSecret)).Returns(PlaintextClientSecret);
            return cryptoService;
        }

        public static WorkTrackingSystemConnection CreateOAuthConnection(int id, string authenticationMethodKey)
        {
            var connection = new WorkTrackingSystemConnection
            {
                Id = id,
                Name = "OAuth Connection",
                WorkTrackingSystem = WorkTrackingSystems.Jira,
                AuthenticationMethodKey = authenticationMethodKey,
            };
            connection.Options.Add(new WorkTrackingSystemConnectionOption
            {
                Key = OAuthWorkTrackingOptionNames.ClientId,
                Value = EncryptedClientId,
                IsSecret = false,
            });
            connection.Options.Add(new WorkTrackingSystemConnectionOption
            {
                Key = OAuthWorkTrackingOptionNames.ClientSecret,
                Value = EncryptedClientSecret,
                IsSecret = true,
            });
            return connection;
        }
    }
}
