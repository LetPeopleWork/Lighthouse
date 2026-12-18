using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>
    /// Everything one pass needs about one owner: how far forward its observations reach, every
    /// chart it has, and how to find where its stored items begin.
    ///
    /// Every chart rather than the one that was opened, because two asks for the same owner are
    /// the same ask. Narrow this to one family and the other families' asks are dropped while the
    /// work they cover is still outstanding, and the charts they belong to never fill at all.
    ///
    /// Every family is the one the live recording uses rather than a copy made here. A copy is a
    /// second place the set can be changed, and the two then disagree about what a scope records
    /// without anything saying so. Each family is only wrapped, so that a reading reaching back
    /// past the work the owner still keeps comes back unusable and is left unwritten.
    /// </summary>
    internal sealed record OverTimeFillTarget(
        UnitId Owner,
        DateOnly LastObservedOn,
        IReadOnlyList<PercentileFamilyReader> PercentileFamilies,
        IReadOnlyList<ProcessBehaviorFamilyReader> ProcessBehaviorFamilies,
        WithinSleFamilyReader WithinSleFamily,
        Action InvalidateReadCache,
        Func<DateOnly?> EarliestDayTheItemsSupport)
    {
        /// <summary>
        /// The owner the ask names, loaded from the pass's own scope, or null when it no longer exists.
        /// </summary>
        public static OverTimeFillTarget? For(IServiceProvider services, OverTimeFillRequest request)
        {
            return request.OwnerType switch
            {
                OwnerType.Team => ForTeam(services, request.OwnerId),
                OwnerType.Portfolio => ForUpperUnit(services, request.OwnerId),
                _ => null,
            };
        }

        private static OverTimeFillTarget? ForTeam(IServiceProvider services, int teamId)
        {
            var team = services.GetRequiredService<IUnitReader>().FindTeam(teamId);
            if (team is null)
            {
                return null;
            }

            var metrics = services.GetRequiredService<ITeamMetricsService>();
            var workItems = services.GetRequiredService<IWorkItemRepository>();
            var clock = services.GetRequiredService<ILighthouseClock>();
            var lastObservedOn = clock.ToInstanceDay(team.UpdateTime);
            var retention = RetentionEdge.For(lastObservedOn, team);

            return new OverTimeFillTarget(
                UnitId.Of(team),
                lastObservedOn,
                [.. Application.PercentileFamilies.For(team, metrics).Select(retention.Guard)],
                [.. services.GetRequiredService<IProcessBehaviorSnapshotWriter>().FamiliesFor(team).Select(retention.Guard)],
                retention.Guard(WithinSleFamilies.For(team, metrics, clock)),
                () => metrics.InvalidateTeamMetrics(team),
                () => retention.NoEarlierThanTheEdge(EarliestFinishedDay(
                    clock,
                    workItems.EarliestClosedDateOfTeam(teamId))));
        }

        private static OverTimeFillTarget? ForUpperUnit(IServiceProvider services, int upperUnitId)
        {
            var upperUnit = services.GetRequiredService<IUnitReader>().FindUpperUnit(upperUnitId);
            if (upperUnit is null)
            {
                return null;
            }

            var metrics = services.GetRequiredService<IPortfolioMetricsService>();
            var deliveries = services.GetRequiredService<IFeatureRepository>();
            var clock = services.GetRequiredService<ILighthouseClock>();
            var lastObservedOn = clock.ToInstanceDay(upperUnit.UpdateTime);
            var retention = RetentionEdge.For(lastObservedOn, upperUnit);

            return new OverTimeFillTarget(
                UnitId.Of(upperUnit),
                lastObservedOn,
                [.. Application.PercentileFamilies.For(upperUnit, metrics).Select(retention.Guard)],
                [.. services.GetRequiredService<IProcessBehaviorSnapshotWriter>().FamiliesFor(upperUnit).Select(retention.Guard)],
                retention.Guard(WithinSleFamilies.For(upperUnit, metrics, clock)),
                () => metrics.InvalidatePortfolioMetrics(upperUnit),
                () => retention.NoEarlierThanTheEdge(EarliestFinishedDay(
                    clock,
                    deliveries.EarliestClosedDateOfPortfolio(upperUnitId))));
        }

        /// <summary>
        /// The first day the owner's stored items can support a reading, or null when nothing has ever
        /// finished. Asked of the database as one aggregate rather than by loading the items, because
        /// an owner with a long history has a lot of them and only the earliest one is wanted.
        /// </summary>
        private static DateOnly? EarliestFinishedDay(ILighthouseClock clock, DateTime? earliest)
        {
            return earliest is null ? null : clock.ToInstanceDay(earliest.Value);
        }
    }
}
