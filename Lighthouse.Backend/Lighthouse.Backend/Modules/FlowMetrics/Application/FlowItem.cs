using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>
    /// An item of a unit on any level as a reader sees it: today, or on a past day. Days are days of the instance, in
    /// its time zone.
    /// </summary>
    public sealed record FlowItem
    {
        private readonly WorkItemBase item;

        private readonly TimeZoneInfo zone;

        private FlowItem(WorkItemBase item, ILighthouseClock clock)
        {
            this.item = item;
            zone = clock.Zone;

            State = item.State;
            StateCategory = item.StateCategory;
            CurrentStateEnteredAt = item.CurrentStateEnteredAt;
            WorkItemAge = item.WorkItemAge(zone, clock.Today);
        }

        public int Id => item.Id;

        public string ReferenceId => item.ReferenceId;

        public string Name => item.Name;

        public string Type => item.Type;

        public string State { get; private init; }

        public StateCategories StateCategory { get; private init; }

        public string? Url => item.Url;

        public string ParentReferenceId => item.ParentReferenceId;

        public bool IsFeature => item is Feature;

        public bool IsBlocked { get; private init; }

        public DateTime? BlockedSince { get; private init; }

        public DateTime? StartedDate => item.StartedDateFor(StateCategory);

        public DateTime? ClosedDate => item.ClosedDate;

        public DateTime? CurrentStateEnteredAt { get; private init; }

        public DateOnly? StartedDay => DayOf(StartedDate);

        public DateOnly? ClosedDay => DayOf(ClosedDate);

        public DateOnly? CurrentStateEnteredDay => DayOf(CurrentStateEnteredAt);

        public int CycleTime => item.CycleTime(zone);

        public int WorkItemAge { get; private init; }

        /// <summary>Null when the unit has no estimation field, or nobody asked for the estimate.</summary>
        public FlowItemEstimate? Estimate { get; private init; }

        public IReadOnlyList<string> Tags => item.Tags;

        public IReadOnlyDictionary<int, string?> AdditionalFieldValues => item.AdditionalFieldValues;

        /// <summary>Null for a Work Item, which has no size.</summary>
        public int? Size => (item as Feature)?.Size;

        /// <summary>Null for a Work Item, which names no owner of its own.</summary>
        public string? OwningUnitName => (item as Feature)?.OwningTeam;

        public static FlowItem Of(WorkItemBase item, ILighthouseClock clock) => new(item, clock);

        /// <param name="day">The day the age counts to.</param>
        /// <param name="stateOnThatDay">The state the item held on that day. Without one, its state of today stands.</param>
        public FlowItem OnDay(DateOnly day, StateAsOf? stateOnThatDay = null)
        {
            return this with
            {
                WorkItemAge = item.AgeOnDay(zone, day),
                State = stateOnThatDay?.State ?? State,
                StateCategory = stateOnThatDay?.StateCategory ?? StateCategory,
                CurrentStateEnteredAt = stateOnThatDay?.EnteredAt ?? CurrentStateEnteredAt,
            };
        }

        public FlowItem Blocked(bool blocked, DateTime? since) => this with { IsBlocked = blocked, BlockedSince = since };

        public FlowItem WithEstimate(FlowItemEstimate? estimate) => this with { Estimate = estimate };

        private DateOnly? DayOf(DateTime? instant) => instant.HasValue ? InstanceCalendar.DayOf(instant.Value, zone) : null;
    }
}
