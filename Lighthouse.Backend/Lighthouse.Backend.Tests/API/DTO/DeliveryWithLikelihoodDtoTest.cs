using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Models.WorkItemRules;
using Lighthouse.Backend.Tests.Modules.Promises.Application;
using Lighthouse.Backend.Tests.TestHelpers;

namespace Lighthouse.Backend.Tests.API.DTO
{
    public class DeliveryWithLikelihoodDtoTest
    {
        private readonly List<Team> teamsOfTheTest = [];

        [SetUp]
        public void ForgetTheTeamsOfThePreviousTest() => teamsOfTheTest.Clear();

        private static readonly BlackoutPeriod[] NoBlackoutPeriods = [];

        private static readonly string[] TheRuleValue = ["Q1"];

        [Test]
        public void Should_Calculate_Likelihood_Based_On_Feature_Forecasts()
        {
            // Arrange
            var deliveryDate = TestToday.FrozenNow.UtcDateTime.AddDays(30);

            // Create a forecast that shows 75% likelihood to complete within 30 days
            var simulationResult = new Dictionary<int, int>
            {
                { 10, 25 }, // 25 simulations completed in 10 days 
                { 20, 25 }, // 25 simulations completed in 20 days
                { 30, 25 }, // 25 simulations completed in 30 days (total: 75 out of 100 = 75%)
                { 40, 25 }  // 25 simulations completed in 40 days
            };
            var forecast = new WhenForecast();
            forecast.GetType()
                .GetMethod("SetSimulationResult", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?
                .Invoke(forecast, [simulationResult]);

            // The rollup starts from each Feature's work per Team and looks up that Team's forecast, so
            // the work and the forecast row have to name the same Team or the Delivery cannot be forecast.
            var team = new Team { Id = 1, Name = "Team" };
            teamsOfTheTest.Add(team);
            forecast.TeamId = team.Id;

            var feature = new Feature { Id = 1 };
            ForecastsArrangedForTheFeatures.CompletionRowsOf(feature).Add(forecast);
            feature.FeatureWork.Add(new FeatureWork { TeamId = team.Id, RemainingWorkItems = 12 });

            var delivery = new Delivery
            {
                Id = 1,
                Name = "Q1 Release",
                Date = deliveryDate
            };
            delivery.Hold([feature]);

            // Act
            var deliveryDto = DeliveryWithLikelihoodDto.FromDelivery(ContentsOfADelivery.Of(delivery), TestToday.Ambient, NoBlackoutPeriods, NamesOfTheTeams.Of(teamsOfTheTest));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(deliveryDto.LikelihoodPercentage, Is.EqualTo(75.0));
                Assert.That(deliveryDto.Id, Is.EqualTo(1));
                Assert.That(deliveryDto.Name, Is.EqualTo("Q1 Release"));
                Assert.That(deliveryDto.Date, Is.EqualTo(deliveryDate));
                Assert.That(deliveryDto.CompletionDates, Is.Not.Null);
                Assert.That(deliveryDto.CompletionDates, Has.Count.EqualTo(3)); // Should have 70%, 85%, 95% forecasts
            }
        }

        [Test]
        public void An_item_above_the_Teams_shows_the_chance_of_its_blended_dates()
        {
            var contents = ADeliveryAboveTheItemsRightAboveTheTeams.WhoseItemHoldsNoWorkItemsOfItsOwn();

            var delivery = DeliveryWithLikelihoodDto.FromDelivery(contents, ADeliveryAboveTheItemsRightAboveTheTeams.Today, NoBlackoutPeriods, NamesOfTheTeams.Of([ADeliveryAboveTheItemsRightAboveTheTeams.Payments]));

            var item = delivery.FeatureLikelihoods.Single(feature => feature.FeatureId == ADeliveryAboveTheItemsRightAboveTheTeams.ItemAboveTheTeamsId);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    item.LikelihoodPercentage,
                    Is.EqualTo(ADeliveryAboveTheItemsRightAboveTheTeams.EvenChance),
                    $"The item above the Teams showed a {item.LikelihoodPercentage} % chance, but half the runs of the item below it finish after the Delivery date. " +
                    "Its chance must be blended from the items below it, as its dates are, not read from Work Items it does not have.");
                Assert.That(
                    item.LikelihoodPercentage,
                    Is.EqualTo(delivery.LikelihoodPercentage),
                    "The Delivery holds only this item, so the item's chance and the Delivery's chance read the same blended dates and must agree.");
            }
        }

        [Test]
        public void An_item_above_the_Teams_whose_blended_dates_end_before_the_Delivery_date_is_certain()
        {
            var item = ChanceOfTheItemAboveTheTeams(ADeliveryAboveTheItemsRightAboveTheTeams.WhoseBlendedDatesEndBeforeTheDeliveryDate());

            Assert.That(item, Is.EqualTo(100.0), "Every run of the item below finishes before the Delivery date, so the item is certain to be done by then.");
        }

        [Test]
        public void An_item_above_the_Teams_with_an_item_below_that_has_no_forecast_has_no_chance()
        {
            var item = ChanceOfTheItemAboveTheTeams(ADeliveryAboveTheItemsRightAboveTheTeams.WhoseItemHasTheOutlook(
                CompletionOutlook.NoForecast([new NoForecastReason.TeamHasNoForecast(ADeliveryAboveTheItemsRightAboveTheTeams.Payments.Id)])));

            Assert.That(
                item,
                Is.Null,
                $"The item showed a {item} % chance, but a Team below it has no forecast; its blended dates are unknown, so its chance must be unknown too, never 100 %.");
        }

        [Test]
        public void An_item_above_the_Teams_with_nothing_left_below_it_is_certain()
        {
            var item = ChanceOfTheItemAboveTheTeams(ADeliveryAboveTheItemsRightAboveTheTeams.WhoseItemHasTheOutlook(CompletionOutlook.NothingLeft));

            Assert.That(item, Is.EqualTo(100.0), "Nothing is left below the item, so it is done by any Delivery date.");
        }

        private static double? ChanceOfTheItemAboveTheTeams(Lighthouse.Backend.Modules.Promises.Application.DeliveryContents contents)
            => DeliveryWithLikelihoodDto.FromDelivery(contents, ADeliveryAboveTheItemsRightAboveTheTeams.Today, NoBlackoutPeriods, NamesOfTheTeams.Of([ADeliveryAboveTheItemsRightAboveTheTeams.Payments]))
                .FeatureLikelihoods.Single(feature => feature.FeatureId == ADeliveryAboveTheItemsRightAboveTheTeams.ItemAboveTheTeamsId).LikelihoodPercentage;

        [Test]
        public void Should_Return_Hundred_Likelihood_When_Its_Only_Feature_Is_Finished_Without_Work_Items()
        {
            // Arrange
            var deliveryDate = TestToday.FrozenNow.UtcDateTime.AddDays(30);

            var feature = new Feature { Id = 1, StateCategory = StateCategories.Done };

            var delivery = new Delivery
            {
                Id = 1,
                Name = "Q1 Release",
                Date = deliveryDate
            };
            delivery.Hold([feature]);

            // Act
            var deliveryDto = DeliveryWithLikelihoodDto.FromDelivery(ContentsOfADelivery.Of(delivery), TestToday.Ambient, NoBlackoutPeriods, NamesOfTheTeams.Of(teamsOfTheTest));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(deliveryDto.LikelihoodPercentage, Is.EqualTo(100.0));
            }
        }

        [Test]
        public void Should_Calculate_Minimum_Likelihood_Across_Multiple_Features()
        {
            // Arrange
            var deliveryDate = TestToday.FrozenNow.UtcDateTime.AddDays(30);

            // Feature 1: 80% likelihood to complete within 30 days
            var simulationResult1 = new Dictionary<int, int>
            {
                { 10, 20 },
                { 20, 30 },
                { 30, 30 }, // Total: 80 out of 100 = 80%
                { 40, 20 }
            };
            var forecast1 = new WhenForecast();
            forecast1.GetType()
                .GetMethod("SetSimulationResult", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?
                .Invoke(forecast1, [simulationResult1]);

            // Feature 2: 60% likelihood to complete within 30 days
            var simulationResult2 = new Dictionary<int, int>
            {
                { 10, 10 },
                { 20, 20 },
                { 30, 30 }, // Total: 60 out of 100 = 60%
                { 40, 40 }
            };
            var forecast2 = new WhenForecast();
            forecast2.GetType()
                .GetMethod("SetSimulationResult", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?
                .Invoke(forecast2, [simulationResult2]);

            // Both pairs already carried the same (unset) team id, so the fixture is ONE team working
            // two features. The rollup looks up each Team's forecast by the Team the work names; the
            // two features then share a bucket and the delivery is the elementwise
            // minimum of their CDFs - still 60 %, now by the comonotonic rule rather than by selecting
            // a governing feature.
            var team = new Team { Id = 1, Name = "Team" };
            teamsOfTheTest.Add(team);
            forecast1.TeamId = team.Id;
            forecast2.TeamId = team.Id;

            var feature1 = new Feature { Id = 1 };
            ForecastsArrangedForTheFeatures.CompletionRowsOf(feature1).Add(forecast1);
            feature1.FeatureWork.Add(new FeatureWork { TeamId = team.Id, RemainingWorkItems = 12 });

            var feature2 = new Feature { Id = 2 };
            ForecastsArrangedForTheFeatures.CompletionRowsOf(feature2).Add(forecast2);
            feature2.FeatureWork.Add(new FeatureWork { TeamId = team.Id, RemainingWorkItems = 12 });

            var delivery = new Delivery
            {
                Id = 1,
                Name = "Q1 Release",
                Date = deliveryDate
            };
            delivery.Hold([feature1, feature2]);

            // Act
            var deliveryDto = DeliveryWithLikelihoodDto.FromDelivery(ContentsOfADelivery.Of(delivery), TestToday.Ambient, NoBlackoutPeriods, NamesOfTheTeams.Of(teamsOfTheTest));

            using (Assert.EnterMultipleScope())
            {
                // Should return the lowest likelihood (most conservative)
                Assert.That(deliveryDto.LikelihoodPercentage, Is.EqualTo(60.0));
                // CompletionDates should come from the least likely feature (feature2 with 60%)
                Assert.That(deliveryDto.CompletionDates, Is.Not.Null);
                Assert.That(deliveryDto.CompletionDates, Has.Count.EqualTo(3)); // Should have 70%, 85%, 95% forecasts
            }
        }

        [Test]
        public void Should_Include_Individual_Feature_Likelihoods()
        {
            // Arrange
            var deliveryDate = TestToday.FrozenNow.UtcDateTime.AddDays(30);

            // Feature 1: 80% likelihood
            var simulationResult1 = new Dictionary<int, int>
            {
                { 10, 20 },
                { 20, 30 },
                { 30, 30 }, // Total: 80 out of 100 = 80%
                { 40, 20 }
            };
            var forecast1 = new WhenForecast();
            forecast1.GetType()
                .GetMethod("SetSimulationResult", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?
                .Invoke(forecast1, [simulationResult1]);

            // Feature 2: 60% likelihood
            var simulationResult2 = new Dictionary<int, int>
            {
                { 10, 10 },
                { 20, 20 },
                { 30, 30 }, // Total: 60 out of 100 = 60%
                { 40, 40 }
            };
            var forecast2 = new WhenForecast();
            forecast2.GetType()
                .GetMethod("SetSimulationResult", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?
                .Invoke(forecast2, [simulationResult2]);

            var team = new Team { Id = 1, Name = "Team" };
            teamsOfTheTest.Add(team);
            forecast1.TeamId = team.Id;
            forecast2.TeamId = team.Id;

            var feature1 = new Feature { Id = 1 };
            ForecastsArrangedForTheFeatures.CompletionRowsOf(feature1).Add(forecast1);
            feature1.FeatureWork.Add(new FeatureWork { TeamId = team.Id, RemainingWorkItems = 12 });

            var feature2 = new Feature { Id = 2 };
            ForecastsArrangedForTheFeatures.CompletionRowsOf(feature2).Add(forecast2);
            feature2.FeatureWork.Add(new FeatureWork { TeamId = team.Id, RemainingWorkItems = 12 });

            var feature3 = new Feature { Id = 3 }; // No forecast

            var delivery = new Delivery
            {
                Id = 1,
                Name = "Q1 Release",
                Date = deliveryDate
            };
            delivery.Hold([feature1, feature2, feature3]);

            // Act
            var deliveryDto = DeliveryWithLikelihoodDto.FromDelivery(ContentsOfADelivery.Of(delivery), TestToday.Ambient, NoBlackoutPeriods, NamesOfTheTeams.Of(teamsOfTheTest));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(deliveryDto.FeatureLikelihoods, Has.Count.EqualTo(3));
                Assert.That(deliveryDto.FeatureLikelihoods[0].FeatureId, Is.EqualTo(1));
                Assert.That(deliveryDto.FeatureLikelihoods[0].LikelihoodPercentage, Is.EqualTo(80.0));
                Assert.That(deliveryDto.FeatureLikelihoods[0].CompletionDates, Has.Count.EqualTo(3)); // 70%, 85%, 95%
                Assert.That(deliveryDto.FeatureLikelihoods[1].FeatureId, Is.EqualTo(2));
                Assert.That(deliveryDto.FeatureLikelihoods[1].LikelihoodPercentage, Is.EqualTo(60.0));
                Assert.That(deliveryDto.FeatureLikelihoods[1].CompletionDates, Has.Count.EqualTo(3)); // 70%, 85%, 95%
                Assert.That(deliveryDto.FeatureLikelihoods[2].FeatureId, Is.EqualTo(3));
                Assert.That(deliveryDto.FeatureLikelihoods[2].LikelihoodPercentage, Is.EqualTo(100.0));
                Assert.That(deliveryDto.FeatureLikelihoods[2].CompletionDates, Has.Count.EqualTo(3)); // Even without forecast
            }
        }

        [Test]
        public void Should_Report_Insufficient_Data_When_Any_Contributing_Feature_Is_Insufficient()
        {
            var deliveryDate = TestToday.FrozenNow.UtcDateTime.AddDays(30);

            var sufficientForecast = CreateForecastWithLikelihood(80);
            sufficientForecast.HasSufficientData = true;
            var insufficientForecast = CreateForecastWithLikelihood(60);
            insufficientForecast.HasSufficientData = false;

            var sufficientFeature = new Feature { Id = 1 };
            ForecastsArrangedForTheFeatures.CompletionRowsOf(sufficientFeature).Add(sufficientForecast);
            sufficientFeature.FeatureWork.Add(new FeatureWork { RemainingWorkItems = 12 });

            var governingFeature = new Feature { Id = 2 };
            ForecastsArrangedForTheFeatures.CompletionRowsOf(governingFeature).Add(insufficientForecast);
            governingFeature.FeatureWork.Add(new FeatureWork { RemainingWorkItems = 12 });

            var delivery = new Delivery { Id = 1, Name = "Q1 Release", Date = deliveryDate };
            delivery.Hold([sufficientFeature, governingFeature]);

            var deliveryDto = DeliveryWithLikelihoodDto.FromDelivery(ContentsOfADelivery.Of(delivery), TestToday.Ambient, NoBlackoutPeriods, NamesOfTheTeams.Of(teamsOfTheTest));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(deliveryDto.HasSufficientData, Is.False);
                Assert.That(deliveryDto.FeatureLikelihoods[0].HasSufficientData, Is.True);
                Assert.That(deliveryDto.FeatureLikelihoods[1].HasSufficientData, Is.False);
            }
        }

        [Test]
        public void A_Delivery_that_holds_no_work_shows_no_progress_rather_than_a_number_divided_by_nothing()
        {
            var delivery = new Delivery { Id = 1, Name = "Empty Release", Date = TestToday.FrozenNow.UtcDateTime.AddDays(30) };

            var deliveryDto = DeliveryWithLikelihoodDto.FromDelivery(ContentsOfADelivery.Of(delivery), TestToday.Ambient, NoBlackoutPeriods, NamesOfTheTeams.Of(teamsOfTheTest));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(deliveryDto.TotalWork, Is.Zero);
                Assert.That(deliveryDto.Progress, Is.Zero);
            }
        }

        [Test]
        public void A_Delivery_chosen_by_rules_shows_its_stored_rules_and_their_mode()
        {
            var ruleSet = new WorkItemRuleSet
            {
                Mode = WorkItemRuleSet.ModeOr,
                Conditions = [new WorkItemRuleCondition { FieldKey = "tags", Operator = "contains", Value = "Q1" }],
            };
            var delivery = new Delivery
            {
                Id = 1,
                Name = "Q1 Release",
                Date = TestToday.FrozenNow.UtcDateTime.AddDays(30),
                RuleDefinitionJson = WorkItemRuleSetJson.Serialize(ruleSet),
            };

            var deliveryDto = DeliveryWithLikelihoodDto.FromDelivery(ContentsOfADelivery.Of(delivery), TestToday.Ambient, NoBlackoutPeriods, NamesOfTheTeams.Of(teamsOfTheTest));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(deliveryDto.Mode, Is.EqualTo(WorkItemRuleSet.ModeOr));
                Assert.That(deliveryDto.Rules.Select(rule => rule.Value), Is.EqualTo(TheRuleValue));
            }
        }

        private static WhenForecast CreateForecastWithLikelihood(int percentInThirtyDays)
        {
            var remainder = 100 - percentInThirtyDays;
            var simulationResult = new Dictionary<int, int>
            {
                { 30, percentInThirtyDays },
                { 40, remainder },
            };
            var forecast = new WhenForecast();
            forecast.GetType()
                .GetMethod("SetSimulationResult", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?
                .Invoke(forecast, [simulationResult]);
            return forecast;
        }
    }
}