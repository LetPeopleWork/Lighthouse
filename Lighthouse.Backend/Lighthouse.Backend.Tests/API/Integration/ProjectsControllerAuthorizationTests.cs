using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using System.Net;

namespace Lighthouse.Backend.Tests.API.Integration
{
    public class ProjectsControllerAuthorizationTests() : IntegrationTestBase
    {
        [Test]
        public async Task CreateProject_AsNonPremiumUser_AboveLimit_Returns403()
        {
            await SetupPortfolios(1);

            var projectSetting = new PortfolioSettingDto();
            var response = await Client.PostAsJsonAsync("/api/latest/portfolios", projectSetting);

            var body = await response.Content.ReadAsStringAsync();
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden), $"Response body: {body}");
        }

        [Test]
        public async Task CreateProject_AsNonPremiumUser_AtLimit_DoesNotReturn403()
        {
            await SetupPortfolios(0);

            var projectSetting = new PortfolioSettingDto();
            var response = await Client.PostAsJsonAsync("/api/latest/portfolios", projectSetting);

            var body = await response.Content.ReadAsStringAsync();
            Assert.That(response.StatusCode, Is.Not.EqualTo(HttpStatusCode.Forbidden), $"Response body: {body}");
        }

        [Test]
        public async Task UpdateAllProjects_AsNonPremiumUser_Returns403()
        {
            var response = await Client.PostAsync("/api/latest/portfolios/refresh-all", null);
            var body = await response.Content.ReadAsStringAsync();
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden), $"Response body: {body}");
        }

        [Test]
        public async Task UpdateProject_AsNonPremiumUser_AboveLimit_Returns403()
        {
            var storedId = await SetupPortfolios(2);

            var projectSetting = new PortfolioSettingDto();
            var response = await Client.PutAsJsonAsync($"/api/latest/portfolios/{storedId}", projectSetting);

            var body = await response.Content.ReadAsStringAsync();
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden), $"Response body: {body}");
        }

        [Test]
        public async Task UpdateProject_AsNonPremiumUser_AtLimit_DoesNotReturn403()
        {
            await SetupPortfolios(1);

            var projectSetting = new PortfolioSettingDto();
            var response = await Client.PutAsJsonAsync("/api/latest/portfolios/123", projectSetting);

            var body = await response.Content.ReadAsStringAsync();
            Assert.That(response.StatusCode, Is.Not.EqualTo(HttpStatusCode.Forbidden), $"Response body: {body}");
        }

        [Test]
        public async Task UpdateFeaturesForProject_AsNonPremiumUser_AboveLimit_Returns403()
        {
            var storedId = await SetupPortfolios(2);

            var response = await Client.PostAsync($"/api/latest/portfolios/{storedId}/refresh", null);

            var body = await response.Content.ReadAsStringAsync();
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden), $"Response body: {body}");
        }

        [Test]
        public async Task UpdateFeaturesForProject_AsNonPremiumUser_AtLimit_DoesNotReturn403()
        {
            await SetupPortfolios(1);

            var response = await Client.PostAsync("/api/latest/portfolios/123/refresh", null);

            var body = await response.Content.ReadAsStringAsync();
            Assert.That(response.StatusCode, Is.Not.EqualTo(HttpStatusCode.Forbidden), $"Response body: {body}");
        }

        [Test]
        public async Task ValidateProjectSettings_AsNonPremiumUser_AboveLimit_Returns403()
        {
            await SetupPortfolios(2);

            var projectSetting = new PortfolioSettingDto();
            var response = await Client.PostAsJsonAsync("/api/latest/portfolios/validate", projectSetting);

            var body = await response.Content.ReadAsStringAsync();
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden), $"Response body: {body}");
        }

        [Test]
        public async Task ValidateProjectSettings_AsNonPremiumUser_AtLimit_DoesNotReturn403()
        {
            await SetupPortfolios(1);

            var projectSetting = new PortfolioSettingDto();
            var response = await Client.PostAsJsonAsync("/api/latest/portfolios/validate", projectSetting);

            var body = await response.Content.ReadAsStringAsync();
            Assert.That(response.StatusCode, Is.Not.EqualTo(HttpStatusCode.Forbidden), $"Response body: {body}");
        }

        /// <returns>The id of the first Portfolio stored, or 0 when none is, so a test can route to a unit that exists.</returns>
        private async Task<int> SetupPortfolios(int numberOfPortfolios)
        {
            var portfolioRepo = ServiceProvider.GetService<IRepository<Portfolio>>();
            var teamRepo = ServiceProvider.GetService<IRepository<Team>>();

            var workTrackingSystemConnection = new WorkTrackingSystemConnection
            {
                Name = "Connection",
                WorkTrackingSystem = WorkTrackingSystems.Jira
            };

            teamRepo.Add(new Team
            {
                Name = "Baseline Team",
                StoredOn = workTrackingSystemConnection
            });
            await teamRepo.Save();

            for (var i = 0; i < numberOfPortfolios; i++)
            {
                var portfolio = new Portfolio
                {
                    Name = $"Project {i + 1}",
                    StoredOn = workTrackingSystemConnection
                };
                portfolioRepo.Add(portfolio);
            }

            await portfolioRepo.Save();

            return portfolioRepo.GetAll().Select(stored => stored.Id).DefaultIfEmpty(0).Min();
        }
    }
}
