using Lighthouse.Backend.Models;
using Lighthouse.Backend.Tests.TestHelpers;
using Lighthouse.Backend.Modules.WorkItems.Domain;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;

namespace Lighthouse.Backend.Tests.Modules.WorkItems.Domain
{
    /// <summary>
    /// A cheap refresh skips an item whose change stamp did not move, so an item stored under an older way of
    /// reading keeps what was read then. A reading version in the fingerprint gives every owner on that tracker
    /// exactly one full refresh after the upgrade, and leaves every other tracker's fingerprint alone so nobody
    /// else pays for it. Jira has one because parents were read from a single override field, Azure DevOps
    /// because only the first 200 revisions of an item were read.
    ///
    /// The digest a reading version results in is pinned to an exact value, so a later change of the version is
    /// a visible decision. The Jira digests in <c>FetchFingerprintPinnedDigestTest</c> and
    /// <c>FetchFingerprintAcrossTheConnectionDefaultsUpgradeTest</c> move with the Jira version and are
    /// re-pinned in the change that raises it. The digests of a tracker without a version must not move at all.
    /// </summary>
    [TestFixture]
    public class ReadingVersionFingerprintTest
    {
        private static readonly Dictionary<WorkTrackingSystems, (string Team, string Portfolio)> TheDigestsBeforeTheUpgrade = new()
        {
            [WorkTrackingSystems.Linear] = ("84866d55cd6efc072cafa3778f552239", "d598704e4cb277f4c2130ce7019d2cae"),
            [WorkTrackingSystems.Csv] = ("fa04b1f34de09f03ffc3e6b499c96c9b", "b3ab6134323d977db36b76e1cf86c1cb"),
            [WorkTrackingSystems.ServiceNow] = ("120a72199f268e6cc33a517ef1836092", "22ad2181303e509bf52ed10e725637c5"),
            [WorkTrackingSystems.KanbanAsCode] = ("8dc81aa523d04d56bd232b3c5650fa19", "f9eee24ba523caf4a36c1fa39f5cb65e"),
        };

        private const string AJiraTeamsFingerprintBeforeTheUpgrade = "550c254f514ed280b0950bf6930cfc58";

        private const string AJiraPortfoliosFingerprintBeforeTheUpgrade = "63438e52e318e6c8a26f9946f1d2975e";

        private const string AJiraTeamsFingerprintWithTheReadingVersion = "5ab2695899eb0536e5436eb47909a917";

        private const string AJiraPortfoliosFingerprintWithTheReadingVersion = "233d628bc02f4adb175670b8e692187e";

        private const string AnAzureDevOpsTeamsFingerprintBeforeTheUpgrade = "f48d8898f4bb88689e49e32cf2157900";

        private const string AnAzureDevOpsPortfoliosFingerprintBeforeTheUpgrade = "76e776854e9b34fd3161e7fc20a67610";

        private const string AnAzureDevOpsTeamsFingerprintWithTheReadingVersion = "084e6a8a19a8ea4306d0275dab7b8b78";

        private const string AnAzureDevOpsPortfoliosFingerprintWithTheReadingVersion = "ea1eca92100ba75c8f0c1a7dc0a31688";

        public static IEnumerable<WorkTrackingSystems> EveryTrackerWithoutAReadingVersion
            => Enum.GetValues<WorkTrackingSystems>().Where(tracker => tracker is not (WorkTrackingSystems.Jira or WorkTrackingSystems.AzureDevOps));

        [Test]
        public void A_Jira_Team_stored_before_the_upgrade_no_longer_matches_so_it_is_refreshed_in_full_once()
        {
            Assert.That(FetchFingerprint.For(ATeamOn(WorkTrackingSystems.Jira).OnItsConnection()), Is.Not.EqualTo(AJiraTeamsFingerprintBeforeTheUpgrade));
        }

        [Test]
        public void A_Jira_Portfolio_stored_before_the_upgrade_no_longer_matches_so_it_is_refreshed_in_full_once()
        {
            Assert.That(FetchFingerprint.For(APortfolioOn(WorkTrackingSystems.Jira).OnItsConnection()), Is.Not.EqualTo(AJiraPortfoliosFingerprintBeforeTheUpgrade));
        }

        [Test]
        public void A_Jira_Team_carries_exactly_the_fingerprint_the_reading_version_gives_it()
        {
            Assert.That(FetchFingerprint.For(ATeamOn(WorkTrackingSystems.Jira).OnItsConnection()), Is.EqualTo(AJiraTeamsFingerprintWithTheReadingVersion));
        }

        [Test]
        public void A_Jira_Portfolio_carries_exactly_the_fingerprint_the_reading_version_gives_it()
        {
            Assert.That(FetchFingerprint.For(APortfolioOn(WorkTrackingSystems.Jira).OnItsConnection()), Is.EqualTo(AJiraPortfoliosFingerprintWithTheReadingVersion));
        }

        [Test]
        public void An_Azure_DevOps_owner_stored_before_the_upgrade_no_longer_matches_so_it_is_refreshed_in_full_once()
        {
            var team = FetchFingerprint.For(ATeamOn(WorkTrackingSystems.AzureDevOps).OnItsConnection());
            var portfolio = FetchFingerprint.For(APortfolioOn(WorkTrackingSystems.AzureDevOps).OnItsConnection());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(team, Is.Not.EqualTo(AnAzureDevOpsTeamsFingerprintBeforeTheUpgrade));
                Assert.That(team, Is.EqualTo(AnAzureDevOpsTeamsFingerprintWithTheReadingVersion));
                Assert.That(portfolio, Is.Not.EqualTo(AnAzureDevOpsPortfoliosFingerprintBeforeTheUpgrade));
                Assert.That(portfolio, Is.EqualTo(AnAzureDevOpsPortfoliosFingerprintWithTheReadingVersion));
            }
        }

        [Test]
        public void Every_tracker_without_a_reading_version_has_its_stored_digests_pinned()
        {
            Assert.That(TheDigestsBeforeTheUpgrade.Keys, Is.EquivalentTo(EveryTrackerWithoutAReadingVersion),
                "A tracker added later must get its digests pinned here, or it could get a reading version unnoticed.");
        }

        [TestCaseSource(nameof(EveryTrackerWithoutAReadingVersion))]
        public void A_Team_on_any_other_tracker_keeps_its_stored_fingerprint_byte_for_byte(WorkTrackingSystems tracker)
        {
            Assert.That(FetchFingerprint.For(ATeamOn(tracker).OnItsConnection()), Is.EqualTo(TheDigestsBeforeTheUpgrade[tracker].Team));
        }

        [TestCaseSource(nameof(EveryTrackerWithoutAReadingVersion))]
        public void A_Portfolio_on_any_other_tracker_keeps_its_stored_fingerprint_byte_for_byte(WorkTrackingSystems tracker)
        {
            Assert.That(FetchFingerprint.For(APortfolioOn(tracker).OnItsConnection()), Is.EqualTo(TheDigestsBeforeTheUpgrade[tracker].Portfolio));
        }

        private static Team ATeamOn(WorkTrackingSystems tracker)
            => new()
            {
                Id = 31,
                Name = "Fraud Signals",
                DataRetrievalValue = "project = FRAUD",
                WorkItemTypes = ["Story"],
                ToDoStates = ["To Do"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
                WorkTrackingSystemConnectionId = 7,
                StoredOn = AConnectionTo(tracker),
            };

        private static Portfolio APortfolioOn(WorkTrackingSystems tracker)
            => new()
            {
                Id = 32,
                Name = "Fleet Platform",
                DataRetrievalValue = "project = FLEET",
                WorkItemTypes = ["Epic"],
                ToDoStates = ["Funnel"],
                DoingStates = ["Implementing"],
                DoneStates = ["Done"],
                WorkTrackingSystemConnectionId = 7,
                StoredOn = AConnectionTo(tracker),
            };

        private static WorkTrackingSystemConnection AConnectionTo(WorkTrackingSystems tracker)
            => new()
            {
                Id = 7,
                Name = "Tracker",
                WorkTrackingSystem = tracker,
                AuthenticationMethodKey = tracker switch
                {
                    WorkTrackingSystems.Jira => AuthenticationMethodKeys.JiraCloud,
                    WorkTrackingSystems.AzureDevOps => AuthenticationMethodKeys.AzureDevOpsPat,
                    WorkTrackingSystems.ServiceNow => AuthenticationMethodKeys.ServiceNowBasic,
                    WorkTrackingSystems.KanbanAsCode => AuthenticationMethodKeys.KanbanAsCodeOpen,
                    WorkTrackingSystems.Csv => AuthenticationMethodKeys.None,
                    _ => AuthenticationMethodKeys.LinearApiKey,
                },
            };
    }
}
