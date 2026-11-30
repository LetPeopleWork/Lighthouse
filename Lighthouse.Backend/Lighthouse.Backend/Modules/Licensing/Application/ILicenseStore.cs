using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.Licensing.Application
{
    public interface ILicenseStore
    {
        LicenseInformation? Current();

        void Add(LicenseInformation license);

        void Remove(int id);

        Task Save();
    }
}
