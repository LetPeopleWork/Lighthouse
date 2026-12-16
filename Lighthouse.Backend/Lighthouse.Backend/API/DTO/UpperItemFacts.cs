using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.API.DTO
{
    /// <summary>
    /// What an item above the Teams shows: its outlook with the dates it reads as, how many of the items below it are done out
    /// of how many there are, and the summed size of the items right above the Teams below it.
    /// </summary>
    public sealed record UpperItemFacts(CompletionOutlook Outlook, WhenForecast? Dates, int ProgressDone, int ProgressTotal, int Size, IReadOnlyDictionary<int, int>? LevelOfItems = null)
    {
        /// <summary>An item above the Teams has children as soon as any item is below it, whatever that item holds.</summary>
        public bool HasNoChildrenYet => ProgressTotal == 0;

        public static UpperItemFacts Of(UpperItemOutlook read) => new(read.Outlook, read.Dates, read.ItemsBelowDone, read.ItemsBelow, read.SizeBelow, read.LevelOfItems);

        /// <summary>The facts of each of these items that sits above the Teams, by its id; an item that holds Team work has none.</summary>
        public static async Task<IReadOnlyDictionary<int, UpperItemFacts>> OfTheUpperItemsAmong(IReadOnlyCollection<Feature> features, IUpperItemOutlookReader? upperItemOutlooks, IOrganisationStructureQuery? structureQuery, CancellationToken cancellationToken)
        {
            var structure = await StructureRead.Of(structureQuery, cancellationToken);
            var upperIds = features.Where(feature => feature.IsAboveTheItemsOfLeafUnits(structure.IsRightAboveTheLeaf)).Select(feature => feature.Id).ToList();
            if (upperItemOutlooks is null || upperIds.Count == 0)
            {
                return new Dictionary<int, UpperItemFacts>();
            }

            var outlooks = await upperItemOutlooks.OutlookOfEach(upperIds);

            return outlooks.ToDictionary(outlook => outlook.Key, outlook => Of(outlook.Value));
        }
    }
}
