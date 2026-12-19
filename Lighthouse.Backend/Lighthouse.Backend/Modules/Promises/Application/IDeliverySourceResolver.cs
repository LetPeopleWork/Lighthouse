using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.DeliverySources;

namespace Lighthouse.Backend.Modules.Promises.Application
{
    /// <summary>
    /// Turns a set of bound source references into verdicts, and intersects the remote membership with
    /// the Features the upper unit actually tracks.
    ///
    /// Every caller that needs a verdict goes through this one resolver, so none of them can drift from
    /// the others on which verdicts are recoverable; the purpose it is handed only says who asked.
    /// Batched in one call per pass, because the cost of a refresh has to stay constant in the number
    /// of bound Deliveries.
    /// </summary>
    public interface IDeliverySourceResolver
    {
        Task<IReadOnlyDictionary<string, PortfolioSourcePreview>> ResolveForUpperUnit(
            Portfolio upperUnit, WorkTrackingSystemConnection connection, string sourceKey, IReadOnlyList<string> sourceReferences, DeliverySourceSweepPurpose purpose);

        /// <summary>
        /// Whether the connection behind this upper unit says it offers the named source at all. A
        /// connection that cannot read remote delivery objects offers none, and so does a connection
        /// asked for a name it does not know - both are permanent answers about what exists here,
        /// which is why they must be told apart from a remote that could not be reached.
        /// </summary>
        bool OffersSource(WorkTrackingSystemConnection connection, string sourceKey);
    }
}
