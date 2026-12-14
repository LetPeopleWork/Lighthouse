using Lighthouse.Backend.Modules.Forecasting.Contracts;

namespace Lighthouse.Backend.Tests.Modules.Forecasting.Contracts
{
    public class CompletionOutlookTest
    {
        [Test]
        public void A_forecast_without_rows_is_refused_and_points_to_the_other_two_outlooks()
        {
            var refusal = Assert.Throws<ArgumentException>(() => CompletionOutlook.Forecast([]));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusal.ParamName, Is.EqualTo("rows"));
                Assert.That(refusal.Message, Does.Contain("an outlook without rows would read as finished"));
                Assert.That(refusal.Message, Does.Contain("Use CompletionOutlook.NothingLeft when no Team has work left"));
            }
        }

        [Test]
        public void An_outlook_without_a_forecast_and_without_a_reason_is_refused()
        {
            var refusal = Assert.Throws<ArgumentException>(() => CompletionOutlook.NoForecast([]));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusal.ParamName, Is.EqualTo("reasons"));
                Assert.That(refusal.Message, Does.Contain("so the reader can be told why there is no date"));
                Assert.That(refusal.Message, Does.Contain("Name the Team without a forecast"));
            }
        }

        [Test]
        public void Forecasts_of_different_rows_are_different_outlooks()
        {
            var first = CompletionOutlook.Forecast([new ForecastRow(1, 1, new Dictionary<int, int> { [10] = 1 })]);
            var second = CompletionOutlook.Forecast([new ForecastRow(2, 1, new Dictionary<int, int> { [10] = 1 })]);

            Assert.That(first, Is.Not.EqualTo(second));
        }

        [Test]
        public void Outlooks_without_a_forecast_for_different_reasons_are_different_outlooks()
        {
            var first = CompletionOutlook.NoForecast([new NoForecastReason.TeamHasNoForecast(1)]);
            var second = CompletionOutlook.NoForecast([new NoForecastReason.TeamHasNoForecast(2)]);

            Assert.That(first, Is.Not.EqualTo(second));
        }
    }
}
