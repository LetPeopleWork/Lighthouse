using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Contracts
{
    /// <summary>Decides when the credentials stored with a connection may be used for a proposed one.</summary>
    public interface IConnectionCredentials
    {
        CredentialReentry Judge(WorkTrackingSystemConnection stored, WorkTrackingSystemConnection proposed);

        /// <summary>The proposed connection with the stored secrets it left empty.</summary>
        WorkTrackingSystemConnection Fill(WorkTrackingSystemConnection stored, WorkTrackingSystemConnection proposed);

        /// <summary>Removes the secrets that were entered for the former address and did not come with the new one.</summary>
        void ForgetFormerSecrets(WorkTrackingSystemConnection stored, WorkTrackingSystemConnection moved);

        /// <summary>Encrypts what was typed for a connection that is being created.</summary>
        void EncryptTyped(WorkTrackingSystemConnection created);

        IEnumerable<string> SecretsThatCannotBeRead(WorkTrackingSystemConnection connection);
    }
}
