using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Contracts
{
    /// <summary>Decides when the credentials stored with a connection may be used for a proposed one.</summary>
    public interface IConnectionCredentials
    {
        CredentialReentry Judge(WorkTrackingSystemConnection stored, WorkTrackingSystemConnection proposed);

        /// <summary>The proposed connection with the stored secrets it left empty.</summary>
        WorkTrackingSystemConnection Fill(WorkTrackingSystemConnection stored, WorkTrackingSystemConnection proposed);

        /// <summary>Encrypts what was typed for a connection that is being created.</summary>
        void EncryptTyped(WorkTrackingSystemConnection created);

        IEnumerable<string> SecretsThatCannotBeRead(WorkTrackingSystemConnection connection);
    }
}
