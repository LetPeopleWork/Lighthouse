using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics.Domain;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Domain
{
    [TestFixture]
    public class CumulativeStateTimeCalculatorTest
    {
        private static readonly DateTime FixtureStart = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        private static readonly string[] CumulativeWorkflowOrder = ["In Progress", "Review", "Test", "Done"];

        private static readonly int[] CumulativeWorkflowOrderIndices = [0, 1, 2, 3];

        private static readonly string[] KnownReferenceIds = ["DONE-1", "DONE-2", "DONE-3"];

        [Test]
        public void ComputeCumulativeStateTime_CompletedVisitsAndInFlightItems_SplitsFullPerVisitDurationsIntoCompletedAndOngoingSegments()
        {
            var includedItems = new List<WorkItem>
            {
                CompletedItemWithReference("DONE-1", inProgressDays: 5, reviewDays: 10, testDays: 15),
                CompletedItemWithReference("DONE-2", inProgressDays: 5, reviewDays: 20, testDays: 15),
                CompletedItemWithReference("DONE-3", inProgressDays: 10, reviewDays: 30, testDays: 0),
                InFlightItem("In Progress", ongoingDays: 40),
                InFlightItem("Test", ongoingDays: 25),
            };

            var result = CumulativeStateTimeCalculator.ComputeCumulativeStateTime(includedItems, CumulativeWorkflowOrder, FixtureStart.AddDays(200));

            using (Assert.EnterMultipleScope())
            {
                var inProgress = Row(result, "In Progress");
                Assert.That(inProgress.CompletedContributionDays, Is.EqualTo(20.0).Within(Tolerance));
                Assert.That(inProgress.OngoingContributionDays, Is.EqualTo(40.0).Within(Tolerance));
                Assert.That(inProgress.TotalDays, Is.EqualTo(60.0).Within(Tolerance));

                var review = Row(result, "Review");
                Assert.That(review.CompletedContributionDays, Is.EqualTo(60.0).Within(Tolerance));
                Assert.That(review.OngoingContributionDays, Is.Zero);
                Assert.That(review.TotalDays, Is.EqualTo(60.0).Within(Tolerance));

                var test = Row(result, "Test");
                Assert.That(test.CompletedContributionDays, Is.EqualTo(30.0).Within(Tolerance));
                Assert.That(test.OngoingContributionDays, Is.EqualTo(25.0).Within(Tolerance));
                Assert.That(test.TotalDays, Is.EqualTo(55.0).Within(Tolerance));
            }
        }

        [Test]
        public void ComputeCumulativeStateTime_ItemEnteredStateBeforeFirstTransition_CountsFullDurationFromStartedDate()
        {
            var straddling = StraddlingReviewItem(reviewEnter: FixtureStart, reviewExit: FixtureStart.AddDays(50));

            var result = CumulativeStateTimeCalculator.ComputeCumulativeStateTime([straddling], CumulativeWorkflowOrder, FixtureStart.AddDays(200));

            var review = Row(result, "Review");
            Assert.That(review.TotalDays, Is.EqualTo(50.0).Within(Tolerance));
        }

        [Test]
        public void ComputeCumulativeStateTime_KnownVisits_ReportsContributingItemAndVisitCountsAndMeanMedianPerState()
        {
            var includedItems = new List<WorkItem>
            {
                CompletedItemWithReference("DONE-1", inProgressDays: 5, reviewDays: 10, testDays: 15),
                CompletedItemWithReference("DONE-2", inProgressDays: 5, reviewDays: 20, testDays: 15),
                CompletedItemWithReference("DONE-3", inProgressDays: 10, reviewDays: 30, testDays: 0),
                InFlightItem("In Progress", ongoingDays: 40),
            };

            var result = CumulativeStateTimeCalculator.ComputeCumulativeStateTime(includedItems, CumulativeWorkflowOrder, FixtureStart.AddDays(200));

            using (Assert.EnterMultipleScope())
            {
                var inProgress = Row(result, "In Progress");
                Assert.That(inProgress.CompletedItemCount, Is.EqualTo(3));
                Assert.That(inProgress.OngoingItemCount, Is.EqualTo(1));
                Assert.That(inProgress.ItemCount, Is.EqualTo(4));
                Assert.That(inProgress.MeanDays, Is.EqualTo(20.0 / 3).Within(Tolerance));
                Assert.That(inProgress.MedianDays, Is.EqualTo(5));
            }
        }

        [Test]
        public void ComputeCumulativeStateTime_StateWithNoContribution_EmitsPlaceholderBarWithZeroTotalInWorkflowOrder()
        {
            var noReviewItem = ItemWalkingInProgressThenTestSkippingReview();

            var result = CumulativeStateTimeCalculator.ComputeCumulativeStateTime([noReviewItem], CumulativeWorkflowOrder, FixtureStart.AddDays(200)).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Select(r => r.State), Is.EqualTo(CumulativeWorkflowOrder));
                Assert.That(result.Select(r => r.WorkflowOrder), Is.EqualTo(CumulativeWorkflowOrderIndices));
                Assert.That(Row(result, "Review").TotalDays, Is.Zero);
                Assert.That(Row(result, "Review").MeanDays, Is.Zero);
                Assert.That(Row(result, "Review").MedianDays, Is.Null);
            }
        }

        [Test]
        public void ComputeCumulativeStateTime_NoIncludedItems_ReturnsEmptyBars()
        {
            var result = CumulativeStateTimeCalculator.ComputeCumulativeStateTime([], CumulativeWorkflowOrder, FixtureStart.AddDays(200));

            Assert.That(result, Is.Empty);
        }

        [Test]
        public void ComputeCumulativeStateTimeItems_KnownState_ReturnsOneRowPerContributingItemWhoseDaysSumToBarTotal()
        {
            var includedItems = new List<WorkItem>
            {
                CompletedItemWithReference("DONE-1", inProgressDays: 5, reviewDays: 10, testDays: 15),
                CompletedItemWithReference("DONE-2", inProgressDays: 5, reviewDays: 20, testDays: 15),
                CompletedItemWithReference("DONE-3", inProgressDays: 10, reviewDays: 30, testDays: 0),
            };

            var items = CumulativeStateTimeCalculator.ComputeCumulativeStateTimeItems(includedItems, "Review", FixtureStart.AddDays(200)).ToList();
            var barTotal = Row(CumulativeStateTimeCalculator.ComputeCumulativeStateTime(includedItems, CumulativeWorkflowOrder, FixtureStart.AddDays(200)), "Review").TotalDays;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(items.Select(i => i.ReferenceId), Is.EquivalentTo(KnownReferenceIds));
                Assert.That(items.Sum(i => i.DaysContributed), Is.EqualTo(barTotal).Within(Tolerance));
            }
        }

        private static readonly string[] FlowWorkflowOrder = ["In Progress", "Waiting for Review", "Ready for Test", "Blocked - External"];

        private static readonly string[] WaitReviewAndTest = ["Waiting for Review", "Ready for Test"];

        private static readonly string[] WaitReviewOnly = ["Waiting for Review"];

        private static readonly string[] WaitReviewAndBlockedExternal = ["Waiting for Review", "Blocked - External"];

        [Test]
        public void ComputeFlowEfficiency_TwoWaitStatesOfTotalDoingTime_ReportsActiveOverTotalAsPercent()
        {
            var includedItems = new List<WorkItem>
            {
                SingleDoingVisitItem("In Progress", days: 184),
                SingleDoingVisitItem("Waiting for Review", days: 200),
                SingleDoingVisitItem("Ready for Test", days: 156),
            };

            var result = ComputeEfficiency(includedItems, FlowWorkflowOrder, WaitReviewAndTest, isConfigured: true, FixtureStart.AddDays(2000));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.IsConfigured, Is.True);
                Assert.That(result.HasDataInScope, Is.True);
                Assert.That(result.TotalDoingDays, Is.EqualTo(540.0).Within(Tolerance));
                Assert.That(result.WaitDays, Is.EqualTo(356.0).Within(Tolerance));
                Assert.That(result.EfficiencyPercent, Is.EqualTo(34.07).Within(EfficiencyTolerance));
            }
        }

        [Test]
        public void ComputeFlowEfficiency_SingleRawWaitState_RemovesThatStatesTimeFromActive()
        {
            var includedItems = new List<WorkItem>
            {
                SingleDoingVisitItem("In Progress", days: 150),
                SingleDoingVisitItem("Waiting for Review", days: 90),
            };

            var result = ComputeEfficiency(includedItems, FlowWorkflowOrder, WaitReviewOnly, isConfigured: true, FixtureStart.AddDays(2000));

            Assert.That(result.EfficiencyPercent, Is.EqualTo(62.5).Within(EfficiencyTolerance));
        }

        [Test]
        public void ComputeFlowEfficiency_MappingNameExpandedToMultipleRawStates_CountsAllUnderlyingTimeAsWait()
        {
            var includedItems = new List<WorkItem>
            {
                SingleDoingVisitItem("In Progress", days: 180),
                SingleDoingVisitItem("Waiting for Review", days: 120),
                SingleDoingVisitItem("Blocked - External", days: 100),
            };

            var result = ComputeEfficiency(includedItems, FlowWorkflowOrder, WaitReviewAndBlockedExternal, isConfigured: true, FixtureStart.AddDays(2000));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.WaitDays, Is.EqualTo(220.0).Within(Tolerance));
                Assert.That(result.EfficiencyPercent, Is.EqualTo(45.0).Within(EfficiencyTolerance));
            }
        }

        [Test]
        public void ComputeFlowEfficiency_FlagsAreDistinct_NotConfiguredAndNoDataAreReportedIndependently()
        {
            var withDoingTime = new List<WorkItem> { SingleDoingVisitItem("In Progress", days: 100) };

            var notConfigured = ComputeEfficiency(withDoingTime, FlowWorkflowOrder, [], isConfigured: false, FixtureStart.AddDays(2000));
            var noDataButConfigured = ComputeEfficiency([], FlowWorkflowOrder, WaitReviewOnly, isConfigured: true, FixtureStart.AddDays(2000));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(notConfigured.IsConfigured, Is.False);
                Assert.That(notConfigured.HasDataInScope, Is.True);
                Assert.That(noDataButConfigured.IsConfigured, Is.True);
                Assert.That(noDataButConfigured.HasDataInScope, Is.False);
            }
        }

        [Test]
        public void Cumulative_InFlightItemEnteredCurrentStateAfterWindowEnd_ContributesZeroOngoingNotNegative()
        {
            var windowEnd = FixtureStart.AddDays(10);
            var inFlight = new WorkItem
            {
                State = "In Progress",
                StateCategory = StateCategories.Doing,
                StartedDate = FixtureStart,
                CurrentStateEnteredAt = windowEnd.AddDays(5),
                SyncedTransitions = [],
            };

            var rows = CumulativeStateTimeCalculator.ComputeCumulativeStateTime([inFlight], ["In Progress"], windowEnd);
            var inProgress = rows.Single(row => row.State == "In Progress");

            Assert.That(inProgress.OngoingContributionDays, Is.Zero,
                "An item that entered its current state after the window end has no ongoing time in the window — the bar segment must never go negative.");
        }

        [TestCase(5, false, 9)]
        [TestCase(5, true, 10)]
        [TestCase(20, true, 25)]
        [TestCase(21, false, 25)]
        [TestCase(0, true, 5, 15)]
        public void IntersectsWindow_VisitsAndTheDaysTenToTwenty(int entered, bool expected, params int[] left)
        {
            var item = new WorkItem
            {
                StartedDate = FixtureStart.AddDays(entered),
                SyncedTransitions = [.. left.Select(day => Transition("In Progress", "Done", FixtureStart.AddDays(day)))],
            };

            var inside = CumulativeStateTimeCalculator.IntersectsWindow(item, FixtureStart.AddDays(10), FixtureStart.AddDays(20));

            Assert.That(inside, Is.EqualTo(expected));
        }

        [TestCase(StateCategories.Doing, 20, true)]
        [TestCase(StateCategories.Doing, 21, false)]
        [TestCase(StateCategories.Done, 15, false)]
        public void IsInFlightAtWindowEnd_AWindowEndingOnDayTwenty(StateCategories category, int enteredCurrentState, bool expected)
        {
            var item = new WorkItem { StateCategory = category, CurrentStateEnteredAt = FixtureStart.AddDays(enteredCurrentState) };

            var inFlight = CumulativeStateTimeCalculator.IsInFlightAtWindowEnd(item, FixtureStart.AddDays(20));

            Assert.That(inFlight, Is.EqualTo(expected));
        }

        [Test]
        public void ComputeCumulativeStateTime_VisitToAStateOutsideTheWorkflow_GetsNoBar()
        {
            var item = new WorkItem
            {
                StartedDate = FixtureStart,
                StateCategory = StateCategories.Done,
                SyncedTransitions =
                [
                    Transition("In Progress", "Waiting", FixtureStart.AddDays(2)),
                    Transition("Waiting", "Done", FixtureStart.AddDays(5)),
                ],
            };

            var rows = CumulativeStateTimeCalculator.ComputeCumulativeStateTime([item], CumulativeWorkflowOrder, FixtureStart.AddDays(10));

            Assert.That(rows.Select(row => row.State), Is.EqualTo(CumulativeWorkflowOrder));
        }

        [Test]
        public void NarrowToSelectedItems_NothingSelected_KeepsEveryItem()
        {
            var items = new List<WorkItem> { new() { Id = 1 }, new() { Id = 2 } };

            using (Assert.EnterMultipleScope())
            {
                Assert.That(CumulativeStateTimeCalculator.NarrowToSelectedItems(items, []), Is.EqualTo(items));
                Assert.That(CumulativeStateTimeCalculator.NarrowToSelectedItems(items, null), Is.EqualTo(items));
            }
        }

        [Test]
        public void ComputeCumulativeStateTime_ItemWithNeitherStartNorCreationDate_CountsFromItsFirstRecordedChange()
        {
            var item = new WorkItem
            {
                StateCategory = StateCategories.Done,
                SyncedTransitions =
                [
                    Transition("In Progress", "Review", FixtureStart.AddDays(2)),
                    Transition("Review", "Done", FixtureStart.AddDays(5)),
                ],
            };

            var rows = CumulativeStateTimeCalculator.ComputeCumulativeStateTime([item], CumulativeWorkflowOrder, FixtureStart.AddDays(10));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Row(rows, "In Progress").TotalDays, Is.Zero);
                Assert.That(Row(rows, "Review").TotalDays, Is.EqualTo(3.0).Within(Tolerance));
            }
        }

        [TestCase(StateCategories.Done, 2)]
        [TestCase(StateCategories.ToDo, 2)]
        [TestCase(StateCategories.Doing, null)]
        public void ComputeCumulativeStateTime_OnlyADoingItemWithAnEntryDateIsStillRunning(StateCategories category, int? enteredOnDay)
        {
            var item = new WorkItem
            {
                State = "Review",
                StateCategory = category,
                StartedDate = FixtureStart,
                CurrentStateEnteredAt = enteredOnDay.HasValue ? FixtureStart.AddDays(enteredOnDay.Value) : null,
                SyncedTransitions = [],
            };

            var review = Row(CumulativeStateTimeCalculator.ComputeCumulativeStateTime([item], CumulativeWorkflowOrder, FixtureStart.AddDays(10)), "Review");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(review.OngoingItemCount, Is.Zero);
                Assert.That(review.TotalDays, Is.Zero);
            }
        }

        [Test]
        public void ComputeCumulativeStateTimeItems_ItemBackInAStateItHadLeft_AddsTheRunningVisitToTheFinishedOne()
        {
            var item = new WorkItem
            {
                State = "In Progress",
                StateCategory = StateCategories.Doing,
                StartedDate = FixtureStart,
                CurrentStateEnteredAt = FixtureStart.AddDays(5),
                SyncedTransitions =
                [
                    Transition("In Progress", "Review", FixtureStart.AddDays(2)),
                    Transition("Review", "In Progress", FixtureStart.AddDays(5)),
                ],
            };

            var items = CumulativeStateTimeCalculator.ComputeCumulativeStateTimeItems([item], "In Progress", FixtureStart.AddDays(10));

            Assert.That(items.Single().DaysContributed, Is.EqualTo(7.0).Within(Tolerance));
        }

        private static WorkItem SingleDoingVisitItem(string doingState, int days)
        {
            var enter = FixtureStart;
            var exit = FixtureStart.AddDays(days);

            return new WorkItem
            {
                Id = NextItemId(),
                ReferenceId = $"FLOW-{doingState}",
                State = "Done",
                StateCategory = StateCategories.Done,
                StartedDate = enter,
                ClosedDate = exit,
                SyncedTransitions =
                [
                    Transition("In Progress", doingState, enter),
                    Transition(doingState, "Done", exit),
                ],
            };
        }

        private const double EfficiencyTolerance = 0.6;

        private const double Tolerance = 0.1;

        private static CumulativeStateTimeStateRowDto Row(IEnumerable<CumulativeStateTimeStateRowDto> result, string state)
        {
            return result.Single(row => row.State == state);
        }

        private static WorkItem CompletedItemWithReference(string referenceId, int inProgressDays, int reviewDays, int testDays)
        {
            var inProgressExit = FixtureStart.AddDays(inProgressDays);
            var reviewExit = inProgressExit.AddDays(reviewDays);
            var testExit = reviewExit.AddDays(testDays);

            var transitions = new List<WorkItemStateTransition>
            {
                Transition("In Progress", "Review", inProgressExit),
                Transition("Review", "Test", reviewExit),
            };
            transitions.Add(testDays > 0
                ? Transition("Test", "Done", testExit)
                : Transition("Review", "Done", reviewExit));

            return new WorkItem
            {
                Id = NextItemId(),
                ReferenceId = referenceId,
                State = "Done",
                StateCategory = StateCategories.Done,
                StartedDate = FixtureStart,
                ClosedDate = testExit,
                SyncedTransitions = transitions,
            };
        }

        private static int itemIdSequence;

        private static int NextItemId()
        {
            return System.Threading.Interlocked.Increment(ref itemIdSequence);
        }

        private static WorkItem StraddlingReviewItem(DateTime reviewEnter, DateTime reviewExit)
        {
            return new WorkItem
            {
                ReferenceId = "STRADDLE",
                State = "Done",
                StateCategory = StateCategories.Done,
                StartedDate = reviewEnter,
                ClosedDate = reviewExit,
                SyncedTransitions =
                [
                    Transition("In Progress", "Review", reviewEnter),
                    Transition("Review", "Done", reviewExit),
                ],
            };
        }

        private static WorkItem ItemWalkingInProgressThenTestSkippingReview()
        {
            return new WorkItem
            {
                ReferenceId = "NOREVIEW",
                State = "Done",
                StateCategory = StateCategories.Done,
                StartedDate = FixtureStart,
                ClosedDate = FixtureStart.AddDays(12),
                SyncedTransitions =
                [
                    Transition("In Progress", "Test", FixtureStart.AddDays(4)),
                    Transition("Test", "Done", FixtureStart.AddDays(12)),
                ],
            };
        }

        private static WorkItem InFlightItem(string state, int ongoingDays)
        {
            var enteredAt = FixtureStart.AddDays(200 - ongoingDays);
            return new WorkItem
            {
                Id = NextItemId(),
                ReferenceId = $"WIP-{state}",
                State = state,
                StateCategory = StateCategories.Doing,
                StartedDate = enteredAt,
                ClosedDate = null,
                CurrentStateEnteredAt = enteredAt,
                SyncedTransitions = [],
            };
        }

        private static WorkItemStateTransition Transition(string fromState, string toState, DateTime transitionedAt)
        {
            return new WorkItemStateTransition
            {
                FromState = fromState,
                ToState = toState,
                TransitionedAt = transitionedAt,
            };
        }

        private static FlowEfficiencyInfoDto ComputeEfficiency(
            IEnumerable<WorkItem> includedItems,
            IReadOnlyList<string> workflowStateOrder,
            IReadOnlyList<string> expandedWaitStates,
            bool isConfigured,
            DateTime nowSnapshot)
        {
            var rows = CumulativeStateTimeCalculator.ComputeCumulativeStateTime(includedItems, workflowStateOrder, nowSnapshot);
            return CumulativeStateTimeCalculator.ComputeFlowEfficiency(rows, expandedWaitStates, isConfigured);
        }
    }
}
