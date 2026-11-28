using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.WorkItemRules;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Lighthouse.Backend.Tests.API.Integration.FasterUpdates
{
    /// <summary>
    /// Step definitions for the fetch fingerprint: a setting costs a refetch only when it changes what
    /// is fetched.
    ///
    /// Backend-observable contract: a stored fetch fingerprint covers everything the delta path skips —
    /// what the query asks the tracker for AND how the answer is read into the stored record. An edit to
    /// any of it makes the next cycle download the whole query and say so, naming configuration as the
    /// reason; an edit to anything else costs nothing at all. The same property set decides, at save
    /// time, whether the stored records have to be discarded — and only a connection change does, because
    /// only a connection change makes the same reference id a different item.
    ///
    /// The summary line's field names are asserted individually, and the fingerprint adds one:
    /// <c>reason=</c>. Asserting the token rather than the sentence is what lets the prose improve
    /// without reding a test, and what gives a log pipeline something stable to grep.
    /// </summary>
    public partial class Slice05FetchFingerprintTest : FasterUpdatesAcceptanceTest
    {
        private const string SummaryMarker = "Update completed";
        private const string ModeField = "mode=";
        private const string ScannedField = "scanned=";
        private const string FetchedField = "fetched=";

        private static readonly DateTime AWhileAgo = new(2026, 8, 1, 9, 0, 0, DateTimeKind.Utc);

        private readonly record struct SeededTeam(int Id, string Name, int ConnectionId);

        private readonly record struct SeededPortfolio(int Id, string Name, int ConnectionId);

        /// <summary>One issue's recorded state changes, rendered so that value equality means "its history is intact".</summary>
        private readonly record struct RecordedHistory(int WorkItemId, string ReferenceId, string Rendered);

        // --- Given: the world before the edit ---

        private SeededTeam GivenATeamWhoseTrackerCanBeScanned()
        {
            var connectionId = SeedConnection();
            var teamName = $"Team {Guid.NewGuid():N}";
            var team = new SeededTeam(SeedTeam(connectionId, teamName), teamName, connectionId);

            TheTrackerCanBeScanned();

            return team;
        }

        private SeededPortfolio GivenAPortfolioWhoseTrackerCanBeScanned()
        {
            var connectionId = SeedConnection();
            var portfolioName = $"Portfolio {Guid.NewGuid():N}";
            var portfolio = new SeededPortfolio(SeedPortfolio(connectionId, portfolioName), portfolioName, connectionId);

            TheTrackerCanBeScanned();

            return portfolio;
        }

        private void GivenTheTrackerHoldsThreeIssues()
            => TheTrackerHolds(
                new RemoteRecord("ITEM-1", AWhileAgo),
                new RemoteRecord("ITEM-2", AWhileAgo),
                new RemoteRecord("ITEM-3", AWhileAgo));

        private void GivenTheTrackerHoldsThreeFeatures()
            => TheTrackerHoldsFeatures(
                new RemoteRecord("FEAT-1", AWhileAgo),
                new RemoteRecord("FEAT-2", AWhileAgo),
                new RemoteRecord("FEAT-3", AWhileAgo));

        /// <summary>
        /// The precondition of every edit scenario is a completed cycle, run through the same
        /// driving port with the same step method — never a hand-built row that happens to look like one.
        /// </summary>
        private Task GivenTheTeamHasAlreadyBeenRefreshed(SeededTeam team) => WhenTheScheduledRefreshRuns(team);

        private Task GivenThePortfolioHasAlreadyBeenRefreshed(SeededPortfolio portfolio) => WhenTheScheduledRefreshRuns(portfolio);

        /// <summary>
        /// A state change the team recorded before the edit. Transitions are the part of a purge that
        /// never comes back: the tracker can be re-read, the history of how work moved cannot.
        /// </summary>
        private RecordedHistory GivenTheTeamRecordedHowItsWorkMoved(SeededTeam team, string referenceId)
        {
            var stored = TheStoredWorkItemsFor(team.Id).Find(workItem => workItem.ReferenceId == referenceId);
            Assert.That(stored, Is.Not.Null, $"'{referenceId}' is not stored for team '{team.Name}'.");

            SeedStoredTransition(stored!.Id, fromState: "New", toState: "In Progress", AWhileAgo.AddDays(-3));

            var history = TheHistoryOf(stored.Id);
            Assert.That(history, Is.Not.Empty, "positive control: with no recorded history, losing it cannot be observed.");

            return new RecordedHistory(stored.Id, referenceId, history);
        }

        /// <summary>
        /// What the portfolio holds going into the edit. The snapshot exists for its positive control:
        /// "the portfolio started from nothing" is an ABSENCE, and an absence read against a portfolio
        /// that never held anything is true before the edit as well as after it.
        /// </summary>
        private string[] GivenThePortfolioAlreadyStoresItsFeatures(SeededPortfolio portfolio)
        {
            var stored = TheFeaturesInThePortfolio(portfolio.Id).ConvertAll(feature => feature.ReferenceId);

            Assert.That(stored, Is.Not.Empty,
                "positive control: with no Features stored, a later assertion that the portfolio holds none says nothing.");

            return [.. stored];
        }

        // --- When: the operator edits something ---

        private Task WhenTheScheduledRefreshRuns(SeededTeam team) => TheTeamRefreshRuns(team.Id);

        private Task WhenTheScheduledRefreshRuns(SeededPortfolio portfolio) => ThePortfolioRefreshRuns(portfolio.Id);

        /// <summary>
        /// The edit goes through the Settings screen's own endpoint, not through the repository: the
        /// save-time half of the fingerprint lives in the controller, and an edit applied underneath it would
        /// measure the fingerprint alone.
        /// </summary>
        private void WhenTheOperatorEditsTheTeamsSettings(SeededTeam team, Action<TeamSettingDto> edit)
        {
            var settings = TheTeamsCurrentSettings(team.Id);
            edit(settings);
            TheOperatorSavesTheTeamsSettings(team.Id, settings);
        }

        private void WhenTheOperatorEditsThePortfoliosSettings(SeededPortfolio portfolio, Action<PortfolioSettingDto> edit)
        {
            var settings = ThePortfoliosCurrentSettings(portfolio.Id);
            edit(settings);
            TheOperatorSavesThePortfoliosSettings(portfolio.Id, settings);
        }

        private void WhenTheOperatorChangesTheTeamsQuery(SeededTeam team)
            => WhenTheOperatorEditsTheTeamsSettings(team, settings => settings.DataRetrievalValue = "project = SOMEWHEREELSE");

        private void WhenTheOperatorChangesThePortfoliosQuery(SeededPortfolio portfolio)
            => WhenTheOperatorEditsThePortfoliosSettings(portfolio, settings => settings.DataRetrievalValue = "project = SOMEWHEREELSE");

        private void WhenTheOperatorMovesTheTeamToADifferentConnection(SeededTeam team)
        {
            var elsewhere = SeedConnection();
            WhenTheOperatorEditsTheTeamsSettings(team, settings => settings.WorkTrackingSystemConnectionId = elsewhere);
        }

        private void WhenTheOperatorMovesThePortfolioToADifferentConnection(SeededPortfolio portfolio)
        {
            var elsewhere = SeedConnection();
            WhenTheOperatorEditsThePortfoliosSettings(portfolio, settings => settings.WorkTrackingSystemConnectionId = elsewhere);
        }

        // --- Then: what the tracker was asked for ---

        private void ThenTheWholeQueryWasDownloaded()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(FullDownloadsIssued, Is.EqualTo(1),
                    "A cycle that cannot trust what it already stored has to re-read the whole query exactly once. The records "
                    + "it now wants are records whose remote timestamp never moved, so no scan can find them - a delta cycle "
                    + "here downloads nothing and leaves every stored record answering the previous question.");
                Assert.That(PayloadDownloads, Is.Empty,
                    "A full download already asked for everything; a by-reference-id fetch on top of it is the saving handed back.");
            }
        }

        // --- Then: what the operator reads and what was recorded ---

        private void ThenTheOperatorSeesAFullUpdate(int scanned, int fetched)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(TheSummaryLine(), Does.Contain($"{ModeField}{SyncMode.Full}").IgnoreCase);
                Assert.That(TheSummaryLine(), Does.Contain($"{ScannedField}{scanned}"));
                Assert.That(TheSummaryLine(), Does.Contain($"{FetchedField}{fetched}"));
            }
        }

        private void ThenTheRefreshReportedAFullUpdateOf(SeededTeam team, int scanned, int fetched)
            => ThenTheRefreshReported(RefreshType.Team, team.Id, SyncMode.Full, scanned, fetched);

        private void ThenTheRefreshReportedAFullUpdateOf(SeededPortfolio portfolio, int scanned, int fetched)
            => ThenTheRefreshReported(RefreshType.Portfolio, portfolio.Id, SyncMode.Full, scanned, fetched);

        private void ThenTheRefreshReported(RefreshType type, int entityId, SyncMode mode, int scanned, int fetched)
        {
            var recorded = TheLastRefreshLogFor(type, entityId);

            Assert.That(recorded, Is.Not.Null, "The refresh recorded nothing at all.");
            using (Assert.EnterMultipleScope())
            {
                Assert.That(recorded!.Mode, Is.EqualTo(mode));
                Assert.That(recorded.RecordsScanned, Is.EqualTo(scanned));
                Assert.That(recorded.RecordsFetched, Is.EqualTo(fetched));
                Assert.That(recorded.Success, Is.True,
                    "A refresh that re-read the whole query because configuration moved is a successful refresh, not a failed one.");
            }
        }

        // --- Then: what the fingerprint remembers ---

        private void ThenTheTeamRemembersWhatItAskedFor(SeededTeam team)
            => Assert.That(TheStoredFetchFingerprintForTeam(team.Id), Is.Not.Null.And.Not.Empty,
                "A cycle that records no fingerprint leaves the next cycle with nothing to compare, so every later cycle is full "
                + "and the epic's second promise never arrives.");

        private void ThenThePortfolioRemembersWhatItAskedFor(SeededPortfolio portfolio)
            => Assert.That(TheStoredFetchFingerprintForPortfolio(portfolio.Id), Is.Not.Null.And.Not.Empty,
                "The portfolio half of the same promise.");

        // --- Then: what was kept and what was discarded ---

        private void ThenTheTeamKeptTheHistoryItRecorded(RecordedHistory history)
            => Assert.That(TheHistoryOf(history.WorkItemId), Is.EqualTo(history.Rendered),
                $"'{history.ReferenceId}' is the same item on the same tracker - only the question being asked about it changed. "
                + "Discarding stored work to answer 'the query changed' throws away transition history the tracker cannot give "
                + "back, to achieve what removed = stored - fetched already achieves on the very next full cycle.");

        private void ThenTheTeamStartedFromNothing(SeededTeam team, RecordedHistory history)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(TheStoredWorkItemsFor(team.Id), Is.Empty,
                    "The same reference id on a different tracker is a different item. Updating the stored copy in place merges "
                    + "two systems' work into one record, and nothing later in the cycle can tell them apart again.");
                Assert.That(TheStoredTransitionsFor(history.WorkItemId), Is.Empty,
                    "And the old system's history goes with it - keeping it would attribute the previous tracker's state changes "
                    + "to whatever the new one now calls the same id.");
            }
        }

        private void ThenThePortfolioStartedFromNothing(SeededPortfolio portfolio, string[] whatItHeld)
            => Assert.That(TheFeaturesInThePortfolio(portfolio.Id), Is.Empty,
                "The portfolio has no equivalent of the team's purge today, which is the asymmetry this slice resolves: one "
                + "question, two entities, one answer. A Feature carried across a connection change is the same reference id "
                + "claimed on a tracker that never issued it. Held before the edit: " + string.Join(",", whatItHeld));

        private void ThenThePortfolioStillHas(SeededPortfolio portfolio, params string[] referenceIds)
            => Assert.That(TheFeaturesInThePortfolio(portfolio.Id).ConvertAll(feature => feature.ReferenceId),
                Is.EquivalentTo(referenceIds),
                "The portfolio still reads the same tracker; only which Features it asks for changed. Discarding what is stored "
                + "loses every Feature's history to answer a question the next full cycle answers by itself.");

        // --- Reading storage and the log ---

        private string TheHistoryOf(int workItemId)
            => string.Join(
                " | ",
                TheStoredTransitionsFor(workItemId).ConvertAll(
                    transition => $"{transition.FromState}->{transition.ToState}@{transition.TransitionedAt:O}"));

        private string TheSummaryLine()
        {
            var summaries = TheOperatorVisibleLines
                .Where(line => line.Contains(SummaryMarker, StringComparison.OrdinalIgnoreCase))
                .ToList();

            Assert.That(summaries, Is.Not.Empty,
                "No update summary was written. Operator-visible lines: " + string.Join(" | ", TheOperatorVisibleLines));

            return summaries[0];
        }

        // --- The edits, as a table (the promise holds for every property, not for one) ---

        /// <summary>
        /// One editable setting, named the way an operator would describe it. <c>Apply</c> is handed a
        /// field-definition id that already exists on the entity's connection, because three of these
        /// settings are references to one.
        /// </summary>
        public sealed record TeamEdit(string What, Action<TeamSettingDto, int> Apply)
        {
            public override string ToString() => What;
        }

        public sealed record PortfolioEdit(string What, Action<PortfolioSettingDto, int> Apply)
        {
            public override string ToString() => What;
        }

        /// <summary>
        /// The team half of the widened fingerprint set. The connection reference is deliberately absent:
        /// it has its own scenario, because it is the one edit that also discards what is stored - which
        /// would leave "nothing stored" as a second, independent reason for the next cycle to be full and
        /// make this table stop discriminating.
        /// </summary>
        private static TeamEdit[] EveryTeamSettingThatChangesWhatIsFetched() =>
        [
            new("the query itself", (settings, _) => settings.DataRetrievalValue = "project = SOMEWHEREELSE"),
            new("which kinds of work count", (settings, _) => settings.WorkItemTypes = ["Story", "Bug"]),
            new("which states mean not started", (settings, _) => settings.ToDoStates = ["New", "Proposed"]),
            new("which states mean in progress", (settings, _) => settings.DoingStates = ["In Progress", "Committed"]),
            new("which states mean finished", (settings, _) => settings.DoneStates = ["Done", "Closed"]),
            new("how far back finished work still counts", (settings, _) => settings.DoneItemsCutoffDays = 90),
            new("which field names the parent", (settings, fieldId) =>
            {
                settings.ParentOverrideSource = SettingSource.Own;
                settings.ParentOverrideAdditionalFieldDefinitionId = fieldId;
            }),
            new("how one tracker state is read", (settings, _) => settings.StateMappings =
                [new StateMappingDto { Name = "In Progress", States = ["Dev", "Test"] }]),
        ];

        private static PortfolioEdit[] EveryPortfolioSettingThatChangesWhatIsFetched() =>
        [
            new("the query itself", (settings, _) => settings.DataRetrievalValue = "project = SOMEWHEREELSE"),
            new("which kinds of work count", (settings, _) => settings.WorkItemTypes = ["Epic", "Initiative"]),
            new("which states mean not started", (settings, _) => settings.ToDoStates = ["New", "Proposed"]),
            new("which states mean in progress", (settings, _) => settings.DoingStates = ["In Progress", "Committed"]),
            new("which states mean finished", (settings, _) => settings.DoneStates = ["Done", "Closed"]),
            new("how far back finished work still counts", (settings, _) => settings.DoneItemsCutoffDays = 90),
            new("which field names the parent", (settings, fieldId) =>
            {
                settings.ParentOverrideSource = SettingSource.Own;
                settings.ParentOverrideAdditionalFieldDefinitionId = fieldId;
            }),
            new("which field names the owning team", (settings, fieldId) =>
            {
                settings.FeatureOwnerSource = SettingSource.Own;
                settings.FeatureOwnerAdditionalFieldDefinitionId = fieldId;
            }),
            new("which field carries the size estimate", (settings, fieldId) =>
            {
                settings.SizeEstimateSource = SettingSource.Own;
                settings.SizeEstimateAdditionalFieldDefinitionId = fieldId;
            }),
            new("how one tracker state is read", (settings, _) => settings.StateMappings =
                [new StateMappingDto { Name = "In Progress", States = ["Dev", "Test"] }]),
        ];
    }
}
