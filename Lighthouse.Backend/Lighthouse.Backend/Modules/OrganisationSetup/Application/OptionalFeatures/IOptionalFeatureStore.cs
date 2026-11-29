using Lighthouse.Backend.Models.OptionalFeatures;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.OptionalFeatures
{
    public interface IOptionalFeatureStore
    {
        Task Save(OptionalFeature changed);
    }
}
