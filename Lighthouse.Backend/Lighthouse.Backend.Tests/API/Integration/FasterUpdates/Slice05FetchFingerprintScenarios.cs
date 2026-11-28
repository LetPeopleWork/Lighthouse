using Lighthouse.Backend.API.DTO;
using NUnit.Framework;

namespace Lighthouse.Backend.Tests.API.Integration.FasterUpdates
{
    /// <summary>
    /// A setting costs a full download only when it changes what is fetched. These rows keep the parts that
    /// only a real host can show: the Settings screen's save and the scheduled refresh working together.
    /// Which settings move the fingerprint is proven on <c>FetchFingerprint</c> itself, and what a refresh
    /// does with a moved one is proven on <c>WorkItemService</c>; this class does not repeat either.
    ///
    /// What stays here:
    /// - one refresh end to end: a query edit makes the next refresh download everything, says so on the
    ///   summary line and in the stored refresh record, and stores the new fingerprint;
    /// - the purge on save, which is narrowed to a connection change. A query edit reconciles itself on the
    ///   next full refresh (what is stored but no longer fetched is removed), so its history is kept. A new
    ///   connection does not: the same reference id on a different tracker is a different item, so the team
    ///   or portfolio starts from nothing;
    /// - in the seam partial, that every fetch-shaping setting the operator saves reaches the stored owner.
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
