using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application
{
    /// <summary>
    /// A stored state change carries the name of the group its state belongs to ("Review"), not the tracker's own state.
    /// Looking back at a past day must still say which category that group was in.
    /// </summary>
    [TestFixture]
    public class MetricsAsOfGroupNameTest
    {
        private static readonly DateTime Day1 = new(2026, 4, 1, 0, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime Day5 = new(2026, 4, 5, 0, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime Day19 = new(2026, 4, 19, 0, 0, 0, DateTimeKind.Utc);

        [Test]
        public void TeamLookingBack_ItemWasInAGroupWhoseNameIsNoStateOfTheTracker_WasStillInDoing()
        {
            var team = new Team { Id = 1, Name = "Test Team", ThroughputHistory = 30, DoingStates = ["Code Review", "Testing"], DoneStates = ["Done"] };
            team.StateMappings.Add(new StateMapping { Name = "Review", States = ["Code Review", "Testing"] });

            var workItems = new List<WorkItem> { new() { Id = 1, StateCategory = StateCategories.Doing, TeamId = 1, StartedDate = Day1 } };
            var transitions = new List<WorkItemStateTransition> { new() { Id = 1, WorkItemId = 1, ToState = "Review", TransitionedAt = Day5 } };

            var workItemRepository = new Mock<IWorkItemRepository>();
            workItemRepository.AnswersTeamReadsFrom(workItems);
            var transitionRepository = new Mock<IWorkItemStateTransitionRepository>();
            transitionRepository.AnswersTransitionReadsFrom(transitions);
            var subject = new MetricsServiceBuilder { WorkItems = workItemRepository.Object, WorkItemTransitions = transitionRepository.Object }.OverOneMemory();

            try
            {
                var snapshot = subject.LeafUnitItems.InProgressOn(team, Day19).Single();

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(snapshot.State, Is.EqualTo("Review"));
                    Assert.That(snapshot.StateCategory, Is.EqualTo(StateCategories.Doing));
                }
            }
            finally
            {
                subject.Metrics.DropRemembered(team);
            }
        }

        [Test]
        public void PortfolioLookingBack_FeatureWasInAGroupWhoseNameIsNoStateOfTheTracker_WasStillInDoing()
        {
            var portfolio = new Portfolio { Id = 3, Name = "Test Portfolio", DoingStates = ["Code Review", "Testing"], DoneStates = ["Done"] };
            portfolio.StateMappings.Add(new StateMapping { Name = "Review", States = ["Code Review", "Testing"] });

            var feature = new Feature { Id = 7, ReferenceId = "F-7", Name = "A feature", StateCategory = StateCategories.Doing, Type = string.Empty, State = string.Empty, Url = string.Empty, Order = string.Empty };
            var transitions = new List<FeatureStateTransition> { new() { Id = 1, FeatureId = 7, ToState = "Review", TransitionedAt = Day5 } };

            var transitionRepository = new Mock<IFeatureStateTransitionRepository>();
            transitionRepository.AnswersTransitionReadsFrom(transitions);

            var subject = new MetricsServiceBuilder { FeatureTransitions = transitionRepository.Object }.OverOneMemory();

            var states = subject.UpperUnitItems.StatesOn(Day19, portfolio, [feature]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(states[7].State, Is.EqualTo("Review"));
                Assert.That(states[7].StateCategory, Is.EqualTo(StateCategories.Doing));
            }
        }
    }
}
