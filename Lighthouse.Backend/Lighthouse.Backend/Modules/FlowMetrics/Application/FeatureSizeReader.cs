using System.Security.Claims;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>The Features a size chart of one unit shows for a period, on any level.</summary>
    public class FeatureSizeReader(IUnitSizeMetrics sizeMetrics, IBlockedItemService blockedItemService, ItemSizes itemSizes, IUnitsOpenToReaderQuery unitsOpenToReader)
    {
        /// <summary>
        /// A leaf unit sizes a Feature by its own share, gives it no estimate and leaves out what the reader may not open.
        /// A Feature is blocked there when any of its upper units says so.
        /// </summary>
        public async Task<FeatureSizes> Of(Team leafUnit, DateTime startDate, DateTime endDate, ClaimsPrincipal reader, CancellationToken cancellationToken)
        {
            var features = sizeMetrics.ForSizeChart(leafUnit, startDate, endDate).ToList();
            var openToReader = await unitsOpenToReader.AmongTheUnitsOf(reader, features, cancellationToken);
            var open = features.Where(openToReader.MayOpen).ToList();

            return new FeatureSizes(
                [.. open.Select(feature => new SizedFeature(feature, feature.SizeFor(leafUnit.Id), feature.UpperUnits.Any(upperUnit => blockedItemService.IsBlocked(feature, upperUnit)), Estimate: null))],
                [.. features.Except(open)],
                openToReader);
        }

        /// <summary>An upper unit sizes a Feature by all the work under it, estimates it and leaves nothing out.</summary>
        public async Task<FeatureSizes> Of(PortfolioOnItsConnection upperUnit, DateTime startDate, DateTime endDate, ClaimsPrincipal reader, CancellationToken cancellationToken)
        {
            var features = sizeMetrics.ForSizeChart(upperUnit.Portfolio, startDate, endDate).ToList();
            var openToReader = await unitsOpenToReader.AmongTheUnitsOf(reader, features, cancellationToken);
            var sizes = await itemSizes.Of(features);

            return new FeatureSizes(
                [.. features.Select(feature => new SizedFeature(feature, sizes[feature], blockedItemService.IsBlocked(feature, upperUnit.Portfolio), FlowItemEstimate.Of(upperUnit, feature)))],
                [],
                openToReader);
        }
    }
}
