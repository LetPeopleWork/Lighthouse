using System.Text.Json.Serialization;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Models.Staleness;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.API.DTO
{
    public class WorkItemDto
    {
        public WorkItemDto(WorkItemBase workItem, ILighthouseClock clock, bool isBlocked)
            : this(workItem, clock, isBlocked, [], null)
        {
        }

        public WorkItemDto(WorkItemBase workItem, ILighthouseClock clock, bool isBlocked, IReadOnlyList<NamedCycleTimeValue> namedCycleTimes)
            : this(workItem, clock, isBlocked, namedCycleTimes, null)
        {
        }

        /// <param name="asOf">
        /// When supplied, <see cref="WorkItemAge"/> reports the age the item had on that day
        /// instead of today. The /wip endpoints pass the day the caller asked about, so the aging
        /// chart's dot heights move with the chosen range the way its percentile card does.
        /// </param>
        /// <param name="stateAsOf">
        /// The state the item held on <paramref name="asOf"/>, for callers that cannot
        /// hand over an already-projected entity. Teams project onto a WorkItem copy instead; a
        /// Feature cannot be copied without losing the forecast/work/portfolio data this DTO reads,
        /// and the entity is EF-tracked, so the portfolio path passes the projection in here.
        /// Omitted means "no history for that day" — the item's current state stands.
        /// </param>
        /// <param name="clock">
        /// Bug #5567: the instance calendar. The entity no longer reads an ambient clock, so this
        /// mapper hands it the day and the zone together and the two can never disagree.
        /// </param>
#pragma warning disable S107 // Bug #5567: the instance calendar has to arrive with the item, taking this one past the threshold. Grouping the projection flags into a record would hide which ones the aging surfaces depend on.
        public WorkItemDto(WorkItemBase workItem, ILighthouseClock clock, bool isBlocked, IReadOnlyList<NamedCycleTimeValue> namedCycleTimes, DateTime? blockedSince, DateTime? asOf = null, StateAsOf? stateAsOf = null)
#pragma warning restore S107
            : this(RowOf(workItem, clock, asOf, stateAsOf).Blocked(isBlocked, blockedSince), namedCycleTimes)
        {
        }

        /// <summary>The answer for a row, without named Cycle Times and without a verdict on staleness.</summary>
        public static WorkItemDto Of(FlowItem row) => new(row, []);

        protected WorkItemDto(FlowItem row, IReadOnlyList<NamedCycleTimeValue> namedCycleTimes)
        {
            Name = row.Name;
            Id = row.Id;
            ReferenceId = row.ReferenceId;
            ParentWorkItemReference = row.ParentReferenceId;
            Url = row.Url;
            Type = row.Type;
            State = row.State;
            StateCategory = row.StateCategory;
            StartedDate = row.StartedDate;
            ClosedDate = row.ClosedDate;
            CycleTime = row.CycleTime;
            NamedCycleTimes = namedCycleTimes;
            WorkItemAge = row.WorkItemAge;
            IsBlocked = row.IsBlocked;
            CurrentStateEnteredAt = row.CurrentStateEnteredAt;
            BlockedSince = row.BlockedSince;
            StartedDay = row.StartedDay;
            ClosedDay = row.ClosedDay;
            CurrentStateEnteredDay = row.CurrentStateEnteredDay;
            Approximate = false;
            Estimate = WorkItemEstimateDto.Of(row.Estimate);
        }

        protected static FlowItem RowOf(WorkItemBase workItem, ILighthouseClock clock, DateTime? asOf, StateAsOf? stateAsOf)
        {
            var row = FlowItem.Of(workItem, clock).InState(stateAsOf);
            return asOf.HasValue ? row.OnDay(DateOnly.FromDateTime(asOf.Value)) : row;
        }

        public string Name { get; }

        public int Id { get; }

        public string ReferenceId { get; }

        public string ParentWorkItemReference { get; }

        public string Url { get; }

        public string Type { get; }

        public string State { get; }

        public bool IsBlocked { get; }

        public DateTime? BlockedSince { get; }

        public StateCategories StateCategory { get; }

        public int CycleTime { get; }

        public IReadOnlyList<NamedCycleTimeValue> NamedCycleTimes { get; protected init; }

        public int WorkItemAge { get; }

        public DateTime? StartedDate { get; }

        public DateTime? ClosedDate { get; }

        public DateTime? CurrentStateEnteredAt { get; }

        /// <summary>
        /// The three days are the dates above as calendar days of the instance, so a browser can count days
        /// without knowing the time zone of the instance.
        /// </summary>
        public DateOnly? StartedDay { get; }

        public DateOnly? ClosedDay { get; }

        public DateOnly? CurrentStateEnteredDay { get; }

        public bool Approximate { get; }

        /// <summary>
        /// Null when the owner has no estimation field, or the row has no single owner to ask.
        /// </summary>
        public WorkItemEstimateDto? Estimate { get; init; }

        /// <summary>
        /// Null on every read that does not judge staleness, and then left off the wire: an absent
        /// answer says "Lighthouse does not say", where a false would claim the item is not stale.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public bool? IsStale { get; private set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public IReadOnlyList<StaleReasonDto>? StaleReasons { get; private set; }

        /// <summary>
        /// Carries the verdict of the row, judged on the state, entry day and blocked start the row holds for the day
        /// asked about.
        /// </summary>
        public void CarryStaleness(FlowItem row)
        {
            if (row.Staleness is not { } verdict)
            {
                return;
            }

            IsStale = verdict.IsStale;
            StaleReasons = [.. verdict.Reasons.Select(StaleReasonDto.From)];
        }
    }
}
