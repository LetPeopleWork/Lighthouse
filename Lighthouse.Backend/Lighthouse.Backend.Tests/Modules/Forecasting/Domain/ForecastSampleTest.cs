using Lighthouse.Backend.Modules.Forecasting.Domain;

namespace Lighthouse.Backend.Tests.Modules.Forecasting.Domain
{
    [TestFixture]
    public class ForecastSampleTest
    {
        private static readonly int[] TwoBusyDaysAroundAQuietOne = [3, 0, 2];

        [Test]
        public void ASample_CountsTheDaysAndItemsItIsMadeFrom()
        {
            var sample = new ForecastSample(TwoBusyDaysAroundAQuietOne);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(sample.Days, Is.EqualTo(3));
                Assert.That(sample.DaysWithItems, Is.EqualTo(2));
                Assert.That(sample.Total, Is.EqualTo(5));
                Assert.That(Enumerable.Range(0, sample.Days).Select(sample.CountOnDay), Is.EqualTo(TwoBusyDaysAroundAQuietOne));
            }
        }

        [Test]
        public void ASample_IsNotChangedThroughTheListItWasMadeFrom()
        {
            List<int> counts = [.. TwoBusyDaysAroundAQuietOne];
            var sample = new ForecastSample(counts);

            counts.Clear();

            Assert.That(sample.Total, Is.EqualTo(5));
        }
    }
}
