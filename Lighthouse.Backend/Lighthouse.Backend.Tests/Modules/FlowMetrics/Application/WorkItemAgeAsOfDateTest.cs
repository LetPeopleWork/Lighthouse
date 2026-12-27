using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application
{
    /// <summary>
    /// Work Item Age percentiles answer as of the last day of the selected range. An age that is anchored to today
    /// is zero for every item that is no longer in progress, so a past range would lose the items closed since.
    /// The age on a day is defined once: the percentiles agree with the total Work Item Age of that day, and for a
    /// range that ends today they agree with the age each item shows.
    /// </summary>
    [TestFixture]
    public class LeafUnitWorkItemAgeAsOfDateTest
    {
        private Mock<IWorkItemRepository> workItemRepositoryMock;
        private UnitAnswers subject;
        private Team leafUnit;
        private List<WorkItem> workItems;

        private static readonly DateTime Jul01 = new DateTime(2026, 7, 1, 0, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime Jul04 = new DateTime(2026, 7, 4, 0, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime Jul06 = new DateTime(2026, 7, 6, 0, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime Jul10 = new DateTime(2026, 7, 10, 0, 0, 0, DateTimeKind.Utc);

        private static readonly int[] ExpectedWipAgesOnJul04 = [1, 4, 4];

        [SetUp]
        public void Setup()
        {
            workItemRepositoryMock = new Mock<IWorkItemRepository>();
            var transitionRepositoryMock = new Mock<IWorkItemStateTransitionRepository>();
            transitionRepositoryMock.AnswersTransitionReadsFrom([]);

            leafUnit = new Team { Id = 1, Name = "Test Team", ThroughputHistory = 30 };
            subject = new MetricsServiceBuilder { WorkItems = workItemRepositoryMock.Object, WorkItemTransitions = transitionRepositoryMock.Object }.OverOneMemory();

            workItems = new List<WorkItem>();
            workItemRepositoryMock.AnswersTeamReadsFrom(workItems);
        }

        [TearDown]
        public void TearDown()
        {
            subject.Metrics.DropRemembered(leafUnit);
        }

        private WorkItem AddItem(string referenceId, DateTime started, DateTime? closed)
        {
            var item = new WorkItem
            {
                Id = workItems.Count + 1,
                ReferenceId = referenceId,
                TeamId = leafUnit.Id,
                StartedDate = started,
                ClosedDate = closed,
                StateCategory = closed.HasValue ? StateCategories.Done : StateCategories.Doing,
            };
            workItems.Add(item);
            return item;
        }

        [Test]
        public void GetWorkItemAgePercentiles_ItemClosedAfterTheSelectedDay_IsIncludedAndAgedToThatDay()
        {
            // Started 01 Jul, closed 06 Jul, range ends 04 Jul: age 4.
            AddItem("ITEM-1", started: Jul01, closed: Jul06);

            var percentiles = subject.Metrics.WorkItemAgePercentiles(leafUnit, Jul04).ToList();

            Assert.That(percentiles.Select(p => p.Value), Has.All.EqualTo(4));
        }

        [Test]
        public void GetWorkItemAgePercentiles_ItemClosedBeforeTheSelectedDay_IsExcluded()
        {
            // Closed 06 Jul, range ends 10 Jul: not part of the answer.
            AddItem("ITEM-CLOSED-EARLIER", started: Jul01, closed: Jul06);
            AddItem("ITEM-STILL-OPEN", started: Jul01, closed: null);

            var percentiles = subject.Metrics.WorkItemAgePercentiles(leafUnit, Jul10).ToList();

            // Only the still-open item contributes; its age on 10 Jul is 10.
            Assert.That(percentiles.Select(p => p.Value), Has.All.EqualTo(10));
        }

        [Test]
        public void GetWorkItemAgePercentiles_ItemClosedOnTheSelectedDayItself_IsExcluded()
        {
            // An item counts as in progress on a day only while it closes after that day, so one that closes on the
            // selected day is not part of the answer.
            AddItem("ITEM-CLOSED-ON-DAY", started: Jul01, closed: Jul06);

            var percentiles = subject.Metrics.WorkItemAgePercentiles(leafUnit, Jul06).ToList();

            // BuildPercentiles always emits the four 50/70/85/95 entries; an empty population shows up
            // as zero VALUES, not as an empty list.
            Assert.That(percentiles.Select(p => p.Value), Has.All.Zero);
        }

        [Test]
        public void GetWorkItemAgePercentiles_ItemStartedAfterTheSelectedDay_IsExcluded()
        {
            AddItem("ITEM-FUTURE", started: Jul10, closed: null);

            var percentiles = subject.Metrics.WorkItemAgePercentiles(leafUnit, Jul04).ToList();

            Assert.That(percentiles.Select(p => p.Value), Has.All.Zero);
        }

        [Test]
        public void GetWorkItemAgePercentiles_AgreesWithTheTotalWorkItemAgeReferenceAtTheSameDate()
        {
            // The percentiles and the total Work Item Age both describe the ages of the items in progress on the last
            // day of the range, so their sum agrees. If they differ, "age on a day" has a second definition.
            AddItem("A", started: Jul01, closed: Jul06);
            AddItem("B", started: Jul01, closed: null);
            AddItem("C", started: Jul04, closed: null);

            var ages = subject.LeafUnitItems.InProgressOn(leafUnit, Jul04)
                .Select(i => i.AgeOnDay(TestToday.Zone, DateOnly.FromDateTime(Jul04)))
                .Where(age => age > 0)
                .ToList();
            var referenceTotal = subject.Metrics.TotalWorkItemAge(leafUnit, Jul04);

            Assert.That(ages.Sum(), Is.EqualTo(referenceTotal));
        }

        [Test]
        public void GetWorkItemAgePercentiles_MatchHandComputedAgesOnTheSelectedDay()
        {
            // The agreement above stays green when both are wrong in the same way. These ages are worked out by hand:
            // (last day of the range - day started) + 1, both days counted.
            //
            //   A: started Jul01, closed Jul06 → in progress on Jul04 → 1,2,3,4  → age 4
            //   B: started Jul01, still open   → in progress on Jul04 → 1,2,3,4  → age 4
            //   C: started Jul04, still open   → in progress on Jul04 → 1        → age 1
            AddItem("A", started: Jul01, closed: Jul06);
            AddItem("B", started: Jul01, closed: null);
            AddItem("C", started: Jul04, closed: null);

            var ages = subject.LeafUnitItems.InProgressOn(leafUnit, Jul04)
                .Select(i => i.AgeOnDay(TestToday.Zone, DateOnly.FromDateTime(Jul04)))
                .OrderBy(age => age)
                .ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ages, Is.EqualTo(ExpectedWipAgesOnJul04));
                // The total the agreement test compares against, so a change to both definitions is still seen.
                Assert.That(ages.Sum(), Is.EqualTo(9));
            }
        }

        [Test]
        public void GetWorkItemAgePercentiles_WhenTheRangeEndsToday_MatchesTheTodayAnchoredProperty()
        {
            // Only past ranges are aged to their last day. For a range that ends today every age equals the age the
            // item shows.
            var today = TestToday.AmbientAsUtcMidnight;
            AddItem("OPEN-NOW", started: today.AddDays(-3), closed: null);
            AddItem("ALSO-OPEN-NOW", started: today.AddDays(-9), closed: null);

            var wip = subject.LeafUnitItems.InProgressOn(leafUnit, today).ToList();
            var asOfAges = wip.Select(i => i.AgeOnDay(TestToday.Zone, DateOnly.FromDateTime(today))).OrderBy(a => a).ToList();
            var todayAnchoredAges = wip.Select(i => i.WorkItemAge(TestToday.Zone, TestToday.Ambient)).OrderBy(a => a).ToList();

            Assert.That(asOfAges, Is.EqualTo(todayAnchoredAges));
        }
    }

    /// <summary>
    /// The same rule for an upper unit, whose items are Features.
    /// </summary>
    [TestFixture]
    public class UpperUnitWorkItemAgeAsOfDateTest
    {
        private Mock<IFeatureRepository> featureRepository;
        private UnitAnswers subject;
        private Portfolio upperUnit;
        private List<Feature> features;

        private static readonly DateTime Jul01 = new DateTime(2026, 7, 1, 0, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime Jul04 = new DateTime(2026, 7, 4, 0, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime Jul06 = new DateTime(2026, 7, 6, 0, 0, 0, DateTimeKind.Utc);

        [SetUp]
        public void Setup()
        {
            featureRepository = new Mock<IFeatureRepository>();
            var featureTransitionRepository = new Mock<IFeatureStateTransitionRepository>();
            featureTransitionRepository.AnswersTransitionReadsFrom([]);

            upperUnit = new Portfolio { Id = 1, Name = "Test Portfolio" };
            subject = new MetricsServiceBuilder { Features = featureRepository.Object, FeatureTransitions = featureTransitionRepository.Object }.OverOneMemory();

            features = new List<Feature>();
            featureRepository.AnswersPortfolioReadsFrom(() => features);
        }

        [TearDown]
        public void TearDown()
        {
            subject.Metrics.DropRemembered(upperUnit);
        }

        private void AddFeature(string referenceId, DateTime started, DateTime? closed)
        {
            var feature = new Feature
            {
                Id = features.Count + 1,
                ReferenceId = referenceId,
                StartedDate = started,
                ClosedDate = closed,
                StateCategory = closed.HasValue ? StateCategories.Done : StateCategories.Doing,
            };
            feature.UpperUnits.Add(upperUnit);
            features.Add(feature);
        }

        [Test]
        public void GetWorkItemAgePercentiles_FeatureClosedAfterTheSelectedDay_IsIncludedAndAgedToThatDay()
        {
            AddFeature("F-1", started: Jul01, closed: Jul06);

            var percentiles = subject.Metrics.WorkItemAgePercentiles(upperUnit, Jul04).ToList();

            Assert.That(percentiles.Select(p => p.Value), Has.All.EqualTo(4));
        }

        [Test]
        public void GetWorkItemAgePercentiles_WhenTheRangeEndsToday_MatchesTheTodayAnchoredProperty()
        {
            var today = TestToday.AmbientAsUtcMidnight;
            AddFeature("F-OPEN", started: today.AddDays(-5), closed: null);

            var wip = subject.UpperUnitItems.InProgressOn(upperUnit, today).ToList();

            Assert.That(
                wip.Select(f => f.AgeOnDay(TestToday.Zone, DateOnly.FromDateTime(today))).OrderBy(a => a),
                Is.EqualTo(wip.Select(f => f.WorkItemAge(TestToday.Zone, TestToday.Ambient)).OrderBy(a => a)));
        }
    }
}
