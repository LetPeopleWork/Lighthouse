using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Application;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application
{
    [TestFixture]
    public class LeafUnitThroughputMetricsTest
    {
        private UnitWorld world = null!;

        [SetUp]
        public void GiveTheLeafUnitItsItems()
        {
            world = new UnitWorld();
            world.BaselineFromFebruary(world.LeafUnit);

            Finished(1, "Story", At(2, 16));
            Finished(2, "Bug", At(2, 17));
            Finished(3, "Story", At(2, 23));
            Finished(4, "Story", At(3, 2));
            Finished(5, "Bug", At(3, 3));
            Finished(6, "Story", At(3, 6));
            Finished(7, "Story", At(3, 10, 23, 30));
            Finished(8, "Bug", At(3, 12));
            Finished(9, "Story", At(3, 14));
        }

        [TearDown]
        public void Forget() => world.Dispose();

        private ILeafUnitThroughputMetrics Metrics => world.Get<ILeafUnitThroughputMetrics>();

        [TestCase(false, ThroughputFilterMode.RespectTeamSetting, 0.5, 0.2)]
        [TestCase(false, ThroughputFilterMode.ApplyFilter, 0.3, 0.1)]
        [TestCase(false, ThroughputFilterMode.SkipFilter, 0.5, 0.2)]
        [TestCase(true, ThroughputFilterMode.RespectTeamSetting, 0.3, 0.1)]
        [TestCase(true, ThroughputFilterMode.ApplyFilter, 0.3, 0.1)]
        [TestCase(true, ThroughputFilterMode.SkipFilter, 0.5, 0.2)]
        public void The_predictability_score_leaves_out_blackout_days_and_filters_as_the_mode_says(bool filterIsOn, ThroughputFilterMode mode, double inMarch, double inFirstDays)
        {
            world.Filter.IsOn = filterIsOn;

            var march = Metrics.PredictabilityScore(world.LeafUnit, At(3, 1), At(3, 15), mode);
            var firstDays = Metrics.PredictabilityScore(world.LeafUnit, At(3, 1), At(3, 6), mode);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(march.PredictabilityScore, Is.EqualTo(inMarch).Within(0.001));
                Assert.That(firstDays.PredictabilityScore, Is.EqualTo(inFirstDays).Within(0.001));
            }
        }

        [Test]
        public void A_unit_with_a_filter_answers_a_score_for_each_mode_from_the_same_memory()
        {
            world.Filter.IsOn = true;

            var respecting = Metrics.PredictabilityScore(world.LeafUnit, At(3, 1), At(3, 15), ThroughputFilterMode.RespectTeamSetting);
            var skipping = Metrics.PredictabilityScore(world.LeafUnit, At(3, 1), At(3, 15), ThroughputFilterMode.SkipFilter);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(respecting.PredictabilityScore, Is.EqualTo(0.3).Within(0.001));
                Assert.That(skipping.PredictabilityScore, Is.EqualTo(0.5).Within(0.001));
            }
        }

        [Test]
        public void The_throughput_chart_of_each_mode_and_period_counts_what_that_mode_keeps()
        {
            world.Filter.IsOn = true;

            var respecting = Chart(At(3, 1), At(3, 12), ThroughputFilterMode.RespectTeamSetting);
            var skipping = Chart(At(3, 1), At(3, 12), ThroughputFilterMode.SkipFilter);
            var shorter = Chart(At(3, 1), At(3, 6), ThroughputFilterMode.SkipFilter);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Written(respecting), Is.EqualTo("0 1 0 0 0 1 0 0 0 0 1 0"));
                Assert.That(Written(skipping), Is.EqualTo("0 1 1 0 0 1 0 0 0 0 1 1"));
                Assert.That(Written(shorter), Is.EqualTo("0 1 1 0 0 1"));
            }
        }

        [Test]
        public void The_throughput_chart_judges_the_baseline_as_of_the_day_asked_for()
        {
            var today = Chart(At(3, 1), At(3, 15), ThroughputFilterMode.SkipFilter);
            var beforeTheBaselineEnded = Metrics.ProcessBehaviour(world.LeafUnit, At(3, 1), At(3, 15), ThroughputFilterMode.SkipFilter, new DateOnly(2026, 2, 20));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(today.Status, Is.EqualTo(BaselineStatus.Ready));
                Assert.That(today.DataPoints, Has.Length.EqualTo(15));
                Assert.That(beforeTheBaselineEnded.Status, Is.EqualTo(BaselineStatus.BaselineInvalid));
            }
        }

        private static DateTime At(int month, int day, int hour = 9, int minute = 0) => UnitWorld.At(month, day, hour, minute);

        private static string Written(ProcessBehaviourChart chart) => string.Join(' ', chart.DataPoints.Select(point => point.YValue));

        private ProcessBehaviourChart Chart(DateTime first, DateTime last, ThroughputFilterMode mode)
            => Metrics.ProcessBehaviour(world.LeafUnit, first, last, mode);

        private void Finished(int id, string type, DateTime closed)
            => world.AddWorkItem(id, At(2, 1), [("Build", At(2, 2)), ("Closed", closed)], type: type);
    }
}
