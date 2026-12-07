using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.DeliverySources;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;

namespace Lighthouse.Backend.Modules.Promises.Application
{
    public class DeliverySourceResolver(IWorkTrackingConnectorFactory workTrackingConnectorFactory,
        IFeatureRepository featureRepository) : IDeliverySourceResolver
    {
        public async Task<IReadOnlyDictionary<string, PortfolioSourcePreview>> ResolveForPortfolio(
            Portfolio portfolio, string sourceKey, IReadOnlyList<string> sourceReferences, DeliverySourceSweepPurpose purpose)
        {
            ArgumentNullException.ThrowIfNull(portfolio);
            ArgumentNullException.ThrowIfNull(sourceReferences);

            var connection = portfolio.WorkTrackingSystemConnection;
            var connector = workTrackingConnectorFactory.GetWorkTrackingConnector(connection.WorkTrackingSystem);

            if (connector is not IDeliverySourceProvider provider)
            {
                return NothingCouldBeAsked(sourceReferences, DeliverySourceUnavailableReason.CapabilityWithdrawn);
            }

            var resolutions = await provider.ResolveMany(connection, sourceKey, sourceReferences, purpose);
            var trackedByReferenceId = featureRepository.EveryFeatureOfPortfolio(portfolio.Id)
                .GroupBy(feature => feature.ReferenceId)
                .ToDictionary(group => group.Key, group => group.ToList());

            var previews = new Dictionary<string, PortfolioSourcePreview>();
            foreach (var sourceReference in sourceReferences.Distinct())
            {
                previews[sourceReference] = NarrowToPortfolio(ResolutionOf(resolutions, sourceReference), trackedByReferenceId);
            }

            return previews;
        }

        public bool OffersSource(Portfolio portfolio, string sourceKey)
        {
            ArgumentNullException.ThrowIfNull(portfolio);

            var connection = portfolio.WorkTrackingSystemConnection;
            var connector = workTrackingConnectorFactory.GetWorkTrackingConnector(connection.WorkTrackingSystem);

            return connector is IDeliverySourceProvider provider
                && provider.AvailableSources(connection).Any(source => source.Key == sourceKey);
        }

        /// <summary>
        /// An answer that simply leaves a reference out says nothing about whether it still exists, so it
        /// must never read as a deletion - only a remote that answered may retire a binding. It says
        /// nothing about the connection either, which is why it is the transient reason rather than the
        /// one meaning this connection has stopped offering the source.
        /// </summary>
        private static DeliverySourceResolution ResolutionOf(
            IReadOnlyDictionary<string, DeliverySourceResolution> resolutions, string sourceReference)
        {
            return resolutions.TryGetValue(sourceReference, out var resolution)
                ? resolution
                : new DeliverySourceResolution.Unavailable(DeliverySourceUnavailableReason.SourceReadFailed);
        }

        private static PortfolioSourcePreview NarrowToPortfolio(
            DeliverySourceResolution resolution, Dictionary<string, List<Feature>> trackedByReferenceId)
        {
            if (resolution is not DeliverySourceResolution.Resolved resolved)
            {
                return new PortfolioSourcePreview(resolution, [], 0);
            }

            var taggedItems = resolved.Snapshot.MemberReferenceIds;
            var trackedFeatures = taggedItems
                .Where(trackedByReferenceId.ContainsKey)
                .SelectMany(referenceId => trackedByReferenceId[referenceId])
                .Distinct()
                .ToList();

            return new PortfolioSourcePreview(resolution, trackedFeatures, taggedItems.Count);
        }

        private static Dictionary<string, PortfolioSourcePreview> NothingCouldBeAsked(
            IReadOnlyList<string> sourceReferences, DeliverySourceUnavailableReason reason)
        {
            return sourceReferences
                .Distinct()
                .ToDictionary(
                    sourceReference => sourceReference,
                    _ => new PortfolioSourcePreview(new DeliverySourceResolution.Unavailable(reason), [], 0));
        }
    }
}
