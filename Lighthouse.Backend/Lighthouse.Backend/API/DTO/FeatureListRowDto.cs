using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.API.DTO
{
    /// <summary>
    /// A row of the list: the same fields as <see cref="FeatureDto"/>, with the same names and shapes, except the
    /// forecast of each contributing Team, which the grid never reads and which only the Delivery timeline draws, and the
    /// level, which the reader of one unit's list knows already.
    /// </summary>
    public class FeatureListRowDto : WorkItemDto
    {
        public FeatureListRowDto(
            Feature feature,
            ItemForecast forecast,
            ILighthouseClock clock,
            IReadOnlyList<BlackoutPeriod> blackoutPeriods,
            bool isBlocked,
            UnitsOpenToReader openToReader,
            UpperItemFacts? upperItem = null)
            : base(feature, clock, isBlocked)
        {
            LastUpdated = DateTime.SpecifyKind(forecast.Completion().CreationTime, DateTimeKind.Utc);
            IsUsingDefaultFeatureSize = feature.IsUsingDefaultFeatureSize;
            HasNoChildWorkItemsYet = upperItem?.HasNoChildrenYet ?? feature.HasNoChildWorkItemsYet;
            Size = upperItem?.Size ?? feature.Size;
            OwningTeam = feature.OwningTeam;

            ProgressDone = upperItem?.ProgressDone ?? feature.WorkItemsDone;
            ProgressTotal = upperItem?.ProgressTotal ?? feature.WorkItemsTotal;

            var usualPercentiles = ForecastDate.UsualPercentiles.ToArray();
            var outlook = upperItem?.Outlook ?? ItemOutlook.Of(feature, forecast);
            var leafUnitsWithoutForecast = ItemOutlook.LeafUnitsWithoutForecastIn(outlook);
            TeamsWithoutForecast.AddRange(openToReader.NamesOf(leafUnitsWithoutForecast));
            OutlookReasons.AddRange(OutlookReasonDto.From(OutlookReason.Of(outlook, openToReader, upperItem?.LevelOfItems ?? Feature.LevelNumbersOf([feature]))));

            var dates = upperItem is null ? forecast.Completion() : upperItem.Dates;
            if (leafUnitsWithoutForecast.Count == 0 && dates is not null)
            {
                Forecasts.AddRange(dates.CreateForecastDtos(clock.Today, blackoutPeriods, usualPercentiles));
            }

            StartForecast = new FeatureStartDto(forecast.StartOf(feature), clock.Today, blackoutPeriods, usualPercentiles);

            foreach (var work in feature.FeatureWork)
            {
                if (RemainingWork.TryAdd(work.TeamId, 0))
                {
                    TotalWork.Add(work.TeamId, 0);
                }

                RemainingWork[work.TeamId] += work.RemainingWorkItems;
                TotalWork[work.TeamId] += work.TotalWorkItems;
            }

            Projects.AddRange(feature.UpperUnits
                .Where(upperUnit => openToReader.HoldsUpperUnit(upperUnit.Id))
                .Select(upperUnit => new EntityReferenceDto(upperUnit.Id, upperUnit.Name)));
            UnitsBelow.AddRange(UpperItemFacts.UnitsBelowOpenTo(upperItem, openToReader));
        }

        public bool IsUsingDefaultFeatureSize { get; }

        public bool HasNoChildWorkItemsYet { get; }

        public int Size { get; }

        public string OwningTeam { get; }

        public int ProgressDone { get; }

        public int ProgressTotal { get; }

        public List<OutlookReasonDto> OutlookReasons { get; } = [];

        public List<EntityReferenceDto> Projects { get; } = [];

        public List<UnitBelowProgressDto> UnitsBelow { get; } = [];

        public DateTime LastUpdated { get; }

        public Dictionary<int, int> RemainingWork { get; } = [];

        public Dictionary<int, int> TotalWork { get; } = [];

        public List<WhenForecastDto> Forecasts { get; } = [];

        public FeatureStartDto StartForecast { get; }

        public List<string> TeamsWithoutForecast { get; } = [];

        public int? Position { get; set; }

        public bool? CanMove { get; set; }

        public string? MoveBlockReason { get; set; }

        public List<EntityReferenceDto> BlockingPortfolios { get; } = [];

        public List<FeatureDependsOnDto> DependsOn { get; } = [];
    }
}
