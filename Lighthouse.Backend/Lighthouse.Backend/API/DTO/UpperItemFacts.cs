using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.API.DTO
{
    /// <summary>
    /// What an item above the Teams shows: its outlook with the dates it reads as, how many of the items below it are done out
    /// of how many there are, and the summed size of the items right above the Teams below it.
    /// </summary>
    public sealed record UpperItemFacts(CompletionOutlook Outlook, WhenForecast? Dates, int ProgressDone, int ProgressTotal, int Size, IReadOnlyDictionary<int, int>? LevelOfItems = null, IReadOnlyCollection<ItemsHeldByUnit>? UnitsBelow = null)
    {
        /// <summary>An item above the Teams has children as soon as any item is below it, whatever that item holds.</summary>
        public bool HasNoChildrenYet => ProgressTotal == 0;

        public static UpperItemFacts Of(UpperItemOutlook read) => new(read.Outlook, read.Dates, read.ItemsBelowDone, read.ItemsBelow, read.SizeBelow, read.LevelOfItems, read.UnitsBelow);

        /// <summary>The units below that hold the item's directly-below children and that the reader may open; a unit they may not open is left out, its children still counting in the progress.</summary>
        public static List<UnitBelowProgressDto> UnitsBelowOpenTo(UpperItemFacts? facts, UnitsOpenToReader openToReader)
            => [.. (facts?.UnitsBelow ?? [])
                .Where(held => openToReader.HoldsUpperUnit(held.Id))
                .Select(UnitBelowProgressDto.Of)];

        /// <summary>The ids of every unit below that holds children of these items.</summary>
        public static IEnumerable<int> UnitIdsBelowIn(IEnumerable<UpperItemFacts> facts)
            => facts.SelectMany(fact => fact.UnitsBelow ?? []).Select(held => held.Id);

        /// <summary>The Teams without a forecast beneath these items, which the items themselves do not list as working on them.</summary>
        public static IEnumerable<int> LeafUnitsWithoutForecastBelow(IEnumerable<UpperItemFacts> facts)
            => facts.SelectMany(fact => ItemOutlook.LeafUnitsWithoutForecastIn(fact.Outlook));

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
