using Lighthouse.Backend.Models.OptionalFeatures;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Contracts
{
    public interface IOptionalFeatureReader
    {
        IEnumerable<OptionalFeature> GetAll();

        OptionalFeature? FindByKey(string key);
    }
}
