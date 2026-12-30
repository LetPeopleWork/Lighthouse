using Lighthouse.Backend.Models.WriteBack;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;

namespace Lighthouse.Backend.API.Helpers
{
    public static class WriteBackMappingsHelper
    {
        public static bool SupportsWriteBackMappings(this IEnumerable<WriteBackMappingDefinition> mappings,
            ILicenseService licenseService)
        {
            return new ConnectionLicence(licenseService).CoversWriteBack(mappings);
        }
    }
}
