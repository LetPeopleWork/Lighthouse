using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Application;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application
{
    [TestFixture]
    public class SleRiskTest
    {
        private UnitWorld world = null!;

        [SetUp]
        public void GiveTheLeafUnitItsItems()
        {
            world = new UnitWorld();
            world.LeafUnit.ServiceLevelExpectationRange = 10;
            world.LeafUnit.ThroughputHistory = 30;

            Finished(1, At(3, 10), At(3, 11));
            Finished(2, At(3, 5), At(3, 8));
            Finished(3, At(3, 1), At(3, 12));
            Finished(4, At(2, 20), At(3, 6));
            Finished(5, At(1, 1), At(2, 10));
            world.AddWorkItem(11, At(3, 17), [("Build", At(3, 18))]);
            world.AddWorkItem(12, At(3, 9), [("Build", At(3, 10))]);
            var notStarted = world.AddWorkItem(13, null, [("Build", At(3, 19))]);
            notStarted.StartedDate = null;
        }

        [TearDown]
        public void Forget() => world.Dispose();

        [Test]
        public void Each_started_item_in_progress_gets_its_risk_from_what_the_unit_finished_in_its_forecast_window()
        {
            Assert.That(Risks(), Is.EqualTo("ITEM-11 67% of 3, 2 missed; ITEM-12 100% of 2, - missed"));
        }

        [Test]
        public void A_unit_without_a_target_has_no_risks([Values(0, -1)] int target)
        {
            world.LeafUnit.ServiceLevelExpectationRange = target;

            Assert.That(Risks(), Is.Empty);
        }

        [Test]
        public void A_change_of_the_target_is_not_answered_from_what_was_remembered()
        {
            var forTenDays = Risks();
            world.LeafUnit.ServiceLevelExpectationRange = 14;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(forTenDays, Is.EqualTo("ITEM-11 67% of 3, 2 missed; ITEM-12 100% of 2, - missed"));
                Assert.That(Risks(), Is.EqualTo("ITEM-11 33% of 3, 1 missed; ITEM-12 50% of 2, 1 missed"));
            }
        }

        [Test]
        public void A_change_of_the_forecast_window_is_answered_from_the_new_window()
        {
            var rolling = Risks();
            world.LeafUnit.UseFixedDatesForThroughput = true;
            world.LeafUnit.ThroughputHistoryStartDate = At(3, 1);
            world.LeafUnit.ThroughputHistoryEndDate = At(3, 11);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(rolling, Is.EqualTo("ITEM-11 67% of 3, 2 missed; ITEM-12 100% of 2, - missed"));
                Assert.That(Risks(), Is.EqualTo("ITEM-11 50% of 2, 1 missed; ITEM-12 100% of 1, - missed"));
            }
        }

        [Test]
        public void The_next_day_is_not_answered_from_what_was_remembered_even_when_the_window_stands_still()
        {
            world.LeafUnit.UseFixedDatesForThroughput = true;
            world.LeafUnit.ThroughputHistoryStartDate = At(2, 19);
            world.LeafUnit.ThroughputHistoryEndDate = At(3, 20);
            var today = Risks();

            world.Clock.SetInstant(new DateTimeOffset(At(3, 22)));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(today, Is.EqualTo("ITEM-11 67% of 3, 2 missed; ITEM-12 100% of 2, - missed"));
                Assert.That(Risks(), Is.EqualTo("ITEM-11 100% of 2, 2 missed; ITEM-12 100% of 1, - missed"));
            }
        }

        [Test]
        public void The_risks_are_remembered_until_the_unit_is_dropped()
        {
            var before = Risks();

            world.AddWorkItem(14, At(3, 17), [("Build", At(3, 18))]);
            var remembered = Risks();
            world.Drop(world.LeafUnit);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(before, Is.EqualTo("ITEM-11 67% of 3, 2 missed; ITEM-12 100% of 2, - missed"));
                Assert.That(remembered, Is.EqualTo(before));
                Assert.That(Risks(), Is.EqualTo("ITEM-11 67% of 3, 2 missed; ITEM-12 100% of 2, - missed; ITEM-14 67% of 3, 2 missed"));
            }
        }

        private static DateTime At(int month, int day) => UnitWorld.At(month, day);

        private void Finished(int id, DateTime started, DateTime closed)
            => world.AddWorkItem(id, started, [("Build", started), ("Closed", closed)]);

        private string Risks() => string.Join("; ", world.Get<ISleRisk>().Of(world.LeafUnit).OrderBy(risk => risk.ReferenceId).Select(Written));

        private static string Written(SleRiskDto risk)
            => $"{risk.ReferenceId} {risk.Risk}% of {risk.FinishedItemsStillOpenAtThisAge}, {risk.FinishedItemsThatWentOnToMiss?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "-"} missed";
    }
}
