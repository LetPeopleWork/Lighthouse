using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.WriteBack;
using Lighthouse.Backend.Modules.Licensing.Contracts;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections
{
    /// <summary>What the plan lets a connection hold.</summary>
    public sealed class ConnectionLicence(ILicenseService licenseService)
    {
        // A field the tracker contributes by itself was not added by the admin, so it takes no place of the plan.
        public bool CoversFields(IEnumerable<AdditionalFieldDefinition> fields)
            => licenseService.CanUsePremiumFeatures() || FreeTierAdditionalFields.Allows(fields.Count(field => !field.IsPredefined));

        public bool CoversWriteBack(IEnumerable<WriteBackMappingDefinition> mappings)
            => !mappings.Any() || licenseService.CanUsePremiumFeatures();
    }
}
