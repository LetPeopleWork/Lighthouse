using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application
{
    [TestFixture]
    public class TeamMetricsServiceTests
    {
        private Mock<IWorkItemRepository> workItemRepositoryMock;
        private Mock<IFeatureRepository> featureRepositoryMock;
        private Mock<IForecastService> forecastServiceMock;
        private Mock<IBlackoutPeriodService> blackoutPeriodServiceMock;
        private Mock<IWorkItemStateTransitionRepository> workItemStateTransitionRepositoryMock;

        private Team testTeam;

        private const string CycleTimeChart = "CycleTime";

        private TeamMetricsService subject;

        private LeafUnitThroughputMetrics throughputMetrics;
        private List<WorkItem> workItems;

        [SetUp]
        public void Setup()
        {
            workItemRepositoryMock = new Mock<IWorkItemRepository>();
            featureRepositoryMock = new Mock<IFeatureRepository>();
            featureRepositoryMock.Holds([]);
            forecastServiceMock = new Mock<IForecastService>();
            blackoutPeriodServiceMock = new Mock<IBlackoutPeriodService>();
            workItemStateTransitionRepositoryMock = new Mock<IWorkItemStateTransitionRepository>();
            workItemStateTransitionRepositoryMock.AnswersTransitionReadsFrom([]);
            SetupEffectiveBlackoutDays();

            testTeam = new Team { Id = 1, Name = "Test Team", ThroughputHistory = 30 };
            var builder = new MetricsServiceBuilder
            {
                WorkItems = workItemRepositoryMock.Object,
                WorkItemTransitions = workItemStateTransitionRepositoryMock.Object,
                Features = featureRepositoryMock.Object,
                BlackoutPeriods = blackoutPeriodServiceMock.Object,
                Forecaster = MetricsServiceBuilder.TheForecasterAsking(forecastServiceMock.Object),
            };
            subject = builder.ForLeafUnits();
            throughputMetrics = builder.ForThroughputOfLeafUnits();

            workItems = new List<WorkItem>();

            workItemRepositoryMock.AnswersTeamReadsFrom(workItems);
        }

        private void SetupEffectiveBlackoutDays(params BlackoutPeriod[] periods)
        {
            blackoutPeriodServiceMock
                .Setup(s => s.GetEffectiveBlackoutDays(It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                .Returns(periods);
        }

        private Team SeedTeamWithItemsOnAprilFirstFifthAndTenth(int teamId)
        {
            AddWorkItem(StateCategories.Done, teamId, string.Empty).ClosedDate = new DateTime(1991, 4, 1, 0, 0, 0, DateTimeKind.Utc);
            AddWorkItem(StateCategories.Done, teamId, string.Empty).ClosedDate = new DateTime(1991, 4, 5, 0, 0, 0, DateTimeKind.Utc);
            AddWorkItem(StateCategories.Done, teamId, string.Empty).ClosedDate = new DateTime(1991, 4, 10, 0, 0, 0, DateTimeKind.Utc);

            return new Team { Id = teamId, Name = $"Team-{teamId}", ThroughputHistory = 30 };
        }

        [TearDown]
        public void TearDown()
        {
            subject.InvalidateTeamMetrics(testTeam);
        }

        [Test]
        public void GetFeaturesInProgressForTeam_NoWorkItemsInDoing_ReturnsEmpty()
        {
            AddWorkItem(StateCategories.ToDo, 1, "Feature1");
            AddWorkItem(StateCategories.Done, 1, "Feature1");

            var featuresInProgress = subject.GetCurrentFeaturesInProgressForTeam(testTeam, TestToday.AmbientAsUtcMidnight.AddDays(5)).ToList();

            Assert.That(featuresInProgress, Has.Count.EqualTo(0));
        }

        [Test]
        public void GetFeaturesInProgressForTeam_NoWorkOfTeamInDoing_ReturnsEmpty()
        {
            AddWorkItem(StateCategories.Doing, 2, "Feature1");

            var featuresInProgress = subject.GetCurrentFeaturesInProgressForTeam(testTeam, TestToday.AmbientAsUtcMidnight).ToList();

            Assert.That(featuresInProgress, Has.Count.EqualTo(0));
        }

        [Test]
        public void GetFeaturesInProgressForTeam_MultipleItemsOfSameFeatureInProgress_ReturnsFeatureOnce()
        {
            AddWorkItem(StateCategories.Doing, 1, "Feature1");
            AddWorkItem(StateCategories.Doing, 1, "Feature1");

            var featuresInProgress = subject.GetCurrentFeaturesInProgressForTeam(testTeam, TestToday.AmbientAsUtcMidnight).ToList();

            Assert.That(featuresInProgress, Has.Count.EqualTo(1));
        }

        [Test]
        public void GetFeaturesInProgressForTeam_MultipleItemsOfDifferentFeatureInProgress_ReturnsFeatures()
        {
            AddWorkItem(StateCategories.Doing, 1, "Feature1");
            AddWorkItem(StateCategories.Doing, 1, "Feature2");

            var featuresInProgress = subject.GetCurrentFeaturesInProgressForTeam(testTeam, TestToday.AmbientAsUtcMidnight).ToList();

            Assert.That(featuresInProgress, Has.Count.EqualTo(2));
        }

        [Test]
        public void GetFeaturesInProgressForTeam_CachesValue()
        {
            AddWorkItem(StateCategories.Doing, 1, "Feature1");

            var featuresInProgress = subject.GetCurrentFeaturesInProgressForTeam(testTeam, TestToday.AmbientAsUtcMidnight).ToList();
            Assert.That(featuresInProgress, Has.Count.EqualTo(1));

            AddWorkItem(StateCategories.Doing, 1, "Feature2");
            featuresInProgress = subject.GetCurrentFeaturesInProgressForTeam(testTeam, TestToday.AmbientAsUtcMidnight).ToList();
            Assert.That(featuresInProgress, Has.Count.EqualTo(1));
        }

        [Test]
        public void GetFeaturesInProgressForTeam_InvalidateCache()
        {
            AddWorkItem(StateCategories.Doing, 1, "Feature1");

            var featuresInProgress = subject.GetCurrentFeaturesInProgressForTeam(testTeam, TestToday.AmbientAsUtcMidnight).ToList();
            Assert.That(featuresInProgress, Has.Count.EqualTo(1));
            subject.InvalidateTeamMetrics(testTeam);

            AddWorkItem(StateCategories.Doing, 1, "Feature2");
            featuresInProgress = subject.GetCurrentFeaturesInProgressForTeam(testTeam, TestToday.AmbientAsUtcMidnight).ToList();
            Assert.That(featuresInProgress, Has.Count.EqualTo(2));
        }

        [Test]
        public void GetFeaturesInProgressForTeam_ReferenceTheRepositoryHolds_ReturnsThatFeatureAlongsideAPlaceholderForAnUntrackedOne()
        {
            featureRepositoryMock.Holds([new Feature { Id = 42, ReferenceId = "Feature1", Name = "Checkout redesign" }]);
            AddWorkItem(StateCategories.Doing, 1, "Feature1");
            AddWorkItem(StateCategories.Doing, 1, "Untracked1");

            var featuresInProgress = subject.GetCurrentFeaturesInProgressForTeam(testTeam, TestToday.AmbientAsUtcMidnight).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(featuresInProgress, Has.Count.EqualTo(2));
                Assert.That(featuresInProgress[0].Id, Is.EqualTo(42));
                Assert.That(featuresInProgress[0].Name, Is.EqualTo("Checkout redesign"));
                Assert.That(featuresInProgress[1].Id, Is.EqualTo(-1));
                Assert.That(featuresInProgress[1].ReferenceId, Is.EqualTo("Untracked1"));
            }
        }

        [Test]
        public void CountingFeaturesInProgress_NeverReadsFeatures()
        {
            AddWorkItem(StateCategories.Doing, 1, "Feature1");
            AddWorkItem(StateCategories.Doing, 1, "Feature2");
            var start = TestToday.AmbientAsUtcMidnight.AddDays(-7);
            var end = TestToday.AmbientAsUtcMidnight;

            subject.InvalidateTeamMetrics(testTeam);
            var workedOn = subject.GetFeaturesWorkedOnInfoForTeam(testTeam, start, end);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(workedOn.Count, Is.EqualTo(2));
                featureRepositoryMock.Verify(r => r.FeaturesWithReferenceIds(It.IsAny<IReadOnlyCollection<string>>()), Times.Never);
                featureRepositoryMock.Verify(r => r.GetAll(), Times.Never);
                featureRepositoryMock.Verify(r => r.FeaturesWithRealWorkForTeam(It.IsAny<int>(), It.IsAny<StateCategories?>()), Times.Never);
                featureRepositoryMock.Verify(r => r.WholeGraphWithoutHistograms(), Times.Never);
                featureRepositoryMock.VerifyNoOtherCalls();
            }
        }

        [Test]
        public void GetCurrentWipForTeam_NoWorkItemsInDoing_ReturnsEmpty()
        {
            AddWorkItem(StateCategories.ToDo, 1, string.Empty);
            AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = TestToday.FrozenNow.UtcDateTime.AddDays(-1);

            var featuresInProgress = subject.GetWipSnapshotForTeam(testTeam, TestToday.AmbientAsUtcMidnight).ToList();

            Assert.That(featuresInProgress, Has.Count.EqualTo(0));
        }

        [Test]
        public void GetCurrentWipForTeam_NoWorkOfTeamInDoing_ReturnsEmpty()
        {
            AddWorkItem(StateCategories.Doing, 2, string.Empty);

            var featuresInProgress = subject.GetWipSnapshotForTeam(testTeam, TestToday.AmbientAsUtcMidnight).ToList();

            Assert.That(featuresInProgress, Has.Count.EqualTo(0));
        }

        [Test]
        public void GetCurrentWipForTeam_MultipleItemsInProgress_ReturnsAllItems()
        {
            AddWorkItem(StateCategories.Doing, 1, "Feature1");
            AddWorkItem(StateCategories.Doing, 1, "Feature1");

            var featuresInProgress = subject.GetWipSnapshotForTeam(testTeam, TestToday.AmbientAsUtcMidnight).ToList();

            Assert.That(featuresInProgress, Has.Count.EqualTo(2));
        }

        [Test]
        public void GetCurrentWipForTeam_MultipleItemsOfDifferentFeatureInProgress_ReturnsItems()
        {
            AddWorkItem(StateCategories.Doing, 1, "Feature1");
            AddWorkItem(StateCategories.Doing, 1, "Feature2");
            AddWorkItem(StateCategories.Doing, 1, "Feature2");

            var featuresInProgress = subject.GetWipSnapshotForTeam(testTeam, TestToday.AmbientAsUtcMidnight).ToList();

            Assert.That(featuresInProgress, Has.Count.EqualTo(3));
        }

        [Test]
        public void GetCurrentWipForTeam_CachesValue()
        {
            AddWorkItem(StateCategories.Doing, 1, "Feature1");

            var featuresInProgress = subject.GetWipSnapshotForTeam(testTeam, TestToday.AmbientAsUtcMidnight).ToList();
            Assert.That(featuresInProgress, Has.Count.EqualTo(1));

            AddWorkItem(StateCategories.Doing, 1, "Feature2");
            featuresInProgress = subject.GetWipSnapshotForTeam(testTeam, TestToday.AmbientAsUtcMidnight).ToList();
            Assert.That(featuresInProgress, Has.Count.EqualTo(1));
        }

        [Test]
        public void GetCurrentWipForTeam_InvalidateCache()
        {
            AddWorkItem(StateCategories.Doing, 1, "Feature1");

            var featuresInProgress = subject.GetWipSnapshotForTeam(testTeam, TestToday.AmbientAsUtcMidnight).ToList();
            Assert.That(featuresInProgress, Has.Count.EqualTo(1));
            subject.InvalidateTeamMetrics(testTeam);

            AddWorkItem(StateCategories.Doing, 1, "Feature2");
            featuresInProgress = subject.GetWipSnapshotForTeam(testTeam, TestToday.AmbientAsUtcMidnight).ToList();
            Assert.That(featuresInProgress, Has.Count.EqualTo(2));
        }

        [Test]
        public void GetCurrentThroughputForTeam_NoItemsDone_ReturnsEmpty()
        {
            AddWorkItem(StateCategories.ToDo, 1, string.Empty);
            AddWorkItem(StateCategories.Doing, 1, string.Empty);
            AddWorkItem(StateCategories.Unknown, 1, string.Empty);

            var throughput = ThroughputOfTheForecastWindow();

            Assert.That(throughput.Total, Is.Zero);
        }

        [Test]
        public void GetCurrentThroughputForTeam_ItemForOtherTeamDone_ReturnsEmpty()
        {
            AddWorkItem(StateCategories.Done, 2, string.Empty);

            var throughput = ThroughputOfTheForecastWindow();

            Assert.That(throughput.Total, Is.Zero);
        }

        [Test]
        public void GetCurrentThroughputForTeam_ItemsDone_ReturnsThroughputByDay()
        {
            testTeam.ThroughputHistory = 10;

            for (var i = 0; i < 10; i++)
            {
                var workItem = AddWorkItem(StateCategories.Done, 1, string.Empty);
                workItem.ClosedDate = TestToday.FrozenNow.UtcDateTime.AddDays(-i);
            }

            var throughput = ThroughputOfTheForecastWindow();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(throughput.Total, Is.EqualTo(10));
                Assert.That(throughput.History, Is.EqualTo(10));

                foreach (var items in throughput.ItemsPerDay)
                {
                    Assert.That(items, Has.Count.EqualTo(1));
                }
            }
        }

        [Test]
        public void GetCurrentThroughputForTeam_ItemClosedBeforeHistory_DoesNotIncludeInThroughput()
        {
            testTeam.ThroughputHistory = 10;

            // After
            AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = TestToday.FrozenNow.UtcDateTime.AddDays(+1);

            // In Range
            AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = TestToday.FrozenNow.UtcDateTime.AddDays(-5);

            // Before
            AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = TestToday.FrozenNow.UtcDateTime.AddDays(-11);

            var throughput = ThroughputOfTheForecastWindow();

            Assert.That(throughput.Total, Is.EqualTo(1));
        }

        [Test]
        public void GetCurrentThroughputForTeam_ItemClosedAfterHistory_DoesNotIncludeInThroughput()
        {
            testTeam.ThroughputHistory = 10;
            AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = TestToday.FrozenNow.UtcDateTime.AddDays(-2);
            AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = TestToday.FrozenNow.UtcDateTime.AddDays(11);

            var throughput = ThroughputOfTheForecastWindow();

            Assert.That(throughput.Total, Is.EqualTo(1));
        }

        [Test]
        public void GetCurrentThroughputForTeam_UseFixedThroughput_UsesSpecificTimeRange()
        {
            testTeam.UseFixedDatesForThroughput = true;
            testTeam.ThroughputHistoryStartDate = new DateTime(1991, 4, 1, 0, 0, 0, DateTimeKind.Utc);
            testTeam.ThroughputHistoryEndDate = new DateTime(1991, 4, 8, 0, 0, 0, DateTimeKind.Utc);

            // Before
            AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = new DateTime(1991, 4, 9, 0, 0, 0, DateTimeKind.Utc);

            // In Range
            AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = new DateTime(1991, 4, 8, 0, 0, 0, DateTimeKind.Utc);
            AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = new DateTime(1991, 4, 5, 0, 0, 0, DateTimeKind.Utc);
            AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = new DateTime(1991, 4, 1, 0, 0, 0, DateTimeKind.Utc);

            // After
            AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = new DateTime(1991, 3, 31, 0, 0, 0, DateTimeKind.Utc);

            var throughput = ThroughputOfTheForecastWindow();

            Assert.That(throughput.Total, Is.EqualTo(3));
        }

        [Test]
        public void GetThroughputForTeam_GivenStartAndEndDate_ReturnsThroughputFromThisRange()
        {
            testTeam.UseFixedDatesForThroughput = false;
            testTeam.ThroughputHistory = 7;

            var startDate = new DateTime(1991, 4, 1, 0, 0, 0, DateTimeKind.Utc);
            var endDate = new DateTime(1991, 4, 8, 0, 0, 0, DateTimeKind.Utc);

            // Before
            AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = new DateTime(1991, 4, 9, 0, 0, 0, DateTimeKind.Utc);

            // In Range
            AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = new DateTime(1991, 4, 8, 0, 0, 0, DateTimeKind.Utc);
            AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = new DateTime(1991, 4, 5, 0, 0, 0, DateTimeKind.Utc);
            AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = new DateTime(1991, 4, 1, 0, 0, 0, DateTimeKind.Utc);

            // After
            AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = new DateTime(1991, 3, 31, 0, 0, 0, DateTimeKind.Utc);

            var throughput = subject.GetThroughputForTeam(testTeam, startDate, endDate);

            Assert.That(throughput.Total, Is.EqualTo(3));
        }

        [Test]
        public void GetCreatedItemsRunChartForTeam_GivenStartAndEndDate_ReturnsCreatedItemsFromThisRange()
        {
            var startDate = new DateTime(1991, 4, 1, 0, 0, 0, DateTimeKind.Utc);
            var endDate = new DateTime(1991, 4, 8, 0, 0, 0, DateTimeKind.Utc);

            // Before
            AddWorkItem(StateCategories.Done, 1, string.Empty).CreatedDate = new DateTime(1991, 4, 9, 0, 0, 0, DateTimeKind.Utc);

            // In Range
            AddWorkItem(StateCategories.Done, 1, string.Empty).CreatedDate = new DateTime(1991, 4, 8, 0, 0, 0, DateTimeKind.Utc);

            var bugItem = AddWorkItem(StateCategories.Done, 1, string.Empty);
            bugItem.CreatedDate = new DateTime(1991, 4, 5, 0, 0, 0, DateTimeKind.Utc);
            bugItem.Type = "Bug";

            AddWorkItem(StateCategories.Done, 1, string.Empty).CreatedDate = new DateTime(1991, 4, 1, 0, 0, 0, DateTimeKind.Utc);

            // After
            AddWorkItem(StateCategories.Done, 1, string.Empty).CreatedDate = new DateTime(1991, 3, 31, 0, 0, 0, DateTimeKind.Utc);

            var createdItems = subject.GetCreatedItemsForTeam(testTeam, ["User Story", "Bug"], startDate, endDate);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(createdItems.Total, Is.EqualTo(3));
                Assert.That(createdItems.History, Is.EqualTo(8));

                var workItemsPerUnitOfTime = createdItems.WorkItemsPerUnitOfTime;
                Assert.That(workItemsPerUnitOfTime.Keys.Select(k => workItemsPerUnitOfTime[k].Count).ToArray(), Is.EqualTo([1, 0, 0, 0, 1, 0, 0, 1]));
            }
        }

        [Test]
        [TestCase("User Story")]
        [TestCase("USER STORY")]
        [TestCase("user story")]
        [TestCase("UsEr StOrY")]
        public void GetCreatedItemsRunChartForTeam_GivenWorkItemTypeFilter_ReturnsOnlyItemsOfType(string includedWorkItemType)
        {
            var startDate = new DateTime(1991, 4, 1, 0, 0, 0, DateTimeKind.Utc);
            var endDate = new DateTime(1991, 4, 8, 0, 0, 0, DateTimeKind.Utc);

            // Before
            AddWorkItem(StateCategories.Done, 1, string.Empty).CreatedDate = new DateTime(1991, 4, 9, 0, 0, 0, DateTimeKind.Utc);

            // In Range
            AddWorkItem(StateCategories.Done, 1, string.Empty).CreatedDate = new DateTime(1991, 4, 8, 0, 0, 0, DateTimeKind.Utc);

            var bugItem = AddWorkItem(StateCategories.Done, 1, string.Empty);
            bugItem.CreatedDate = new DateTime(1991, 4, 5, 0, 0, 0, DateTimeKind.Utc);
            bugItem.Type = "Bug";

            AddWorkItem(StateCategories.Done, 1, string.Empty).CreatedDate = new DateTime(1991, 4, 1, 0, 0, 0, DateTimeKind.Utc);

            // After
            AddWorkItem(StateCategories.Done, 1, string.Empty).CreatedDate = new DateTime(1991, 3, 31, 0, 0, 0, DateTimeKind.Utc);

            var createdItems = subject.GetCreatedItemsForTeam(testTeam, [includedWorkItemType], startDate, endDate);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(createdItems.Total, Is.EqualTo(2));
                Assert.That(createdItems.History, Is.EqualTo(8));

                var workItemsPerUnitOfTime = createdItems.WorkItemsPerUnitOfTime;
                Assert.That(workItemsPerUnitOfTime.Keys.Select(k => workItemsPerUnitOfTime[k].Count).ToArray(), Is.EqualTo([1, 0, 0, 0, 0, 0, 0, 1]));
            }
        }



        [Test]
        public void GetCreatedItemsRunChartForTeam_NoMatchingItems_ReturnsEmpty()
        {
            var startDate = new DateTime(1991, 4, 1, 0, 0, 0, DateTimeKind.Utc);
            var endDate = new DateTime(1991, 4, 8, 0, 0, 0, DateTimeKind.Utc);

            // Before
            AddWorkItem(StateCategories.Done, 1, string.Empty).CreatedDate = new DateTime(1991, 4, 9, 0, 0, 0, DateTimeKind.Utc);

            // After
            AddWorkItem(StateCategories.Done, 1, string.Empty).CreatedDate = new DateTime(1991, 3, 31, 0, 0, 0, DateTimeKind.Utc);

            var createdItems = subject.GetCreatedItemsForTeam(testTeam, ["User Story", "Bug"], startDate, endDate);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(createdItems.Total, Is.Zero);
                Assert.That(createdItems.History, Is.EqualTo(8));

                var workItemsPerUnitOfTime = createdItems.WorkItemsPerUnitOfTime;
                Assert.That(workItemsPerUnitOfTime.Keys.Select(k => workItemsPerUnitOfTime[k].Count).ToArray(), Is.EqualTo([0, 0, 0, 0, 0, 0, 0, 0]));
            }
        }

        [Test]
        public void GetCurrentThroughputForTeam_CachesValue()
        {
            AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = TestToday.FrozenNow.UtcDateTime.AddDays(-1);

            var throughput = ThroughputOfTheForecastWindow();
            Assert.That(throughput.Total, Is.EqualTo(1));

            AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = TestToday.FrozenNow.UtcDateTime.AddDays(-1);
            throughput = ThroughputOfTheForecastWindow();

            Assert.That(throughput.Total, Is.EqualTo(1));
        }

        [Test]
        public void GetCurrentThroughputForTeam_InvalidateCache()
        {
            AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = TestToday.FrozenNow.UtcDateTime.AddDays(-1);

            var throughput = ThroughputOfTheForecastWindow();
            Assert.That(throughput.Total, Is.EqualTo(1));

            AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = TestToday.FrozenNow.UtcDateTime.AddDays(-1);
            subject.InvalidateTeamMetrics(testTeam);

            throughput = ThroughputOfTheForecastWindow();

            Assert.That(throughput.Total, Is.EqualTo(2));
        }

        [Test]
        public void GetWorkInProgressOverTime_NoWorkItemsInDoing_ReturnsEmpty()
        {
            var startDate = TestToday.FrozenNow.UtcDateTime.AddDays(-10);
            var endDate = TestToday.FrozenNow.UtcDateTime;

            AddWorkItem(StateCategories.ToDo, 1, string.Empty);
            AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = TestToday.FrozenNow.UtcDateTime.AddDays(-11);

            var wipData = subject.GetWorkInProgressOverTimeForTeam(testTeam, startDate, endDate);

            Assert.That(wipData.Total, Is.Zero);
        }

        [Test]
        public void GetWorkInProgressOverTime_ItemInDoneState_NoClosedDateSet_AssumeItWasClosedOnSameDay()
        {
            var startDate = TestToday.FrozenNow.UtcDateTime.AddDays(-2);
            var endDate = TestToday.FrozenNow.UtcDateTime;

            var workItem = AddWorkItem(StateCategories.Done, 1, string.Empty);
            workItem.StartedDate = TestToday.FrozenNow.UtcDateTime.AddDays(-1);
            workItem.ClosedDate = null;

            var wipData = subject.GetWorkInProgressOverTimeForTeam(testTeam, startDate, endDate);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(wipData.WorkItemsPerUnitOfTime, Has.Count.EqualTo(3));
                Assert.That(wipData.WorkItemsPerUnitOfTime[0], Has.Count.EqualTo(0));
                Assert.That(wipData.WorkItemsPerUnitOfTime[1], Has.Count.EqualTo(0));
                Assert.That(wipData.WorkItemsPerUnitOfTime[2], Has.Count.EqualTo(0));
            }
        }

        [Test]
        public void GetWorkItemAgePercentilesForTeam_InProgressItemsOfKnownAges_ReturnsNearestRankPercentiles()
        {
            foreach (var age in new[] { 1, 2, 2, 3, 3, 4, 5, 6, 7, 9 })
            {
                AddInProgressItemAged(age);
            }

            var percentiles = subject.GetWorkItemAgePercentilesForTeam(testTeam, TestToday.AmbientAsUtcMidnight).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(percentiles[0].Percentile, Is.EqualTo(50));
                Assert.That(percentiles[0].Value, Is.EqualTo(3));
                Assert.That(percentiles[1].Percentile, Is.EqualTo(70));
                Assert.That(percentiles[1].Value, Is.EqualTo(5));
                Assert.That(percentiles[2].Percentile, Is.EqualTo(85));
                Assert.That(percentiles[2].Value, Is.EqualTo(6));
                Assert.That(percentiles[3].Percentile, Is.EqualTo(95));
                Assert.That(percentiles[3].Value, Is.EqualTo(7));
            }
        }

        [Test]
        public void GetWorkItemAgePercentilesForTeam_NoInProgressItems_ReturnsFourZeroValuedEntries()
        {
            AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = TestToday.FrozenNow.UtcDateTime.AddDays(-2);

            var percentiles = subject.GetWorkItemAgePercentilesForTeam(testTeam, TestToday.AmbientAsUtcMidnight);

            Assert.That(string.Join(", ", percentiles.Select(p => $"{p.Percentile}% {p.Value}")), Is.EqualTo("50% 0, 70% 0, 85% 0, 95% 0"));
        }

        [Test]
        public void GetClosedItemsForTeam_ReturnsAllClosedItemsInTimeRange()
        {
            // Set up work item cycle times (1, 2, 3, ... 10)
            for (var index = 0; index < 10; index++)
            {
                AddWorkItem(StateCategories.Done, 1, string.Empty);
                workItems[index].ClosedDate = TestToday.FrozenNow.UtcDateTime.AddDays(-index);
                workItems[index].StartedDate = workItems[index].ClosedDate?.AddDays(-index);
            }

            var closedItemsInRange = subject.GetClosedItemsForTeam(testTeam, TestToday.FrozenNow.UtcDateTime.AddDays(-10), TestToday.FrozenNow.UtcDateTime).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(closedItemsInRange, Has.Count.EqualTo(10));

                for (var index = 0; index < 10; index++)
                {
                    Assert.That(closedItemsInRange[index].CycleTime(TestToday.Zone), Is.EqualTo(index + 1));
                }
            }
        }

        [Test]
        public void GetClosedItemsForTeam_ItemClosedAtEndDate_ReturnsItem()
        {
            var workItem = AddWorkItem(StateCategories.Done, 1, string.Empty);
            workItem.StartedDate = TestToday.FrozenNow.UtcDateTime.AddDays(-1);
            workItem.ClosedDate = TestToday.FrozenNow.UtcDateTime;

            var closedItemsInRange = subject.GetClosedItemsForTeam(testTeam, TestToday.FrozenNow.UtcDateTime.AddDays(-1), TestToday.FrozenNow.UtcDateTime).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(closedItemsInRange, Has.Count.EqualTo(1));
                Assert.That(closedItemsInRange[0].CycleTime(TestToday.Zone), Is.EqualTo(2));
            }
        }

        [Test]
        public void GetClosedItemsForTeam_ItemClosedAtStartDate_ReturnsItem()
        {
            var workItem = AddWorkItem(StateCategories.Done, 1, string.Empty);
            workItem.StartedDate = TestToday.Clock.Now.UtcDateTime.AddDays(-1);
            workItem.ClosedDate = TestToday.Clock.Now.UtcDateTime.AddDays(-1);

            var closedItemsInRange = subject.GetClosedItemsForTeam(testTeam, TestToday.AmbientAsUtcMidnight.AddDays(-1), TestToday.AmbientAsUtcMidnight).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(closedItemsInRange, Has.Count.EqualTo(1));
                Assert.That(closedItemsInRange[0].CycleTime(TestToday.Zone), Is.EqualTo(1));
            }
        }

        [Test]
        public void GetClosedItemsForTeam_IgnoresItemsOutOfDateRange()
        {
            // Set up work item cycle times (1, 2, 3, ... 20)
            for (var index = 0; index < 20; index++)
            {
                AddWorkItem(StateCategories.Done, 1, string.Empty);
                workItems[index].ClosedDate = TestToday.Clock.Now.UtcDateTime.AddDays(-index);
                workItems[index].StartedDate = workItems[index].ClosedDate?.AddDays(-index);
            }

            var closedItemsInRange = subject.GetClosedItemsForTeam(testTeam, TestToday.Clock.Now.UtcDateTime.AddDays(-10), TestToday.Clock.Now.UtcDateTime).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(closedItemsInRange, Has.Count.EqualTo(11));

                for (var index = 0; index < 11; index++)
                {
                    Assert.That(closedItemsInRange[index].CycleTime(TestToday.Zone), Is.EqualTo(index + 1));
                }
            }
        }

        [Test]
        public void GetTotalWorkItemAge_NoWorkItemsInDoing_ReturnsZero()
        {
            AddWorkItem(StateCategories.ToDo, 1, string.Empty);

            // Item was closed yesterday
            var closedItem = AddWorkItem(StateCategories.Done, 1, string.Empty);
            closedItem.ClosedDate = TestToday.FrozenNow.UtcDateTime.AddDays(-1);

            var totalAge = subject.GetTotalWorkItemAge(testTeam, TestToday.AmbientAsUtcMidnight);

            Assert.That(totalAge, Is.Zero);
        }

        [Test]
        public void GetDailyTotalWorkItemAgeForTeam_CachedDaysCannotBeChangedByACaller()
        {
            var startDate = TestToday.AmbientAsUtcMidnight.AddDays(-2);
            var endDate = TestToday.AmbientAsUtcMidnight;
            AddWorkItem(StateCategories.Doing, 1, string.Empty).StartedDate = TestToday.FrozenNow.UtcDateTime.AddDays(-5);

            var days = subject.GetDailyTotalWorkItemAgeForTeam(testTeam, startDate, endDate);

            Assert.That(days, Is.Not.InstanceOf<int[]>().And.InstanceOf<System.Collections.ObjectModel.ReadOnlyCollection<int>>());
        }

        [Test]
        public void GetTotalWorkItemAge_MixedStateItems_OnlyCountsDoingItems()
        {
            var doingItem = AddWorkItem(StateCategories.Doing, 1, string.Empty);
            doingItem.StartedDate = TestToday.FrozenNow.UtcDateTime.AddDays(-5);

            var doneItem = AddWorkItem(StateCategories.Done, 1, string.Empty);
            doneItem.StartedDate = TestToday.FrozenNow.UtcDateTime.AddDays(-10);
            doneItem.ClosedDate = TestToday.FrozenNow.UtcDateTime.AddDays(-2);

            AddWorkItem(StateCategories.ToDo, 1, string.Empty);

            var totalAge = subject.GetTotalWorkItemAge(testTeam, TestToday.AmbientAsUtcMidnight);

            Assert.That(totalAge, Is.EqualTo(6));
        }

        [Test]
        public void GetTotalWorkItemAge_ItemWithNoStartedDate_UsesCreatedDate()
        {
            var workItem = AddWorkItem(StateCategories.Doing, 1, string.Empty);
            workItem.StartedDate = null;
            workItem.CreatedDate = TestToday.FrozenNow.UtcDateTime.AddDays(-7);
            workItem.ClosedDate = null;

            var totalAge = subject.GetTotalWorkItemAge(testTeam, TestToday.AmbientAsUtcMidnight);

            Assert.That(totalAge, Is.EqualTo(8));
        }

        [Test]
        public void GetThroughputProcessBehaviourChart_BaselineDatesNotSet_ShortRange_ReturnsBaselineInvalid()
        {
            testTeam.ProcessBehaviourChartBaselineStartDate = null;
            testTeam.ProcessBehaviourChartBaselineEndDate = null;

            var result = subject.GetThroughputProcessBehaviourChart(testTeam, TestToday.FrozenNow.UtcDateTime.AddDays(-7), TestToday.FrozenNow.UtcDateTime);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Status, Is.EqualTo(BaselineStatus.BaselineInvalid));
                Assert.That(result.DataPoints, Is.Empty);
                Assert.That(result.BaselineConfigured, Is.False);
            }
        }

        [Test]
        public void GetThroughputProcessBehaviourChart_BaselineDatesNotSet_LongRange_ReturnsReadyWithImplicitBaseline()
        {
            testTeam.ProcessBehaviourChartBaselineStartDate = null;
            testTeam.ProcessBehaviourChartBaselineEndDate = null;

            var displayStart = TestToday.FrozenNow.UtcDateTime.AddDays(-30).Date;
            var displayEnd = TestToday.AmbientAsUtcMidnight;

            var result = subject.GetThroughputProcessBehaviourChart(testTeam, displayStart, displayEnd);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Status, Is.EqualTo(BaselineStatus.Ready));
                Assert.That(result.BaselineConfigured, Is.False);
                Assert.That(result.DataPoints, Has.Length.EqualTo(31));
            }
        }

        [Test]
        public void GetThroughputProcessBehaviourChart_BaselineInvalid_ReturnsBaselineInvalid()
        {
            testTeam.ProcessBehaviourChartBaselineStartDate = TestToday.FrozenNow.UtcDateTime.AddDays(-5);
            testTeam.ProcessBehaviourChartBaselineEndDate = TestToday.FrozenNow.UtcDateTime.AddDays(-2);

            var result = subject.GetThroughputProcessBehaviourChart(testTeam, TestToday.FrozenNow.UtcDateTime.AddDays(-7), TestToday.FrozenNow.UtcDateTime);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Status, Is.EqualTo(BaselineStatus.BaselineInvalid));
                Assert.That(result.DataPoints, Is.Empty);
            }
        }

        /// <summary>
        /// The browser sends the window ending on the viewer's today, which can be ahead of the
        /// instance's day. With no baseline configured that window stands in for one, and a window
        /// the viewer picked as "up to today" is never a baseline in the future.
        /// </summary>
        [Test]
        [Combinatorial]
        public void GetProcessBehaviourChart_NoBaselineAndDisplayWindowEndsAheadOfTheInstanceDay_IsReady(
            [Values("Throughput", "FilteredThroughput", "Wip", "TotalWorkItemAge", CycleTimeChart, "Arrivals")] string chart,
            [Values(1, 2)] int daysAheadOfTheInstance)
        {
            testTeam.ProcessBehaviourChartBaselineStartDate = null;
            testTeam.ProcessBehaviourChartBaselineEndDate = null;

            var displayStart = TestToday.AmbientAsUtcMidnight.AddDays(-30);
            var displayEnd = TestToday.AmbientAsUtcMidnight.AddDays(daysAheadOfTheInstance);

            var item = AddWorkItem(StateCategories.Done, 1, string.Empty);
            item.StartedDate = displayStart;
            item.ClosedDate = displayStart.AddDays(3);

            var result = GetTeamProcessBehaviourChart(chart, displayStart, displayEnd);

            var expectedDataPoints = chart == CycleTimeChart ? 1 : (displayEnd - displayStart).Days + 1;
            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Status, Is.EqualTo(BaselineStatus.Ready), result.StatusReason);
                Assert.That(result.BaselineConfigured, Is.False);
                Assert.That(result.DataPoints, Has.Length.EqualTo(expectedDataPoints));
            }
        }

        [Test]
        public void GetThroughputProcessBehaviourChart_ConfiguredBaselineEndsOneDayAfterTheInstanceDay_IsReady()
        {
            testTeam.ProcessBehaviourChartBaselineStartDate = TestToday.AmbientAsUtcMidnight.AddDays(-30);
            testTeam.ProcessBehaviourChartBaselineEndDate = TestToday.AmbientAsUtcMidnight.AddDays(1);

            var result = subject.GetThroughputProcessBehaviourChart(testTeam, TestToday.AmbientAsUtcMidnight.AddDays(-7), TestToday.AmbientAsUtcMidnight);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Status, Is.EqualTo(BaselineStatus.Ready), result.StatusReason);
                Assert.That(result.BaselineConfigured, Is.True);
            }
        }

        [Test]
        public void GetThroughputProcessBehaviourChart_ConfiguredBaselineEndsTwoDaysAfterTheInstanceDay_IsInvalidAsFuture()
        {
            testTeam.ProcessBehaviourChartBaselineStartDate = TestToday.AmbientAsUtcMidnight.AddDays(-30);
            testTeam.ProcessBehaviourChartBaselineEndDate = TestToday.AmbientAsUtcMidnight.AddDays(2);

            var result = subject.GetThroughputProcessBehaviourChart(testTeam, TestToday.AmbientAsUtcMidnight.AddDays(-7), TestToday.AmbientAsUtcMidnight);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Status, Is.EqualTo(BaselineStatus.BaselineInvalid));
                Assert.That(result.StatusReason, Does.Contain("future"));
                Assert.That(result.BaselineConfigured, Is.True);
            }
        }

        [TestCase(true, false)]
        [TestCase(false, true)]
        public void GetThroughputProcessBehaviourChart_OnlyOneBaselineBoundConfigured_IsInvalidRatherThanFallingBackToTheDisplayWindow(bool startSet, bool endSet)
        {
            testTeam.ProcessBehaviourChartBaselineStartDate = startSet ? TestToday.AmbientAsUtcMidnight.AddDays(-30) : null;
            testTeam.ProcessBehaviourChartBaselineEndDate = endSet ? TestToday.AmbientAsUtcMidnight.AddDays(-1) : null;

            var result = subject.GetThroughputProcessBehaviourChart(testTeam, TestToday.AmbientAsUtcMidnight.AddDays(-30), TestToday.AmbientAsUtcMidnight);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Status, Is.EqualTo(BaselineStatus.BaselineInvalid));
                Assert.That(result.StatusReason, Does.Contain("both"));
                Assert.That(result.BaselineConfigured, Is.True);
            }
        }

        private ProcessBehaviourChart GetTeamProcessBehaviourChart(string chart, DateTime displayStart, DateTime displayEnd)
        {
            return chart switch
            {
                "Throughput" => subject.GetThroughputProcessBehaviourChart(testTeam, displayStart, displayEnd),
                "FilteredThroughput" => throughputMetrics.ProcessBehaviour(testTeam, displayStart, displayEnd, ThroughputFilterMode.ApplyFilter),
                "Wip" => subject.GetWipProcessBehaviourChart(testTeam, displayStart, displayEnd),
                "TotalWorkItemAge" => subject.GetTotalWorkItemAgeProcessBehaviourChart(testTeam, displayStart, displayEnd),
                CycleTimeChart => subject.GetCycleTimeProcessBehaviourChart(testTeam, displayStart, displayEnd),
                "Arrivals" => subject.GetArrivalsProcessBehaviourChart(testTeam, displayStart, displayEnd),
                _ => throw new ArgumentOutOfRangeException(nameof(chart), chart, "Unknown process behaviour chart"),
            };
        }

        [Test]
        public void GetThroughputProcessBehaviourChart_PinnedBaseline_GivesTheSameLimitsForEveryDisplayedPeriodHoweverThePeriodsThroughputMoves()
        {
            var today = TestToday.AmbientAsUtcMidnight;
            var baselineStart = today.AddDays(-60);
            testTeam.ProcessBehaviourChartBaselineStartDate = baselineStart;
            testTeam.ProcessBehaviourChartBaselineEndDate = today.AddDays(-46);

            for (var day = 0; day < 15; day++)
            {
                FinishItemsOn(baselineStart.AddDays(day), 1 + (day % 3));
            }

            var earlierPeriodStart = today.AddDays(-30);
            var laterPeriodStart = today.AddDays(-15);
            for (var day = 0; day < 15; day++)
            {
                FinishItemsOn(earlierPeriodStart.AddDays(day), 1);
                FinishItemsOn(laterPeriodStart.AddDays(day), 6);
            }

            var earlier = subject.GetThroughputProcessBehaviourChart(testTeam, earlierPeriodStart, earlierPeriodStart.AddDays(14));
            var later = subject.GetThroughputProcessBehaviourChart(testTeam, laterPeriodStart, laterPeriodStart.AddDays(14));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(earlier.Status, Is.EqualTo(BaselineStatus.Ready), "Both periods are long enough to read, so the limits are there to compare.");
                Assert.That(earlier.Average, Is.GreaterThan(0), "The pinned stretch has finished work, so there is a band to compare.");
                Assert.That(later.Average, Is.EqualTo(earlier.Average), "Limits drawn from a pinned stretch must not follow the displayed period.");
                Assert.That(later.UpperNaturalProcessLimit, Is.EqualTo(earlier.UpperNaturalProcessLimit));
                Assert.That(later.LowerNaturalProcessLimit, Is.EqualTo(earlier.LowerNaturalProcessLimit));
            }
        }

        private void FinishItemsOn(DateTime day, int count)
        {
            for (var item = 0; item < count; item++)
            {
                AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = day;
            }
        }

        [Test]
        public void GetThroughputProcessBehaviourChart_OnlyStartDateSet_ReturnsBaselineInvalid()
        {
            testTeam.ProcessBehaviourChartBaselineStartDate = TestToday.FrozenNow.UtcDateTime.AddDays(-30);
            testTeam.ProcessBehaviourChartBaselineEndDate = null;

            var result = subject.GetThroughputProcessBehaviourChart(testTeam, TestToday.FrozenNow.UtcDateTime.AddDays(-7), TestToday.FrozenNow.UtcDateTime);

            Assert.That(result.Status, Is.EqualTo(BaselineStatus.BaselineInvalid));
        }

        // --- WIP PBC Tests ---

        [Test]
        public void GetWipProcessBehaviourChart_BaselineDatesNotSet_ShortRange_ReturnsBaselineInvalid()
        {
            testTeam.ProcessBehaviourChartBaselineStartDate = null;
            testTeam.ProcessBehaviourChartBaselineEndDate = null;

            var result = subject.GetWipProcessBehaviourChart(testTeam, TestToday.FrozenNow.UtcDateTime.AddDays(-7), TestToday.FrozenNow.UtcDateTime);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Status, Is.EqualTo(BaselineStatus.BaselineInvalid));
                Assert.That(result.DataPoints, Is.Empty);
                Assert.That(result.BaselineConfigured, Is.False);
            }
        }

        [Test]
        public void GetWipProcessBehaviourChart_BaselineDatesNotSet_LongRange_ReturnsReadyWithImplicitBaseline()
        {
            testTeam.ProcessBehaviourChartBaselineStartDate = null;
            testTeam.ProcessBehaviourChartBaselineEndDate = null;

            var displayStart = TestToday.FrozenNow.UtcDateTime.AddDays(-30).Date;
            var displayEnd = TestToday.AmbientAsUtcMidnight;

            var result = subject.GetWipProcessBehaviourChart(testTeam, displayStart, displayEnd);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Status, Is.EqualTo(BaselineStatus.Ready));
                Assert.That(result.BaselineConfigured, Is.False);
                Assert.That(result.DataPoints, Has.Length.EqualTo(31));
            }
        }

        // --- Total Work Item Age PBC Tests ---

        [Test]
        public void GetTotalWorkItemAgeProcessBehaviourChart_BaselineDatesNotSet_ShortRange_ReturnsBaselineInvalid()
        {
            testTeam.ProcessBehaviourChartBaselineStartDate = null;
            testTeam.ProcessBehaviourChartBaselineEndDate = null;

            var result = subject.GetTotalWorkItemAgeProcessBehaviourChart(testTeam, TestToday.FrozenNow.UtcDateTime.AddDays(-7), TestToday.FrozenNow.UtcDateTime);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Status, Is.EqualTo(BaselineStatus.BaselineInvalid));
                Assert.That(result.DataPoints, Is.Empty);
                Assert.That(result.BaselineConfigured, Is.False);
            }
        }

        [Test]
        public void GetTotalWorkItemAgeProcessBehaviourChart_BaselineDatesNotSet_LongRange_ReturnsReadyWithImplicitBaseline()
        {
            testTeam.ProcessBehaviourChartBaselineStartDate = null;
            testTeam.ProcessBehaviourChartBaselineEndDate = null;

            var displayStart = TestToday.FrozenNow.UtcDateTime.AddDays(-30).Date;
            var displayEnd = TestToday.AmbientAsUtcMidnight;

            var result = subject.GetTotalWorkItemAgeProcessBehaviourChart(testTeam, displayStart, displayEnd);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Status, Is.EqualTo(BaselineStatus.Ready));
                Assert.That(result.BaselineConfigured, Is.False);
                Assert.That(result.DataPoints, Has.Length.EqualTo(31));
            }
        }

        // --- Cycle Time PBC Tests ---

        [Test]
        public void GetCycleTimeProcessBehaviourChart_BaselineDatesNotSet_ShortRange_ReturnsBaselineInvalid()
        {
            testTeam.ProcessBehaviourChartBaselineStartDate = null;
            testTeam.ProcessBehaviourChartBaselineEndDate = null;

            var result = subject.GetCycleTimeProcessBehaviourChart(testTeam, TestToday.FrozenNow.UtcDateTime.AddDays(-7), TestToday.FrozenNow.UtcDateTime);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Status, Is.EqualTo(BaselineStatus.BaselineInvalid));
                Assert.That(result.DataPoints, Is.Empty);
                Assert.That(result.BaselineConfigured, Is.False);
            }
        }

        [Test]
        public void GetCycleTimeProcessBehaviourChart_BaselineDatesNotSet_LongRange_ReturnsReadyWithImplicitBaseline()
        {
            testTeam.ProcessBehaviourChartBaselineStartDate = null;
            testTeam.ProcessBehaviourChartBaselineEndDate = null;

            var displayStart = TestToday.FrozenNow.UtcDateTime.AddDays(-30).Date;
            var displayEnd = TestToday.AmbientAsUtcMidnight;

            var item = AddWorkItem(StateCategories.Done, 1, string.Empty);
            item.StartedDate = displayStart;
            item.ClosedDate = displayStart.AddDays(3);

            var result = subject.GetCycleTimeProcessBehaviourChart(testTeam, displayStart, displayEnd);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Status, Is.EqualTo(BaselineStatus.Ready));
                Assert.That(result.BaselineConfigured, Is.False);
                Assert.That(result.DataPoints, Has.Length.EqualTo(1));
            }
        }

        [Test]
        public void GetCycleTimeProcessBehaviourChart_ValidBaseline_OrderedByClosedDateThenId()
        {
            var baselineStart = TestToday.FrozenNow.UtcDateTime.AddDays(-30).Date;
            var baselineEnd = TestToday.FrozenNow.UtcDateTime.AddDays(-16).Date;
            var displayStart = TestToday.FrozenNow.UtcDateTime.AddDays(-7).Date;
            var displayEnd = TestToday.AmbientAsUtcMidnight;

            testTeam.ProcessBehaviourChartBaselineStartDate = baselineStart;
            testTeam.ProcessBehaviourChartBaselineEndDate = baselineEnd;

            // item2 created first (lower ID), closed later
            var item1 = AddWorkItem(StateCategories.Done, 1, string.Empty);
            item1.StartedDate = displayStart;
            item1.ClosedDate = displayStart.AddDays(5);

            // item2 created second (higher ID), closed earlier
            var item2 = AddWorkItem(StateCategories.Done, 1, string.Empty);
            item2.StartedDate = displayStart;
            item2.ClosedDate = displayStart.AddDays(2);

            var result = subject.GetCycleTimeProcessBehaviourChart(testTeam, displayStart, displayEnd);

            using (Assert.EnterMultipleScope())
            {
                // Should be ordered by ClosedDate: item2 first, then item1
                Assert.That(result.DataPoints[0].WorkItemIds[0], Is.EqualTo(item2.Id));
                Assert.That(result.DataPoints[1].WorkItemIds[0], Is.EqualTo(item1.Id));
            }
        }

        #region GetForecastInputCandidates

        [Test]
        public void GetForecastInputCandidates_OnlyDoingItems_CurrentWipCountEqualsDoingCount()
        {
            AddWorkItem(StateCategories.Doing, 1, string.Empty);
            AddWorkItem(StateCategories.Doing, 1, string.Empty);
            AddWorkItem(StateCategories.ToDo, 1, string.Empty);

            var result = subject.GetForecastInputCandidates(testTeam, []);

            Assert.That(result.CurrentWipCount, Is.EqualTo(2));
        }

        [Test]
        public void GetForecastInputCandidates_DoingAndToDoItems_BacklogCountEqualsSum()
        {
            AddWorkItem(StateCategories.Doing, 1, string.Empty);
            AddWorkItem(StateCategories.ToDo, 1, string.Empty);
            AddWorkItem(StateCategories.ToDo, 1, string.Empty);
            AddWorkItem(StateCategories.Done, 1, string.Empty);

            var result = subject.GetForecastInputCandidates(testTeam, []);

            Assert.That(result.BacklogCount, Is.EqualTo(3));
        }

        [Test]
        public void GetForecastInputCandidates_ItemsFromOtherTeam_ExcludedFromCounts()
        {
            AddWorkItem(StateCategories.Doing, 1, string.Empty);
            AddWorkItem(StateCategories.Doing, 2, string.Empty);
            AddWorkItem(StateCategories.ToDo, 2, string.Empty);

            var result = subject.GetForecastInputCandidates(testTeam, []);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.CurrentWipCount, Is.EqualTo(1));
                Assert.That(result.BacklogCount, Is.EqualTo(1));
            }
        }

        [Test]
        public void GetForecastInputCandidates_NoItems_ReturnsBothCountsZero()
        {
            var result = subject.GetForecastInputCandidates(testTeam, []);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.CurrentWipCount, Is.Zero);
                Assert.That(result.BacklogCount, Is.Zero);
            }
        }

        [Test]
        public void GetForecastInputCandidates_FeatureHandedIn_IsOfferedWithTheTeamsOpenWork()
        {
            var feature = new Feature { Id = 1, Name = "Feature A" };
            feature.FeatureWork.Add(new FeatureWork(testTeam, 5, 10, feature));

            var result = subject.GetForecastInputCandidates(testTeam, [feature]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Features, Has.Count.EqualTo(1));
                Assert.That(result.Features[0].Id, Is.EqualTo(1));
                Assert.That(result.Features[0].Name, Is.EqualTo("Feature A"));
                Assert.That(result.Features[0].RemainingWork, Is.EqualTo(5));
            }
        }

        [Test]
        public void GetFeaturesWithOpenWork_FeatureWithZeroRemainingWorkForTeam_IsLeftOut()
        {
            var feature = new Feature { Id = 1, Name = "Feature Done" };
            feature.FeatureWork.Add(new FeatureWork(testTeam, 0, 10, feature));

            featureRepositoryMock.Setup(r => r.GetAll()).Returns(new[] { feature }.AsQueryable());

            var result = subject.GetFeaturesWithOpenWork(testTeam);

            Assert.That(result, Is.Empty);
        }

        [Test]
        public void GetFeaturesWithOpenWork_FeatureWithRemainingWorkForDifferentTeam_IsLeftOut()
        {
            var otherTeam = new Team { Id = 99, Name = "Other Team" };
            var feature = new Feature { Id = 1, Name = "Feature B" };
            feature.FeatureWork.Add(new FeatureWork(otherTeam, 8, 10, feature));

            featureRepositoryMock.Setup(r => r.GetAll()).Returns(new[] { feature }.AsQueryable());

            var result = subject.GetFeaturesWithOpenWork(testTeam);

            Assert.That(result, Is.Empty);
        }

        [Test]
        public void GetFeaturesWithOpenWork_MultipleFeatures_OnlyIncludesFeaturesWithRemainingWork()
        {
            var featureA = new Feature { Id = 1, Name = "Feature A" };
            featureA.FeatureWork.Add(new FeatureWork(testTeam, 3, 10, featureA));

            var featureB = new Feature { Id = 2, Name = "Feature B" };
            featureB.FeatureWork.Add(new FeatureWork(testTeam, 0, 5, featureB));

            var featureC = new Feature { Id = 3, Name = "Feature C" };
            featureC.FeatureWork.Add(new FeatureWork(testTeam, 7, 12, featureC));

            featureRepositoryMock.Setup(r => r.GetAll()).Returns(new[] { featureA, featureB, featureC }.AsQueryable());

            var result = subject.GetFeaturesWithOpenWork(testTeam);

            Assert.That(result.Select(f => f.Id), Is.EquivalentTo([1, 3]));
        }

        #endregion

        private Throughput ThroughputOfTheForecastWindow()
        {
            var window = testTeam.GetThroughputSettings(TestToday.Clock.Today);

            return subject.GetBlackoutAwareThroughputForTeam(testTeam, window.StartDate, window.EndDate);
        }

        private WorkItem AddWorkItem(StateCategories stateCategory, int teamId, string parentReference)
        {
            var workItem = new WorkItem
            {
                Id = workItems.Count + 1,
                StateCategory = stateCategory,
                TeamId = teamId,
                ParentReferenceId = parentReference,
                Type = "User Story",
            };

            if (stateCategory == StateCategories.Done)
            {
                workItem.ClosedDate = TestToday.FrozenNow.UtcDateTime.AddDays(1);
            }

            if (stateCategory != StateCategories.ToDo)
            {
                workItem.StartedDate = TestToday.FrozenNow.UtcDateTime.AddDays(-5);
            }

            workItems.Add(workItem);

            return workItem;
        }

        private WorkItem AddInProgressItemAged(int ageDays)
        {
            var item = AddWorkItem(StateCategories.Doing, testTeam.Id, string.Empty);
            item.StartedDate = TestToday.AmbientAsUtcMidnight.AddDays(-(ageDays - 1));
            return item;
        }

        #region GetEstimationVsCycleTimeData

        [Test]
        public void GetEstimationVsCycleTimeData_NoEstimationFieldConfigured_ReturnsNotConfigured()
        {
            testTeam.OwningEstimationField(null);

            var result = subject.GetEstimationVsCycleTimeData(testTeam.OnAConnectionWithoutDefaults(), TestToday.FrozenNow.UtcDateTime.AddDays(-30), TestToday.FrozenNow.UtcDateTime);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Status, Is.EqualTo(EstimationVsCycleTimeStatus.NotConfigured));
                Assert.That(result.DataPoints, Is.Empty);
                Assert.That(result.Diagnostics.TotalCount, Is.Zero);
            }
        }

        [Test]
        public void GetEstimationVsCycleTimeData_EstimationConfiguredButNoClosedItems_ReturnsNoData()
        {
            testTeam.OwningEstimationField(42);

            var result = subject.GetEstimationVsCycleTimeData(testTeam.OnAConnectionWithoutDefaults(), TestToday.FrozenNow.UtcDateTime.AddDays(-30), TestToday.FrozenNow.UtcDateTime);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Status, Is.EqualTo(EstimationVsCycleTimeStatus.NoData));
                Assert.That(result.DataPoints, Is.Empty);
                Assert.That(result.Diagnostics.TotalCount, Is.Zero);
            }
        }

        [Test]
        public void GetEstimationVsCycleTimeData_DecimalEstimates_PreservesDecimals()
        {
            const int fieldId = 42;
            testTeam.OwningEstimationField(fieldId);
            testTeam.OwningNonNumericEstimation(false);

            var startDate = TestToday.FrozenNow.UtcDateTime.AddDays(-30).Date;
            var endDate = TestToday.AmbientAsUtcMidnight;

            var item1 = AddWorkItem(StateCategories.Done, 1, string.Empty);
            item1.StartedDate = startDate;
            item1.ClosedDate = startDate.AddDays(5);
            item1.AdditionalFieldValues[fieldId] = "3.5";

            var result = subject.GetEstimationVsCycleTimeData(testTeam.OnAConnectionWithoutDefaults(), startDate, endDate);

            Assert.That(result.DataPoints[0].EstimationNumericValue, Is.EqualTo(3.5));
        }

        [Test]
        public void GetEstimationVsCycleTimeData_SameEstimateAndCycleTime_GroupsIntoSingleDataPoint()
        {
            const int fieldId = 42;
            testTeam.OwningEstimationField(fieldId);
            testTeam.OwningNonNumericEstimation(false);

            var startDate = TestToday.FrozenNow.UtcDateTime.AddDays(-30).Date;
            var endDate = TestToday.AmbientAsUtcMidnight;

            var item1 = AddWorkItem(StateCategories.Done, 1, string.Empty);
            item1.StartedDate = startDate;
            item1.ClosedDate = startDate.AddDays(5);
            item1.AdditionalFieldValues[fieldId] = "3";

            var item2 = AddWorkItem(StateCategories.Done, 1, string.Empty);
            item2.StartedDate = startDate;
            item2.ClosedDate = startDate.AddDays(5);
            item2.AdditionalFieldValues[fieldId] = "3";

            var result = subject.GetEstimationVsCycleTimeData(testTeam.OnAConnectionWithoutDefaults(), startDate, endDate);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.DataPoints, Has.Count.EqualTo(1));
                Assert.That(result.DataPoints[0].WorkItemIds, Has.Length.EqualTo(2));
                Assert.That(result.DataPoints[0].WorkItemIds, Does.Contain(item1.Id));
                Assert.That(result.DataPoints[0].WorkItemIds, Does.Contain(item2.Id));
            }
        }

        [Test]
        public void GetEstimationVsCycleTimeData_InvalidEstimate_ExcludedFromDataPoints()
        {
            const int fieldId = 42;
            testTeam.OwningEstimationField(fieldId);
            testTeam.OwningNonNumericEstimation(false);

            var startDate = TestToday.FrozenNow.UtcDateTime.AddDays(-30).Date;
            var endDate = TestToday.AmbientAsUtcMidnight;

            var item1 = AddWorkItem(StateCategories.Done, 1, string.Empty);
            item1.StartedDate = startDate;
            item1.ClosedDate = startDate.AddDays(5);
            item1.AdditionalFieldValues[fieldId] = "3";

            var item2 = AddWorkItem(StateCategories.Done, 1, string.Empty);
            item2.StartedDate = startDate;
            item2.ClosedDate = startDate.AddDays(5);
            item2.AdditionalFieldValues[fieldId] = "not-a-number";

            var result = subject.GetEstimationVsCycleTimeData(testTeam.OnAConnectionWithoutDefaults(), startDate, endDate);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Status, Is.EqualTo(EstimationVsCycleTimeStatus.Ready));
                Assert.That(result.DataPoints, Has.Count.EqualTo(1));
                Assert.That(result.Diagnostics.MappedCount, Is.EqualTo(1));
                Assert.That(result.Diagnostics.InvalidCount, Is.EqualTo(1));
            }
        }

        [Test]
        public void GetEstimationVsCycleTimeData_MissingEstimate_ExcludedFromDataPoints()
        {
            const int fieldId = 42;
            testTeam.OwningEstimationField(fieldId);
            testTeam.OwningNonNumericEstimation(false);

            var startDate = TestToday.FrozenNow.UtcDateTime.AddDays(-30).Date;
            var endDate = TestToday.AmbientAsUtcMidnight;

            var item1 = AddWorkItem(StateCategories.Done, 1, string.Empty);
            item1.StartedDate = startDate;
            item1.ClosedDate = startDate.AddDays(5);
            item1.AdditionalFieldValues[fieldId] = "5";

            // item2 has no estimate value at all
            var item2 = AddWorkItem(StateCategories.Done, 1, string.Empty);
            item2.StartedDate = startDate;
            item2.ClosedDate = startDate.AddDays(3);

            var result = subject.GetEstimationVsCycleTimeData(testTeam.OnAConnectionWithoutDefaults(), startDate, endDate);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.DataPoints, Has.Count.EqualTo(1));
                Assert.That(result.Diagnostics.MappedCount, Is.EqualTo(1));
                Assert.That(result.Diagnostics.InvalidCount, Is.EqualTo(1));
            }
        }

        [Test]
        public void GetEstimationVsCycleTimeData_AllInvalid_ReturnsNoData()
        {
            const int fieldId = 42;
            testTeam.OwningEstimationField(fieldId);
            testTeam.OwningNonNumericEstimation(false);

            var startDate = TestToday.FrozenNow.UtcDateTime.AddDays(-30).Date;
            var endDate = TestToday.AmbientAsUtcMidnight;

            var item1 = AddWorkItem(StateCategories.Done, 1, string.Empty);
            item1.StartedDate = startDate;
            item1.ClosedDate = startDate.AddDays(5);
            item1.AdditionalFieldValues[fieldId] = "abc";

            var result = subject.GetEstimationVsCycleTimeData(testTeam.OnAConnectionWithoutDefaults(), startDate, endDate);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Status, Is.EqualTo(EstimationVsCycleTimeStatus.NoData));
                Assert.That(result.DataPoints, Is.Empty);
                Assert.That(result.Diagnostics.TotalCount, Is.EqualTo(1));
                Assert.That(result.Diagnostics.InvalidCount, Is.EqualTo(1));
            }
        }

        [Test]
        public void GetEstimationVsCycleTimeData_NonNumericMode_MapsCategoriesToOrdinalPositions()
        {
            const int fieldId = 42;
            testTeam.OwningEstimationField(fieldId);
            testTeam.OwningNonNumericEstimation(true);
            testTeam.OwningEstimationCategories(["XS", "S", "M", "L", "XL"]);

            var startDate = TestToday.FrozenNow.UtcDateTime.AddDays(-30).Date;
            var endDate = TestToday.AmbientAsUtcMidnight;

            var item1 = AddWorkItem(StateCategories.Done, 1, string.Empty);
            item1.StartedDate = startDate;
            item1.ClosedDate = startDate.AddDays(3);
            item1.AdditionalFieldValues[fieldId] = "M";

            var item2 = AddWorkItem(StateCategories.Done, 1, string.Empty);
            item2.StartedDate = startDate;
            item2.ClosedDate = startDate.AddDays(7);
            item2.AdditionalFieldValues[fieldId] = "XL";

            var result = subject.GetEstimationVsCycleTimeData(testTeam.OnAConnectionWithoutDefaults(), startDate, endDate);

            var expectedCategories = new[] { "XS", "S", "M", "L", "XL" };

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Status, Is.EqualTo(EstimationVsCycleTimeStatus.Ready));
                Assert.That(result.UseNonNumericEstimation, Is.True);
                Assert.That(result.CategoryValues, Is.EqualTo(expectedCategories));
                Assert.That(result.DataPoints, Has.Count.EqualTo(2));

                var mDataPoint = result.DataPoints.First(dp => dp.EstimationDisplayValue == "M");
                Assert.That(mDataPoint.EstimationNumericValue, Is.EqualTo(2));

                var xlDataPoint = result.DataPoints.First(dp => dp.EstimationDisplayValue == "XL");
                Assert.That(xlDataPoint.EstimationNumericValue, Is.EqualTo(4));
            }
        }

        [Test]
        public void GetEstimationVsCycleTimeData_NonNumericMode_UnmappedValuesExcludedFromDataPoints()
        {
            const int fieldId = 42;
            testTeam.OwningEstimationField(fieldId);
            testTeam.OwningNonNumericEstimation(true);
            testTeam.OwningEstimationCategories(["S", "M", "L"]);

            var startDate = TestToday.FrozenNow.UtcDateTime.AddDays(-30).Date;
            var endDate = TestToday.AmbientAsUtcMidnight;

            var item1 = AddWorkItem(StateCategories.Done, 1, string.Empty);
            item1.StartedDate = startDate;
            item1.ClosedDate = startDate.AddDays(3);
            item1.AdditionalFieldValues[fieldId] = "M";

            var item2 = AddWorkItem(StateCategories.Done, 1, string.Empty);
            item2.StartedDate = startDate;
            item2.ClosedDate = startDate.AddDays(5);
            item2.AdditionalFieldValues[fieldId] = "XXL";

            var result = subject.GetEstimationVsCycleTimeData(testTeam.OnAConnectionWithoutDefaults(), startDate, endDate);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.DataPoints, Has.Count.EqualTo(1));
                Assert.That(result.Diagnostics.MappedCount, Is.EqualTo(1));
                Assert.That(result.Diagnostics.UnmappedCount, Is.EqualTo(1));
            }
        }

        #endregion

        #region Blackout Period Filtering

        [Test]
        public void GetCurrentThroughputForTeam_RollingWindow_NoBlackoutPeriods_BehaviorUnchanged()
        {
            testTeam.ThroughputHistory = 10;

            for (var i = 0; i < 10; i++)
            {
                AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = TestToday.FrozenNow.UtcDateTime.AddDays(-i);
            }

            var throughput = ThroughputOfTheForecastWindow();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(throughput.Total, Is.EqualTo(10));
                Assert.That(throughput.History, Is.EqualTo(10));
            }
        }

        [Test]
        public void GetCurrentThroughputForTeam_RollingWindow_WithBlackoutDays_KeepsFixedCalendarWindowAndStripsBlackoutDays()
        {
            testTeam.ThroughputHistory = 10;

            for (var dayOffset = 0; dayOffset < 12; dayOffset++)
            {
                AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = TestToday.FrozenNow.UtcDateTime.AddDays(-dayOffset);
            }

            var blackoutStart = DateOnly.FromDateTime(TestToday.AmbientAsUtcMidnight.AddDays(-3));
            var blackoutEnd = DateOnly.FromDateTime(TestToday.AmbientAsUtcMidnight.AddDays(-2));
            SetupEffectiveBlackoutDays(new BlackoutPeriod(blackoutStart, blackoutEnd, string.Empty) { Id = 1 });

            var throughput = ThroughputOfTheForecastWindow();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(throughput.History, Is.EqualTo(8), "10 calendar-day window minus 2 blackout days = 8 effective days");
                Assert.That(throughput.Total, Is.EqualTo(8), "items older than the 10 calendar-day window are not pulled in to backfill the blackout days");
            }
        }

        [Test]
        public void GetCurrentThroughputForTeam_RollingWindow_WithBlackoutDays_ThroughputExcludesBlackoutDayItems()
        {
            testTeam.ThroughputHistory = 5;

            for (var dayOffset = 0; dayOffset <= 5; dayOffset++)
            {
                AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = TestToday.FrozenNow.UtcDateTime.AddDays(-dayOffset);
            }

            var blackoutDate = DateOnly.FromDateTime(TestToday.AmbientAsUtcMidnight.AddDays(-2));
            SetupEffectiveBlackoutDays(new BlackoutPeriod(blackoutDate, blackoutDate, string.Empty) { Id = 1 });

            var throughput = ThroughputOfTheForecastWindow();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(throughput.History, Is.EqualTo(4), "5 calendar-day window minus 1 blackout day = 4 effective days");
                Assert.That(throughput.Total, Is.EqualTo(4), "blackout-day item and the item older than the 5 calendar-day window are both excluded");
            }
        }

        [Test]
        public void GetCurrentThroughputForTeam_RollingWindow_BlackoutDaysDoNotExtendLookbackBeyondCalendarWindow()
        {
            testTeam.ThroughputHistory = 5;

            AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = TestToday.FrozenNow.UtcDateTime;
            AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = TestToday.FrozenNow.UtcDateTime.AddDays(-4);
            AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = TestToday.FrozenNow.UtcDateTime.AddDays(-6);

            SetupEffectiveBlackoutDays(
                new BlackoutPeriod(DateOnly.FromDateTime(TestToday.AmbientAsUtcMidnight.AddDays(-1)), DateOnly.FromDateTime(TestToday.AmbientAsUtcMidnight.AddDays(-1)), string.Empty) { Id = 1 },
                new BlackoutPeriod(DateOnly.FromDateTime(TestToday.AmbientAsUtcMidnight.AddDays(-2)), DateOnly.FromDateTime(TestToday.AmbientAsUtcMidnight.AddDays(-2)), string.Empty) { Id = 2 },
                new BlackoutPeriod(DateOnly.FromDateTime(TestToday.AmbientAsUtcMidnight.AddDays(-3)), DateOnly.FromDateTime(TestToday.AmbientAsUtcMidnight.AddDays(-3)), string.Empty) { Id = 3 });

            var throughput = ThroughputOfTheForecastWindow();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(throughput.Total, Is.EqualTo(2), "the item closed 6 days ago is outside the 5 calendar-day window and must not be pulled in by blackout stripping");
                Assert.That(throughput.History, Is.EqualTo(2), "5 calendar-day window minus 3 blackout days = 2 effective days");
            }
        }

        [Test]
        public void GetCurrentThroughputForTeam_FixedWindow_WithBlackoutDays_ReducesSamples()
        {
            testTeam.UseFixedDatesForThroughput = true;
            testTeam.ThroughputHistoryStartDate = new DateTime(1991, 4, 1, 0, 0, 0, DateTimeKind.Utc);
            testTeam.ThroughputHistoryEndDate = new DateTime(1991, 4, 10, 0, 0, 0, DateTimeKind.Utc);

            // Add items on specific dates
            AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = new DateTime(1991, 4, 1, 0, 0, 0, DateTimeKind.Utc);
            AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = new DateTime(1991, 4, 2, 0, 0, 0, DateTimeKind.Utc);
            AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = new DateTime(1991, 4, 3, 0, 0, 0, DateTimeKind.Utc);
            AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = new DateTime(1991, 4, 5, 0, 0, 0, DateTimeKind.Utc);
            AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = new DateTime(1991, 4, 8, 0, 0, 0, DateTimeKind.Utc);
            AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = new DateTime(1991, 4, 10, 0, 0, 0, DateTimeKind.Utc);

            // Blackout Apr 4-6 (3 days)
            SetupEffectiveBlackoutDays(new BlackoutPeriod(new DateOnly(1991, 4, 4), new DateOnly(1991, 4, 6), string.Empty) { Id = 1 });

            var throughput = ThroughputOfTheForecastWindow();

            using (Assert.EnterMultipleScope())
            {
                // 10 calendar days - 3 blackout days = 7 effective days
                Assert.That(throughput.History, Is.EqualTo(7));
                // Item on Apr 5 is excluded (inside blackout), items on Apr 1,2,3,8,10 remain
                Assert.That(throughput.Total, Is.EqualTo(5));
            }
        }

        [Test]
        public void GetBlackoutAwareThroughputForTeam_ExcludesBlackoutDays()
        {
            var startDate = new DateTime(1991, 4, 1, 0, 0, 0, DateTimeKind.Utc);
            var endDate = new DateTime(1991, 4, 10, 0, 0, 0, DateTimeKind.Utc);

            AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = new DateTime(1991, 4, 1, 0, 0, 0, DateTimeKind.Utc);
            AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = new DateTime(1991, 4, 2, 0, 0, 0, DateTimeKind.Utc);
            AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = new DateTime(1991, 4, 5, 0, 0, 0, DateTimeKind.Utc);
            AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = new DateTime(1991, 4, 10, 0, 0, 0, DateTimeKind.Utc);

            // Blackout Apr 4-6
            SetupEffectiveBlackoutDays(new BlackoutPeriod(new DateOnly(1991, 4, 4), new DateOnly(1991, 4, 6), string.Empty) { Id = 1 });

            var throughput = subject.GetBlackoutAwareThroughputForTeam(testTeam, startDate, endDate);

            using (Assert.EnterMultipleScope())
            {
                // 10 days - 3 blackout days = 7 effective days
                Assert.That(throughput.History, Is.EqualTo(7));
                // Item on Apr 5 excluded
                Assert.That(throughput.Total, Is.EqualTo(3));
            }
        }

        [Test]
        public void GetBlackoutAwareThroughputForTeam_RecurringRuleDay_StripsThroughputIdenticallyToOneOffPeriodAndDiffersFromNoRule()
        {
            var startDate = new DateTime(1991, 4, 1, 0, 0, 0, DateTimeKind.Utc);
            var endDate = new DateTime(1991, 4, 10, 0, 0, 0, DateTimeKind.Utc);
            var recurringDay = new DateOnly(1991, 4, 5);

            var recurringTeam = SeedTeamWithItemsOnAprilFirstFifthAndTenth(teamId: 4577);
            var oneOffTeam = SeedTeamWithItemsOnAprilFirstFifthAndTenth(teamId: 4974);
            var noRuleTeam = SeedTeamWithItemsOnAprilFirstFifthAndTenth(teamId: 5577);

            SetupEffectiveBlackoutDays(new BlackoutPeriod(recurringDay, recurringDay, string.Empty) { Id = 0 });
            var recurringThroughput = subject.GetBlackoutAwareThroughputForTeam(recurringTeam, startDate, endDate);

            SetupEffectiveBlackoutDays(new BlackoutPeriod(recurringDay, recurringDay, string.Empty) { Id = 1 });
            var oneOffThroughput = subject.GetBlackoutAwareThroughputForTeam(oneOffTeam, startDate, endDate);

            SetupEffectiveBlackoutDays();
            var noRuleThroughput = subject.GetBlackoutAwareThroughputForTeam(noRuleTeam, startDate, endDate);

            try
            {
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(recurringThroughput.History, Is.EqualTo(oneOffThroughput.History), "recurring-rule day must strip the same number of effective days as an equivalent one-off period");
                    Assert.That(recurringThroughput.Total, Is.EqualTo(oneOffThroughput.Total), "recurring-rule day must exclude the same throughput items as an equivalent one-off period");
                    Assert.That(recurringThroughput.History, Is.EqualTo(9), "the single recurring-rule day must reduce the 10-day window to 9 effective days");
                    Assert.That(recurringThroughput.Total, Is.EqualTo(2), "the item closed on the recurring-rule day must be excluded");
                    Assert.That(noRuleThroughput.Total, Is.EqualTo(3), "with no rule, the Apr-5 item is retained");
                    Assert.That(recurringThroughput.Total, Is.Not.EqualTo(noRuleThroughput.Total), "stripping a recurring-rule day must differ from the no-rule baseline");
                }
            }
            finally
            {
                subject.InvalidateTeamMetrics(recurringTeam);
                subject.InvalidateTeamMetrics(oneOffTeam);
                subject.InvalidateTeamMetrics(noRuleTeam);
            }
        }

        [Test]
        public void GetBlackoutAwareThroughputForTeam_NoBlackoutPeriods_ReturnsSameAsGetThroughputForTeam()
        {
            var startDate = new DateTime(1991, 4, 1, 0, 0, 0, DateTimeKind.Utc);
            var endDate = new DateTime(1991, 4, 10, 0, 0, 0, DateTimeKind.Utc);

            AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = new DateTime(1991, 4, 1, 0, 0, 0, DateTimeKind.Utc);
            AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = new DateTime(1991, 4, 5, 0, 0, 0, DateTimeKind.Utc);
            AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = new DateTime(1991, 4, 10, 0, 0, 0, DateTimeKind.Utc);

            var throughput = subject.GetBlackoutAwareThroughputForTeam(testTeam, startDate, endDate);
            var normalThroughput = subject.GetThroughputForTeam(testTeam, startDate, endDate);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(throughput.History, Is.EqualTo(normalThroughput.History));
                Assert.That(throughput.Total, Is.EqualTo(normalThroughput.Total));
            }
        }

        [Test]
        public void GetBlackoutAwareThroughputForTeam_BlackoutConfigChangesAfterCaching_StaysStaleUntilInvalidated()
        {
            var startDate = new DateTime(1991, 4, 1, 0, 0, 0, DateTimeKind.Utc);
            var endDate = new DateTime(1991, 4, 10, 0, 0, 0, DateTimeKind.Utc);

            AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = new DateTime(1991, 4, 1, 0, 0, 0, DateTimeKind.Utc);
            AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = new DateTime(1991, 4, 5, 0, 0, 0, DateTimeKind.Utc);
            AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = new DateTime(1991, 4, 10, 0, 0, 0, DateTimeKind.Utc);

            SetupEffectiveBlackoutDays();
            var beforeConfigChange = subject.GetBlackoutAwareThroughputForTeam(testTeam, startDate, endDate);

            SetupEffectiveBlackoutDays(new BlackoutPeriod(new DateOnly(1991, 4, 5), new DateOnly(1991, 4, 5), string.Empty) { Id = 1 });
            var afterConfigChangeWithoutInvalidation = subject.GetBlackoutAwareThroughputForTeam(testTeam, startDate, endDate);

            subject.InvalidateTeamMetrics(testTeam);
            var afterInvalidation = subject.GetBlackoutAwareThroughputForTeam(testTeam, startDate, endDate);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(afterConfigChangeWithoutInvalidation.History, Is.EqualTo(beforeConfigChange.History), "without invalidation the throughput cache must stay stale after a blackout config change");
                Assert.That(afterConfigChangeWithoutInvalidation.Total, Is.EqualTo(beforeConfigChange.Total), "without invalidation the cached throughput keeps the now-blacked-out day's item");
                Assert.That(afterInvalidation.History, Is.EqualTo(9), "after invalidation the blackout day reduces the 10-day window to 9 effective days");
                Assert.That(afterInvalidation.Total, Is.EqualTo(2), "after invalidation the item closed on the blackout day is excluded");
            }
        }

        [Test]
        public void GetCurrentThroughputForTeam_RollingWindow_MultipleBlackoutPeriods_ExcludesAll()
        {
            testTeam.ThroughputHistory = 5;

            for (var dayOffset = 0; dayOffset < 10; dayOffset++)
            {
                AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = TestToday.FrozenNow.UtcDateTime.AddDays(-dayOffset);
            }

            var blackout1 = DateOnly.FromDateTime(TestToday.AmbientAsUtcMidnight.AddDays(-1));
            var blackout2 = DateOnly.FromDateTime(TestToday.AmbientAsUtcMidnight.AddDays(-3));
            SetupEffectiveBlackoutDays(
                new BlackoutPeriod(blackout1, blackout1, string.Empty) { Id = 1 },
                new BlackoutPeriod(blackout2, blackout2, string.Empty) { Id = 2 });

            var throughput = ThroughputOfTheForecastWindow();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(throughput.History, Is.EqualTo(3), "5 calendar-day window minus 2 blackout days = 3 effective days");
                Assert.That(throughput.Total, Is.EqualTo(3), "both blackout-day items are excluded");
            }
        }

        private static readonly DateTime TrendStart = new(1991, 4, 11, 0, 0, 0, DateTimeKind.Utc);

        private static readonly DateTime TrendEnd = new(1991, 4, 20, 0, 0, 0, DateTimeKind.Utc);

        private static readonly DateTime InTrendPeriod = new(1991, 4, 15, 0, 0, 0, DateTimeKind.Utc);

        private static readonly DateTime InPeriodBeforeIt = new(1991, 4, 5, 0, 0, 0, DateTimeKind.Utc);

        private void ForecastNothing()
            => forecastServiceMock.Setup(x => x.HowMany(It.IsAny<Throughput>(), It.IsAny<int>())).Returns(new HowManyForecast(new Dictionary<int, int> { { 0, 10 } }, 30, TrendEnd));

        [Test]
        public void ThePredictabilityScoreHasNoTrend_WhenNothingWasClosedInThePreviousPeriod()
        {
            ForecastNothing();
            AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = InTrendPeriod;

            var comparison = subject.GetPredictabilityScoreInfoForTeam(testTeam, TrendStart, TrendEnd).Comparison;

            Assert.That((comparison.Direction, comparison.CurrentValue, comparison.PreviousLabel, comparison.PreviousValue, comparison.PercentageDelta),
                Is.EqualTo(("none", "0%", "1991-04-01 – 1991-04-10", "–", (string?)null)));
        }

        [Test]
        public void ThePredictabilityScoreHasNoTrend_WhenNothingWasClosedInTheCurrentPeriod()
        {
            ForecastNothing();
            AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = InPeriodBeforeIt;

            var comparison = subject.GetPredictabilityScoreInfoForTeam(testTeam, TrendStart, TrendEnd).Comparison;

            Assert.That(comparison, Is.EqualTo(new InfoWidgetComparisonDto("none", "Predictability Score", null, null, null, null, null, null)));
        }

        [Test]
        public void ThePredictabilityScoreKeepsItsTrend_WhenBothPeriodsHaveThroughputAndScoreNothing()
        {
            ForecastNothing();
            AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = InTrendPeriod;
            AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = InPeriodBeforeIt;

            var info = subject.GetPredictabilityScoreInfoForTeam(testTeam, TrendStart, TrendEnd);

            Assert.That((info.Score, info.Comparison.Direction), Is.EqualTo((0d, "flat")));
        }

        [Test]
        public void ThePredictabilityScoreHasNoTrend_WhenThePreviousPeriodClosedWorkOnBlackoutDaysOnly()
        {
            ForecastNothing();
            AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = InTrendPeriod;
            AddWorkItem(StateCategories.Done, 1, string.Empty).ClosedDate = InPeriodBeforeIt;
            SetupEffectiveBlackoutDays(new BlackoutPeriod(DateOnly.FromDateTime(InPeriodBeforeIt), DateOnly.FromDateTime(InPeriodBeforeIt), string.Empty) { Id = 1 });

            var info = subject.GetPredictabilityScoreInfoForTeam(testTeam, TrendStart, TrendEnd);

            Assert.That(info.Comparison.Direction, Is.EqualTo("none"));
        }

        [Test]
        public void ThePredictabilityScoreHasNoTrend_WhenTheThroughputFilterLeavesNothingOfThePreviousPeriod()
        {
            ForecastNothing();
            var kept = AddWorkItem(StateCategories.Done, 1, string.Empty);
            kept.Id = 1;
            kept.ClosedDate = InTrendPeriod;
            var filteredOut = AddWorkItem(StateCategories.Done, 1, string.Empty);
            filteredOut.Id = 2;
            filteredOut.ClosedDate = InPeriodBeforeIt;
            var filter = new Mock<IThroughputFilter>();
            filter.Setup(x => x.Filter(It.IsAny<Throughput>(), testTeam, ThroughputFilterMode.RespectTeamSetting))
                .Returns((Throughput throughput, Team _, ThroughputFilterMode _) => new FilteredThroughput(throughput.Keeping([kept]), true, null));
            var filtering = new MetricsServiceBuilder
            {
                WorkItems = workItemRepositoryMock.Object,
                BlackoutPeriods = blackoutPeriodServiceMock.Object,
                Forecaster = MetricsServiceBuilder.TheForecasterAsking(forecastServiceMock.Object),
                ThroughputFilter = filter.Object,
            }.ForLeafUnits();

            var info = filtering.GetPredictabilityScoreInfoForTeam(testTeam, TrendStart, TrendEnd);

            Assert.That(info.Comparison.Direction, Is.EqualTo("none"));
        }

        #endregion

        #region State mappings in the state-time charts

        private const string Analyzing = "Analyzing";
        private const string Building = "Building";
        private const string Validating = "Validating";
        private const string Review = "Review";

        private static readonly DateTime MappedWindowEnd = new(2026, 5, 25, 0, 0, 0, DateTimeKind.Utc);

        private static readonly DateTime MappedWindowStart = MappedWindowEnd.AddDays(-180);

        private static readonly string[] GroupThenBuildingColumns = ["Review", "Building"];

        [Test]
        public void GetCumulativeStateTimeForTeam_MappingGroupsTwoNonAdjacentDoingStates_ShowsTheGroupOnceAtItsFirstMembersPosition()
        {
            var team = ATeamGroupingAnalyzingAndValidatingAsReview();

            var result = subject.GetCumulativeStateTimeForTeam(team, MappedWindowStart, MappedWindowEnd);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.States.Select(row => row.State), Is.EqualTo(GroupThenBuildingColumns));
                Assert.That(result.States[0].CompletedContributionDays, Is.EqualTo(20.0).Within(0.1));
            }
        }

        [Test]
        public void GetAgeInStatePercentilesForTeam_MappingGroupsTwoNonAdjacentDoingStates_ShowsTheGroupOnceAtItsFirstMembersPosition()
        {
            var team = ATeamGroupingAnalyzingAndValidatingAsReview();

            var result = subject.GetAgeInStatePercentilesForTeam(team, MappedWindowStart, MappedWindowEnd).ToList();

            Assert.That(result.Select(column => column.State), Is.EqualTo(GroupThenBuildingColumns));
        }

        [Test]
        public void GetFlowEfficiencyInfoForTeam_MappingGroupsTwoNonAdjacentDoingStates_GroupTimeCountsInTheTotalButNotAsWait()
        {
            var team = ATeamGroupingAnalyzingAndValidatingAsReview();
            team.WaitStates = [Building];

            var result = subject.GetFlowEfficiencyInfoForTeam(team, MappedWindowStart, MappedWindowEnd);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.TotalDoingDays, Is.EqualTo(30.0).Within(0.1));
                Assert.That(result.WaitDays, Is.EqualTo(10.0).Within(0.1));
            }
        }

        private Team ATeamGroupingAnalyzingAndValidatingAsReview()
        {
            var team = new Team
            {
                Id = 42,
                Name = "Mapped Team",
                ToDoStates = ["New"],
                DoingStates = [Analyzing, Building, Validating],
                DoneStates = ["Done"],
                StateMappings = [new StateMapping { Name = Review, States = [Analyzing, Validating] }],
            };

            var started = MappedWindowStart.AddDays(20);
            var item = new WorkItem
            {
                Id = 4201,
                ReferenceId = "MAP-1",
                Name = "Mapped item",
                State = "Done",
                StateCategory = StateCategories.Done,
                Team = team,
                TeamId = team.Id,
                CreatedDate = started.AddDays(-1),
                StartedDate = started,
                ClosedDate = started.AddDays(30),
            };
            workItems.Add(item);

            // After a sync, the transitions carry the mapping's name, never the raw states it groups.
            List<WorkItemStateTransition> transitions =
            [
                new() { WorkItemId = item.Id, FromState = Review, ToState = Building, TransitionedAt = started.AddDays(5) },
                new() { WorkItemId = item.Id, FromState = Building, ToState = Review, TransitionedAt = started.AddDays(15) },
                new() { WorkItemId = item.Id, FromState = Review, ToState = "Done", TransitionedAt = started.AddDays(30) },
            ];
            workItemStateTransitionRepositoryMock.AnswersTransitionReadsFrom(transitions);

            return team;
        }

        #endregion
    }
}
