using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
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
                OwnerType.Team => ForLeafUnit(services, request.OwnerId),
                OwnerType.Portfolio => ForUpperUnit(services, request.OwnerId),
                _ => null,
            };
        }

        private static OverTimeFillTarget? ForLeafUnit(IServiceProvider services, int leafUnitId)
        {
            var leafUnit = services.GetRequiredService<IUnitReader>().FindTeam(leafUnitId);
            if (leafUnit is null)
            {
                return null;
            }

            var workItems = services.GetRequiredService<IWorkItemRepository>();

            return For(services, leafUnit, () => workItems.EarliestClosedDateOfTeam(leafUnitId));
        }

        private static OverTimeFillTarget? ForUpperUnit(IServiceProvider services, int upperUnitId)
        {
            var upperUnit = services.GetRequiredService<IUnitReader>().FindUpperUnit(upperUnitId);
            if (upperUnit is null)
            {
                return null;
            }

            var deliveries = services.GetRequiredService<IFeatureRepository>();

            return For(services, upperUnit, () => deliveries.EarliestClosedDateOfPortfolio(upperUnitId));
        }

        private static OverTimeFillTarget For(IServiceProvider services, Unit unit, Func<DateTime?> earliestClosed)
        {
            var metrics = services.GetRequiredService<IUnitMetrics>();
            var clock = services.GetRequiredService<ILighthouseClock>();
            var lastObservedOn = clock.ToInstanceDay(unit.UpdateTime);
            var retention = RetentionEdge.For(lastObservedOn, unit);
            var withinSle = WithinSleFamilies.For(
                unit, services.GetRequiredService<ILeafUnitItems>(), services.GetRequiredService<IUpperUnitItems>(), clock);

            return new OverTimeFillTarget(
                UnitId.Of(unit),
                lastObservedOn,
                [.. Application.PercentileFamilies.For(unit, metrics).Select(retention.Guard)],
                [.. services.GetRequiredService<IProcessBehaviorSnapshotWriter>().FamiliesFor(unit).Select(retention.Guard)],
                retention.Guard(withinSle),
                () => metrics.DropRemembered(unit),
                () => retention.NoEarlierThanTheEdge(EarliestFinishedDay(clock, earliestClosed())));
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
