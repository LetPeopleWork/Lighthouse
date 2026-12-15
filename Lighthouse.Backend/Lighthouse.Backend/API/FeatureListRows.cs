using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.API
{
    /// <summary>Turns what a list read worked out into the answer a reader is handed, each row carrying what was decided about it.</summary>
    public class FeatureListRows(
        IBlackoutPeriodService blackoutPeriodService,
        IBlockedItemService blockedItemService,
        ILighthouseClock clock,
        IItemForecastReader itemForecasts,
        IUnitReader unitReader,
        IUpperItemOutlookReader? upperItemOutlooks = null,
        IOrganisationStructureQuery? structureQuery = null)
    {
        public async Task<FeatureListDto> Of(FeatureListRead read)
        {
            var list = new FeatureListDto();

            list.Features.AddRange(await Rows(read));
            list.Parents.AddRange(read.Parents.Select(parent => new FeatureListParentDto(parent.ReferenceId, parent.Name, parent.Url)));
            list.ActiveWork.AddRange(read.ActiveWork.Select(work => new FeatureListActiveWorkDto(work.LeafUnitId, work.FeatureReferenceIds)));
            list.HeldElsewhere.AddRange(read.HeldElsewhere);
            list.WithoutParent = read.WithoutParent;

            return list;
        }

        private async Task<List<FeatureListRowDto>> Rows(FeatureListRead read)
        {
            var forecasts = await itemForecasts.ForecastsOf([.. read.Features.Select(feature => feature.Id)], ForecastParts.CompletionAndItemStart);
            var forecastWindowStart = clock.TodayAsUtcMidnight;
            var blackoutPeriods = blackoutPeriodService.GetEffectiveBlackoutDays(
                forecastWindowStart, FeatureForecastWindow.EndFor(forecastWindowStart, forecasts.Values));

            var upperFacts = await FactsOfTheUpperItems(read.Features);
            var leafUnitIds = Feature.LeafUnitIdsOf(read.Features)
                .Concat(upperFacts.Values.SelectMany(facts => ItemOutlook.LeafUnitsWithoutForecastIn(facts.Outlook)))
                .Distinct()
                .ToList();
            var unitNames = unitReader.NamesOf(leafUnitIds);

            return [.. read.Features.Select(feature => ARow(feature, forecasts[feature.Id], blackoutPeriods, unitNames, read, upperFacts.GetValueOrDefault(feature.Id)))];
        }

        // An item above the Teams holds no work of a Team: its date and progress come from the items right below it.
        private async Task<Dictionary<int, UpperItemFacts>> FactsOfTheUpperItems(IReadOnlyList<Feature> features)
        {
            var structure = await StructureRead.Of(structureQuery, CancellationToken.None);
            var upperIds = features.Where(feature => feature.IsAboveTheItemsOfLeafUnits(structure.IsRightAboveTheLeaf)).Select(feature => feature.Id).ToList();
            if (upperItemOutlooks is null || upperIds.Count == 0)
            {
                return [];
            }

            var outlooks = await upperItemOutlooks.OutlookOfEach(upperIds);

            return outlooks.ToDictionary(outlook => outlook.Key, outlook => UpperItemFacts.Of(outlook.Value));
        }

        private FeatureListRowDto ARow(Feature feature, ItemForecast forecast, IReadOnlyList<BlackoutPeriod> blackoutPeriods, UnitNames unitNames, FeatureListRead read, UpperItemFacts? upperItem)
        {
            var isBlocked = feature.Portfolios.Any(upperUnit => blockedItemService.IsBlocked(feature, upperUnit));
            var verdict = read.Verdicts[feature.Id];

            var row = new FeatureListRowDto(feature, forecast, clock, blackoutPeriods, isBlocked, unitNames, read.ReadableUpperUnitIds, upperItem)
            {
                // Null only if the Feature was deleted between the row read and the position read.
                Position = read.Positions.TryGetValue(feature.Id, out var position) ? position : null,
                CanMove = verdict.CanMove,
                MoveBlockReason = verdict.BlockReason,
            };

            row.DependsOn.AddRange(read.Dependencies.Of(feature));
            row.BlockingPortfolios.AddRange(verdict.BlockingPortfolios.Select(portfolio => new EntityReferenceDto(portfolio.Id, portfolio.Name)));

            return row;
        }
    }
}
