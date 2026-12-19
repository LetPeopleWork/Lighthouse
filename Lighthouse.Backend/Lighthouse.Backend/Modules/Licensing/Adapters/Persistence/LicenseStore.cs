using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Licensing.Application;

namespace Lighthouse.Backend.Modules.Licensing.Adapters.Persistence
{
    public sealed class LicenseStore(LighthouseAppContext context) : ILicenseStore
    {
        public LicenseInformation? Current()
        {
            return context.LicenseInformation.OrderBy(license => license.Id).FirstOrDefault();
        }

        public void Add(LicenseInformation license)
        {
            context.LicenseInformation.Add(license);
        }

        public void Remove(int id)
        {
            var license = context.LicenseInformation.Find(id);

            if (license != null)
            {
                context.LicenseInformation.Remove(license);
            }
        }

        public async Task Save()
        {
            await context.SaveChangesAsync();
        }
    }
}
