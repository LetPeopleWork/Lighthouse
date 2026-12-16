using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    public class OverTimeHistory(
        IPercentilesOverTimeSeriesQuery percentiles,
        IProcessBehaviorSeriesQuery processBehavior,
        IWithinSleOverTimeSeriesQuery withinSle,
        IUnitReader units) : IOverTimeHistory
    {
        public OverTimeAnswer<IReadOnlyList<PercentilesOverTimeSnapshot>> Percentiles(UnitId unit, MetricType metricType, int? horizon, DateTime? start, DateTime? end)
        {
            return Answer(unit, start, end, null, (owner, from, to) => percentiles.GetSeries(unit.Number, owner, metricType, horizon, from, to));
        }

        public OverTimeAnswer<IReadOnlyList<ProcessBehaviorSnapshot>> ProcessBehavior(UnitId unit, ProcessBehaviorMetricType type, DateTime? start, DateTime? end)
        {
            var refusal = Enum.IsDefined(type) ? (OverTimeRefusal?)null : OverTimeRefusal.MetricTypeIsUnsupported;

            return Answer(unit, start, end, refusal, (owner, from, to) => processBehavior.GetSeries(unit.Number, owner, type, from, to));
        }

        public OverTimeAnswer<WithinSleOverTimeDto> WithinSle(UnitId unit, int horizon, DateTime? start, DateTime? end)
        {
            var refusal = WithinSleSnapshotWriter.Horizons.Contains(horizon) ? (OverTimeRefusal?)null : OverTimeRefusal.HorizonIsNotKept;

            return Answer(unit, start, end, refusal, (owner, from, to) => withinSle.GetSeries(unit.Number, owner, horizon, from, to));
        }

        private OverTimeAnswer<T> Answer<T>(UnitId unit, DateTime? start, DateTime? end, OverTimeRefusal? requestRefusal, Func<OwnerType, DateOnly?, DateOnly?, T> read)
        {
            var refusal = requestRefusal ?? (IsInverted(start, end) ? OverTimeRefusal.WindowIsInverted : null);

            if (refusal is { } reason)
            {
                return new Refused<T>(reason);
            }

            if (!Exists(unit))
            {
                return new NoSuchUnit<T>();
            }

            var owner = unit.IsTeam ? OwnerType.Team : OwnerType.Portfolio;

            return new Series<T>(read(owner, AsRecordedDay(start), AsRecordedDay(end)));
        }

        private bool Exists(UnitId unit)
        {
            return unit.IsTeam ? units.FindTeam(unit.Number) != null : units.FindUpperUnit(unit.Number) != null;
        }

        private static bool IsInverted(DateTime? start, DateTime? end)
        {
            return start.HasValue && end.HasValue && start.Value.Date > end.Value.Date;
        }

        private static DateOnly? AsRecordedDay(DateTime? bound)
        {
            return bound.HasValue ? DateOnly.FromDateTime(bound.Value.Date) : null;
        }
    }
}
