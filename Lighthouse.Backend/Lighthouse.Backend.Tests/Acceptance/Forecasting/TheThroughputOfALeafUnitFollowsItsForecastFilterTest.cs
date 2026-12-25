using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.OptionalFeatures;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.Forecasting
{
    /// <summary>
    /// A leaf unit's forecast filter leaves out Bugs. Its throughput chart and its process behaviour chart show the
    /// filtered numbers only to a reader who asks for them on an instance that may use premium features.
    /// </summary>
    [TestFixture]
    public class TheThroughputOfALeafUnitFollowsItsForecastFilterTest
    {
        private const string BugsAreLeftOut = """{"Version":1,"Conditions":[{"FieldKey":"workitem.type","Operator":"equals","Value":"Bug"}]}""";

        private static readonly DateTime Start = new(2026, 7, 1, 0, 0, 0, DateTimeKind.Utc);

        private static readonly DateTime End = new(2026, 7, 10, 0, 0, 0, DateTimeKind.Utc);

        private static readonly DateTime BaselineStart = new(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc);

        private static readonly DateTime BaselineEnd = new(2026, 6, 30, 0, 0, 0, DateTimeKind.Utc);

        private ServicePortHarness harness = null!;

        private bool premium;

        private int leafUnit;

        private int closedItems;

        [SetUp]
        public void SetUp()
        {
            premium = true;
            closedItems = 0;
            harness = new ServicePortHarness(Register);
        }

        [TearDown]
        public void TearDown() => harness.Dispose();

        [TestCase(true, "filtered", new[] { 0, 0, 0, 1, 0, 0, 0, 0, 2, 0 })]
        [TestCase(true, "raw", new[] { 0, 0, 0, 1, 0, 1, 0, 1, 2, 0 })]
        [TestCase(true, null, new[] { 0, 0, 0, 1, 0, 1, 0, 1, 2, 0 })]
        [TestCase(false, "filtered", new[] { 0, 0, 0, 1, 0, 1, 0, 1, 2, 0 })]
        public void Both_throughput_charts_leave_out_items_only_when_asked_for_the_filtered_view_on_a_premium_instance(bool mayUsePremium, string? view, int[] perDay)
        {
            premium = mayUsePremium;
            GivenALeafUnitThatFinished((new(2026, 7, 4), "Story", 1), (new(2026, 7, 6), "Bug", 1), (new(2026, 7, 8), "Bug", 1), (new(2026, 7, 9), "Story", 2));

            var (throughput, chart) = WhenAReaderLooks(ThroughputView.Named(view));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(throughput.ItemsPerDay.Select(day => day.Count), Is.EqualTo(perDay), "throughput chart");
                Assert.That(throughput.Total, Is.EqualTo(perDay.Sum()), "total of the throughput chart");
                Assert.That(chart.DataPoints.Select(point => (int)point.YValue), Is.EqualTo(perDay), "process behaviour chart");
            }
        }

        [TestCase(null, 15, 20, 10)]
        [TestCase("filtered", 10, 15, 5)]
        public void The_limit_lines_are_calculated_from_the_baseline_of_the_view_shown(string? view, int average, int upperLimit, int lowerLimit)
        {
            var baseline = Enumerable.Range(0, 30).SelectMany(day => new (DateOnly, string, int)[]
            {
                (new DateOnly(2026, 6, 1).AddDays(day), "Story", day % 2 == 0 ? 9 : 11),
                (new DateOnly(2026, 6, 1).AddDays(day), "Bug", 5),
            });
            GivenALeafUnitThatFinished([.. baseline]);

            var (_, chart) = WhenAReaderLooks(ThroughputView.Named(view));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(chart.Average, Is.EqualTo(average));
                Assert.That(chart.UpperNaturalProcessLimit, Is.EqualTo(upperLimit));
                Assert.That(chart.LowerNaturalProcessLimit, Is.EqualTo(lowerLimit));
            }
        }

        [Test]
        public void A_leaf_unit_asked_to_skip_its_forecast_filter_counts_every_item()
        {
            GivenALeafUnitThatFinished((new(2026, 7, 4), "Story", 3), (new(2026, 7, 6), "Bug", 2));

            using var scope = harness.NewScope();
            var throughput = scope.ServiceProvider.GetRequiredService<ITeamMetricsService>()
                .GetThroughputForTeam(TheLeafUnit(scope), Start, End, ThroughputFilterMode.SkipFilter);

            Assert.That(throughput.Total, Is.EqualTo(5));
        }

        private void GivenALeafUnitThatFinished(params (DateOnly Day, string Type, int Items)[] finished)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var unit = new Team
            {
                Name = "Leaf unit",
                StoredOn = new WorkTrackingSystemConnection { Name = "Connection", WorkTrackingSystem = WorkTrackingSystems.Jira },
                ForecastFilterRuleSetJson = BugsAreLeftOut,
                ProcessBehaviourChartBaselineStartDate = BaselineStart,
                ProcessBehaviourChartBaselineEndDate = BaselineEnd,
                DoneItemsCutoffDays = 0,
            };

            foreach (var (day, type, items) in finished)
            {
                for (var item = 0; item < items; item++)
                {
                    context.WorkItems.Add(AFinishedItem(unit, type, day.ToDateTime(new TimeOnly(12, 0), DateTimeKind.Utc)));
                }
            }

            context.SaveChanges();
            leafUnit = unit.Id;
        }

        private WorkItem AFinishedItem(Team unit, string type, DateTime closed)
        {
            var reference = $"ITEM-{++closedItems}";
            return new WorkItem
            {
                Team = unit,
                ReferenceId = reference,
                Name = reference,
                Type = type,
                State = "Done",
                StateCategory = StateCategories.Done,
                CreatedDate = closed.AddDays(-5),
                StartedDate = closed.AddDays(-3),
                ClosedDate = closed,
                Order = reference,
            };
        }

        private (Throughput Throughput, ProcessBehaviourChart Chart) WhenAReaderLooks(ThroughputView view)
        {
            using var scope = harness.NewScope();
            var charts = scope.ServiceProvider.GetRequiredService<IThroughputViewQuery>();
            var unit = TheLeafUnit(scope);

            return (charts.Throughput(unit, Start, End, view), charts.ProcessBehaviour(unit, Start, End, view));
        }

        private Team TheLeafUnit(IServiceScope scope)
            => scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Teams.Single(unit => unit.Id == leafUnit);

        private void Register(IServiceCollection services)
        {
            var licence = new Mock<ILicenseService>();
            licence.Setup(service => service.CanUsePremiumFeatures()).Returns(() => premium);

            services.AddSingleton<ILighthouseClock>(new FakeLighthouseClock(new DateTimeOffset(2026, 7, 31, 8, 0, 0, TimeSpan.Zero), TimeZoneInfo.Utc));
            services.AddSingleton(PortDoubles.SettingsAsSeeded());
            services.AddScoped(_ => licence.Object);
            services.AddScoped<IFeatureRepository, FeatureRepository>();
            services.AddScoped<IFeatureOrdering, FeatureOrdering>();
            services.AddScoped<IFeatureOrderingPolicyProvider, FeatureOrderingPolicyProvider>();
            services.AddScoped<IOptionalFeatureReader, OptionalFeatureReader>();
            services.AddScoped<IOptionalFeatureStore, OptionalFeatureStore>();
            services.AddSingleton<IDomainEventDispatcher, DomainEventDispatcher>();
            services.AddMetricsServices();
            services.AddScoped<IThroughputViewQuery, ThroughputViewQuery>();
        }
    }
}
