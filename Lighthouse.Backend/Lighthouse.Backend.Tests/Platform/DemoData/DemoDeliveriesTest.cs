using System.Text.Json;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Platform.DemoData;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestDoubles;
using Moq;

namespace Lighthouse.Backend.Tests.Platform.DemoData
{
    public class DemoDeliveriesTest
    {
        private static readonly DateTimeOffset Now = new(2026, 3, 10, 12, 0, 0, TimeSpan.Zero);

        [TestCase("2026-02-24", "2026-03-17", 60, 0, 60, 40d, "50:03-10 70:03-17 85:03-24 95:04-07",
            "DEMO-FEAT-1 Crew Life Support 0% done, 65% likely, 20 items, own size",
            "DEMO-FEAT-2 Orbital Docking 0% done, 45% likely, 10 items, own size",
            "DEMO-FEAT-3 Heat Shield Testing 0% done, 50% likely, 30 items, default size")]
        [TestCase("2026-03-02", "2026-03-17", 94, 18, 76, 64d, "50:03-10 70:03-14 85:03-18 95:03-26",
            "DEMO-FEAT-1 Crew Life Support 55.7% done, 80% likely, 41 items, own size",
            "DEMO-FEAT-2 Orbital Docking 21.4% done, 30% likely, 23 items, own size",
            "DEMO-FEAT-3 Heat Shield Testing 25.7% done, 50% likely, 30 items, default size")]
        [TestCase("2026-03-03", "2026-03-24", 96, 21, 75, 68d, "50:03-10 70:03-13 85:03-17 95:03-24",
            "DEMO-FEAT-1 Crew Life Support 65% done, 82.5% likely, 42 items, own size",
            "DEMO-FEAT-2 Orbital Docking 25% done, 27.5% likely, 24 items, own size",
            "DEMO-FEAT-3 Heat Shield Testing 30% done, 50% likely, 30 items, default size")]
        [TestCase("2026-03-05", "2026-03-24", 86, 27, 59, 76d, "50:03-10 70:03-12 85:03-15 95:03-20",
            "DEMO-FEAT-1 Crew Life Support 83.6% done, 87.5% likely, 43 items, own size",
            "DEMO-FEAT-2 Orbital Docking 32.1% done, 22.5% likely, 25 items, own size",
            "DEMO-FEAT-3 Heat Shield Testing 38.6% done, 50% likely, 18 items, own size")]
        [TestCase("2026-03-10", "2026-03-24", 102, 37, 65, 95d, "50:03-10 70:03-10 85:03-11 95:03-12",
            "DEMO-FEAT-1 Crew Life Support 100% done, 100% likely, 51 items, own size",
            "DEMO-FEAT-2 Orbital Docking 50% done, 10% likely, 33 items, own size",
            "DEMO-FEAT-3 Heat Shield Testing 60% done, 50% likely, 18 items, own size")]
        public async Task The_stored_history_of_the_demo_delivery_tells_each_day_of_the_past_two_weeks(
            string day, string targetDate, int totalWork, int doneWork, int remainingWork, double likelihood, string forecastDates,
            string firstFeature, string secondFeature, string thirdFeature)
        {
            var history = await TheHistoryStoredForTheDemoDelivery();

            var snapshot = history[DateOnly.Parse(day, System.Globalization.CultureInfo.InvariantCulture)];

            using (Assert.EnterMultipleScope())
            {
                Assert.That(snapshot.TargetDateAtSnapshot?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), Is.EqualTo(targetDate));
                Assert.That(snapshot.TotalWork, Is.EqualTo(totalWork));
                Assert.That(snapshot.DoneWork, Is.EqualTo(doneWork));
                Assert.That(snapshot.RemainingWork, Is.EqualTo(remainingWork));
                Assert.That(snapshot.LikelihoodPercentage, Is.EqualTo(likelihood));
                Assert.That(ForecastDatesOf(snapshot), Is.EqualTo(forecastDates));
                Assert.That(FeaturesOf(snapshot), Is.EqualTo(new[] { firstFeature, secondFeature, thirdFeature }));
            }
        }

        private static async Task<IReadOnlyDictionary<DateOnly, DeliveryMetricSnapshot>> TheHistoryStoredForTheDemoDelivery()
        {
            var written = new Dictionary<DateOnly, DeliveryMetricSnapshot>();
            var stored = new Dictionary<DateOnly, DeliveryMetricSnapshot>();
            var snapshots = new Mock<IDeliveryMetricSnapshotRepository>();
            snapshots.Setup(x => x.GetOrCreateForDay(It.IsAny<int>(), It.IsAny<DateOnly>()))
                .Returns((int deliveryId, DateOnly day) => written[day] = new DeliveryMetricSnapshot { DeliveryId = deliveryId, RecordedDay = day });
            snapshots.Setup(x => x.Save()).Callback(() => stored = new(written));
            var subject = new DemoDeliveries(Mock.Of<IDeliveryRepository>(), snapshots.Object, new FakeLighthouseClock(Now));

            await subject.SeedDemoDeliveryWithBurnup(new Dictionary<string, Portfolio> { ["Project Apollo"] = new Portfolio { Id = 7, Name = "Project Apollo" } });

            return stored;
        }

        private static string ForecastDatesOf(DeliveryMetricSnapshot snapshot)
        {
            using var distribution = JsonDocument.Parse(snapshot.WhenDistributionJson!);

            return string.Join(' ', distribution.RootElement.EnumerateArray()
                .Select(entry => string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{entry.GetProperty("Probability").GetDouble()}:{entry.GetProperty("ExpectedDate").GetDateTime():MM-dd}")));
        }

        private static string[] FeaturesOf(DeliveryMetricSnapshot snapshot)
        {
            using var features = JsonDocument.Parse(snapshot.FeatureBreakdownJson!);

            return features.RootElement.EnumerateArray()
                .Select(feature => string.Create(System.Globalization.CultureInfo.InvariantCulture,
                    $"{feature.GetProperty("ReferenceId").GetString()} {feature.GetProperty("Name").GetString()} {feature.GetProperty("Completion").GetDouble()}% done, {feature.GetProperty("Likelihood").GetDouble()}% likely, {feature.GetProperty("TotalItems").GetInt32()} items, {(feature.GetProperty("IsUsingDefaultSize").GetBoolean() ? "default" : "own")} size"))
                .ToArray();
        }
    }
}
