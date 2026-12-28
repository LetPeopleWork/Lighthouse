using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Tests.TestDoubles;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application
{
    [TestFixture]
    public class ProcessBehaviourReaderTest
    {
        private const int Stored = 1;

        private const int NoLongerStored = 99;

        private static readonly DateTime From = new(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc);

        private static readonly DateTime To = new(2026, 3, 10, 0, 0, 0, DateTimeKind.Utc);

        private Mock<IUnitMetrics> unitMetrics = null!;

        private Mock<IThroughputViewQuery> throughputView = null!;

        private Mock<IUnitSizeMetrics> sizeMetrics = null!;

        private Mock<ILeafUnitItems> leafUnitItems = null!;

        private Mock<IUpperUnitItems> upperUnitItems = null!;

        private Team leafUnit = null!;

        private Portfolio upperUnit = null!;

        private ProcessBehaviourReader subject = null!;

        private Mock<IFeatureWorkReader> featureWork = null!;

        [SetUp]
        public void SetUp()
        {
            unitMetrics = new Mock<IUnitMetrics>();
            throughputView = new Mock<IThroughputViewQuery>();
            sizeMetrics = new Mock<IUnitSizeMetrics>();
            leafUnitItems = new Mock<ILeafUnitItems>();
            upperUnitItems = new Mock<IUpperUnitItems>();
            leafUnit = new Team { Id = 1 };
            upperUnit = new Portfolio { Id = 2 };

            var blackoutDays = new Mock<IChartBlackoutDays>();
            blackoutDays.Setup(days => days.Annotate(It.IsAny<ProcessBehaviourChart>(), From, To))
                .Returns((ProcessBehaviourChart chart, DateTime _, DateTime _) => chart);

            var flowItems = new FlowItemReader(Mock.Of<IBlockedItemService>(), new FakeLighthouseClock(TestToday.FrozenNow));
            var itemList = new ItemListReader(flowItems, Mock.Of<IBlockedHistoryQuery>(), leafUnitItems.Object, upperUnitItems.Object);
            featureWork = new Mock<IFeatureWorkReader>();
            var itemSizes = new ItemSizes(featureWork.Object, ThreeLevels());
            subject = new ProcessBehaviourReader(unitMetrics.Object, throughputView.Object, sizeMetrics.Object, blackoutDays.Object, itemList, flowItems, itemSizes);
        }

        [TestCase(ProcessBehaviorMetricType.Throughput, false)]
        [TestCase(ProcessBehaviorMetricType.Arrivals, false)]
        [TestCase(ProcessBehaviorMetricType.Wip, false)]
        [TestCase(ProcessBehaviorMetricType.WorkItemAge, false)]
        [TestCase(ProcessBehaviorMetricType.CycleTime, false)]
        [TestCase(ProcessBehaviorMetricType.Throughput, true)]
        [TestCase(ProcessBehaviorMetricType.Arrivals, true)]
        [TestCase(ProcessBehaviorMetricType.Wip, true)]
        [TestCase(ProcessBehaviorMetricType.WorkItemAge, true)]
        [TestCase(ProcessBehaviorMetricType.CycleTime, true)]
        [TestCase(ProcessBehaviorMetricType.FeatureSize, true)]
        public void TheChartOfAMetricNamesTheItemsThatAreStillStored(ProcessBehaviorMetricType metric, bool onTheUpperUnit)
        {
            Unit unit = onTheUpperUnit ? upperUnit : leafUnit;
            var calculated = ChartNaming(Stored, NoLongerStored);
            Arrange(metric, unit, calculated);

            var chart = subject.Chart(unit, metric, ThroughputView.Unfiltered, From, To);
            var items = subject.ItemsBehind(OnItsConnection(unit), metric, calculated, From, To);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(chart, Is.SameAs(calculated));
                Assert.That(items.Select(item => item.Id), Is.EqualTo(new[] { Stored }));
            }
        }

        [Test]
        public void AnItemSizedByTheItemsBelowItCarriesTheirNumberAsItsSize()
        {
            var feature = new Feature { Id = Stored };
            upperUnit.PlaceOnUpperLevel(LevelId.FromNumber(3));
            feature.UpperUnits.Add(upperUnit);
            sizeMetrics.Setup(metrics => metrics.ForSizeChart(upperUnit, From, To)).Returns([feature]);
            featureWork.Setup(work => work.ChildrenOf(It.IsAny<IReadOnlyCollection<int>>()))
                .ReturnsAsync(new Dictionary<int, IReadOnlyList<Feature>> { [Stored] = [new Feature { Id = 10 }, new Feature { Id = 11 }] });

            var items = subject.ItemsBehind(OnItsConnection(upperUnit), ProcessBehaviorMetricType.FeatureSize, ChartNaming(Stored), From, To);

            Assert.That(items.Select(item => item.Size), Is.EqualTo(new int?[] { 2 }));
        }

        [TestCase(ProcessBehaviorMetricType.Arrivals)]
        [TestCase(ProcessBehaviorMetricType.Wip)]
        public void TheItemsBehindTheDaysComeInTheOrderOfTheDays(ProcessBehaviorMetricType metric)
        {
            var days = new RunChartData(new Dictionary<int, List<WorkItemBase>>
            {
                [1] = [new WorkItem { Id = 20 }],
                [0] = [new WorkItem { Id = 10 }],
            });
            unitMetrics.Setup(metrics => metrics.StartedItems(leafUnit, From, To)).Returns(days);
            unitMetrics.Setup(metrics => metrics.WorkInProgressOverTime(leafUnit, From, To)).Returns(days);

            var items = subject.ItemsBehind(OnItsConnection(leafUnit), metric, ChartNaming(20, 10), From, To);

            int[] inTheOrderOfTheDays = [10, 20];

            Assert.That(items.Select(item => item.Id), Is.EqualTo(inTheOrderOfTheDays));
        }

        private static IOrganisationStructureQuery ThreeLevels()
        {
            var structure = new Mock<IOrganisationStructureQuery>();
            structure.Setup(query => query.Structure(It.IsAny<CancellationToken>())).ReturnsAsync(new StructureRead.Migrated(new OrganisationStructureView([
                new LevelView(LevelId.Team, 1, "Team", "Teams", "Work Item", "Work Items"),
                new LevelView(LevelId.Portfolio, 2, "Initiative", "Initiatives", "Epic", "Epics"),
                new LevelView(LevelId.FromNumber(3), 3, "Program", "Programs", "Change", "Changes"),
            ])));
            return structure.Object;
        }

        [Test]
        public void ALeafUnitHasNoFeatureSizeChart()
        {
            var chart = subject.Chart(leafUnit, ProcessBehaviorMetricType.FeatureSize, ThroughputView.Unfiltered, From, To);

            Assert.That(chart, Is.Null);
        }

        [Test]
        public void TheFilteredViewChangesTheThroughputChartOfALeafUnit()
        {
            var filtered = ChartNaming(Stored);
            throughputView.Setup(view => view.ProcessBehaviour(leafUnit, From, To, ThroughputView.Filtered)).Returns(filtered);

            var chart = subject.Chart(leafUnit, ProcessBehaviorMetricType.Throughput, ThroughputView.Filtered, From, To);

            Assert.That(chart, Is.SameAs(filtered));
        }

        [TestCase(ProcessBehaviorMetricType.Arrivals, false)]
        [TestCase(ProcessBehaviorMetricType.Throughput, true)]
        public void TheFilteredViewChangesNoOtherChart(ProcessBehaviorMetricType metric, bool onTheUpperUnit)
        {
            Unit unit = onTheUpperUnit ? upperUnit : leafUnit;
            var calculated = ChartNaming(Stored);
            Arrange(metric, unit, calculated);

            var chart = subject.Chart(unit, metric, ThroughputView.Filtered, From, To);

            Assert.That(chart, Is.SameAs(calculated));
        }

        private void Arrange(ProcessBehaviorMetricType metric, Unit unit, ProcessBehaviourChart chart)
        {
            var feature = new Feature { Id = Stored };
            var item = unit is Team ? new WorkItem { Id = Stored } : (WorkItemBase)feature;
            var days = new RunChartData(new Dictionary<int, List<WorkItemBase>> { [0] = [item, item] });

            if (unit is Team team)
            {
                leafUnitItems.Setup(items => items.CycleTimeData(team, From, To, null)).Returns([new CycleTimeWorkItem((WorkItem)item, [])]);
            }
            else
            {
                upperUnitItems.Setup(items => items.CycleTimeData((Portfolio)unit, From, To, null)).Returns([new CycleTimeFeature(feature, [])]);
            }

            switch (metric)
            {
                case ProcessBehaviorMetricType.Throughput when unit is Team leaf:
                    throughputView.Setup(view => view.ProcessBehaviour(leaf, From, To, ThroughputView.Unfiltered)).Returns(chart);
                    break;
                case ProcessBehaviorMetricType.Throughput:
                    unitMetrics.Setup(metrics => metrics.ThroughputProcessBehaviour(unit, From, To, null)).Returns(chart);
                    break;
                case ProcessBehaviorMetricType.Arrivals:
                    unitMetrics.Setup(metrics => metrics.ArrivalsProcessBehaviour(unit, From, To, null)).Returns(chart);
                    unitMetrics.Setup(metrics => metrics.StartedItems(unit, From, To)).Returns(days);
                    break;
                case ProcessBehaviorMetricType.Wip:
                    unitMetrics.Setup(metrics => metrics.WipProcessBehaviour(unit, From, To, null)).Returns(chart);
                    unitMetrics.Setup(metrics => metrics.WorkInProgressOverTime(unit, From, To)).Returns(days);
                    break;
                case ProcessBehaviorMetricType.WorkItemAge:
                    unitMetrics.Setup(metrics => metrics.TotalWorkItemAgeProcessBehaviour(unit, From, To, null)).Returns(chart);
                    unitMetrics.Setup(metrics => metrics.WorkInProgressOverTime(unit, From, To)).Returns(days);
                    break;
                case ProcessBehaviorMetricType.CycleTime:
                    unitMetrics.Setup(metrics => metrics.CycleTimeProcessBehaviour(unit, From, To, null)).Returns(chart);
                    break;
                case ProcessBehaviorMetricType.FeatureSize:
                    sizeMetrics.Setup(metrics => metrics.ProcessBehaviour((Portfolio)unit, From, To, null)).Returns(chart);
                    sizeMetrics.Setup(metrics => metrics.ForSizeChart(unit, From, To)).Returns([feature]);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(metric), metric, null);
            }
        }

        private static ProcessBehaviourChart ChartNaming(params int[] itemIds) => new()
        {
            DataPoints = [new ProcessBehaviourChartDataPoint("2026-03-01", itemIds.Length, [], itemIds)],
        };

        private static UnitOnItsConnection OnItsConnection(Unit unit) => unit is Team leaf
            ? new TeamOnItsConnection(leaf, new WorkTrackingSystemConnection())
            : new PortfolioOnItsConnection((Portfolio)unit, new WorkTrackingSystemConnection());
    }
}
