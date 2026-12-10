using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.DeliverySources;

namespace Lighthouse.Backend.Modules.Promises.Application
{
    /// <summary>
    /// What a bound source currently is, seen from one Portfolio: the remote verdict, plus the Features
    /// this Portfolio tracks among the work tagged against the source. The tagged count is kept
    /// alongside because it is the only thing that tells a source nobody tagged any work against apart
    /// from one whose work this Portfolio simply does not cover - two situations that are put right in
    /// two different places.
    /// </summary>
    public sealed record PortfolioSourcePreview(
        DeliverySourceResolution Resolution,
        IReadOnlyList<Feature> TrackedFeatures,
        int TaggedItemCount);
}
