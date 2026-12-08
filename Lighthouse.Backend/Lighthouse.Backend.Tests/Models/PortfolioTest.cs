using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Tests.Models
{
    public class PortfolioTest
    {
        [Test]
        public void NewPortfolio_PercentileHistoryInDays_IsTheNamedDefaultOfNinetyDays()
        {
            var portfolio = new Portfolio();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Portfolio.DefaultPercentileHistoryInDays, Is.EqualTo(90));
                Assert.That(portfolio.PercentileHistoryInDays, Is.EqualTo(Portfolio.DefaultPercentileHistoryInDays));
            }
        }

        [Category("story-6313")]
        [TestCase(ConnectionDefaultSetting.ParentOverrideForTeams)]
        [TestCase(ConnectionDefaultSetting.EstimationForTeams)]
        public void NewPortfolio_FollowsNoDefaultHeldForTheTeams(ConnectionDefaultSetting teamsDefault)
        {
            var portfolio = new Portfolio();

            Assert.That(portfolio.FollowsConnectionDefault(teamsDefault), Is.False);
        }

        [Test]
        public void RefreshUpdateTime_RefreshesLastUpdateTime()
        {
            var subject = CreateSubject();

            subject.RefreshUpdateTime(TestToday.FrozenNow.UtcDateTime);

            Assert.That(subject.UpdateTime, Is.EqualTo(TestToday.FrozenNow.UtcDateTime));
        }

        [Test]
        public void LeafUnitIds_NoFeatures_ReturnsEmptyList()
        {
            Assert.That(Feature.LeafUnitIdsOf([]), Is.Empty);
        }

        [Test]
        public void LeafUnitIds_FeaturesWithNoFeatureWork_ReturnsEmptyList()
        {
            var subject = CreateSubject();
            Feature[] heldFeatures = [new Feature(), new Feature()];
            foreach (var held in heldFeatures)
            {
                held.IsHeldBy(subject);
            }

            Assert.That(Feature.LeafUnitIdsOf(heldFeatures), Is.Empty);
        }

        [Test]
        public void LeafUnitIds_SingleFeatureWithSingleTeam_ReturnsThatTeamsId()
        {
            var team = new Team { Id = 1 };
            var feature = new Feature(team, remainingItems: 3);

            var subject = CreateSubject();
            feature.IsHeldBy(subject);

            Assert.That(Feature.LeafUnitIdsOf([feature]), Is.EqualTo([team.Id]));
        }

        [Test]
        public void LeafUnitIds_MultipleFeaturesDifferentTeams_ReturnsAllDistinctTeamIds()
        {
            var teamA = new Team { Id = 1 };
            var teamB = new Team { Id = 2 };

            var subject = CreateSubject();
            Feature[] heldFeatures = [
                new Feature(teamA, remainingItems: 1),
                new Feature(teamB, remainingItems: 1),
            ];
            foreach (var held in heldFeatures)
            {
                held.IsHeldBy(subject);
            }

            Assert.That(Feature.LeafUnitIdsOf(heldFeatures), Is.EquivalentTo(new[] { teamA.Id, teamB.Id }));
        }

        [Test]
        public void LeafUnitIds_SameTeamAcrossMultipleFeatures_IsReturnedOnlyOnce()
        {
            var team = new Team { Id = 1 };

            var subject = CreateSubject();
            Feature[] heldFeatures = [
                new Feature(team, remainingItems: 1),
                new Feature(team, remainingItems: 2),
            ];
            foreach (var held in heldFeatures)
            {
                held.IsHeldBy(subject);
            }

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Feature.LeafUnitIdsOf(heldFeatures), Has.Count.EqualTo(1));
                Assert.That(Feature.LeafUnitIdsOf(heldFeatures), Contains.Item(team.Id));
            }
        }

        [Test]
        public void LeafUnitIds_SingleFeatureMultipleTeams_ReturnsAllTeamIds()
        {
            var teamA = new Team { Id = 1 };
            var teamB = new Team { Id = 2 };
            var feature = new Feature([(teamA, 1, 5), (teamB, 2, 5)]);

            var subject = CreateSubject();
            feature.IsHeldBy(subject);

            Assert.That(Feature.LeafUnitIdsOf([feature]), Is.EquivalentTo([teamA.Id, teamB.Id]));
        }

        private static Portfolio CreateSubject()
        {
            return new Portfolio();
        }
    }
}