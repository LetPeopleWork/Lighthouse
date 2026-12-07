using System.Text.Json;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Tests.API.DTO
{
    // Two features on two separate teams, each 90 % likely by the delivery date. Each feature on its own
    // answers 90 %; the joint across every (team, feature) row is .90 x .90 = .81, and the delivery row
    // the deliveries route returns carries the joint.
    [TestFixture]
    public class DeliveryJointRollupDtoTest
    {
        private static readonly Team TeamAlpha = new() { Id = 1, Name = "Team Alpha" };
        private static readonly Team TeamBeta = new() { Id = 2, Name = "Team Beta" };

        private const int TargetDays = 10;
        private const int TailDays = 20;

        private static readonly BlackoutPeriod[] NoBlackoutPeriods = [];

        private static readonly JsonSerializerOptions WireOptions = new(JsonSerializerDefaults.Web);

        // Every key the deliveries payload carries. The CLI and the MCP server read this payload by
        // name, so a key silently appearing or vanishing breaks them somewhere nobody is looking -
        // which is why the whole set is written out here and compared exactly. Growing it is a
        // deliberate act; a diff to this list is the moment to ask whether those clients were told.
        private static readonly string[] ExpectedDeliveryPayloadKeys =
        [
            "id", "name", "date", "portfolioId", "likelihoodPercentage", "teamsWithoutForecast",
            "completionDates", "progress", "remainingWork", "totalWork", "features",
            "featureLikelihoods", "hasSufficientData", "metricSnapshotCount", "selectionMode",
            "rules", "mode", "concurrencyToken",
            "sourceKey", "sourceReference", "sourceLastSyncedOn", "sourceUnavailableReason",
            "publishForecastToSource", "lastPublishRefusedOn", "lastPublishRefusalReason", "isOverdue",
        ];

        private static DateTime TodayAtMidnight => TestToday.Ambient.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        [Test]
        public void TwoFeaturesOnSeparateTeams_LikelihoodIsTheJointAcrossEveryFeature()
        {
            var dto = DeliveryRowOfTwoSingleTeamFeatures();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    dto.FeatureLikelihoods.Select(feature => feature.LikelihoodPercentage),
                    Has.All.EqualTo(90).Within(0.01),
                    "each feature on its own");
                Assert.That(dto.LikelihoodPercentage, Is.EqualTo(81).Within(0.01), "joint across both features");
            }
        }

        [Test]
        public void TwoFeaturesOnSeparateTeams_PercentileDatesComeFromTheJointHistogram()
        {
            // The percentile chips move outward too, not only the badge. The joint 85th percentile falls
            // past the target day onto the tail, while each feature's own 85th is still the target day.
            var dto = DeliveryRowOfTwoSingleTeamFeatures();

            var eightyFifth = dto.CompletionDates.Single(forecast => forecast.Probability == 85);

            Assert.That(eightyFifth.ExpectedDate, Is.EqualTo(TodayAtMidnight.AddDays(TailDays)));
        }

        [Test]
        public void JointRollup_LeavesTheDeliveryPayloadShapeUnchanged()
        {
            // LikelihoodPercentage and CompletionDates carry different values on the SAME wire shape,
            // which is what keeps the CLI and MCP clients working.
            var dto = DeliveryRowOfTwoSingleTeamFeatures();

            using var payload = JsonDocument.Parse(JsonSerializer.Serialize(dto, WireOptions));
            var keys = payload.RootElement.EnumerateObject().Select(property => property.Name).ToList();

            Assert.That(keys, Is.EquivalentTo(ExpectedDeliveryPayloadKeys));
        }

        private static DeliveryWithLikelihoodDto DeliveryRowOfTwoSingleTeamFeatures()
        {
            var checkout = FeatureForecastedBy(1, TeamAlpha, "Checkout");
            var reporting = FeatureForecastedBy(2, TeamBeta, "Reporting");

            var delivery = new Delivery { Id = 1, Name = "Q3 Launch", Date = TodayAtMidnight.AddDays(TargetDays) };
            delivery.ReplaceFeatures([checkout, reporting]);

            return DeliveryWithLikelihoodDto.FromDelivery(delivery, ForecastsArrangedForTheFeatures.OfEach(delivery.Features), TestToday.Ambient, NoBlackoutPeriods, UnitNames.Of([TeamAlpha, TeamBeta]));
        }

        private static Feature FeatureForecastedBy(int id, Team team, string name)
        {
            var feature = new Feature([(team, 3, 3)]) { Id = id, Name = name };

            var simulation = new SimulationResult();
            simulation.SimulationResults[TargetDays] = 9000;
            simulation.SimulationResults[TailDays] = 1000;

            ForecastsArrangedForTheFeatures.Of(feature).ReplaceCompletion([new WhenForecast(simulation, TestToday.FrozenNow.UtcDateTime) { TeamId = team.Id, HasSufficientData = true }]);

            return feature;
        }
    }
}
