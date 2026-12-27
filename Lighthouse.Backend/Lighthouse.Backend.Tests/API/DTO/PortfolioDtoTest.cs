using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Tests.TestHelpers;

namespace Lighthouse.Backend.Tests.API.DTO
{
    public class PortfolioDtoTest
    {
        [Test]
        public void CreatePortfolioDto_GivenLastUpdatedTime_ReturnsDateAsUTC()
        {
            var projectUpdateTime = TestToday.FrozenNow.DateTime;
            var project = new Portfolio
            {
                UpdateTime = projectUpdateTime
            };

            var subject = CreateSubject(project);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(subject.LastUpdated, Is.EqualTo(projectUpdateTime));
                Assert.That(subject.LastUpdated.Kind, Is.EqualTo(DateTimeKind.Utc));
            }
        }

        [Test]
        public void CreatePortfolioDto_GivenPortfolioWithInvolvedTeams_ReturnsInvolvedTeams()
        {
            var team1 = new Team { Id = 1, Name = "Team 1" };
            var team2 = new Team { Id = 2, Name = "Team 2" };

            var portfolio = new Portfolio();

            Feature[] heldFeatures = [new Feature(team1, 12), new Feature(team2, 12)];
            foreach (var held in heldFeatures)
            {
                held.IsHeldBy(portfolio);
            }

            var subject = CreateSubject(portfolio, OpenToTheReader.Teams([team1, team2]), heldFeatures);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(subject.InvolvedTeams, Has.Count.EqualTo(2));
                Assert.That(subject.InvolvedTeams.Any(t => t.Id == team1.Id && t.Name == team1.Name), Is.True);
                Assert.That(subject.InvolvedTeams.Any(t => t.Id == team2.Id && t.Name == team2.Name), Is.True);
            }
        }

        [Test]
        public void CreatePortfolioDto_WhereTheSizeIsGuessedFromAPercentile_ReportsItsProbabilityAndRange()
        {
            var portfolio = new Portfolio { UsePercentileToCalculateDefaultAmountOfWorkItems = true, DefaultWorkItemPercentile = 85, PercentileHistoryInDays = 40 };

            var subject = CreateSubject(portfolio);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(subject.FeatureSizeTargetProbability, Is.EqualTo(85));
                Assert.That(subject.FeatureSizeTargetRange, Is.EqualTo(40));
            }
        }

        [Test]
        public void CreatePortfolioDto_WhereThePercentileHasNoHistory_ReportsARangeOfZero()
        {
            var portfolio = new Portfolio { UsePercentileToCalculateDefaultAmountOfWorkItems = true, DefaultWorkItemPercentile = 85, PercentileHistoryInDays = null };

            Assert.That(CreateSubject(portfolio).FeatureSizeTargetRange, Is.Zero);
        }

        [Test]
        public void CreatePortfolioDto_WhereTheSizeIsNotGuessedFromAPercentile_ReportsNoTarget()
        {
            var portfolio = new Portfolio { UsePercentileToCalculateDefaultAmountOfWorkItems = false, DefaultWorkItemPercentile = 85, PercentileHistoryInDays = 40 };

            var subject = CreateSubject(portfolio);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(subject.FeatureSizeTargetProbability, Is.Zero);
                Assert.That(subject.FeatureSizeTargetRange, Is.Zero);
            }
        }

        private static PortfolioDto CreateSubject(Portfolio project, UnitsOpenToReader? openToReader = null, IEnumerable<Feature>? heldFeatures = null)
        {
            return UnitSettingsForms.PortfolioOverview(project, [.. heldFeatures ?? []], FeatureOrderingTestHelper.FollowingTheTracker(), openToReader ?? OpenToTheReader.Nothing);
        }
    }
}
