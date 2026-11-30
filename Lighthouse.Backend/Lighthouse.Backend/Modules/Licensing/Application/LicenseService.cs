using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using System.Text.Json;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.Licensing.Application
{
    public class LicenseService(
        ILogger<LicenseService> logger,
        ILicenseStore licenseStore,
        ILicenseVerifier licenseVerifier,
        ILighthouseClock clock)
        : ILicenseService
    {
        public async Task<LicenseInformation?> ImportLicense(string licenseContent)
        {
            try
            {
                var licenseInformation = ExtractLicenseInformation(licenseContent);

                var verifyLicense = licenseVerifier.VerifyLicense(licenseInformation);

                if (verifyLicense)
                {
                    StoreAsTheOnlyLicense(licenseInformation);
                    await licenseStore.Save();
                    return licenseInformation;
                }

                return null;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "An error occurred while importing the license.");
                return null;
            }
        }

        public (LicenseInformation? licenseInfo, bool isValid) GetLicenseData()
        {
            var licenseInfo = licenseStore.Current();

            var isValid = licenseInfo != null && licenseVerifier.VerifyLicense(licenseInfo);

            return (licenseInfo, isValid);
        }

        public bool CanUsePremiumFeatures()
        {
            var (licenseInfo, isValid) = GetLicenseData();
            if (!isValid || licenseInfo == null)
            {
                return false;
            }

            var today = clock.Today;
            var isNotExpired = DateOnly.FromDateTime(licenseInfo.ExpiryDate) >= today;
            var isValidFromDate = !licenseInfo.ValidFrom.HasValue || DateOnly.FromDateTime(licenseInfo.ValidFrom.Value) <= today;

            return isNotExpired && isValidFromDate;
        }

        public async Task ClearLicense()
        {
            var licenseInfo = licenseStore.Current();
            if (licenseInfo != null)
            {
                licenseStore.Remove(licenseInfo.Id);
                await licenseStore.Save();
            }
        }

        private void StoreAsTheOnlyLicense(LicenseInformation imported)
        {
            var stored = licenseStore.Current();

            if (stored == null)
            {
                licenseStore.Add(imported);
                return;
            }

            stored.Name = imported.Name;
            stored.Email = imported.Email;
            stored.LicenseNumber = imported.LicenseNumber;
            stored.Organization = imported.Organization;
            stored.ExpiryDate = imported.ExpiryDate;
            stored.ValidFrom = imported.ValidFrom;
            stored.Signature = imported.Signature;
        }

        private LicenseInformation ExtractLicenseInformation(string license)
        {
            using JsonDocument licenseDoc = JsonDocument.Parse(license);

            var licenseElement = licenseDoc.RootElement.GetProperty("license");
            var signatureBase64 = licenseDoc.RootElement.GetProperty("signature").GetString();

            DateTime? validFrom = null;
            if (licenseElement.TryGetProperty("valid_from", out var validFromElement))
            {
                validFrom = DateTime.SpecifyKind(validFromElement.GetDateTime(), DateTimeKind.Utc);
            }

            return new LicenseInformation
            {
                Name = licenseElement.GetProperty("name").GetString() ?? string.Empty,
                Email = licenseElement.GetProperty("email").GetString() ?? string.Empty,
                Organization = licenseElement.GetProperty("organization").GetString() ?? string.Empty,
                ExpiryDate = DateTime.SpecifyKind(licenseElement.GetProperty("expiry").GetDateTime(), DateTimeKind.Utc),
                ValidFrom = validFrom,
                LicenseNumber = licenseElement.TryGetProperty("license_number", out var licenseNumberElement) 
                    ? licenseNumberElement.GetString() ?? string.Empty 
                    : string.Empty,
                Signature = signatureBase64,
            };
        }
    }
}
