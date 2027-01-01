using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.OptionalFeatures
{
    /// <summary>Switches one optional feature on or off, if it exists and the licence allows it.</summary>
    public class OptionalFeatureSwitching(
        IOptionalFeatureReader reader,
        SetUpLicence license,
        OptionalFeatureApplierRegistry appliers,
        ILogger<OptionalFeatureSwitching> logger)
    {
        public async Task<OptionalFeatureSwitchOutcome> Switch(string key, bool enabled)
        {
            // By key, not by Id: the store keys these rows by their key, so nothing generates the number
            // and every row carries zero. Choosing a row by it matches all of them the moment there is
            // more than one.
            var feature = reader.FindByKey(key);
            if (feature == null)
            {
                return new OptionalFeatureSwitchOutcome.NotFound();
            }

            if (feature.IsPremium && !license.CoversPremiumChanges())
            {
                return new OptionalFeatureSwitchOutcome.NotPremium();
            }

            var wasEnabled = feature.Enabled;

            await appliers.ApplierFor(feature.Key).ApplyAsync(feature, enabled);

            logger.LogInformation("Optional feature {FeatureKey} switched from {WasEnabled} to {Enabled}", feature.Key, wasEnabled, feature.Enabled);

            return new OptionalFeatureSwitchOutcome.Switched(feature);
        }
    }
}
