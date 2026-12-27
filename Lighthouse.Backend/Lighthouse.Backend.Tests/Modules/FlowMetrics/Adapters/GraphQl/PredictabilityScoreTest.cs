using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl;
using Lighthouse.Backend.Tests.TestDoubles;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Adapters.GraphQl
{
    public class PredictabilityScoreTest
    {
        private static readonly int[] SmallestFirst = [2, 5, 9];

        [Test]
        public void How_often_each_number_came_out_is_listed_from_the_smallest_number_up()
        {
            var score = PredictabilityScore.Of(new ForecastPredictabilityScore(new HowManyForecast(new Dictionary<int, int> { [5] = 1, [2] = 3, [9] = 2 }, 30, TestToday.FrozenNow.UtcDateTime)));

            Assert.That(score.Results.Select(result => result.Value), Is.EqualTo(SmallestFirst));
        }
    }
}
