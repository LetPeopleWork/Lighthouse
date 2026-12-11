using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.WorkItems.Contracts
{
    /// <summary>Reads Features and the work in them by their ids, in one batch however many are asked for.</summary>
    public interface IFeatureWorkReader
    {
        /// <summary>The Features by ascending id, to be read and not changed. An id no Feature has is left out.</summary>
        Task<IReadOnlyList<Feature>> FeaturesWithTheirWork(IReadOnlyCollection<int> featureIds);
    }
}
