using System.Security.Claims;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>The Features a leaf unit works on or has left to do, as far as the reader may open them.</summary>
    public class WorkedOnFeatureReader(IWorkOnFeatures workOnFeatures, IBlockedItemService blockedItemService, IUnitsOpenToReaderQuery unitsOpenToReader)
    {
        /// <summary>
        /// Each Feature is sized by the unit's own share, has no estimate and is blocked when any of its upper units says so.
        /// </summary>
        public async Task<FeatureSizes> InProgressOn(Team leafUnit, DateTime day, ClaimsPrincipal reader, CancellationToken cancellationToken)
        {
            var features = workOnFeatures.InProgress(leafUnit, day).ToList();
            var openToReader = await unitsOpenToReader.AmongTheUnitsOf(reader, features, cancellationToken);
            var open = features.Where(openToReader.MayOpen).ToList();

            return new FeatureSizes(
                [.. open.Select(feature => new SizedFeature(feature, feature.SizeFor(leafUnit.Id), feature.UpperUnits.Any(upperUnit => blockedItemService.IsBlocked(feature, upperUnit)), Estimate: null))],
                [.. features.Except(open)],
                openToReader);
        }

        /// <summary>What a forecast of the unit starts from. The counts are the unit's own work, whoever asks.</summary>
        public async Task<ForecastInputCandidatesDto> ForecastInputsOf(Team leafUnit, ClaimsPrincipal reader, CancellationToken cancellationToken)
        {
            var features = workOnFeatures.WithOpenWork(leafUnit);
            var openToReader = await unitsOpenToReader.AmongTheUnitsOf(reader, features, cancellationToken);

            return workOnFeatures.ForecastInputCandidates(leafUnit, [.. features.Where(openToReader.MayOpen)]);
        }
    }
}
