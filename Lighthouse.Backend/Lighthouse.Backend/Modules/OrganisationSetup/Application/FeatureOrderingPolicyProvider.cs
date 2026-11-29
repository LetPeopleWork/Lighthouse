using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.OptionalFeatures;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application
{
    /// <summary>
    /// The one place that knows the ordering switch in the behaviour-settings table and the ordering
    /// policy the rest of the code works in are the same choice said two ways. Everyone else sees the
    /// policy.
    /// </summary>
    public class FeatureOrderingPolicyProvider(IOptionalFeatureReader reader) : IFeatureOrderingPolicyProvider
    {
        public FeatureOrderingPolicy GetPolicy()
        {
            var setting = reader.FindByKey(OptionalFeatureKeys.FeatureOrderingKey);

            // An absent row - a fresh install, or an instance downgraded from a build that had one - reads
            // as the tracker owning the order rather than throwing. Nothing here asks about the licence:
            // a customer whose licence lapsed while they owned the order keeps the list they arranged.
            return setting?.Enabled == true
                ? FeatureOrderingPolicy.ManualOrder
                : FeatureOrderingPolicy.SourceOrder;
        }
    }
}
