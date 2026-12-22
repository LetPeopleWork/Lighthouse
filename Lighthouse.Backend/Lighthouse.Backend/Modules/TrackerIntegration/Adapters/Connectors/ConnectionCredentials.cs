using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Jira;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.OAuth;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.Encryption;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors
{
    internal sealed class ConnectionCredentials(ICryptoService cryptoService) : IConnectionCredentials
    {
        public CredentialReentry Judge(WorkTrackingSystemConnection stored, WorkTrackingSystemConnection proposed)
        {
            if (stored.WorkTrackingSystem == proposed.WorkTrackingSystem && AddressesOf(stored).SetEquals(AddressesOf(proposed)))
            {
                return new CredentialReentry.AddressKept();
            }

            if (AuthenticationMethodSchema.SignsInAtTheTracker(proposed.AuthenticationMethodKey))
            {
                return new CredentialReentry.SignInNeeded();
            }

            List<string> missing = [.. SecretsNeededBy(proposed, stored).Where(key => !IsEnteredAgain(key, stored, proposed))];
            return missing.Count == 0 ? new CredentialReentry.EnteredAgain() : new CredentialReentry.SecretMissing(missing);
        }

        public void ForgetFormerSecrets(WorkTrackingSystemConnection stored, WorkTrackingSystemConnection moved)
            => moved.Options.RemoveAll(option => option.IsSecret && option.Key != OAuthWorkTrackingOptionNames.ClientSecret && !IsEnteredAgain(option.Key, stored, moved));

        public WorkTrackingSystemConnection Fill(WorkTrackingSystemConnection stored, WorkTrackingSystemConnection proposed)
        {
            foreach (var option in proposed.Options.Where(option => option.IsSecret && string.IsNullOrEmpty(option.Value)))
            {
                option.Value = stored.Options.SingleOrDefault(candidate => candidate.Key == option.Key)?.Value ?? option.Value;
            }

            return proposed;
        }

        public void EncryptTyped(WorkTrackingSystemConnection created)
        {
            foreach (var option in created.Options.Where(option => option.IsSecret && !string.IsNullOrEmpty(option.Value)))
            {
                option.Value = cryptoService.Encrypt(option.Value);
            }
        }

        public IEnumerable<string> SecretsThatCannotBeRead(WorkTrackingSystemConnection connection)
            => ConnectionSecrets.FieldsThatCannotBeRead(connection, cryptoService);

        // Compared as the connection is stored, and letter by letter: an address that only looks alike may be
        // another server. One given twice counts with both values, because either could be the one that is asked.
        private static HashSet<string> AddressesOf(WorkTrackingSystemConnection connection)
        {
            var addressKeys = AuthenticationMethodSchema.GetAddressKeys(connection.WorkTrackingSystem);
            return connection.Options
                .Where(option => addressKeys.Contains(option.Key) && !string.IsNullOrEmpty(option.Value))
                .Select(option => JiraSiteAddress.ForOption(connection.WorkTrackingSystem, option.Key, option.Value))
                .ToHashSet(StringComparer.Ordinal);
        }

        // A tracker with a single way to sign in uses it whatever the connection names. Otherwise a method nobody
        // knows says nothing about its secret, so every stored secret the tracker could be sent is needed.
        private static IEnumerable<string> SecretsNeededBy(WorkTrackingSystemConnection proposed, WorkTrackingSystemConnection stored)
        {
            var methods = AuthenticationMethodSchema.GetMethodsForSystem(proposed.WorkTrackingSystem);
            var method = methods is [var only] ? only : methods.Find(candidate => candidate.Key == proposed.AuthenticationMethodKey);
            return method is not null
                ? AuthenticationMethodSchema.GetKeysOfSecretsSentToTheTracker(method)
                : methods.SelectMany(AuthenticationMethodSchema.GetKeysOfSecretsSentToTheTracker).Distinct().Where(key => stored.Options.Exists(option => option.Key == key));
        }

        private static bool IsEnteredAgain(string key, WorkTrackingSystemConnection stored, WorkTrackingSystemConnection proposed)
        {
            var sent = proposed.Options.FindAll(option => option.Key == key);
            return sent.Count > 0 && sent.TrueForAll(option => !string.IsNullOrEmpty(option.Value) && !IsStoredSecret(option.Value, stored));
        }

        private static bool IsStoredSecret(string value, WorkTrackingSystemConnection stored)
            => stored.Options.Exists(option => option.IsSecret && option.Value == value);
    }
}
