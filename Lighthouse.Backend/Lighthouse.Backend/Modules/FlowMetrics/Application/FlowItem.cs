using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Models.Staleness;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>
    /// An item of a unit on any level as a reader sees it: today, or on a past day. Days are days of the instance, in
    /// its time zone.
    /// </summary>
    public sealed record FlowItem : IFlowItemKey
    {
        private readonly WorkItemBase item;

        private readonly TimeZoneInfo zone;

        // The day the row is read for: today, or the past day its age counts to.
        private DateOnly day { get; init; }

        private StalenessPolicy? stalenessPolicy { get; init; }

        private int? countedSize { get; init; }

        private FlowItem(WorkItemBase item, ILighthouseClock clock)
        {
            this.item = item;
            zone = clock.Zone;
            day = clock.Today;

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

        public int? FeatureId => IsFeature ? Id : null;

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

        /// <summary>Empty when the item reached no named end state, or nobody asked.</summary>
        public IReadOnlyList<NamedCycleTimeValue> NamedCycleTimes { get; private init; } = [];

        public IReadOnlyList<string> Tags => item.Tags;

        public IReadOnlyDictionary<int, string?> AdditionalFieldValues => item.AdditionalFieldValues;

        /// <summary>Null for a Work Item, which has no size.</summary>
        public int? Size => countedSize ?? (item as Feature)?.Size;

        /// <summary>Null for a Work Item, which names no owner of its own.</summary>
        public string? OwningUnitName => (item as Feature)?.OwningTeam;

        /// <summary>Null for a row nobody judges.</summary>
        public StalenessVerdict? Staleness => stalenessPolicy?.Evaluate(
            new StalenessCandidate(StateCategory, State, CurrentStateEnteredAt, IsBlocked, BlockedSince), zone, day);

        public static FlowItem Of(WorkItemBase item, ILighthouseClock clock) => new(item, clock);

        /// <summary>The row of a Feature whose size was counted, where its own work does not say how big it is.</summary>
        public FlowItem Sized(int size) => this with { countedSize = size };

        /// <param name="day">The day the age counts to.</param>
        public FlowItem OnDay(DateOnly day) => this with { WorkItemAge = item.AgeOnDay(zone, day), day = day };

        /// <param name="held">The state the item held on another day. Without one, its state of today stands.</param>
        public FlowItem InState(StateAsOf? held) => held is null
            ? this
            : this with { State = held.State, StateCategory = held.StateCategory, CurrentStateEnteredAt = held.EnteredAt };

        public FlowItem Blocked(bool blocked, DateTime? since) => this with { IsBlocked = blocked, BlockedSince = since };

        public FlowItem JudgedBy(StalenessPolicy policy) => this with { stalenessPolicy = policy };

        public FlowItem WithEstimate(FlowItemEstimate? estimate) => this with { Estimate = estimate };

        public FlowItem WithNamedCycleTimes(IReadOnlyList<NamedCycleTimeValue> values) => this with { NamedCycleTimes = values };

        private DateOnly? DayOf(DateTime? instant) => instant.HasValue ? InstanceCalendar.DayOf(instant.Value, zone) : null;
    }
}
