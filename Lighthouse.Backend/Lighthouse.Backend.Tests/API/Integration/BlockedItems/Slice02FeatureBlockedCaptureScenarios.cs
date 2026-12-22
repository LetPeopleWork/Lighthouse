using NUnit.Framework;

namespace Lighthouse.Backend.Tests.API.Integration.BlockedItems
{
    /// <summary>
    /// DISTILL acceptance scenarios (portfolio-blocked-history, ADO #5524) — Slice 02 / US-02:
    /// capture feature blocked spells and surface blocked duration. Job: job-flow-coach-see-how-long-blocked.
    /// Persona: flow-coach (Priya). Driving ports: the portfolio refresh service port
    /// (IUpperUnitRefresh.UpdateFeaturesForPortfolio — real service, real EF, real dispatcher; only the
    /// connector boundary is faked, per the project infrastructure policy) and the portfolio metrics
    /// wip read port. Row-level spell semantics (open/close/re-block new spell, idempotent handlers,
    /// id-timing second pass, departure sweep + empty-refresh guard) are DELIVER inner-loop unit tests
    /// — see distill/wave-decisions.md.
    /// </summary>
    [TestFixture]
    [Category("acceptance")]
    [Category("portfolio-blocked-history")]
    public partial class Slice02FeatureBlockedCaptureTest
    {
        // (US-02 AC1+AC3)
        [Test]
        [Category("walking_skeleton")]
        public async Task A_feature_that_becomes_blocked_shows_how_long_it_has_been_blocked()
        {
            var portfolio = GivenAPortfolioWhoseRulesBlockAFeatureState();
            await GivenTheFeatureWasObservedNotBlocked(portfolio, "F-100");

            await WhenThePortfolioRefreshesAndTheFeatureNowMatchesTheBlockedRules(portfolio, "F-100");

            await ThenTheFeatureExposesABlockedDuration(portfolio, "F-100");
        }

        // (US-02 AC2 — leave clears the duration)
        [Test]
        public async Task A_feature_that_stops_matching_the_blocked_rules_no_longer_shows_a_duration()
        {
            var portfolio = GivenAPortfolioWhoseRulesBlockAFeatureState();
            await GivenTheFeatureWasObservedBlocked(portfolio, "F-100");

            await WhenThePortfolioRefreshesAndTheFeatureNoLongerMatchesTheBlockedRules(portfolio, "F-100");

            await ThenTheFeatureExposesNoBlockedDuration(portfolio, "F-100");
        }

        // (US-02 AC4 — first-observation "—": a feature
        // already blocked when capture first sees it opens NO spell and exposes no duration)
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
