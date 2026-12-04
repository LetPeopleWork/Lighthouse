using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Adapters.Persistence;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Adapters.Persistence
{
    [TestFixture]
    [Category("epic-5427-percentiles-over-time")]
    public class PercentilesOverTimeSnapshotRepositoryTests : RepositoryAdapterFixture
    {
        private static readonly DateOnly[] July1To2 = [new(2026, 7, 1), new(2026, 7, 2)];
        private static readonly DateOnly[] July2To4 = [new(2026, 7, 2), new(2026, 7, 3), new(2026, 7, 4)];
        private static readonly DateOnly[] July4To5 = [new(2026, 7, 4), new(2026, 7, 5)];

        [Test]
        public async Task GetSeries_ReturnsMatchingSeriesOrderedByRecordedAt_WithAllFieldsRoundTripped()
        {
            await GivenSnapshot(1, OwnerType.Team, new DateOnly(2026, 7, 3), MetricType.CycleTime, 30, 4, 6, 9, 14);
            await GivenSnapshot(1, OwnerType.Team, new DateOnly(2026, 7, 1), MetricType.CycleTime, 30, 3, 5, 8, 13);
            await GivenSnapshot(1, OwnerType.Team, new DateOnly(2026, 7, 2), MetricType.CycleTime, 30, 2, 4, 7, 12);

            var subject = CreateSubject();
            var series = subject.GetSeries(1, OwnerType.Team, MetricType.CycleTime, 30, from: null, to: null);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(series, Has.Count.EqualTo(3));
                Assert.That(series[0].RecordedAt, Is.EqualTo(new DateOnly(2026, 7, 1)));
                Assert.That(series[1].RecordedAt, Is.EqualTo(new DateOnly(2026, 7, 2)));
                Assert.That(series[2].RecordedAt, Is.EqualTo(new DateOnly(2026, 7, 3)));

                var first = series[0];
                Assert.That(first.OwnerId, Is.EqualTo(1));
                Assert.That(first.OwnerType, Is.EqualTo(OwnerType.Team));
                Assert.That(first.MetricType, Is.EqualTo(MetricType.CycleTime));
                Assert.That(first.Horizon, Is.EqualTo(30));
                Assert.That(first.P50, Is.EqualTo(3));
                Assert.That(first.P70, Is.EqualTo(5));
                Assert.That(first.P85, Is.EqualTo(8));
                Assert.That(first.P95, Is.EqualTo(13));
            }
        }

        [Test]
        public async Task GetSeries_NeverReturnsSnapshotsOfOtherOwnersTypesOrHorizons()
        {
            await GivenSnapshot(1, OwnerType.Team, new DateOnly(2026, 7, 1), MetricType.CycleTime, 30, 3, 5, 8, 13);
            await GivenSnapshot(2, OwnerType.Team, new DateOnly(2026, 7, 1), MetricType.CycleTime, 30, 30, 40, 50, 60);
            await GivenSnapshot(1, OwnerType.Portfolio, new DateOnly(2026, 7, 1), MetricType.CycleTime, 30, 70, 80, 90, 99);
            await GivenSnapshot(1, OwnerType.Team, new DateOnly(2026, 7, 1), MetricType.CycleTime, 60, 11, 12, 13, 14);

            var subject = CreateSubject();
            var series = subject.GetSeries(1, OwnerType.Team, MetricType.CycleTime, 30, from: null, to: null);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(series, Has.Count.EqualTo(1));
                Assert.That(series[0].OwnerId, Is.EqualTo(1));
                Assert.That(series[0].OwnerType, Is.EqualTo(OwnerType.Team));
                Assert.That(series[0].Horizon, Is.EqualTo(30));
                Assert.That(series[0].P50, Is.EqualTo(3));
            }
        }

        [Test]
        public async Task GetSeries_MatchesNullHorizon_WithoutMatchingHorizonedRows()
        {
            await GivenSnapshot(1, OwnerType.Team, new DateOnly(2026, 7, 1), MetricType.CycleTime, null, 3, 5, 8, 13);
            await GivenSnapshot(1, OwnerType.Team, new DateOnly(2026, 7, 2), MetricType.CycleTime, 30, 4, 6, 9, 14);

            var subject = CreateSubject();
            var series = subject.GetSeries(1, OwnerType.Team, MetricType.CycleTime, null, from: null, to: null);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(series, Has.Count.EqualTo(1));
                Assert.That(series[0].Horizon, Is.Null);
                Assert.That(series[0].RecordedAt, Is.EqualTo(new DateOnly(2026, 7, 1)));
            }
        }

        [Test]
        public async Task GetSeries_NoMatchingRows_ReturnsEmpty()
        {
            await GivenSnapshot(2, OwnerType.Team, new DateOnly(2026, 7, 1), MetricType.CycleTime, 30, 3, 5, 8, 13);

            var subject = CreateSubject();
            var series = subject.GetSeries(1, OwnerType.Team, MetricType.CycleTime, 30, from: null, to: null);

            Assert.That(series, Is.Empty);
        }

        [Test]
        public async Task GetSeries_WindowIsInclusiveAtBothEnds()
        {
            await GivenFiveConsecutiveDaysFromJuly1();

            var subject = CreateSubject();
            var series = subject.GetSeries(1, OwnerType.Team, MetricType.CycleTime, 30, new DateOnly(2026, 7, 2), new DateOnly(2026, 7, 4));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(series.Select(s => s.RecordedAt), Is.EqualTo(July2To4).AsCollection,
                    "a snapshot recorded exactly on the lower or upper bound is inside the window");
                Assert.That(series, Has.Count.EqualTo(3));
            }
        }

        [Test]
        public async Task GetSeries_LowerBoundOnly_ReturnsEveryDayOnOrAfterIt()
        {
            await GivenFiveConsecutiveDaysFromJuly1();

            var subject = CreateSubject();
            var series = subject.GetSeries(1, OwnerType.Team, MetricType.CycleTime, 30, new DateOnly(2026, 7, 4), to: null);

            Assert.That(series.Select(s => s.RecordedAt), Is.EqualTo(July4To5).AsCollection);
        }

        [Test]
        public async Task GetSeries_UpperBoundOnly_ReturnsEveryDayOnOrBeforeIt()
        {
            await GivenFiveConsecutiveDaysFromJuly1();

            var subject = CreateSubject();
            var series = subject.GetSeries(1, OwnerType.Team, MetricType.CycleTime, 30, from: null, to: new DateOnly(2026, 7, 2));

            Assert.That(series.Select(s => s.RecordedAt), Is.EqualTo(July1To2).AsCollection);
        }

        [Test]
        public async Task GetSeries_NoBounds_ReturnsTheFullHistory()
        {
            await GivenFiveConsecutiveDaysFromJuly1();

            var subject = CreateSubject();
            var series = subject.GetSeries(1, OwnerType.Team, MetricType.CycleTime, 30, from: null, to: null);

            Assert.That(series, Has.Count.EqualTo(5), "omitting both bounds must not filter anything out");
        }

        [Test]
        public async Task GetSeries_WindowWithNothingRecordedInside_ReturnsEmptyWithoutTouchingNeighbouringDays()
        {
            await GivenFiveConsecutiveDaysFromJuly1();

            var subject = CreateSubject();
            var series = subject.GetSeries(1, OwnerType.Team, MetricType.CycleTime, 30, new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 30));

            Assert.That(series, Is.Empty);
        }

        private async Task GivenFiveConsecutiveDaysFromJuly1()
        {
            for (var dayOffset = 0; dayOffset < 5; dayOffset++)
            {
                await GivenSnapshot(1, OwnerType.Team, new DateOnly(2026, 7, 1).AddDays(dayOffset), MetricType.CycleTime, 30, 3, 5, 8, 13);
            }
        }

        [Test]
        public async Task GetOnDate_ReadsTheRowOfThatOwnerFamilyHorizonAndDay_AndNoOtherRow()
        {
            var day = new DateOnly(2026, 7, 9);
            await GivenSnapshot(1, OwnerType.Team, day, MetricType.CycleTime, 30, 3, 5, 8, 13);
            await GivenSnapshot(1, OwnerType.Team, day.AddDays(-1), MetricType.CycleTime, 30, 90, 91, 92, 93);
            await GivenSnapshot(1, OwnerType.Team, day, MetricType.CycleTime, 60, 94, 95, 96, 97);
            await GivenSnapshot(1, OwnerType.Team, day, MetricType.WorkItemAge, 30, 98, 99, 100, 101);
            await GivenSnapshot(2, OwnerType.Team, day, MetricType.CycleTime, 30, 102, 103, 104, 105);
            await GivenSnapshot(1, OwnerType.Portfolio, day, MetricType.CycleTime, 30, 106, 107, 108, 109);

            var found = CreateSubject().GetOnDate(1, OwnerType.Team, MetricType.CycleTime, 30, day);

            Assert.That(found, Is.Not.Null);
            Assert.That(found.P50, Is.EqualTo(3));
        }

        [Test]
        public async Task GetOnDate_NothingMatchesTheDay_ReadsNull()
        {
            var day = new DateOnly(2026, 7, 9);
            await GivenSnapshot(1, OwnerType.Team, day.AddDays(1), MetricType.CycleTime, 30, 3, 5, 8, 13);
            await GivenSnapshot(2, OwnerType.Team, day, MetricType.CycleTime, 30, 3, 5, 8, 13);

            Assert.That(CreateSubject().GetOnDate(1, OwnerType.Team, MetricType.CycleTime, 30, day), Is.Null);
        }

        [Test]
        public async Task HasSnapshotBefore_TwoSnapshotsOfTheFamilyBeforeTheDay_AnswersTrueWithoutThrowing()
        {
            var day = new DateOnly(2026, 7, 9);
            await GivenSnapshot(1, OwnerType.Team, day.AddDays(-1), MetricType.CycleTime, 30, 3, 5, 8, 13);
            await GivenSnapshot(1, OwnerType.Team, day.AddDays(-1), MetricType.CycleTime, 60, 3, 5, 8, 13);

            Assert.That(CreateSubject().HasSnapshotBefore(1, OwnerType.Team, MetricType.CycleTime, day), Is.True);
        }

        [Test]
        public async Task HasSnapshotBefore_OnlyTheDayItselfLaterDaysOtherFamiliesOwnersOrTypesExist_AnswersFalse()
        {
            var day = new DateOnly(2026, 7, 9);
            await GivenSnapshot(1, OwnerType.Team, day, MetricType.CycleTime, 30, 3, 5, 8, 13);
            await GivenSnapshot(1, OwnerType.Team, day.AddDays(1), MetricType.CycleTime, 30, 3, 5, 8, 13);
            await GivenSnapshot(1, OwnerType.Team, day.AddDays(-1), MetricType.WorkItemAge, null, 3, 5, 8, 13);
            await GivenSnapshot(2, OwnerType.Team, day.AddDays(-1), MetricType.CycleTime, 30, 3, 5, 8, 13);
            await GivenSnapshot(1, OwnerType.Portfolio, day.AddDays(-1), MetricType.CycleTime, 30, 3, 5, 8, 13);

            Assert.That(CreateSubject().HasSnapshotBefore(1, OwnerType.Team, MetricType.CycleTime, day), Is.False);
        }

        private PercentilesOverTimeSnapshotRepository CreateSubject()
        {
            return new PercentilesOverTimeSnapshotRepository(AFreshContext(), Mock.Of<ILogger<PercentilesOverTimeSnapshotRepository>>());
        }

        private async Task GivenSnapshot(
            int ownerId,
            OwnerType ownerType,
            DateOnly recordedAt,
            MetricType metricType,
            int? horizon,
            int p50,
            int p70,
            int p85,
            int p95)
        {
            DatabaseContext.PercentilesOverTimeSnapshots.Add(new PercentilesOverTimeSnapshot
            {
                OwnerId = ownerId,
                OwnerType = ownerType,
                RecordedAt = recordedAt,
                MetricType = metricType,
                Horizon = horizon,
                P50 = p50,
                P70 = p70,
                P85 = p85,
                P95 = p95,
            });
            await DatabaseContext.SaveChangesAsync();
        }
    }
}
