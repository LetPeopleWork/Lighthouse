using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Jira;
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

            var method = AuthenticationMethodSchema.GetMethodInUse(proposed.WorkTrackingSystem, proposed.AuthenticationMethodKey);
            if (method is null)
            {
                // Nobody can say which credential a method the tracker does not have would use, so nothing typed
                // for it is enough and nothing stored may go out with it.
                var asked = AuthenticationMethodSchema.GetFirstMethodThatNeedsASecret(proposed.WorkTrackingSystem);
                return new CredentialReentry.SecretMissing([.. AuthenticationMethodSchema.GetKeysOfSecretsSentToTheTracker(asked)]);
            }

            if (AuthenticationMethodSchema.SignsInAtTheTracker(method))
            {
                return new CredentialReentry.SignInNeeded();
            }

            List<string> missing = [.. AuthenticationMethodSchema.GetKeysOfSecretsSentToTheTracker(method).Where(key => !IsEnteredAgain(key, stored, proposed))];
            return missing.Count == 0 ? new CredentialReentry.EnteredAgain() : new CredentialReentry.SecretMissing(missing);
        }

        public void ForgetFormerSecrets(WorkTrackingSystemConnection stored, WorkTrackingSystemConnection moved)
            => moved.Options.RemoveAll(option => option.IsSecret && AuthenticationMethodSchema.IsSentToTheTracker(option.Key) && !IsEnteredAgain(option.Key, stored, moved));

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

        private static bool IsEnteredAgain(string key, WorkTrackingSystemConnection stored, WorkTrackingSystemConnection proposed)
        {
            var sent = proposed.Options.FindAll(option => option.Key == key);
            return sent.Count > 0 && sent.TrueForAll(option => !string.IsNullOrEmpty(option.Value) && !IsStoredSecret(option.Value, stored));
        }

        private static bool IsStoredSecret(string value, WorkTrackingSystemConnection stored)
            => stored.Options.Exists(option => option.IsSecret && option.Value == value);
    }
}
