using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Adapters.Persistence;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using NUnit.Framework;

namespace Lighthouse.Backend.Tests.API.Integration.PercentilesOverTime
{
    public partial class Slice03bDateRangeTest
    {
        private const int Horizon = 30;

        private ServicePortHarness harness = null!;

        private int leafUnit;

        public enum Series
        {
            Percentiles,
            ProcessBehavior,
        }

        [SetUp]
        public void SetUp()
        {
            harness = new ServicePortHarness(Register);

            using var scope = harness.NewScope();
            var units = scope.ServiceProvider.GetRequiredService<TeamRepository>();
            var team = new Team { Name = "Unit", StoredOn = new WorkTrackingSystemConnection { Name = "Connection" } };
            units.Add(team);
            units.Save().GetAwaiter().GetResult();
            leafUnit = team.Id;
        }

        [TearDown]
        public void TearDown() => harness.Dispose();

        private static void Register(IServiceCollection services)
        {
            services.AddScoped<IPercentilesOverTimeSnapshotRepository, PercentilesOverTimeSnapshotRepository>();
            services.AddScoped<IProcessBehaviorSnapshotRepository, ProcessBehaviorSnapshotRepository>();
            services.AddScoped<IPercentilesOverTimeSeriesQuery, PercentilesOverTimeSeriesQuery>();
            services.AddScoped<IProcessBehaviorSeriesQuery, ProcessBehaviorSeriesQuery>();
            services.AddSingleton(Mock.Of<IWithinSleOverTimeSeriesQuery>());
            services.AddScoped<IOverTimeHistory, OverTimeHistory>();
        }

        private List<DateOnly> GivenFiveConsecutiveRecordedDays()
        {
            var firstDay = new DateOnly(2026, 6, 11);
            List<DateOnly> days = [.. Enumerable.Range(0, 5).Select(firstDay.AddDays)];

            using var scope = harness.NewScope();
            var percentiles = scope.ServiceProvider.GetRequiredService<IPercentilesOverTimeSnapshotRepository>();
            var processBehavior = scope.ServiceProvider.GetRequiredService<IProcessBehaviorSnapshotRepository>();

            foreach (var day in days)
            {
                percentiles.Add(new PercentilesOverTimeSnapshot { OwnerId = leafUnit, OwnerType = OwnerType.Team, RecordedAt = day, MetricType = MetricType.CycleTime, Horizon = Horizon, P50 = 3, P70 = 5, P85 = 8, P95 = 13 });
                processBehavior.Add(new ProcessBehaviorSnapshot { OwnerId = leafUnit, OwnerType = OwnerType.Team, RecordedAt = day, MetricType = ProcessBehaviorMetricType.Throughput, Unpl = 13, Average = 8, Lnpl = 3 });
            }

            percentiles.Save().GetAwaiter().GetResult();
            processBehavior.Save().GetAwaiter().GetResult();

            return days;
        }

        private IReadOnlyList<DateOnly> WhenTheSeriesIsAskedFor(Series series, DateOnly? from, DateOnly? to)
        {
            using var scope = harness.NewScope();
            var history = scope.ServiceProvider.GetRequiredService<IOverTimeHistory>();
            var unit = UnitId.ForTeam(leafUnit);
            var start = from?.ToDateTime(TimeOnly.MinValue);
            var end = to?.ToDateTime(TimeOnly.MinValue);

            return series == Series.Percentiles
                ? Recorded(history.Percentiles(unit, MetricType.CycleTime, Horizon, start, end), snapshot => snapshot.RecordedAt)
                : Recorded(history.ProcessBehavior(unit, ProcessBehaviorMetricType.Throughput, start, end), snapshot => snapshot.RecordedAt);
        }

        private static IReadOnlyList<DateOnly> Recorded<TSnapshot>(OverTimeAnswer<IReadOnlyList<TSnapshot>> answer, Func<TSnapshot, DateOnly> dayOf)
            => answer.Match(
                refusal => throw new AssertionException($"The window was refused: {refusal}."),
                () => throw new AssertionException("The unit was not found."),
                snapshots => (IReadOnlyList<DateOnly>)[.. snapshots.Select(dayOf)]);
    }
}
