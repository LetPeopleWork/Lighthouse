using System.Collections.Immutable;

namespace Lighthouse.Backend.Modules.Forecasting.Contracts
{
    /// <summary>One Team's work on one item, with the day each simulated run finished on.</summary>
    public sealed record ForecastRow
    {
        public ForecastRow(int itemId, int teamId, IReadOnlyDictionary<int, int> runsPerDay)
        {
            ItemId = itemId;
            TeamId = teamId;
            RunsPerDay = runsPerDay.ToImmutableSortedDictionary();
        }

        public int ItemId { get; }

        public int TeamId { get; }

        public ImmutableSortedDictionary<int, int> RunsPerDay { get; }

        public bool Equals(ForecastRow? other)
            => other is not null
                && ItemId == other.ItemId
                && TeamId == other.TeamId
                && RunsPerDay.SequenceEqual(other.RunsPerDay);

        public override int GetHashCode() => HashCode.Combine(ItemId, TeamId, RunsPerDay.Count);
    }
}
