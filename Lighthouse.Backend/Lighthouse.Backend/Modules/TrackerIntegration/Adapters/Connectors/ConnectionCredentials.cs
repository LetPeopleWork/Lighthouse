using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.Encryption;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors
{
    internal sealed class ConnectionCredentials(ICryptoService cryptoService) : IConnectionCredentials
    {
        public CredentialReentry Judge(WorkTrackingSystemConnection stored, WorkTrackingSystemConnection proposed)
            => new CredentialReentry.AddressKept();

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
    }
}
