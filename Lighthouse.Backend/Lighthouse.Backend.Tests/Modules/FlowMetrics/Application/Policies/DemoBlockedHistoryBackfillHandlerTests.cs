using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics.Adapters.Persistence;
using Lighthouse.Backend.Modules.FlowMetrics.Application.Policies;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Tests.TestDoubles;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application.Policies
{
    [TestFixture]
    [Category("epic-5074-blocked-items")]
    public class DemoBlockedHistoryBackfillHandlerTests
    {
        // The subject is handed a clock parked on a fixed day, and every day-dependent expectation
        // below is a literal built from that day. Taking the day from the machine's clock here would
        // agree with the subject by construction.
        private static readonly DateTimeOffset FixedInstant = new(2026, 3, 10, 9, 0, 0, TimeSpan.Zero);

        private static readonly DateTime FixedToday = new(2026, 3, 10, 0, 0, 0, DateTimeKind.Utc);
        private DbContextOptions<LighthouseAppContext> options = null!;
        private Mock<ICryptoService> cryptoServiceMock = null!;
        private Mock<ILogger<LighthouseAppContext>> appContextLoggerMock = null!;

        private Mock<ILeafUnitItems> leafUnitItemsMock = null!;
        private Mock<IUpperUnitItems> upperUnitItemsMock = null!;
        private Mock<IUnitReader> unitReaderMock = null!;
        private Mock<IConnectionReader> connectionReaderMock = null!;
        private Mock<IBlockedItemService> blockedItemServiceMock = null!;

        [SetUp]
        public void SetUp()
        {
            options = new DbContextOptionsBuilder<LighthouseAppContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            cryptoServiceMock = new Mock<ICryptoService>();
            appContextLoggerMock = new Mock<ILogger<LighthouseAppContext>>();

            leafUnitItemsMock = new Mock<ILeafUnitItems>();
            upperUnitItemsMock = new Mock<IUpperUnitItems>();
            unitReaderMock = new Mock<IUnitReader>();
            connectionReaderMock = new Mock<IConnectionReader>();
            blockedItemServiceMock = new Mock<IBlockedItemService>();

            blockedItemServiceMock
                .Setup(x => x.IsBlocked(It.IsAny<WorkItem>(), It.IsAny<Team>()))
                .Returns(true);
        }

        private LighthouseAppContext CreateContext()
        {
            return new LighthouseAppContext(options, cryptoServiceMock.Object, appContextLoggerMock.Object);
        }

        private DemoBlockedHistoryBackfillHandler CreateSubject(LighthouseAppContext context)
        {
            var snapshotRepo = new BlockedCountSnapshotRepository(context, Mock.Of<ILogger<BlockedCountSnapshotRepository>>());
            var transitionRepo = new WorkItemBlockedTransitionRepository(context, Mock.Of<ILogger<WorkItemBlockedTransitionRepository>>());
            var featureTransitionRepo = new FeatureBlockedTransitionRepository(context, Mock.Of<ILogger<FeatureBlockedTransitionRepository>>());

            return new DemoBlockedHistoryBackfillHandler(
                leafUnitItemsMock.Object,
                upperUnitItemsMock.Object,
                unitReaderMock.Object,
                connectionReaderMock.Object,
                blockedItemServiceMock.Object,
                new DemoBlockedHistory(
                    new BackdatedBlockedSpells(transitionRepo, featureTransitionRepo),
                    snapshotRepo,
                    new FakeLighthouseClock(FixedInstant),
                    Mock.Of<ILogger<DemoBlockedHistory>>()));
        }

        private void ArrangeConnection(int connectionId, bool isDemo)
        {
            var connection = new WorkTrackingSystemConnection
            {
                Id = connectionId,
                Name = "Connection",
                WorkTrackingSystem = WorkTrackingSystems.Csv,
            };

            if (isDemo)
            {
                connection.Options.Add(new WorkTrackingSystemConnectionOption
                {
                    Key = CsvWorkTrackingOptionNames.SynthesizeStateJourneyForDemo,
                    Value = bool.TrueString,
                });
            }

            connectionReaderMock.Setup(x => x.Find(connectionId)).Returns(connection);
        }

        private Team ArrangeTeam(int teamId, int connectionId, IReadOnlyList<WorkItem> blockedItems)
        {
            var team = new Team { Id = teamId, Name = $"Team {teamId}", WorkTrackingSystemConnectionId = connectionId };
            unitReaderMock.Setup(x => x.FindTeam(teamId)).Returns(team);
            leafUnitItemsMock.Setup(x => x.ToDoOrInProgress(team)).Returns(blockedItems);
            return team;
        }

        private static WorkItem CreateBlockedItem(int id, DateTime? startedDate)
        {
            var item = new WorkItem(new WorkItemBase
            {
                ReferenceId = $"WI-{id}",
                Name = $"Item {id}",
                State = "Active",
                StateCategory = StateCategories.Doing,
                Type = "Story",
                Url = $"https://letpeople.work/{id}",
                StartedDate = startedDate,
            }, new Team { Id = 1, Name = "T" });
            item.Id = id;
            return item;
        }

        [Test]
        public async Task HandleTeamRefreshed_DemoOwnerWithBlockedItems_WritesBackdatedTransitionsAndRisingSnapshotHistory()
        {
            const int teamId = 7;
            const int connectionId = 1886;
            ArrangeConnection(connectionId, isDemo: true);

            var blockedItems = new List<WorkItem>
            {
                CreateBlockedItem(101, FixedToday.AddDays(-40)),
                CreateBlockedItem(102, FixedToday.AddDays(-40)),
                CreateBlockedItem(103, FixedToday.AddDays(-40)),
            };
            ArrangeTeam(teamId, connectionId, blockedItems);

            using var context = CreateContext();
            var subject = CreateSubject(context);

            await subject.HandleAsync(new TeamDataRefreshed(teamId), CancellationToken.None);

            var transitions = context.WorkItemBlockedTransitions.ToList();
            var snapshots = context.BlockedCountSnapshots
                .Where(s => s.OwnerId == teamId && s.OwnerType == OwnerType.Team)
                .OrderBy(s => s.RecordedAt)
                .ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(transitions, Has.Count.EqualTo(3), "one backdated transition per blocked item");
                Assert.That(transitions.All(t => t.LeftAt == null), Is.True, "demo blocked items are still blocked (open interval)");
                Assert.That(transitions.Select(t => t.EnteredAt.Date).Distinct().Count(), Is.GreaterThan(1), "entered dates are spread, not identical");

                Assert.That(snapshots, Is.Not.Empty);
                Assert.That(snapshots[0].BlockedCount, Is.LessThan(snapshots[^1].BlockedCount), "blocked count rises across the window");
                Assert.That(snapshots[^1].BlockedCount, Is.EqualTo(3), "all three are blocked by today");
                Assert.That(snapshots[^1].RecordedAt, Is.EqualTo(new DateOnly(2026, 3, 10)));
            }
        }

        // Three blocked items spread over the 14 days before 10 March in the order of their numbers, the longest
        // blocked first; the last one is moved to the day it was started.
        [Test]
        public async Task A_refresh_of_a_demo_unit_makes_up_when_its_items_were_blocked_and_how_many_were_each_day([Values] UnitLevel level)
        {
            const int unitNumber = 7;
            ArrangeConnection(1886, isDemo: true);
            blockedItemServiceMock.Setup(x => x.IsBlocked(It.IsAny<WorkItem>(), It.IsAny<Team>())).Returns((WorkItem item, Team _) => item.Id != 104);
            blockedItemServiceMock.Setup(x => x.IsBlocked(It.IsAny<Feature>(), It.IsAny<Portfolio>())).Returns((Feature item, Portfolio _) => item.Id != 104);
            (int Id, DateTime Started)[] items =
                [(103, FixedToday.AddDays(-2)), (101, FixedToday.AddDays(-40)), (104, FixedToday.AddDays(-40)), (102, FixedToday.AddDays(-40))];

            using var context = CreateContext();
            var subject = CreateSubject(context);

            if (level == UnitLevel.Leaf)
            {
                ArrangeTeam(unitNumber, 1886, [.. items.Select(item => CreateBlockedItem(item.Id, item.Started))]);
                await subject.HandleAsync(new TeamDataRefreshed(unitNumber), CancellationToken.None);
            }
            else
            {
                var upperUnit = new Portfolio { Id = unitNumber, Name = "Upper unit 7", WorkTrackingSystemConnectionId = 1886 };
                unitReaderMock.Setup(x => x.FindUpperUnit(unitNumber)).Returns(upperUnit);
                upperUnitItemsMock.Setup(x => x.ToDoOrInProgress(upperUnit)).Returns([.. items.Select(item => new Feature { Id = item.Id, StartedDate = item.Started })]);
                await subject.HandleAsync(new UnitItemsRefreshed(unitNumber), CancellationToken.None);
            }

            var ofLeafUnits = context.WorkItemBlockedTransitions.AsEnumerable().Select(spell => $"{spell.WorkItemId} {spell.EnteredAt:MM-dd}");
            var ofUpperUnits = context.FeatureBlockedTransitions.AsEnumerable().Select(spell => $"{spell.FeatureId} {spell.EnteredAt:MM-dd}");
            var counts = context.BlockedCountSnapshots.AsEnumerable().OrderBy(day => day.RecordedAt).ToList();
            string[] expected = ["101 02-24", "102 03-01", "103 03-08"];

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ofLeafUnits, Is.EqualTo(level == UnitLevel.Leaf ? expected : []));
                Assert.That(ofUpperUnits, Is.EqualTo(level == UnitLevel.Leaf ? [] : expected));
                Assert.That(string.Concat(counts.Select(day => day.BlockedCount)), Is.EqualTo("111112222222333"));
                Assert.That(counts.Select(day => (day.OwnerId, day.OwnerType)).Distinct(),
                    Is.EqualTo(new[] { (unitNumber, level == UnitLevel.Leaf ? OwnerType.Team : OwnerType.Portfolio) }));
                Assert.That(counts[^1].RecordedAt, Is.EqualTo(new DateOnly(2026, 3, 10)));
            }
        }

        [Test]
        public async Task HandleTeamRefreshed_NonDemoOwner_DoesNothing()
        {
            const int teamId = 7;
            const int connectionId = 55;
            ArrangeConnection(connectionId, isDemo: false);
            ArrangeTeam(teamId, connectionId, new List<WorkItem> { CreateBlockedItem(101, FixedToday.AddDays(-10)) });

            using var context = CreateContext();
            var subject = CreateSubject(context);

            await subject.HandleAsync(new TeamDataRefreshed(teamId), CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(context.WorkItemBlockedTransitions.ToList(), Is.Empty);
                Assert.That(context.BlockedCountSnapshots.ToList(), Is.Empty);
            }
        }

        [Test]
        public async Task A_demo_unit_without_a_blocked_item_gains_no_spell_and_no_count()
        {
            ArrangeConnection(1886, isDemo: true);
            ArrangeTeam(7, 1886, []);

            using var context = CreateContext();
            var subject = CreateSubject(context);

            await subject.HandleAsync(new TeamDataRefreshed(7), CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(context.WorkItemBlockedTransitions.ToList(), Is.Empty);
                Assert.That(context.BlockedCountSnapshots.ToList(), Is.Empty);
            }
        }

        [Test]
        public async Task A_count_stored_today_is_corrected_and_stays_the_only_one_for_that_day()
        {
            ArrangeConnection(1886, isDemo: true);
            ArrangeTeam(7, 1886, [CreateBlockedItem(101, FixedToday.AddDays(-20))]);

            using var seedContext = CreateContext();
            seedContext.BlockedCountSnapshots.Add(new BlockedCountSnapshot
            {
                OwnerId = 7,
                OwnerType = OwnerType.Team,
                RecordedAt = DateOnly.FromDateTime(FixedToday),
                BlockedCount = 9,
            });
            await seedContext.SaveChangesAsync();

            using var context = CreateContext();
            var subject = CreateSubject(context);

            await subject.HandleAsync(new TeamDataRefreshed(7), CancellationToken.None);

            using var readContext = CreateContext();
            var ofToday = readContext.BlockedCountSnapshots.AsEnumerable()
                .Where(snapshot => snapshot.RecordedAt == DateOnly.FromDateTime(FixedToday))
                .Select(snapshot => snapshot.BlockedCount);
            Assert.That(string.Join(",", ofToday), Is.EqualTo("1"));
        }

        [TestCase("True", true, TestName = "The demo option switched on beside other options makes a demo unit")]
        [TestCase(null, false, TestName = "Another option switched on does not make a demo unit")]
        public async Task A_unit_is_a_demo_unit_by_the_demo_option_alone(string? demoOptionValue, bool isDemoUnit)
        {
            var connection = new WorkTrackingSystemConnection { Id = 1886, Name = "Connection", WorkTrackingSystem = WorkTrackingSystems.Csv };
            connection.Options.Add(new WorkTrackingSystemConnectionOption
            {
                Key = "Another option",
                Value = demoOptionValue == null ? bool.TrueString : bool.FalseString,
            });
            if (demoOptionValue != null)
            {
                connection.Options.Add(new WorkTrackingSystemConnectionOption
                {
                    Key = CsvWorkTrackingOptionNames.SynthesizeStateJourneyForDemo,
                    Value = demoOptionValue,
                });
            }

            connectionReaderMock.Setup(x => x.Find(1886)).Returns(connection);
            ArrangeTeam(7, 1886, [CreateBlockedItem(101, FixedToday.AddDays(-20))]);

            using var context = CreateContext();
            var subject = CreateSubject(context);

            await subject.HandleAsync(new TeamDataRefreshed(7), CancellationToken.None);

            Assert.That(context.BlockedCountSnapshots.Any(), Is.EqualTo(isDemoUnit));
        }

        [Test]
        public async Task HandleTeamRefreshed_AlreadyBackfilled_IsIdempotent()
        {
            const int teamId = 7;
            const int connectionId = 1886;
            ArrangeConnection(connectionId, isDemo: true);
            ArrangeTeam(teamId, connectionId, new List<WorkItem> { CreateBlockedItem(101, FixedToday.AddDays(-20)) });

            using var seedContext = CreateContext();
            // Several backdated rows — the idempotency guard must treat "any history exists" as
            // already-backfilled without tripping over more than one match.
            foreach (var daysAgo in new[] { 2, 3, 4 })
            {
                seedContext.BlockedCountSnapshots.Add(new BlockedCountSnapshot
                {
                    OwnerId = teamId,
                    OwnerType = OwnerType.Team,
                    RecordedAt = DateOnly.FromDateTime(FixedToday.AddDays(-daysAgo)),
                    BlockedCount = 1,
                });
            }
            await seedContext.SaveChangesAsync();

            using var context = CreateContext();
            var subject = CreateSubject(context);

            await subject.HandleAsync(new TeamDataRefreshed(teamId), CancellationToken.None);

            Assert.That(context.WorkItemBlockedTransitions.ToList(), Is.Empty, "second run must not re-write history");
        }
    }
}
