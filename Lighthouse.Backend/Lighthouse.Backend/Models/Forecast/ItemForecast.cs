namespace Lighthouse.Backend.Models.Forecast
{
    /// <summary>
    /// What the simulation said about one item: its completion rows, one per contributing team, and its start rows,
    /// plus the rules that read them. Both lists are the item's own rows, shared and not copied, so a row added
    /// through the item stays visible here.
    /// </summary>
    public sealed class ItemForecast
    {
        private readonly List<WhenForecast> completionRows;
        private readonly List<StartForecast> startRows;

        public ItemForecast(int itemId, List<WhenForecast> completionRows, List<StartForecast> startRows)
        {
            ItemId = itemId;
            this.completionRows = completionRows;
            this.startRows = startRows;
        }

        public int ItemId { get; }

        public static ItemForecast None(int itemId) => new(itemId, [], []);

        /// <summary>The completion rows folded into one distribution.</summary>
        public WhenForecast Completion() => new AggregatedWhenForecast(completionRows);

        public double LikelihoodFor(int daysToTarget) => Completion().GetLikelihood(daysToTarget);

        /// <summary>
        /// The chance the item is done by a date, unknown when a team that must still finish has no honest distribution,
        /// and certain when there is no date or no work left.
        /// </summary>
        public double? LikelihoodOn(DateTime date, DateOnly today, IReadOnlyList<BlackoutPeriod> blackoutPeriods, IReadOnlyCollection<FeatureWork> work)
        {
            if (date == default || work.Sum(unit => unit.RemainingWorkItems) <= 0)
            {
                return 100;
            }

            if (LeafUnitsWithoutForecast(work).Any())
            {
                return null;
            }

            return LikelihoodFor(blackoutPeriods.CountWorkingDays(InstanceCalendar.AsUtcMidnight(today), date));
        }

        /// <summary>The start of the item's own row, the one no single team owns, or nothing when it has no trials.</summary>
        public FeatureStart WhenWorkBegins()
        {
            var acrossEveryTeam = startRows.Find(forecast => forecast.TeamId is null);

            return acrossEveryTeam is null || acrossEveryTeam.TotalTrials == 0
                ? FeatureStart.NotKnown
                : FeatureStart.ExpectedFrom(acrossEveryTeam);
        }

        /// <summary>
        /// When work on an item begins: the day it began once it has, never a prediction then, and otherwise what
        /// the simulation expects, or nothing when a team that must still finish has no honest distribution. The
        /// simulation is never told what is in flight; this is decided on the way out, so nothing about how a
        /// forecast is produced depends on it.
        /// </summary>
        public FeatureStart StartOf(Feature item)
        {
            if (item.WorkHasBegun)
            {
                return item.ObservedStart;
            }

            return LeafUnitsWithoutForecast(item.FeatureWork).Any() ? FeatureStart.NotKnown : WhenWorkBegins();
        }

        /// <summary>What the simulation expects of one contributing team, or nothing if it has no answer.</summary>
        public StartForecast? StartForecastFor(Team team)
            => SomethingToSay(startRows.Find(forecast => forecast.TeamId == team.Id));

        /// <summary>What the simulation expects of one contributing team's completion, mirroring the above.</summary>
        public WhenForecast? CompletionForecastFor(Team team)
            => SomethingToSay(completionRows.Find(forecast => IsRowOfTeam(forecast, team.Id)));

        public bool HasForecastRowFor(FeatureWork work)
            => completionRows.Exists(forecast => IsRowOfTeam(forecast, work.TeamId));

        /// <summary>
        /// The contributing teams that must still finish but have no honest completion distribution. An item with no
        /// remaining work is exempt - it carries a day-0 sentinel with no trials, which is a fact, not a forecast.
        /// </summary>
        public IEnumerable<Team> LeafUnitsWithoutForecast(IReadOnlyCollection<FeatureWork> work)
        {
            if (work.Sum(unit => unit.RemainingWorkItems) <= 0)
            {
                return [];
            }

            var withoutThroughput = completionRows
                .Where(forecast => forecast.TotalTrials == 0)
                .Select(forecast => forecast.Team ?? work.Select(unit => unit.Team).FirstOrDefault(team => team.Id == forecast.TeamId));

            // A pair added by work-item sync after the last forecast run has no row at all, which
            // is strictly worse than a zero-trial one - nothing has been simulated for it.
            var withoutAnyRow = work
                .Where(unit => unit.RemainingWorkItems > 0)
                .Where(unit => !HasForecastRowFor(unit))
                .Select(unit => unit.Team);

            // Distinct at the source: both clauses can name the same team.
            return withoutThroughput
                .Concat(withoutAnyRow)
                .Where(team => team is not null)
                .Select(team => team!)
                .Distinct();
        }

        /// <summary>A forecast is current state, so a run replaces the completion rows in full.</summary>
        public void ReplaceCompletion(IEnumerable<WhenForecast> forecasts)
        {
            completionRows.Clear();

            foreach (var forecast in forecasts)
            {
                forecast.FeatureId = ItemId;
                completionRows.Add(forecast);
            }
        }

        /// <summary>Replaced in the same pass as the completion rows, so the item never starts on a day unrelated to the day it finishes.</summary>
        public void ReplaceStarts(IEnumerable<StartForecast> startForecasts)
        {
            startRows.Clear();

            foreach (var startForecast in startForecasts)
            {
                startForecast.FeatureId = ItemId;
                startRows.Add(startForecast);
            }
        }

        /// <summary>The forecast of an item among those answered by the forecast port, or one with nothing in it when the item was not asked about.</summary>
        public static ItemForecast Of(IReadOnlyDictionary<int, ItemForecast> forecasts, int itemId)
            => forecasts.TryGetValue(itemId, out var forecast) ? forecast : None(itemId);

        /// <summary>The completion row of one team as it was stored, runs or not, or nothing when the team has no row.</summary>
        public WhenForecast? CompletionRowOf(int teamId)
            => completionRows.Find(forecast => IsRowOfTeam(forecast, teamId));

        /// <summary>Whether every completion row rests on enough history: the answer the folded distribution gives, without folding it.</summary>
        public bool RestsOnEnoughHistory()
            => completionRows.TrueForAll(forecast => forecast.HasSufficientData);

        /// <summary>Whether every contributing team that must still finish has an honest completion distribution.</summary>
        public bool CanBeForecast(IReadOnlyCollection<FeatureWork> work)
            => !LeafUnitsWithoutForecast(work).Any();

        // A row names its team through the navigation just after a run, and through the id alone once read back.
        private static bool IsRowOfTeam(WhenForecast forecast, int teamId)
            => (forecast.Team?.Id ?? forecast.TeamId) == teamId;

        // A distribution built from no runs at all is not an answer: every percentile off an empty histogram
        // reads as day zero, which every date projection turns into today.
        private static TForecast? SomethingToSay<TForecast>(TForecast? forecast) where TForecast : ForecastBase
            => forecast is not null && forecast.TotalTrials > 0 ? forecast : null;
    }
}
