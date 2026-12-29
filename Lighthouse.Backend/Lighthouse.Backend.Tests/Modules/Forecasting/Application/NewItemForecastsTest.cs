using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Tests.TestDoubles;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.Forecasting.Application
{
    /// <summary>It is half past midnight on 16 January 2026 in Zurich, and still the 15th in UTC.</summary>
    [TestFixture]
    public class NewItemForecastsTest
    {
        private static readonly DateOnly Today = new(2026, 1, 16);

        [TestCase(30)]
        [TestCase(0)]
        [TestCase(-3)]
        public void The_counts_say_so_many_or_fewer_by_a_day_counted_from_the_day_of_the_instance(int daysToTarget)
        {
            var leafUnit = new Team { Id = 7, Name = "Payments" };
            string[] itemTypes = ["Bug", "Task"];
            var simulation = new Mock<IHowManySimulation>();
            simulation
                .Setup(howMany => howMany.PredictWorkItemCreation(
                    leafUnit,
                    itemTypes,
                    new DateTime(2025, 12, 1, 0, 0, 0, DateTimeKind.Utc),
                    new DateTime(2025, 12, 31, 0, 0, 0, DateTimeKind.Utc),
                    daysToTarget))
                .Returns(new HowManyForecast(new Dictionary<int, int> { [1] = 50, [4] = 20, [6] = 15, [8] = 10, [9] = 5 }, daysToTarget, DateTime.UnixEpoch));
            var clock = new FakeLighthouseClock(new DateTimeOffset(2026, 1, 15, 23, 30, 0, TimeSpan.Zero), TimeZoneInfo.FindSystemTimeZoneById("Europe/Zurich"));

            var itemCounts = new NewItemForecasts(simulation.Object, clock)
                .Of(leafUnit, new DateOnly(2025, 12, 1), new DateOnly(2025, 12, 31), Today.AddDays(daysToTarget), itemTypes);

            Assert.That(
                string.Join(", ", itemCounts.Select(itemCount => $"{itemCount.Percentile}: {itemCount.Count}")),
                Is.EqualTo("95: 9, 85: 8, 70: 6, 50: 4"));
        }
    }
}
