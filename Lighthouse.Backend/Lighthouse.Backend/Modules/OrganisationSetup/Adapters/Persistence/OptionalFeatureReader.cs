using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models.OptionalFeatures;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence
{
    public sealed class OptionalFeatureReader(LighthouseAppContext context) : IOptionalFeatureReader
    {
        public IEnumerable<OptionalFeature> GetAll() => context.OptionalFeatures.ToList();

        // Filtered in the database and tracked, so a caller can change the row and hand it to the store.
        public OptionalFeature? FindByKey(string key)
            => context.OptionalFeatures.SingleOrDefault(feature => feature.Key == key);
    }
}
