using Lighthouse.Backend.Tests.TestDoubles;
using System.Net.Http.Json;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.DTO.Archived;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Lighthouse.Backend.Tests.API.Integration
{
    // The joint rollup over a Delivery read from the database leaves the change tracker as it was. The
    // joint values and the payload shape are checked on the delivery row itself, in DeliveryJointRollupDtoTest.
    [TestFixture]
    public class DeliveryJointForecastIntegrationTest() : IntegrationTestBase
    {
        private const int TargetDays = 10;
        private const int TailDays = 20;

        [Test]
        public async Task FromDelivery_JointRollup_AttachesNothingToTheChangeTracker()
        {
            // The delivery read path is read-only over the entity graph. The
            // per-team carriers deliberately leave Team/Feature unset, which is what structurally stops
            // EF fixing these transient read-path entities onto a tracked Feature or Team.
            var portfolio = await SeedPortfolioWithTwoSingleTeamFeatures();
            await CreateDelivery(portfolio, InstanceToday.AddDays(TargetDays));

            var delivery = ServiceProvider.GetRequiredService<IRepository<Delivery>>().GetAll().Single();

            var trackedBefore = DatabaseContext.ChangeTracker.Entries<WhenForecast>().Count();
            var trackedResultsBefore = DatabaseContext.ChangeTracker.Entries<IndividualSimulationResult>().Count();

            DeliveryWithLikelihoodDto.FromDelivery(delivery, ForecastsArrangedForTheFeatures.OfEach(delivery.Features), DateOnly.FromDateTime(InstanceToday), []);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(DatabaseContext.ChangeTracker.Entries<WhenForecast>().Count(), Is.EqualTo(trackedBefore));
                Assert.That(DatabaseContext.ChangeTracker.Entries<IndividualSimulationResult>().Count(), Is.EqualTo(trackedResultsBefore));
            }
        }

        private static WhenForecast NinetyPercentByTargetDay()
        {
            var simulation = new SimulationResult();
            simulation.SimulationResults[TargetDays] = 9000;
            simulation.SimulationResults[TailDays] = 1000;

            return new WhenForecast(simulation, DateTime.UtcNow) { HasSufficientData = true };
        }

        private async Task<Portfolio> SeedPortfolioWithTwoSingleTeamFeatures()
        {
            var connection = new WorkTrackingSystemConnection { Name = "Connection", WorkTrackingSystem = WorkTrackingSystems.Jira };
            var alpha = new Team { Name = "Team Alpha", WorkTrackingSystemConnection = connection };
            var beta = new Team { Name = "Team Beta", WorkTrackingSystemConnection = connection };

            var teamRepository = ServiceProvider.GetRequiredService<IRepository<Team>>();
            teamRepository.Add(alpha);
            teamRepository.Add(beta);
            await teamRepository.Save();

            var checkout = FeatureForecastedBy(alpha, "Checkout", "11");
            var reporting = FeatureForecastedBy(beta, "Reporting", "12");

            var portfolio = new Portfolio { Name = "Test Portfolio", WorkTrackingSystemConnection = connection };
            portfolio.UpdateFeatures([checkout, reporting]);

            var portfolioRepository = ServiceProvider.GetRequiredService<IRepository<Portfolio>>();
            portfolioRepository.Add(portfolio);
            await portfolioRepository.Save();

            return portfolioRepository.GetAll().Single();
        }

        private static Feature FeatureForecastedBy(Team team, string name, string order)
        {
            var feature = new Feature([(team, 3, 3)]) { Name = name, Order = order };

            var forecast = NinetyPercentByTargetDay();
            forecast.TeamId = team.Id;
            ForecastsArrangedForTheFeatures.Of(feature).ReplaceCompletion([forecast]);

            return feature;
        }

        private async Task CreateDelivery(Portfolio portfolio, DateTime date)
        {
            var featureRepository = ServiceProvider.GetRequiredService<IRepository<Feature>>();
            var featureIds = featureRepository.GetAll().Select(feature => feature.Id).ToList();

            var request = new UpdateDeliveryRequest
            {
                Name = "Q3 Launch",
                Date = date,
                FeatureIds = featureIds,
                SelectionMode = DeliverySelectionMode.Manual,
            };

            Client.AsPortfolioViewer(portfolio.Id);
            var content = JsonContent.Create(request);
            var response = await Client.PostAsync($"/api/latest/deliveries/portfolio/{portfolio.Id}", content);
            response.EnsureSuccessStatusCode();
        }
    }
}
