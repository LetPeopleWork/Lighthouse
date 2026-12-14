using System.Collections.Immutable;

namespace Lighthouse.Backend.Modules.Forecasting.Contracts
{
    /// <summary>
    /// When an item, or a Delivery made of items, is likely done: nothing is left, or it is forecast from the rows of the
    /// Teams that still have work, or it cannot be forecast for named reasons. The three states are distinct so that an
    /// empty set of rows can never be read as "finished".
    /// </summary>
    public abstract record CompletionOutlook
    {
        private CompletionOutlook()
        {
        }

        public static CompletionOutlook NothingLeft { get; } = new NothingLeftOutlook();

        public static CompletionOutlook Forecast(IEnumerable<ForecastRow> rows)
        {
            var distinctRows = rows.ToImmutableHashSet();

            if (distinctRows.IsEmpty)
            {
                throw new ArgumentException(
                    "A forecast needs at least one row, because an outlook without rows would read as finished. " +
                    "Use CompletionOutlook.NothingLeft when no Team has work left, or CompletionOutlook.NoForecast with the reason.",
                    nameof(rows));
            }

            return new ForecastOutlook(distinctRows);
        }

        public static CompletionOutlook NoForecast(IEnumerable<NoForecastReason> reasons)
        {
            var distinctReasons = reasons.ToImmutableHashSet();

            if (distinctReasons.IsEmpty)
            {
                throw new ArgumentException(
                    "An outlook without a forecast needs at least one reason, so the reader can be told why there is no date. " +
                    "Name the Team without a forecast or the item without children.",
                    nameof(reasons));
            }

            return new NoForecastOutlook(distinctReasons);
        }

        /// <summary>
        /// The outlook of two parts taken together: any reason wins and every reason is kept, otherwise the rows are joined,
        /// and nothing left adds nothing. Grouping and order do not matter.
        /// </summary>
        public abstract CompletionOutlook Blend(CompletionOutlook other);

        public sealed record NothingLeftOutlook : CompletionOutlook
        {
            internal NothingLeftOutlook()
            {
            }

            public override CompletionOutlook Blend(CompletionOutlook other) => other;
        }

        public sealed record ForecastOutlook : CompletionOutlook
        {
            internal ForecastOutlook(ImmutableHashSet<ForecastRow> rows)
            {
                Rows = rows;
            }

            public ImmutableHashSet<ForecastRow> Rows { get; }

            public override CompletionOutlook Blend(CompletionOutlook other) => other switch
            {
                ForecastOutlook forecast => new ForecastOutlook(Rows.Union(forecast.Rows)),
                NoForecastOutlook => other,
                _ => this,
            };

            /// <summary>
            /// The single distribution shown for the whole outlook: the latest of each Team's rows first, then the Teams
            /// joined. Only display calls it; the rows stay apart until then, because blending one distribution per Team
            /// at each level would show a different date when the Teams ran different numbers of simulations.
            /// </summary>
            public TDistribution Combine<TDistribution>(
                Func<IReadOnlyList<ForecastRow>, TDistribution> latestOfOneTeam,
                Func<IReadOnlyList<TDistribution>, TDistribution> joinTeams)
            {
                var perTeam = Rows
                    .GroupBy(row => row.TeamId)
                    .OrderBy(team => team.Key)
                    .Select(team => latestOfOneTeam([.. team.OrderBy(row => row.ItemId)]))
                    .ToList();

                return joinTeams(perTeam);
            }

            public bool Equals(ForecastOutlook? other) => other is not null && Rows.SetEquals(other.Rows);

            public override int GetHashCode() => Rows.Count;
        }

        public sealed record NoForecastOutlook : CompletionOutlook
        {
            internal NoForecastOutlook(ImmutableHashSet<NoForecastReason> reasons)
            {
                Reasons = reasons;
            }

            public ImmutableHashSet<NoForecastReason> Reasons { get; }

            public override CompletionOutlook Blend(CompletionOutlook other)
                => other is NoForecastOutlook noForecast ? new NoForecastOutlook(Reasons.Union(noForecast.Reasons)) : this;

            public bool Equals(NoForecastOutlook? other) => other is not null && Reasons.SetEquals(other.Reasons);

            public override int GetHashCode() => Reasons.Count;
        }
    }
}
