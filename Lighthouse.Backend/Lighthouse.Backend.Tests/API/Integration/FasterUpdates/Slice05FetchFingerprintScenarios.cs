using Lighthouse.Backend.API.DTO;
using NUnit.Framework;

namespace Lighthouse.Backend.Tests.API.Integration.FasterUpdates
{
    /// <summary>
    /// DISTILL acceptance scenarios (Epic 5687 — Faster Updates), slice 05: a setting costs a refetch
    /// only when it changes what is fetched. Driving ports: the Settings screen's own save endpoint, and
    /// the scheduled refresh. US-05, AC-5.1 … AC-5.6, plus amendment A2.
    ///
    /// This slice is a correctness gate over everything delta has shipped, not an optimisation. Without
    /// it, widening a query gets no refetch at all: a record whose remote stamp did not move is skipped
    /// even when the query now asks the tracker for more of it.
    ///
    /// Two things here are wider than the brief, and both are why the fixture is shaped as it is:
    ///
    /// 1. <b>The fingerprint covers what shapes the stored RECORD, not only what shapes the query.</b>
    ///    Delta skips the whole of an unchanged record's derivation, so a state mapping, a connection
    ///    field definition or a portfolio's owner/size field reference is every bit as fetch-shaping as
    ///    the query text — and none of them is reachable from <c>PrepareQuery</c>. Scenarios 5, 6 and 7
    ///    are the three edits that prove it: each one leaves the request byte-identical.
    /// 2. <b>The purge is narrowed to a connection change.</b> A query edit already reconciles itself
    ///    through <c>removed = stored − fetched</c> on the next full cycle, which is exactly how the
    ///    portfolio side copes today without a purge. A connection change does not: the same reference id
    ///    on a different tracker is a different item, and the update path merges it into the stored copy
    ///    in place. Scenarios 14-17 are that pair, once per entity.
    ///
    /// Every scenario asserts its headline claim BEFORE the mode, so the failure a reader sees is the
    /// failure the scenario is named after (slice 03, DT3-11).
    ///
    /// Every scenario ships [Ignore]d. DELIVER un-ignores one at a time; each is one TDD cycle.
    /// </summary>
    [TestFixture]
    [Category("acceptance")]
    [Category("epic-5687-faster-updates")]
    [Category("slice-05")]
    public partial class Slice05FetchFingerprintTest
    {
        // The promise the slice is named after, in the one shape an operator recognises: edit the query,
        // save, and the next cycle really does go and get the new answer.
        [Test]
        public async Task A_query_edit_makes_the_next_refresh_download_everything_again()
        {
            var team = GivenATeamWhoseTrackerCanBeScanned();
            GivenTheTrackerHoldsThreeIssues();
            await GivenTheTeamHasAlreadyBeenRefreshed(team);

            WhenTheOperatorChangesTheTeamsQuery(team);
            await WhenTheScheduledRefreshRuns(team);

            ThenTheWholeQueryWasDownloaded();
            ThenTheOperatorSeesAFullUpdate(scanned: 3, fetched: 3);
            ThenTheRefreshReportedAFullUpdateOf(team, scanned: 3, fetched: 3);
            ThenTheTeamRemembersWhatItAskedFor(team);
        }

        // The one edit the purge is FOR: the same reference id on a different tracker is a different
        // item, and SyncWorkItem updates the stored copy in place - so without a purge the old system's
        // transition history silently becomes the new system's.
        [Test]
        public async Task A_team_that_moves_to_a_different_connection_starts_from_nothing()
        {
            var team = GivenATeamWhoseTrackerCanBeScanned();
            GivenTheTrackerHoldsThreeIssues();
            await GivenTheTeamHasAlreadyBeenRefreshed(team);
            var history = GivenTheTeamRecordedHowItsWorkMoved(team, "ITEM-1");

            WhenTheOperatorMovesTheTeamToADifferentConnection(team);

            ThenTheTeamStartedFromNothing(team, history);
            await WhenTheScheduledRefreshRuns(team);
            ThenTheRefreshReportedAFullUpdateOf(team, scanned: 3, fetched: 3);
        }

        // And the edit the purge is NOT for. Same tracker, different question - removed = stored - fetched
        // reconciles it on the very next full cycle, which is exactly how the portfolio side has always
        // coped without a purge. Paying for it in transition history is a cost with nothing bought.
        [Test]
        public async Task A_team_whose_query_changed_keeps_the_history_it_already_recorded()
        {
            var team = GivenATeamWhoseTrackerCanBeScanned();
            GivenTheTrackerHoldsThreeIssues();
            await GivenTheTeamHasAlreadyBeenRefreshed(team);
            var history = GivenTheTeamRecordedHowItsWorkMoved(team, "ITEM-1");

            WhenTheOperatorChangesTheTeamsQuery(team);

            ThenTheTeamKeptTheHistoryItRecorded(history);
            await WhenTheScheduledRefreshRuns(team);
            ThenTheRefreshReportedAFullUpdateOf(team, scanned: 3, fetched: 3);
        }

        // The portfolio half of the same rule. Today PortfolioController has no change detection at all,
        // so a portfolio repointed at a different tracker carries every Feature - and every Feature's
        // recorded history - across with it.
        [Test]
        public async Task A_portfolio_that_moves_to_a_different_connection_starts_from_nothing()
        {
            var portfolio = GivenAPortfolioWhoseTrackerCanBeScanned();
            GivenTheTrackerHoldsThreeFeatures();
            await GivenThePortfolioHasAlreadyBeenRefreshed(portfolio);
            var whatItHeld = GivenThePortfolioAlreadyStoresItsFeatures(portfolio);

            WhenTheOperatorMovesThePortfolioToADifferentConnection(portfolio);

            ThenThePortfolioStartedFromNothing(portfolio, whatItHeld);
            await WhenTheScheduledRefreshRuns(portfolio);
            ThenTheRefreshReportedAFullUpdateOf(portfolio, scanned: 3, fetched: 3);
        }

        [Test]
        public async Task A_portfolio_whose_query_changed_keeps_the_features_it_already_stored()
        {
            var portfolio = GivenAPortfolioWhoseTrackerCanBeScanned();
            GivenTheTrackerHoldsThreeFeatures();
            await GivenThePortfolioHasAlreadyBeenRefreshed(portfolio);

            WhenTheOperatorChangesThePortfoliosQuery(portfolio);

            ThenThePortfolioStillHas(portfolio, "FEAT-1", "FEAT-2", "FEAT-3");
            await WhenTheScheduledRefreshRuns(portfolio);
            ThenThePortfolioRemembersWhatItAskedFor(portfolio);
            ThenTheRefreshReportedAFullUpdateOf(portfolio, scanned: 3, fetched: 3);
        }
    }
}
