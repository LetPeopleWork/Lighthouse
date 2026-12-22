using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.AzureDevOps;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Jira;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Linear;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.ServiceNow;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.OAuth;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Application
{
    /// <summary>
    /// Provides the authentication schema for each work tracking system.
    /// This is the single source of truth for auth methods and their required options.
    /// </summary>
    public static class AuthenticationMethodSchema
    {
        private const string OAuthKeySuffix = ".oauth";
        private const string JiraUrlDisplayName = "Jira URL";

        private static readonly Dictionary<WorkTrackingSystems, List<AuthenticationMethod>> MethodsBySystem = new()
        {
            {
                WorkTrackingSystems.AzureDevOps,
                [
                    new AuthenticationMethod
                    {
                        Key = AuthenticationMethodKeys.AzureDevOpsPat,
                        DisplayName = "Personal Access Token",
                        Options =
                        [
                            new AuthenticationMethodOption { Key = AzureDevOpsWorkTrackingOptionNames.Url, DisplayName = "Organization URL", IsSecret = false, IsAddress = true },
                            new AuthenticationMethodOption { Key = AzureDevOpsWorkTrackingOptionNames.PersonalAccessToken, DisplayName = "Personal Access Token", IsSecret = true }
                        ]
                    },
                    new AuthenticationMethod
                    {
                        Key = AuthenticationMethodKeys.AzureDevOpsOAuth,
                        DisplayName = "Azure DevOps (OAuth)",
                        IsPremium = true,
                        Options =
                        [
                            new AuthenticationMethodOption { Key = AzureDevOpsWorkTrackingOptionNames.Url, DisplayName = "Organization URL", IsSecret = false, IsAddress = true },
                            new AuthenticationMethodOption { Key = OAuthWorkTrackingOptionNames.ClientId, DisplayName = "Client ID", IsSecret = false },
                            new AuthenticationMethodOption { Key = OAuthWorkTrackingOptionNames.TenantId, DisplayName = "Directory (Tenant) ID", IsSecret = false },
                            new AuthenticationMethodOption { Key = OAuthWorkTrackingOptionNames.ClientSecret, DisplayName = "Client Secret", IsSecret = true }
                        ]
                    }
                ]
            },
            {
                WorkTrackingSystems.Jira,
                [
                    new AuthenticationMethod
                    {
                        Key = AuthenticationMethodKeys.JiraCloud,
                        DisplayName = "Jira Cloud (API Token)",
                        Options =
                        [
                            new AuthenticationMethodOption { Key = JiraWorkTrackingOptionNames.Url, DisplayName = JiraUrlDisplayName, IsSecret = false, IsAddress = true },
                            new AuthenticationMethodOption { Key = JiraWorkTrackingOptionNames.Username, DisplayName = "Username (Email)", IsSecret = false },
                            new AuthenticationMethodOption { Key = JiraWorkTrackingOptionNames.ApiToken, DisplayName = "API Token", IsSecret = true }
                        ]
                    },
                    new AuthenticationMethod
                    {
                        Key = AuthenticationMethodKeys.JiraDataCenter,
                        DisplayName = "Jira Data Center (Personal Access Token)",
                        Options =
                        [
                            new AuthenticationMethodOption { Key = JiraWorkTrackingOptionNames.Url, DisplayName = JiraUrlDisplayName, IsSecret = false, IsAddress = true },
                            new AuthenticationMethodOption { Key = JiraWorkTrackingOptionNames.ApiToken, DisplayName = "Personal Access Token", IsSecret = true }
                        ]
                    },
                    new AuthenticationMethod
                    {
                        Key = AuthenticationMethodKeys.JiraScopedToken,
                        DisplayName = "Jira Cloud (Scoped Access Token)",
                        Options =
                        [
                            new AuthenticationMethodOption { Key = JiraWorkTrackingOptionNames.Url, DisplayName = JiraUrlDisplayName, IsSecret = false, IsAddress = true },
                            new AuthenticationMethodOption { Key = JiraWorkTrackingOptionNames.Username, DisplayName = "Username (Email)", IsSecret = false },
                            new AuthenticationMethodOption { Key = JiraWorkTrackingOptionNames.ApiToken, DisplayName = "Scoped Access Token", IsSecret = true }
                        ]
                    },
                    new AuthenticationMethod
                    {
                        Key = AuthenticationMethodKeys.JiraOAuth,
                        DisplayName = "Jira Cloud (OAuth)",
                        IsPremium = true,
                        Options =
                        [
                            new AuthenticationMethodOption { Key = JiraWorkTrackingOptionNames.Url, DisplayName = JiraUrlDisplayName, IsSecret = false, IsAddress = true },
                            new AuthenticationMethodOption { Key = OAuthWorkTrackingOptionNames.ClientId, DisplayName = "Client ID", IsSecret = false },
                            new AuthenticationMethodOption { Key = OAuthWorkTrackingOptionNames.ClientSecret, DisplayName = "Client Secret", IsSecret = true }
                        ]
                    }
                ]
            },
            {
                WorkTrackingSystems.Linear,
                [
                    new AuthenticationMethod
                    {
                        Key = AuthenticationMethodKeys.LinearApiKey,
                        DisplayName = "API Key",
                        Options =
                        [
                            new AuthenticationMethodOption { Key = LinearWorkTrackingOptionNames.ApiKey, DisplayName = "API Key", IsSecret = true }
                        ]
                    }
                ]
            },
            {
                WorkTrackingSystems.Csv,
                [
                    new AuthenticationMethod
                    {
                        Key = AuthenticationMethodKeys.None,
                        DisplayName = "No Authentication",
                        Options = []
                    }
                ]
            },
            {
                WorkTrackingSystems.ServiceNow,
                [
                    new AuthenticationMethod
                    {
                        Key = AuthenticationMethodKeys.ServiceNowBasic,
                        DisplayName = "Username and Password",
                        Options =
                        [
                            new AuthenticationMethodOption { Key = ServiceNowWorkTrackingOptionNames.InstanceUrl, DisplayName = "ServiceNow Instance URL", IsSecret = false, IsAddress = true },
                            new AuthenticationMethodOption { Key = ServiceNowWorkTrackingOptionNames.Username, DisplayName = "Username", IsSecret = false },
                            new AuthenticationMethodOption { Key = ServiceNowWorkTrackingOptionNames.Password, DisplayName = "Password", IsSecret = true }
                        ]
                    }
                ]
            }
        };

        public static List<AuthenticationMethod> GetMethodsForSystem(WorkTrackingSystems system)
        {
            return MethodsBySystem.TryGetValue(system, out var methods)
                ? methods
                : throw new NotSupportedException($"No authentication methods defined for {system}");
        }

        public static AuthenticationMethod? GetMethodByKey(WorkTrackingSystems system, string key)
        {
            return GetMethodsForSystem(system).FirstOrDefault(m => m.Key == key);
        }

        public static HashSet<string> GetAddressKeys(WorkTrackingSystems system)
        {
            return [.. GetMethodsForSystem(system).SelectMany(method => method.Options).Where(option => option.IsAddress).Select(option => option.Key)];
        }

        /// <summary>
        /// The secrets a connection sends to its tracker. The client secret goes to the sign-in service of the
        /// tracker's vendor instead, so it is not one of them.
        /// </summary>
        public static IEnumerable<string> GetKeysOfSecretsSentToTheTracker(AuthenticationMethod method)
        {
            return method.Options.Where(option => option.IsSecret && option.Key != OAuthWorkTrackingOptionNames.ClientSecret).Select(option => option.Key);
        }

        public static bool SignsInAtTheTracker(string key) => key.EndsWith(OAuthKeySuffix, StringComparison.Ordinal);

        public static string GetDisplayName(WorkTrackingSystems system, string key)
        {
            var method = GetMethodByKey(system, key);
            return method?.DisplayName ?? key;
        }

        public static IEnumerable<string> GetOAuthProviderKeys()
        {
            return MethodsBySystem.Values
                .SelectMany(methods => methods)
                .Select(method => method.Key)
                .Where(SignsInAtTheTracker)
                .Distinct(StringComparer.Ordinal);
        }
    }
}
