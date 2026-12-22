using Lighthouse.Backend.Modules.OrganisationSetup.Domain;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections
{
    public sealed record ConnectionSaveOutcome(IReadOnlyList<AdditionalFieldInUse> FieldsInUse)
    {
        /// <summary>What has to be entered again because the address changed; null when nothing has to.</summary>
        public CredentialReentry.SecretMissing? SecretMissing { get; init; }

        public bool Refused => FieldsInUse.Count > 0 || SecretMissing is not null;
    }
}
