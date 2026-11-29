using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models.OptionalFeatures;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.OptionalFeatures;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence
{
    public sealed class OptionalFeatureStore(LighthouseAppContext context) : IOptionalFeatureStore
    {
        public async Task Save(OptionalFeature changed)
        {
            context.OptionalFeatures.Update(changed);
            await context.SaveChangesAsync();
        }
    }
}
