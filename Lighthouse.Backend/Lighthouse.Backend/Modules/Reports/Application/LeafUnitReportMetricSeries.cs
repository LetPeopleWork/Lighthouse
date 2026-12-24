using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using static Lighthouse.Backend.Modules.Reports.Domain.ReportSeriesReading;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Modules.Reports.Domain;

namespace Lighthouse.Backend.Modules.Reports.Application
{
    /// <summary>A Team's series, read through the same service the Team's Metrics tab reads, so a report and the tab never disagree.</summary>
    public class LeafUnitReportMetricSeries(IUnitReader units, ITeamMetricsService metrics, ILighthouseClock clock) : IReportMetricSeries
    {
        public CycleTimePercentiles CycleTimePercentiles(ReportOwner owner, ReportWindow window)
            => OverWindow(owner, window, (team, start, end) =>
            {
                var percentiles = metrics.GetCycleTimePercentilesForTeam(team, start, end).ToDictionary(percentile => percentile.Percentile, percentile => percentile.Value);
                var finishedItems = metrics.GetClosedItemsForTeam(team, start, end).Count(item => item.CycleTime(clock.Zone) > 0);

                return new CycleTimePercentiles(
                    percentiles.GetValueOrDefault(50), percentiles.GetValueOrDefault(70), percentiles.GetValueOrDefault(85), percentiles.GetValueOrDefault(95), finishedItems);
            });

        public IReadOnlyList<int> DailyThroughput(ReportOwner owner, ReportWindow window)
            => OverWindow(owner, window, (team, start, end) => metrics.GetThroughputForTeam(team, start, end).CountPerDay.ToArray());

        public IReadOnlyList<int> DailyArrivals(ReportOwner owner, ReportWindow window)
            => OverWindow(owner, window, (team, start, end) => metrics.GetStartedItemsForTeam(team, start, end).CountPerDay.ToArray());

        public IReadOnlyList<int> DailyWorkInProgress(ReportOwner owner, ReportWindow window)
            => OverWindow(owner, window, (team, start, end) => metrics.GetWorkInProgressOverTimeForTeam(team, start, end).CountPerDay.ToArray());

        public IReadOnlyList<int> DailyTotalWorkItemAge(ReportOwner owner, ReportWindow window)
            => OverWindow(owner, window, metrics.GetDailyTotalWorkItemAgeForTeam);

        private T OverWindow<T>(ReportOwner owner, ReportWindow window, Func<Team, DateTime, DateTime, T> read)
        {
            var team = TeamOf(owner);
            var (start, end) = DaysOf(window);

            return read(team, start, end);
        }

        private Team TeamOf(ReportOwner owner)
        {
            if (owner.Unit.IsUpper)
            {
                throw new ArgumentException($"Only a leaf unit's series can be read here, not the series of the upper {owner}", nameof(owner));
            }

            return units.FindTeam(owner.Id) ?? throw new ReportOwnerGoneException(owner);
        }
    }
}
