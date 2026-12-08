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

        private static Portfolio CreateSubject()
        {
            return new Portfolio();
        }
    }
}