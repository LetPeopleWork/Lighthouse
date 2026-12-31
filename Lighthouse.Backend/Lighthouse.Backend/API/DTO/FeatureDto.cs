using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.API.DTO
{
    public class FeatureDto : WorkItemDto
    {
        /// <param name="asOf">
        /// The moment ages are measured at, handed down to the base so every aging surface measures from
        /// the same one. Left unthreaded, the portfolio aging chart stays anchored on today while the
        /// portfolio Work Item Age Percentiles card moves to the end of the chosen range, and the two
        /// report different ages for the same Feature over the same range.
        /// </param>
#pragma warning disable S107 // Bug #5567: the instance calendar has to arrive with the item, taking this one past the threshold. Grouping the projection flags into a record would hide which ones the aging surfaces depend on.
        public FeatureDto(Feature feature, ItemForecast forecast, ILighthouseClock clock, IReadOnlyList<BlackoutPeriod> blackoutPeriods, bool isBlocked, DateTime? blockedSince, UnitsOpenToReader openToReader, DateTime? asOf = null, StateAsOf? stateAsOf = null, UpperItemFacts? upperItem = null)
#pragma warning restore S107
            : this(RowOf(feature, clock, asOf, stateAsOf).Blocked(isBlocked, blockedSince), feature, forecast, clock, blackoutPeriods, openToReader, upperItem)
        {
        }

        /// <param name="row">What the answer shares with every item: its state, age and blocked reading.</param>
        public FeatureDto(FlowItem row, Feature feature, ItemForecast forecast, ILighthouseClock clock, IReadOnlyList<BlackoutPeriod> blackoutPeriods, UnitsOpenToReader openToReader, UpperItemFacts? upperItem = null)
            : base(row)
        {
            LastUpdated = DateTime.SpecifyKind(forecast.Completion().CreationTime, DateTimeKind.Utc);
            IsUsingDefaultFeatureSize = feature.IsUsingDefaultFeatureSize;
            HasNoChildWorkItemsYet = upperItem?.HasNoChildrenYet ?? feature.HasNoChildWorkItemsYet;
            Size = upperItem?.Size ?? feature.Size;
            OwningTeam = feature.OwningTeam;
            Level = feature.LevelsOfItsUnits() is { Count: 1 } levels ? levels.Single().ToNumber() : null;

            ProgressDone = upperItem?.ProgressDone ?? feature.WorkItemsDone;
            ProgressTotal = upperItem?.ProgressTotal ?? feature.WorkItemsTotal;

            // A feature a contributing team cannot be forecast for reports no dates at all rather than
            // dates built from the teams that could be forecast - a partial forecast reads as a whole one.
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

            foreach (var teamId in feature.FeatureWork.Select(work => work.TeamId).Distinct())
            {
                TeamForecasts.Add(new FeatureTeamForecastDto(
                    teamId,
                    forecast.StartForecastFor(teamId),
                    forecast.CompletionForecastFor(teamId),
                    clock.Today,
                    blackoutPeriods,
                    usualPercentiles));
            }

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

        public int Size { get; init; }

        public string OwningTeam { get; }

        // The id of the level this item sits on, null when no unit holds it. For an item held on several levels only a
        // read that knows the places of the levels can say which one is lowest, so that read sets it.
        public int? Level { get; init; }

        public int ProgressDone { get; }

        public int ProgressTotal { get; }

        public List<OutlookReasonDto> OutlookReasons { get; } = [];

        public List<EntityReferenceDto> Projects { get; } = new List<EntityReferenceDto>();

        public List<UnitBelowProgressDto> UnitsBelow { get; } = [];

        public DateTime LastUpdated { get; }

        public Dictionary<int, int> RemainingWork { get; } = new Dictionary<int, int>();

        public Dictionary<int, int> TotalWork { get; } = new Dictionary<int, int>();

        public List<WhenForecastDto> Forecasts { get; } = new List<WhenForecastDto>();

        // When work on this Feature begins, and where that answer came from. Never absent - an
        // un-forecastable Feature says so rather than saying nothing.
        public FeatureStartDto StartForecast { get; }

        // Both ends, per contributing team. Empty for a Feature nobody is working.
        public List<FeatureTeamForecastDto> TeamForecasts { get; } = [];

        // Non-empty means the feature cannot be forecast, and names the teams to chase.
        public List<string> TeamsWithoutForecast { get; } = [];

        // The place this Feature holds across the whole instance. Null on read paths that do not number.
        public int? Position { get; set; }

        // The move verdict is decided here and rendered as given. Null on read paths that do not
        // authorize, and a client must read "absent" as "not allowed" - absent is not permission.
        public bool? CanMove { get; set; }

        public string? MoveBlockReason { get; set; }

        // Only Portfolios the caller may read are ever named, so this never leaks a Portfolio's existence.
        public List<EntityReferenceDto> BlockingPortfolios { get; } = [];

        // Which Features this one is waiting on, named on the row itself. A link naming something this
        // Lighthouse does not hold is stored but cannot be named, so it is not here - this is never the
        // count of links drawn in the work tracking system. Empty means it waits on nothing.
        public List<FeatureDependsOnDto> DependsOn { get; } = [];
    }
}
