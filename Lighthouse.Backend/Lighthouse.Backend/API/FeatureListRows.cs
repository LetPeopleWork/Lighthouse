using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Access.Contracts;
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
            list.ActiveThroughUnreadableTeams.AddRange(read.ActiveThroughUnreadableTeams ?? []);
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

            // An item above the Teams holds no work of a Team: its date, progress and size come from the items below it.
            var upperFacts = await UpperItemFacts.OfTheUpperItemsAmong(read.Features, upperItemOutlooks, await StructureRead.Of(structureQuery, CancellationToken.None));
            var openToReader = await OpenToTheReaderOf(read, upperFacts.Values);

            return [.. read.Features.Select(feature => ARow(feature, forecasts[feature.Id], blackoutPeriods, openToReader, read, upperFacts.GetValueOrDefault(feature.Id)))];
        }

        private async Task<UnitsOpenToReader> OpenToTheReaderOf(FeatureListRead read, IEnumerable<UpperItemFacts> upperFacts)
        {
            var readableUnitsBelow = read.ReadableAmong is null ? [] : await read.ReadableAmong(UpperItemFacts.UnitIdsBelowIn(upperFacts));
            var readableTeamIds = await read.ReadableTeamsAmong(Feature.LeafUnitIdsOf(read.Features).Concat(UpperItemFacts.LeafUnitsWithoutForecastBelow(upperFacts)));

            return new UnitsOpenToReader(read.ReadableUpperUnitIds.Union(readableUnitsBelow).ToHashSet(), unitReader.NamesOf(readableTeamIds));
        }

        private FeatureListRowDto ARow(Feature feature, ItemForecast forecast, IReadOnlyList<BlackoutPeriod> blackoutPeriods, UnitsOpenToReader openToReader, FeatureListRead read, UpperItemFacts? upperItem)
        {
            var isBlocked = feature.UpperUnits.Any(upperUnit => blockedItemService.IsBlocked(feature, upperUnit));
            var verdict = read.Verdicts[feature.Id];

            var row = new FeatureListRowDto(feature, forecast, clock, blackoutPeriods, isBlocked, openToReader, upperItem)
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
