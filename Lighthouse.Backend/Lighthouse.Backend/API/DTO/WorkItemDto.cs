using System.Text.Json.Serialization;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Models.Staleness;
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
        {
            Name = workItem.Name;
            Id = workItem.Id;
            ReferenceId = workItem.ReferenceId;
            ParentWorkItemReference = workItem.ParentReferenceId;
            Url = workItem.Url;
            Type = workItem.Type;
            State = stateAsOf?.State ?? workItem.State;
            StateCategory = stateAsOf?.StateCategory ?? workItem.StateCategory;
            StartedDate = workItem.StartedDateFor(StateCategory);
            ClosedDate = workItem.ClosedDate;
            CycleTime = workItem.CycleTime(clock.Zone);
            NamedCycleTimes = namedCycleTimes;
            WorkItemAge = asOf.HasValue
                ? workItem.AgeOnDay(clock.Zone, DateOnly.FromDateTime(asOf.Value))
                : workItem.WorkItemAge(clock.Zone, clock.Today);
            IsBlocked = isBlocked;
            CurrentStateEnteredAt = stateAsOf?.EnteredAt ?? workItem.CurrentStateEnteredAt;
            BlockedSince = blockedSince;
            StartedDay = DayOf(StartedDate, clock);
            ClosedDay = DayOf(ClosedDate, clock);
            CurrentStateEnteredDay = DayOf(CurrentStateEnteredAt, clock);
            Approximate = false;
        }

        private static DateOnly? DayOf(DateTime? instant, ILighthouseClock clock)
            => instant.HasValue ? InstanceCalendar.DayOf(instant.Value, clock.Zone) : null;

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

        public IReadOnlyList<NamedCycleTimeValue> NamedCycleTimes { get; }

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
        /// Judges the item on the fields this DTO already resolved for the day asked about, so the verdict
        /// and the badge beside it always read the same state, entry day and blocked start.
        /// </summary>
        public void CarryStaleness(StalenessPolicy policy, TimeZoneInfo zone, DateOnly asOfDay)
        {
            var candidate = new StalenessCandidate(StateCategory, State, CurrentStateEnteredAt, IsBlocked, BlockedSince);
            var verdict = policy.Evaluate(candidate, zone, asOfDay);

            IsStale = verdict.IsStale;
            StaleReasons = [.. verdict.Reasons.Select(StaleReasonDto.From)];
        }
    }
}
