using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;

namespace Lighthouse.Backend.API.Helpers
{
    public static class AdditionalFieldsHelper
    {
        public static bool SupportsAdditionalFields(this IEnumerable<AdditionalFieldDefinition> additionalFields,
            ILicenseService licenseService)
        {
            return new ConnectionLicence(licenseService).CoversFields(additionalFields);
        }
    }
}