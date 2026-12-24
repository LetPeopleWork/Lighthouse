using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;

namespace Lighthouse.Backend.Modules.FlowMetrics.Domain
{
    /// <summary>
    /// The time the items spent in each state, and the share of it that was not waiting.
    /// </summary>
    public static class CumulativeStateTimeCalculator
    {
        public static bool IntersectsWindow(WorkItem item, DateTime startDate, DateTime endDate)
        {
            if (!item.StartedDate.HasValue || item.SyncedTransitions.Count == 0)
            {
                return false;
            }

            var exits = StateHistory.InOrder(item.SyncedTransitions)
                .Select(transition => transition.TransitionedAt)
                .ToList();

            return exits
                .Prepend(item.StartedDate.Value)
                .Zip(exits, (entry, exit) => entry <= endDate && exit >= startDate)
                .Any(intersects => intersects);
        }

        public static bool IsInFlightAtWindowEnd(WorkItem item, DateTime endDate)
        {
            return item.StateCategory != StateCategories.Done
                && item.CurrentStateEnteredAt.HasValue
                && item.CurrentStateEnteredAt.Value <= endDate;
        }

        public static IReadOnlyList<CumulativeStateTimeStateRowDto> ComputeCumulativeStateTime(
            IEnumerable<WorkItem> includedItems,
            IReadOnlyList<string> workflowStateOrder,
            DateTime nowSnapshot)
        {
            var items = includedItems.ToList();
            if (items.Count == 0)
            {
                return [];
            }

            var completedVisitsByState = GroupCompletedVisitDurationsByState(items);
            var ongoingByState = GroupOngoingContributionsByState(items, nowSnapshot);

            return workflowStateOrder
                .Select((state, order) => BuildCumulativeStateTimeRow(
                    state,
                    order,
                    completedVisitsByState.TryGetValue(state, out var completed) ? completed : [],
                    ongoingByState.TryGetValue(state, out var ongoing) ? ongoing : []))
                .ToList();
        }

        public static FlowEfficiencyInfoDto ComputeFlowEfficiency(
            IReadOnlyList<CumulativeStateTimeStateRowDto> doingStateRows,
            IReadOnlyList<string> waitDisplayStates,
            bool isConfigured)
        {
            var totalDoingDays = doingStateRows.Sum(row => row.TotalDays);
            if (!isConfigured || totalDoingDays <= 0)
            {
                return new FlowEfficiencyInfoDto(isConfigured, HasDataInScope: totalDoingDays > 0, EfficiencyPercent: 0, totalDoingDays, WaitDays: 0);
            }

            var waitStateSet = waitDisplayStates.ToHashSet(StringComparer.OrdinalIgnoreCase);
            var waitDays = doingStateRows
                .Where(row => waitStateSet.Contains(row.State))
                .Sum(row => row.TotalDays);

            var efficiencyPercent = (totalDoingDays - waitDays) / totalDoingDays * 100.0;

            return new FlowEfficiencyInfoDto(isConfigured, HasDataInScope: true, efficiencyPercent, totalDoingDays, waitDays);
        }

        private static Dictionary<string, List<double>> GroupOngoingContributionsByState(IEnumerable<WorkItem> items, DateTime nowSnapshot)
        {
            var byState = new Dictionary<string, List<double>>();

            foreach (var item in items.Where(IsInFlight))
            {
                if (!byState.TryGetValue(item.State, out var durations))
                {
                    durations = [];
                    byState[item.State] = durations;
                }

                durations.Add(OngoingDuration(item, nowSnapshot));
            }

            return byState;
        }

        public static IReadOnlyList<CumulativeStateTimeItemDto> ComputeCumulativeStateTimeItems(
            IEnumerable<WorkItem> includedItems,
            string state,
            DateTime nowSnapshot)
        {
            return includedItems
                .Select(item => (item, days: ContributionForState(item, state, nowSnapshot)))
                .Where(entry => entry.days > 0)
                .Select(entry => new CumulativeStateTimeItemDto
                {
                    WorkItemId = entry.item.Id,
                    ReferenceId = entry.item.ReferenceId,
                    Title = entry.item.Name,
                    Type = entry.item.Type,
                    State = entry.item.State,
                    StateCategory = entry.item.StateCategory.ToString(),
                    Url = entry.item.Url,
                    DaysContributed = entry.days,
                })
                .ToList();
        }

        public static IReadOnlyList<CumulativeStateTimeCandidateRowDto> ProjectCumulativeStateTimeCandidates(IEnumerable<WorkItem> includedItems)
        {
            return includedItems
                .Select(item => new CumulativeStateTimeCandidateRowDto(item.Id, item.ReferenceId, item.Name, item.Type))
                .ToList();
        }

        public static List<WorkItem> NarrowToSelectedItems(List<WorkItem> includedItems, IReadOnlyList<int>? itemIds)
        {
            if (itemIds is not { Count: > 0 })
            {
                return includedItems;
            }

            var selection = itemIds.ToHashSet();
            return includedItems.Where(item => selection.Contains(item.Id)).ToList();
        }

        private static Dictionary<string, List<(int ItemId, double Days)>> GroupCompletedVisitDurationsByState(IEnumerable<WorkItem> items)
        {
            var byState = new Dictionary<string, List<(int ItemId, double Days)>>();

            foreach (var visit in items.SelectMany(CompletedVisits))
            {
                if (!byState.TryGetValue(visit.State, out var visits))
                {
                    visits = [];
                    byState[visit.State] = visits;
                }

                visits.Add((visit.ItemId, visit.Days));
            }

            return byState;
        }

        private static IEnumerable<(string State, int ItemId, double Days)> CompletedVisits(WorkItem item)
        {
            return RawCompletedVisits(item)
                .Select(visit => (visit.State, visit.ItemId, (visit.End - visit.Start).TotalDays));
        }

        private static IEnumerable<(string State, int ItemId, DateTime Start, DateTime End)> RawCompletedVisits(WorkItem item)
        {
            var orderedTransitions = StateHistory.InOrder(item.SyncedTransitions);

            var entryIntoState = StateHistory.WorkflowEntryIntoFirstState(item, orderedTransitions);

            foreach (var transition in orderedTransitions)
            {
                if (entryIntoState.HasValue && !string.IsNullOrEmpty(transition.FromState))
                {
                    yield return (transition.FromState, item.Id, entryIntoState.Value, transition.TransitionedAt);
                }

                entryIntoState = transition.TransitionedAt;
            }
        }

        private static bool IsInFlight(WorkItem item)
        {
            return item.StateCategory == StateCategories.Doing && item.CurrentStateEnteredAt.HasValue;
        }

        private static double OngoingDuration(WorkItem item, DateTime nowSnapshot)
        {
            // An item that entered its current state after the window end has accrued no ongoing time
            // within the window — never a negative bar segment.
            return Math.Max(0, (nowSnapshot - item.CurrentStateEnteredAt!.Value).TotalDays);
        }

        private static double ContributionForState(WorkItem item, string state, DateTime nowSnapshot)
        {
            var completed = CompletedVisits(item)
                .Where(visit => visit.State == state)
                .Sum(visit => visit.Days);

            var ongoing = IsInFlight(item) && item.State == state
                ? OngoingDuration(item, nowSnapshot)
                : 0;

            return completed + ongoing;
        }

        private static CumulativeStateTimeStateRowDto BuildCumulativeStateTimeRow(
            string state,
            int workflowOrder,
            IReadOnlyList<(int ItemId, double Days)> completedVisits,
            List<double> ongoingDurations)
        {
            var completedContribution = completedVisits.Sum(visit => visit.Days);
            var ongoingContribution = ongoingDurations.Sum();
            var completedItemCount = completedVisits.Select(visit => visit.ItemId).Distinct().Count();

            return new CumulativeStateTimeStateRowDto(
                State: state,
                WorkflowOrder: workflowOrder,
                TotalDays: completedContribution + ongoingContribution,
                CompletedContributionDays: completedContribution,
                OngoingContributionDays: ongoingContribution,
                ItemCount: completedItemCount + ongoingDurations.Count,
                CompletedItemCount: completedItemCount,
                OngoingItemCount: ongoingDurations.Count,
                MeanDays: CumulativeMean(completedVisits),
                MedianDays: CumulativeMedian(completedVisits));
        }

        private static double CumulativeMean(IReadOnlyList<(int ItemId, double Days)> completedVisits)
        {
            return completedVisits.Count == 0 ? 0 : completedVisits.Average(visit => visit.Days);
        }

        private static double? CumulativeMedian(IReadOnlyList<(int ItemId, double Days)> completedVisits)
        {
            if (completedVisits.Count == 0)
            {
                return null;
            }

            var roundedDays = completedVisits.Select(visit => (int)Math.Round(visit.Days)).ToList();
            return PercentileCalculator.CalculatePercentile(roundedDays, 50);
        }
    }
}
