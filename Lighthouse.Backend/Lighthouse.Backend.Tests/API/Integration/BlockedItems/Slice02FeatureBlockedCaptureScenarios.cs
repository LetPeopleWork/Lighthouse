using NUnit.Framework;

namespace Lighthouse.Backend.Tests.API.Integration.BlockedItems
{
    /// <summary>
    /// What a reader sees of how long a Feature has been blocked, through the refresh of its unit and the unit's list of
    /// work in progress. The refresh, the database and the events are the product's own; only the tracker is replaced.
    /// </summary>
    [TestFixture]
    [Category("acceptance")]
    [Category("portfolio-blocked-history")]
    public partial class Slice02FeatureBlockedCaptureTest
    {
        [Test]
        [Category("walking_skeleton")]
        public async Task A_feature_that_becomes_blocked_shows_how_long_it_has_been_blocked()
        {
            var portfolio = GivenAPortfolioWhoseRulesBlockAFeatureState();
            await GivenTheFeatureWasObservedNotBlocked(portfolio, "F-100");

            await WhenThePortfolioRefreshesAndTheFeatureNowMatchesTheBlockedRules(portfolio, "F-100");

            await ThenTheFeatureExposesABlockedDuration(portfolio, "F-100");
        }

        [Test]
        public async Task A_feature_that_stops_matching_the_blocked_rules_no_longer_shows_a_duration()
        {
            var portfolio = GivenAPortfolioWhoseRulesBlockAFeatureState();
            await GivenTheFeatureWasObservedBlocked(portfolio, "F-100");

            await WhenThePortfolioRefreshesAndTheFeatureNoLongerMatchesTheBlockedRules(portfolio, "F-100");

            await ThenTheFeatureExposesNoBlockedDuration(portfolio, "F-100");
        }

        // Nobody saw when it became blocked, so any duration would be made up.
        [Test]
        public async Task A_feature_blocked_on_its_first_observation_shows_no_duration_until_a_baseline_exists()
        {
            var portfolio = GivenAPortfolioWhoseRulesBlockAFeatureState();

            await WhenThePortfolioRefreshesAndTheFeatureNowMatchesTheBlockedRules(portfolio, "F-100");

            await ThenTheFeatureExposesNoBlockedDuration(portfolio, "F-100");
        }

        // Blocked is judged by the rules of the upper unit that holds the item. The other upper unit reads the same item
        // on its own connection, where it is not blocked, and its rules block nothing; its refresh must neither write the
        // item nor make it appear in its own work in progress.
        [Test]
        public async Task An_item_blocked_by_its_holders_rules_stays_blocked_there_when_the_other_upper_unit_refreshes_and_only_the_holder_lists_it()
        {
            var holder = GivenAPortfolioWhoseRulesBlockAFeatureState();
            var other = GivenAPortfolioWhoseRulesBlockNothing();
            GivenASharedFeature(holder, other, "F-SHARED");

            await WhenTheHolderSeesItBlockedAndTheOtherUpperUnitSeesItInProgress(holder, other);

            await ThenTheFeatureReadsBlockedOn(holder, "F-SHARED");
            await ThenTheItemIsNotInTheWorkInProgressOf(other, "F-SHARED");
        }
    }
}
