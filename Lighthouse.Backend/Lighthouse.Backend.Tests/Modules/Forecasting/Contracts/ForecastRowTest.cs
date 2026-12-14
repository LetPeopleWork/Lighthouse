using Lighthouse.Backend.Modules.Forecasting.Contracts;

namespace Lighthouse.Backend.Tests.Modules.Forecasting.Contracts
{
    public class ForecastRowTest
    {
        [Test]
        public void Rows_of_the_same_Team_and_runs_for_different_items_are_different_rows()
        {
            var runs = new Dictionary<int, int> { [10] = 1 };

            Assert.That(new ForecastRow(1, 1, runs), Is.Not.EqualTo(new ForecastRow(2, 1, runs)));
        }
    }
}
