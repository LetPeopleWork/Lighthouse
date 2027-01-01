using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.Licensing.Contracts
{
    public interface ILicenseService
    {
        /// <summary>What every refusal for a missing Premium licence says.</summary>
        const string PremiumRequired = "Access Denied: Premium Features Required";

        (LicenseInformation? licenseInfo, bool isValid) GetLicenseData();

        Task<LicenseInformation?> ImportLicense(string licenseContent);

        bool CanUsePremiumFeatures();

        Task ClearLicense();
    }
}