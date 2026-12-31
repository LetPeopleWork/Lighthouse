using System.Globalization;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Models.WorkItemRules;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Jira;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestDoubles;
using Microsoft.Extensions.Logging;
using Moq;
using System.Text.Json;
using Lighthouse.Backend.Modules.WorkItems.Domain;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Tests.TestHelpers;

namespace Lighthouse.Backend.Tests.Modules.WorkItems.Application
{
    /// <summary>
    /// A Team that reads no item types is not refreshed: a query narrowed by no type finds nothing, and storing that
    /// answer would remove every Work Item the Team holds. The operator is told why.
    /// </summary>
    [TestFixture]
    public class LeafUnitRefreshTest : WorkItemRefreshScenarios
    {
        [Test]
        public async Task A_Team_that_reads_no_item_types_is_kept_as_it_is_and_the_operator_is_told()
        {
            var logger = new RecordingLogger<LeafUnitRefresh>();
            var team = new Team { Id = 3, Name = "Atlantic", NeedsItemTypes = true };

            // Every collaborator is left out on purpose: a refresh that went past the check would fail on the first one.
            var outcome = await new LeafUnitRefresh(logger, null!, null!, null!, null!)
                .UpdateWorkItemsForTeam(new TeamOnItsConnection(team, new WorkTrackingSystemConnection()));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.SameAs(SyncOutcome.KeptBecauseItNeedsItemTypes));
                Assert.That(outcome.Reason, Is.EqualTo("needs item types"));
                Assert.That(logger.Written(Microsoft.Extensions.Logging.LogLevel.Information), Is.EqualTo(new List<string>
                {
                    "Not refreshing Atlantic: it reads no item types, so its data is kept until one is ticked",
                }));
            }
        }

        private const string TheRecordUnderAFeatureAndAnIncident = "ITEM-1";
        private const string TheRecordUnderTwoIncidents = "ITEM-2";
        private const string TheRecordWithOneLink = "ITEM-3";
        private const string TheRecordWithNoLink = "ITEM-4";
        private const string TheRecordThatSatStill = "ITEM-5";
        private const string TheRecordWithALinkToAFeature = "ITEM-6";
        private const int ThePlainField = 8;

        private static readonly ParentCandidate[] OneStoredFeature = [new ParentCandidate(TheStoredFeature, null)];

        private static readonly string[] EveryKindOfRecord =
            [TheRecordUnderAFeatureAndAnIncident, TheRecordUnderTwoIncidents, TheRecordWithOneLink, TheRecordWithNoLink];

        [Test]
        public async Task UpdateWorkItemsForTeam_NoExistingItems_AddsWorkItems()
        {
            var team = CreateTeam();

            AddWorkItemForTeam(team);
            AddWorkItemForTeam(team);

            workTrackingConnectorMock.Setup(x => x.GetWorkItemsForTeam(team.OnItsConnection(), CancellationToken.None)).ReturnsAsync(workItems.ToList());

            workItems.Clear();

            var subject = CreateSubject();

            await subject.UpdateWorkItemsForTeam(team.OnItsConnection());

            workItemRepositoryMock.Verify(x => x.Add(It.IsAny<WorkItem>()), Times.Exactly(2));
            workItemRepositoryMock.Verify(x => x.Update(It.IsAny<WorkItem>()), Times.Never);
            workItemRepositoryMock.Verify(x => x.Remove(It.IsAny<int>()), Times.Never);
            workItemRepositoryMock.Verify(x => x.Save(), Times.AtLeastOnce);
        }

        [Test]
        public async Task UpdateWorkItemsForTeam_ItemsExist_UpdatesWorkItems()
        {
            var team = CreateTeam();

            AddWorkItemForTeam(team);
            AddWorkItemForTeam(team);

            workTrackingConnectorMock.Setup(x => x.GetWorkItemsForTeam(team.OnItsConnection(), CancellationToken.None)).ReturnsAsync(workItems);

            var subject = CreateSubject();

            await subject.UpdateWorkItemsForTeam(team.OnItsConnection());

            workItemRepositoryMock.Verify(x => x.Update(It.IsAny<WorkItem>()), Times.Exactly(2));
            workItemRepositoryMock.Verify(x => x.Add(It.IsAny<WorkItem>()), Times.Never);
            workItemRepositoryMock.Verify(x => x.Remove(It.IsAny<int>()), Times.Never);
            workItemRepositoryMock.Verify(x => x.Save(), Times.AtLeastOnce);
        }

        [TestCase(2, 1)]
        [TestCase(1, 1)]
        [TestCase(0, 0)]
        public async Task A_leaf_unit_whose_items_another_leaf_unit_reads_too_warns_the_operator_once(int shared, int warnings)
        {
            var team = CreateTeam();
            workTrackingConnectorMock.Setup(x => x.GetWorkItemsForTeam(team.OnItsConnection(), CancellationToken.None)).ReturnsAsync([]);
            workItemRepositoryMock.Setup(x => x.CountItemsOfLeafUnitAlsoReadByAnother(team.Id)).Returns(shared);

            await CreateSubject().UpdateWorkItemsForTeam(team.OnItsConnection());

            var sharedWarnings = whatTheRefreshWrote.Warnings.Where(line => line.Contains("also read by another leaf unit")).ToList();
            Assert.That(sharedWarnings, Has.Count.EqualTo(warnings));
            if (warnings > 0)
            {
                Assert.That(sharedWarnings[0], Does.StartWith($"{shared} Work Items of {team.Name}"));
            }
        }

        [Test]
        public async Task UpdateWorkItemsForTeam_ItemsDontExistAnymore_RemovesWorkItems()
        {
            var team = CreateTeam();

            AddWorkItemForTeam(team);
            AddWorkItemForTeam(team);

            workTrackingConnectorMock.Setup(x => x.GetWorkItemsForTeam(team.OnItsConnection(), CancellationToken.None)).ReturnsAsync([]);

            var subject = CreateSubject();

            await subject.UpdateWorkItemsForTeam(team.OnItsConnection());

            workItemRepositoryMock.Verify(x => x.Remove(It.IsAny<int>()), Times.Exactly(2));
            workItemRepositoryMock.Verify(x => x.Add(It.IsAny<WorkItem>()), Times.Never);
            workItemRepositoryMock.Verify(x => x.Update(It.IsAny<WorkItem>()), Times.Never);
            workItemRepositoryMock.Verify(x => x.Save(), Times.AtLeastOnce);
        }

        [Test]
        public void UpdateWorkItemsForTeam_TrackerCouldNotBeAsked_RemovesNothing()
        {
            var team = CreateTeam();

            AddWorkItemForTeam(team);
            AddWorkItemForTeam(team);

            workTrackingConnectorMock.Setup(x => x.GetWorkItemsForTeam(team.OnItsConnection(), CancellationToken.None))
                .ThrowsAsync(new InvalidOperationException("The tracker could not be asked."));

            var subject = CreateSubject();

            Assert.That(async () => await subject.UpdateWorkItemsForTeam(team.OnItsConnection()),
                Throws.Exception,
                "A cycle that could not read the tracker has to fail rather than complete. One team's update "
                + "is skipped and retried; the alternative is a cycle that reports success having emptied it.");

            workItemRepositoryMock.Verify(x => x.Remove(It.IsAny<int>()), Times.Never,
                "Removal is a set difference against what the query returned. Run against a fetch that threw, "
                + "it deletes every Work Item the team has - and their blocked spells do not come back.");
        }

        /// <summary>
        /// Jira would not hand over its status list, so the refresh cannot tell which state each item is in.
        /// What the Team already holds has to stay exactly as it was, and the fingerprint must not move on,
        /// so the next refresh is retried the same way: the sentence shown to the administrator promises it.
        /// </summary>
        [Test]
        public async Task UpdateWorkItemsForTeam_JiraStatusListCouldNotBeRead_LeavesTheStoredWorkItemsAsTheyWere()
        {
            var team = CreateTeam();
            fetchStates.Hold(team, "fingerprint-of-the-last-refresh");

            AddWorkItemForTeam(team);
            AddWorkItemForTeam(team);
            var held = workItems.Select(item => (item.ReferenceId, item.State, item.Type, item.StateCategory)).ToList();

            workTrackingConnectorMock.Setup(x => x.GetWorkItemsForTeam(team.OnItsConnection(), CancellationToken.None))
                .ThrowsAsync(JiraReadException.StatusListRefused(
                    JiraReadException.ReadFor.TeamRefresh, System.Net.HttpStatusCode.ServiceUnavailable, "{}"));

            var subject = CreateSubject();

            await Assert.ThatAsync(() => subject.UpdateWorkItemsForTeam(team.OnItsConnection()), Throws.InstanceOf<JiraReadException>());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(workItems.Select(item => (item.ReferenceId, item.State, item.Type, item.StateCategory)), Is.EqualTo(held));
                Assert.That(fetchStates.Of(team), Is.EqualTo("fingerprint-of-the-last-refresh"));
            }

            workItemRepositoryMock.Verify(x => x.Add(It.IsAny<WorkItem>()), Times.Never);
            workItemRepositoryMock.Verify(x => x.Update(It.IsAny<WorkItem>()), Times.Never);
            workItemRepositoryMock.Verify(x => x.Remove(It.IsAny<int>()), Times.Never);
            workItemRepositoryMock.Verify(x => x.Save(), Times.Never);
        }

        /// <summary>
        /// A cheap refresh downloads only the records whose remote stamp moved, and it is the refresh an
        /// instance runs by default - so the count it reports has to be taken from that download. Reporting
        /// none would tell every operator on the cheap path that their tracker is in perfect order.
        ///
        /// The mode is asserted beside the count because without it this fixture could quietly fall back to
        /// the whole-query path and keep passing there, leaving the cheap path unread.
        /// </summary>
        [Test]
        public async Task UpdateWorkItemsForTeam_CheaperRefresh_CountsWhatItDownloadedAndCouldNotPlace()
        {
            const string theRecordThatMoved = "ITEM-1";
            const string theRecordThatSatStill = "ITEM-2";
            var whenEveryStoredRecordLastChanged = new DateTime(2026, 8, 1, 9, 0, 0, DateTimeKind.Utc);
            var whenTheRecordThatMovedChanged = whenEveryStoredRecordLastChanged.AddDays(30);

            var team = CreateTeam();
            fetchStates.Hold(team, FetchFingerprint.For(team.OnItsConnection()));

            AddStampedWorkItemForTeam(team, theRecordThatMoved, whenEveryStoredRecordLastChanged);
            AddStampedWorkItemForTeam(team, theRecordThatSatStill, whenEveryStoredRecordLastChanged);

            TheTrackerCanBeScanned();

            workTrackingConnectorMock
                .As<IIncrementalSource>().Setup(connector => connector.SweepWorkItemsForTeam(team.OnItsConnection(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([
                    new RemoteRecordStamp(theRecordThatMoved, whenTheRecordThatMovedChanged),
                    new RemoteRecordStamp(theRecordThatSatStill, whenEveryStoredRecordLastChanged)]);

            workTrackingConnectorMock
                .As<IIncrementalSource>().Setup(connector => connector.GetWorkItemsForTeam(team.OnItsConnection(), It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([ADownloadThatNobodyCouldPlace(theRecordThatMoved, whenTheRecordThatMovedChanged)]);

            featureRepositoryMock
                .Setup(repository => repository.GetStoredFeatureCreatedDates())
                .Returns(new StoredFeatures(new Dictionary<string, DateTime?>()));

            var subject = CreateSubject();

            var outcome = await subject.UpdateWorkItemsForTeam(team.OnItsConnection());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome.Mode, Is.EqualTo(SyncMode.Delta),
                    "positive control: one stored record moved and the other did not, so this refresh has to be the cheap one - "
                    + "on the whole-query path the count below is already covered and proves nothing.");
                Assert.That(outcome.RecordsWhoseLinksNamedMoreThanOneParent, Is.EqualTo(1),
                    "The one record this refresh downloaded came back with links naming two parents, and a row that says none "
                    + "sends whoever reads refresh history looking for a tracker problem that is right in front of them.");
            }
        }

        /// <summary>
        /// A whole-query refresh judges every link against the stored Features, and counts as placed or not
        /// placed only the records whose links named several issues. A record no link could place hangs
        /// under the next source that has a parent, never a guess from its links.
        /// </summary>
        [Test]
        public async Task UpdateWorkItemsForTeam_FullRefresh_PlacesEveryLinkAndCountsOnlyTheRecordsWhoseLinksNameSeveralIssues()
        {
            var team = CreateTeam();
            team.OwnParentOverride(TheFieldThatNamesTheLinkType);

            workTrackingConnectorMock
                .Setup(connector => connector.GetWorkItemsForTeam(team.OnItsConnection(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(ADownloadOfEveryKindOfRecord(TheFirstReadingDay));
            TheStoredFeaturesAre(TheStoredFeature);

            var subject = CreateSubject();

            var outcome = await subject.UpdateWorkItemsForTeam(team.OnItsConnection());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome.Mode, Is.EqualTo(SyncMode.Full),
                    "positive control: this fixture is about the whole-query path, so it has to have taken it.");
                ThePlacingStepCountedOnlyTheRecordsWhoseLinksNameSeveralIssues(outcome);
            }

            featureRepositoryMock.Verify(repository => repository.GetStoredFeatureCreatedDates(), Times.Once,
                "One read of the stored Features answers every record of the fetch; one per record would be a query per Work Item.");
        }

        /// <summary>
        /// The cheap refresh places what it downloaded in exactly the same way, and counts nothing it did
        /// not download: the record that sat still is neither placed nor counted.
        /// </summary>
        [Test]
        public async Task UpdateWorkItemsForTeam_CheaperRefresh_PlacesAndCountsOnlyTheRecordsItDownloaded()
        {
            var whenEveryStoredRecordLastChanged = TheFirstReadingDay.AddDays(-30);

            var team = CreateTeam();
            team.OwnParentOverride(TheFieldThatNamesTheLinkType);
            fetchStates.Hold(team, FetchFingerprint.For(team.OnItsConnection()));

            foreach (var referenceId in EveryKindOfRecord)
            {
                AddStampedWorkItemForTeam(team, referenceId, whenEveryStoredRecordLastChanged);
            }

            AddStampedWorkItemForTeam(team, TheRecordThatSatStill, whenEveryStoredRecordLastChanged);

            TheTrackerCanBeScanned();

            workTrackingConnectorMock
                .As<IIncrementalSource>().Setup(connector => connector.SweepWorkItemsForTeam(team.OnItsConnection(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([
                    .. EveryKindOfRecord.Select(referenceId => new RemoteRecordStamp(referenceId, TheFirstReadingDay)),
                    new RemoteRecordStamp(TheRecordThatSatStill, whenEveryStoredRecordLastChanged)]);

            workTrackingConnectorMock
                .As<IIncrementalSource>().Setup(connector => connector.GetWorkItemsForTeam(team.OnItsConnection(), It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(ADownloadOfEveryKindOfRecord(TheFirstReadingDay));
            TheStoredFeaturesAre(TheStoredFeature);

            var subject = CreateSubject();

            var outcome = await subject.UpdateWorkItemsForTeam(team.OnItsConnection());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome.Mode, Is.EqualTo(SyncMode.Delta),
                    "positive control: four stored records moved and one did not, so this refresh has to be the cheap one.");
                ThePlacingStepCountedOnlyTheRecordsWhoseLinksNameSeveralIssues(outcome);
                Assert.That(WhatTheStoredRecordShows(TheRecordThatSatStill), Is.EqualTo((string.Empty, (string?)null)),
                    "A record the refresh did not download is not read, so nothing about it can have changed.");
            }

            featureRepositoryMock.Verify(repository => repository.GetStoredFeatureCreatedDates(), Times.Once,
                "One read of the stored Features answers every record the cheap refresh downloaded.");
        }

        /// <summary>
        /// A connector that can sweep is asked, per connection, whether it can sweep this one. When the answer
        /// is no, the refresh downloads the whole query: it neither sweeps nor asks for records by key.
        /// </summary>
        [Test]
        public async Task UpdateWorkItemsForTeam_ConnectorCannotSweepThisConnection_DownloadsTheWholeQueryWithoutSweeping()
        {
            var whenEveryStoredRecordLastChanged = TheFirstReadingDay.AddDays(-30);

            var team = CreateTeam();
            fetchStates.Hold(team, FetchFingerprint.For(team.OnItsConnection()));
            AddStampedWorkItemForTeam(team, TheRecordThatSatStill, whenEveryStoredRecordLastChanged);

            TheTrackerCannotBeScannedOnThisConnection();

            var incrementalSource = workTrackingConnectorMock.As<IIncrementalSource>();
            incrementalSource
                .Setup(connector => connector.SweepWorkItemsForTeam(team.OnItsConnection(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([new RemoteRecordStamp(TheRecordThatSatStill, whenEveryStoredRecordLastChanged)]);
            workTrackingConnectorMock
                .Setup(connector => connector.GetWorkItemsForTeam(team.OnItsConnection(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([ARecordWithNoLinks(TheRecordThatSatStill, whenEveryStoredRecordLastChanged)]);

            var outcome = await CreateSubject().UpdateWorkItemsForTeam(team.OnItsConnection());

            Assert.That(outcome.Mode, Is.EqualTo(SyncMode.Full));
            incrementalSource.Verify(connector => connector.SweepWorkItemsForTeam(It.IsAny<TeamOnItsConnection>(), It.IsAny<CancellationToken>()), Times.Never);
            incrementalSource.Verify(connector => connector.GetWorkItemsForTeam(It.IsAny<TeamOnItsConnection>(), It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()), Times.Never);
            workTrackingConnectorMock.Verify(connector => connector.GetWorkItemsForTeam(team.OnItsConnection(), It.IsAny<CancellationToken>()), Times.Once);
        }

        /// <summary>
        /// A lone link is judged against the stored Features like several are, but nobody is told about it:
        /// the counts and the warning lines say links named more than one issue, and these did not.
        /// </summary>
        [Test]
        public async Task UpdateWorkItemsForTeam_ADownloadOfSingleLinks_GivesZeroCountsAndNoWarningLines()
        {
            var team = ATeamReadingLinksThenItsOwnParent();
            TheTeamDownloads(team, [
                ADownload(TheRecordWithOneLink, TheLoneLink, OneIncident, TheLoneLink, TheFirstReadingDay),
                ADownload(TheRecordWithALinkToAFeature, TheStoredFeature, OneStoredFeature, TheStoredFeature, TheFirstReadingDay)]);
            TheStoredFeaturesAre(TheStoredFeature);

            var outcome = await CreateSubject().UpdateWorkItemsForTeam(team.OnItsConnection());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome.RecordsPlacedFromLinksNamingMoreThanOneParent, Is.Zero);
                Assert.That(outcome.RecordsWhoseLinksNamedMoreThanOneParent, Is.Zero);
                Assert.That(whatTheRefreshWrote.Warnings, Is.Empty);
                Assert.That(WhatTheStoredRecordShows(TheRecordWithALinkToAFeature), Is.EqualTo((TheStoredFeature, (string?)TheStoredFeature)),
                    "positive control: the lone Feature was judged and kept, so the silence above is not the placing step having been skipped.");
                Assert.That(WhatTheStoredRecordShows(TheRecordWithOneLink), Is.EqualTo((TheTrackersOwnParent, (string?)string.Empty)),
                    "positive control: the lone incident was judged and left behind, and that adds no count and no line either.");
            }
        }

        /// <summary>
        /// A record whose link names nothing the instance holds is not stuck on it: the next reading decides,
        /// and a field's value yields even though it names no Feature either.
        /// </summary>
        [Test]
        public async Task UpdateWorkItemsForTeam_ARecordWhoseOnlyLinkIsNoStoredFeature_FallsThroughToTheNextReading()
        {
            const string theNextFieldsValue = "INC-7001";
            var team = ATeamReadingLinksThenItsOwnParent();
            var download = ADownload(TheRecordWithOneLink, TheLoneLink, OneIncident, TheLoneLink, TheFirstReadingDay);
            download.ParentReadings = ParentReadings.Of(
                ALinkEntryReading(OneIncident),
                new ParentReadingAt(ParentSourceEntry.Field(ThePlainField), ParentReading.FieldValue(theNextFieldsValue)));
            download.AdditionalFieldValues[ThePlainField] = theNextFieldsValue;
            TheTeamDownloads(team, [download]);
            TheStoredFeaturesAre(TheStoredFeature);

            await CreateSubject().UpdateWorkItemsForTeam(team.OnItsConnection());

            var stored = workItems.Single(workItem => workItem.ReferenceId == TheRecordWithOneLink);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(stored.ParentReferenceId, Is.EqualTo(theNextFieldsValue));
                Assert.That(stored.AdditionalFieldValues[TheFieldThatNamesTheLinkType], Is.Empty,
                    "The link did not win, so its field shows no key anybody would go looking for.");
                Assert.That(stored.AdditionalFieldValues[ThePlainField], Is.EqualTo(theNextFieldsValue),
                    "A field's value is the tracker's and stays as it is.");
            }
        }

        /// <summary>
        /// The connector cannot see the stored Features, so it hangs a record under its lone link at face
        /// value. When that link fails the test and nothing else yields, the key is taken back: the record
        /// has no parent, rather than one nobody can find.
        /// </summary>
        [Test]
        public async Task UpdateWorkItemsForTeam_AProvisionalParentThatFailsTheFeatureTest_IsTakenBack()
        {
            var team = ATeamReadingLinksThenItsOwnParent();
            var download = ADownload(TheRecordWithOneLink, TheLoneLink, OneIncident, TheLoneLink, TheFirstReadingDay);
            download.ParentReadings = ParentReadings.Of(ALinkEntryReading(OneIncident));
            TheTeamDownloads(team, [download]);
            TheStoredFeaturesAre(TheStoredFeature);

            await CreateSubject().UpdateWorkItemsForTeam(team.OnItsConnection());

            Assert.That(WhatTheStoredRecordShows(TheRecordWithOneLink), Is.EqualTo((string.Empty, (string?)string.Empty)));
        }

        /// <summary>
        /// One refresh of a mixed download: the placing step writes the record that needed it, and no other
        /// record differs in any member, whether its parent came from a field, from the tracker, or it
        /// carries no readings at all, as everything Linear and CSV hand over does.
        /// </summary>
        [Test]
        public async Task UpdateWorkItemsForTeam_RecordsNeedingNoStoredFeatures_AreEqualBeforeAndAfterThePlacement()
        {
            var team = ATeamReadingLinksThenItsOwnParent();
            var theRecordsThatNeedNothing = TheRecordsThatNeedNoStoredFeatures();
            var before = theRecordsThatNeedNothing.ConvertAll(EveryMemberOf);
            TheTeamDownloads(team, [
                .. theRecordsThatNeedNothing,
                ADownload(TheRecordUnderAFeatureAndAnIncident, TheTrackersOwnParent, AStoredFeatureAndAnIncident, string.Empty, TheFirstReadingDay)]);
            TheStoredFeaturesAre(TheStoredFeature);

            await CreateSubject().UpdateWorkItemsForTeam(team.OnItsConnection());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(WhatTheStoredRecordShows(TheRecordUnderAFeatureAndAnIncident), Is.EqualTo((TheStoredFeature, (string?)TheStoredFeature)),
                    "positive control: the placing step did run on this download.");
                Assert.That(theRecordsThatNeedNothing.ConvertAll(EveryMemberOf), Is.EqualTo(before));
            }
        }

        /// <summary>
        /// A refresh where no record has a link to judge has no question to answer, so it does not ask the
        /// database which Features it holds.
        /// </summary>
        [Test]
        public async Task UpdateWorkItemsForTeam_NoRecordNeedsTheStoredFeatures_NeverReadsThem()
        {
            var team = ATeamReadingLinksThenItsOwnParent();
            TheTeamDownloads(team, TheRecordsThatNeedNoStoredFeatures());

            var outcome = await CreateSubject().UpdateWorkItemsForTeam(team.OnItsConnection());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome.RecordsPlacedFromLinksNamingMoreThanOneParent, Is.Zero);
                Assert.That(outcome.RecordsWhoseLinksNamedMoreThanOneParent, Is.Zero);
            }

            featureRepositoryMock.Verify(repository => repository.GetStoredFeatureCreatedDates(), Times.Never,
                "Nothing needed placing, so a read of every stored Feature would be a query spent on no question.");
        }

        /// <summary>
        /// Judging links only ever reads: the Features Lighthouse holds are asked questions, and a Team's
        /// refresh writes none of them.
        /// </summary>
        [Test]
        public async Task UpdateWorkItemsForTeam_SeveralRecordsNeedTheStoredFeatures_ReadsThemOnceAndWritesNoneOfThem()
        {
            var team = ATeamReadingLinksThenItsOwnParent();
            TheTeamDownloads(team, ADownloadOfEveryKindOfRecord(TheFirstReadingDay));
            TheStoredFeaturesAre(TheStoredFeature);

            await CreateSubject().UpdateWorkItemsForTeam(team.OnItsConnection());

            featureRepositoryMock.Verify(repository => repository.GetStoredFeatureCreatedDates(), Times.Once);
            featureRepositoryMock.Verify(repository => repository.Add(It.IsAny<Feature>()), Times.Never);
        }

        /// <summary>
        /// A record that lists two link entries is still one record: it is counted once, by the links that
        /// won or else by the links that were passed over, and links naming one issue are never what it is
        /// counted by.
        /// </summary>
        [TestCase(new[] { "INC-5620" }, new[] { TheStoredFeature, "INC-5602" }, 1, 0, TheStoredFeature, TestName = "A lone link fails and the several behind it place the record")]
        [TestCase(new[] { "INC-5602", "INC-5610" }, new[] { TheStoredFeature }, 0, 1, TheStoredFeature, TestName = "Several links fail and the lone link behind them places the record")]
        [TestCase(new[] { "INC-5602", "INC-5610" }, new[] { "INC-5620", "INC-5630" }, 0, 1, "", TestName = "Two sets of several links both fail")]
        [TestCase(new[] { TheStoredFeature }, new[] { "INC-5602", "INC-5610" }, 0, 0, TheStoredFeature, TestName = "A lone link wins and the several behind it are never read")]
        public async Task UpdateWorkItemsForTeam_TwoLinkEntries_CountTheRecordOnce(string[] first, string[] second, int placed, int notPlaced, string parent)
        {
            var team = ATeamReadingLinksThenItsOwnParent();
            var download = ADownload(TheRecordWithOneLink, string.Empty, [], string.Empty, TheFirstReadingDay);
            download.ParentReadings = ParentReadings.Of(
                ALinkEntryReading([.. first.Select(key => new ParentCandidate(key, null))]),
                new ParentReadingAt(ParentSourceEntry.Field(ThePlainField), ParentReading.LinkCandidates(ParentResolution.From(second))));
            TheTeamDownloads(team, [download]);
            TheStoredFeaturesAre(TheStoredFeature);

            var outcome = await CreateSubject().UpdateWorkItemsForTeam(team.OnItsConnection());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome.RecordsPlacedFromLinksNamingMoreThanOneParent, Is.EqualTo(placed));
                Assert.That(outcome.RecordsWhoseLinksNamedMoreThanOneParent, Is.EqualTo(notPlaced));
                Assert.That(workItems.Single().ParentReferenceId, Is.EqualTo(parent));
            }
        }

        /// <summary>
        /// When somebody asks why an item hangs where it does, one line per fetch says which list was read
        /// and how many records each position of it decided, instead of one line per item.
        /// </summary>
        [Test]
        public async Task UpdateWorkItemsForTeam_ADownloadWithReadings_WritesOneDebugLineNamingTheListAndTheCountAtEachPosition()
        {
            var team = ATeamReadingLinksThenItsOwnParent();
            team.Name = "Payments";
            var theRecordNothingYieldsFor = ADownload(TheRecordThatSatStill, string.Empty, OneIncident, string.Empty, TheFirstReadingDay);
            theRecordNothingYieldsFor.ParentReadings = ParentReadings.Of(ALinkEntryReading(OneIncident));
            TheTeamDownloads(team, [.. ADownloadOfEveryKindOfRecord(TheFirstReadingDay), theRecordNothingYieldsFor]);
            TheStoredFeaturesAre(TheStoredFeature);

            await CreateSubject().UpdateWorkItemsForTeam(team.OnItsConnection());

            Assert.That(TheParentSourceLines(), Is.EqualTo(new[]
            {
                $"Parent sources for Team \"Payments\": F:{TheFieldThatNamesTheLinkType},P; 5 records resolved by position 1: 1, 2: 3, none: 1; 4 fell through to stored-Feature placement",
            }));
        }

        [Test]
        public async Task UpdateWorkItemsForTeam_NoRecordNeedsTheStoredFeatures_StillWritesTheDebugLine()
        {
            var team = ATeamReadingLinksThenItsOwnParent();
            team.Name = "Payments";
            TheTeamDownloads(team, [ADownload(TheRecordWithNoLink, TheTrackersOwnParent, [], string.Empty, TheFirstReadingDay)]);

            await CreateSubject().UpdateWorkItemsForTeam(team.OnItsConnection());

            Assert.That(TheParentSourceLines(), Is.EqualTo(new[]
            {
                $"Parent sources for Team \"Payments\": F:{TheFieldThatNamesTheLinkType},P; 1 record resolved by position 1: 0, 2: 1, none: 0; 0 fell through to stored-Feature placement",
            }));
        }

        [Test]
        public async Task UpdateWorkItemsForTeam_RecordsWithNoReadings_AreLeftOutOfTheDebugLine()
        {
            var team = ATeamReadingLinksThenItsOwnParent();
            TheTeamDownloads(team, [
                ADownload(TheRecordWithNoLink, TheTrackersOwnParent, [], string.Empty, TheFirstReadingDay),
                ARecordWithNoReadings("ITEM-90")]);

            await CreateSubject().UpdateWorkItemsForTeam(team.OnItsConnection());

            Assert.That(TheParentSourceLines().Single(), Does.Contain("; 1 record resolved by position"));
        }

        [Test]
        public async Task UpdateWorkItemsForTeam_ADownloadWithNoReadingsAtAll_WritesNoDebugLine()
        {
            var team = CreateTeam();
            TheTeamDownloads(team, [ARecordWithNoReadings("ITEM-90")]);

            await CreateSubject().UpdateWorkItemsForTeam(team.OnItsConnection());

            Assert.That(TheParentSourceLines(), Is.Empty,
                "Linear and CSV hand over no readings, so a line about them would describe a list nobody read.");
        }

        private List<string> TheParentSourceLines()
            => [.. whatTheRefreshWrote.Written(LogLevel.Debug).Where(line => line.StartsWith("Parent sources for ", StringComparison.Ordinal))];

        private Team ATeamReadingLinksThenItsOwnParent()
        {
            var team = CreateTeam();
            team.OwnParentOverride(TheFieldThatNamesTheLinkType);

            return team;
        }

        private void TheTeamDownloads(Team team, List<WorkItem> download)
            => workTrackingConnectorMock
                .Setup(connector => connector.GetWorkItemsForTeam(team.OnItsConnection(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(download);

        private static List<WorkItem> TheRecordsThatNeedNoStoredFeatures()
        {
            var aFieldValueWins = ADownload("ITEM-91", "INC-7001", OneIncident, string.Empty, TheFirstReadingDay);
            aFieldValueWins.ParentReadings = ParentReadings.Of(
                new ParentReadingAt(ParentSourceEntry.Field(ThePlainField), ParentReading.FieldValue("INC-7001")),
                ALinkEntryReading(OneIncident));

            return
            [
                aFieldValueWins,
                ADownload(TheRecordWithNoLink, TheTrackersOwnParent, [], string.Empty, TheFirstReadingDay),
                ARecordWithNoReadings("ITEM-92"),
            ];
        }

        /// <summary>What Linear and CSV hand over: the parent the tracker gave, and no readings behind it.</summary>
        private static WorkItem ARecordWithNoReadings(string referenceId)
            => new()
            {
                ReferenceId = referenceId,
                State = "To Do",
                StateCategory = StateCategories.ToDo,
                LastChangedRemote = TheFirstReadingDay,
                ParentReferenceId = TheTrackersOwnParent,
            };

        /// <summary>
        /// Every public member, read by reflection so a member added later is covered, and each Additional
        /// Field value as its own entry, so a write to one of them cannot hide inside the dictionary.
        /// </summary>
        private static Dictionary<string, object?> EveryMemberOf(WorkItem record)
        {
            var members = typeof(WorkItem).GetProperties()
                .Where(member => member.Name != nameof(WorkItem.AdditionalFieldValues))
                .ToDictionary(member => member.Name, member => member.GetValue(record));

            foreach (var (field, value) in record.AdditionalFieldValues)
            {
                members[$"AdditionalField:{field}"] = value;
            }

            return members;
        }

        private void ThePlacingStepCountedOnlyTheRecordsWhoseLinksNameSeveralIssues(SyncOutcome outcome)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome.RecordsPlacedFromLinksNamingMoreThanOneParent, Is.EqualTo(1),
                    "One downloaded record named a stored Feature and an incident, so one was placed.");
                Assert.That(outcome.RecordsWhoseLinksNamedMoreThanOneParent, Is.EqualTo(1),
                    "One downloaded record named two incidents and no stored Feature, so one could not be placed.");
                Assert.That(WhatTheStoredRecordShows(TheRecordUnderAFeatureAndAnIncident), Is.EqualTo((TheStoredFeature, (string?)TheStoredFeature)),
                    "The placed record hangs under the Feature, and the Additional Field shows the key that was used.");
                Assert.That(WhatTheStoredRecordShows(TheRecordUnderTwoIncidents), Is.EqualTo((TheTrackersOwnParent, (string?)string.Empty)),
                    "A record its links could not place hangs under the next source, here the tracker's own parent, and the link's field shows nothing.");
                Assert.That(WhatTheStoredRecordShows(TheRecordWithOneLink), Is.EqualTo((TheTrackersOwnParent, (string?)string.Empty)),
                    "A lone link to something that is no stored Feature is judged like several: the record moves on to the next source.");
                Assert.That(whatTheRefreshWrote.Warnings.Where(line => line.Contains(TheRecordWithOneLink, StringComparison.Ordinal)), Is.Empty,
                    "The lines say the links name more than one issue, which a lone link does not.");
                Assert.That(WhatTheStoredRecordShows(TheRecordWithNoLink), Is.EqualTo((TheTrackersOwnParent, (string?)string.Empty)),
                    "A record with no link is not a question: the record keeps exactly what the tracker gave it.");
            }
        }

        private (string Parent, string? Shown) WhatTheStoredRecordShows(string referenceId)
        {
            var stored = workItems.Single(workItem => workItem.ReferenceId == referenceId);

            return (stored.ParentReferenceId, stored.AdditionalFieldValues.GetValueOrDefault(TheFieldThatNamesTheLinkType));
        }

        private static List<WorkItem> ADownloadOfEveryKindOfRecord(DateTime lastChangedRemote)
            =>
            [
                ADownload(TheRecordUnderAFeatureAndAnIncident, TheTrackersOwnParent, AStoredFeatureAndAnIncident, string.Empty, lastChangedRemote),
                ADownload(TheRecordUnderTwoIncidents, TheTrackersOwnParent, TwoIssuesNobodyHoldsAsAFeature, string.Empty, lastChangedRemote),
                ADownload(TheRecordWithOneLink, TheLoneLink, OneIncident, TheLoneLink, lastChangedRemote),
                ADownload(TheRecordWithNoLink, TheTrackersOwnParent, [], string.Empty, lastChangedRemote),
            ];

        private static WorkItem ADownload(string referenceId, string trackersOwnParent, ParentCandidate[] candidates, string shown, DateTime lastChangedRemote)
            => new()
            {
                ReferenceId = referenceId,
                State = "To Do",
                StateCategory = StateCategories.ToDo,
                LastChangedRemote = lastChangedRemote,
                ParentReferenceId = trackersOwnParent,
                ParentReadings = ReadingsOf(candidates),
                AdditionalFieldValues = { [TheFieldThatNamesTheLinkType] = shown },
            };

        [Test]
        public async Task UpdateWorkItemsForTeam_FullRefreshWhereARecordCarriesAFinding_ReportsItOnceUnderTheTeamsName()
        {
            var team = CreateTeam();
            var finding = new RefreshFinding(RefreshFindingKind.RelationTypeCannotBeReadHere, RefreshFindingSetting.ParentOverrideField, "Contoso.DependsOn-Forward", []);

            workTrackingConnectorMock
                .Setup(connector => connector.GetWorkItemsForTeam(team.OnItsConnection(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([
                    new WorkItem { ReferenceId = "ITEM-1", Team = team, TeamId = team.Id, RefreshFindings = [finding] },
                    new WorkItem { ReferenceId = "ITEM-2", Team = team, TeamId = team.Id, RefreshFindings = [finding] },
                ]);

            var outcome = await CreateSubject().UpdateWorkItemsForTeam(team.OnItsConnection());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome.Findings, Is.EqualTo(new[] { finding }),
                    "Refresh History reads a Team's findings off what its refresh returns, once per kind and setting.");
                Assert.That(whatTheRefreshWrote.Warnings, Has.One.EqualTo(
                    $"Team {team.Name}: its Parent sources list names 'Contoso.DependsOn-Forward', an Azure DevOps relation type, "
                    + "which only the Dependency Field reads, so it was skipped."));
            }
        }

        [Test]
        public async Task UpdateWorkItemsForTeam_ConnectorReturnsSameItemTwice_PersistsItemOnceWithoutDuplicatingTransitions()
        {
            var team = CreateTeam();
            var duplicates = CreateSameItemReturnedTwice(team, "Doing", new DateTime(2026, 7, 20, 8, 0, 0, DateTimeKind.Utc));
            AssignIdentitiesOnSave();

            workTrackingConnectorMock.Setup(x => x.GetWorkItemsForTeam(team.OnItsConnection(), CancellationToken.None)).ReturnsAsync(duplicates);

            var subject = CreateSubject();
            await subject.UpdateWorkItemsForTeam(team.OnItsConnection());

            var persisted = workItems.Where(wi => wi.ReferenceId == duplicates[0].ReferenceId).ToList();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(persisted, Has.Count.EqualTo(1));
                Assert.That(storedTransitions, Has.Count.EqualTo(1));
            }
        }

        [Test]
        public async Task UpdateWorkItemsForTeam_ConnectorReturnsSameItemTwice_FollowUpSyncStillPersistsItemOnce()
        {
            var team = CreateTeam();
            var duplicates = CreateSameItemReturnedTwice(team, "Doing", new DateTime(2026, 7, 20, 8, 0, 0, DateTimeKind.Utc));
            AssignIdentitiesOnSave();

            workTrackingConnectorMock.Setup(x => x.GetWorkItemsForTeam(team.OnItsConnection(), CancellationToken.None)).ReturnsAsync(duplicates);

            var subject = CreateSubject();
            await subject.UpdateWorkItemsForTeam(team.OnItsConnection());
            await subject.UpdateWorkItemsForTeam(team.OnItsConnection());

            var persisted = workItems.Where(wi => wi.ReferenceId == duplicates[0].ReferenceId).ToList();
            Assert.That(persisted, Has.Count.EqualTo(1));
        }

        [Test]
        public async Task RefreshWorkItems_DerivesCurrentStateEnteredAt_FromLatestMatchingTransition_Idempotently()
        {
            var team = CreateTeam();

            var earlierDoing = new DateTime(2026, 5, 20, 9, 0, 0, DateTimeKind.Utc);
            var latestDoing = new DateTime(2026, 5, 23, 14, 0, 0, DateTimeKind.Utc);

            var incoming = CreateWorkItemWithTransitions(team, "Doing",
                ("To Do", "Doing", earlierDoing),
                ("Doing", "Review", new DateTime(2026, 5, 22, 10, 0, 0, DateTimeKind.Utc)),
                ("Review", "Doing", latestDoing));

            workTrackingConnectorMock.Setup(x => x.GetWorkItemsForTeam(team.OnItsConnection(), CancellationToken.None)).ReturnsAsync([incoming]);

            var subject = CreateSubject();
            await subject.UpdateWorkItemsForTeam(team.OnItsConnection());

            var persistedAfterFirstSync = workItems.Single(wi => wi.ReferenceId == incoming.ReferenceId);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(persistedAfterFirstSync.CurrentStateEnteredAt, Is.EqualTo(latestDoing));
                Assert.That(storedTransitions, Has.Count.EqualTo(3));
            }

            await subject.UpdateWorkItemsForTeam(team.OnItsConnection());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(storedTransitions, Has.Count.EqualTo(3));
                Assert.That(persistedAfterFirstSync.CurrentStateEnteredAt, Is.EqualTo(latestDoing));
            }
        }

        [Test]
        public async Task RefreshWorkItems_NoTransitionMatchesCurrentState_LeavesCurrentStateEnteredAtNull()
        {
            var team = CreateTeam();

            var incoming = CreateWorkItemWithTransitions(team, "Doing",
                ("To Do", "Review", new DateTime(2026, 5, 21, 9, 0, 0, DateTimeKind.Utc)));

            workTrackingConnectorMock.Setup(x => x.GetWorkItemsForTeam(team.OnItsConnection(), CancellationToken.None)).ReturnsAsync([incoming]);

            var subject = CreateSubject();
            await subject.UpdateWorkItemsForTeam(team.OnItsConnection());

            var persisted = workItems.Single(wi => wi.ReferenceId == incoming.ReferenceId);
            Assert.That(persisted.CurrentStateEnteredAt, Is.Null);
        }

        [Test]
        public async Task UpdateWorkItemsForTeam_StateChanges_PublishesWorkItemTransitionedWithFromAndToState()
        {
            var team = CreateTeam();
            var existing = CreateWorkItemWithTransitions(team, "To Do");
            existing.State = "To Do";
            existing.StateCategory = StateCategories.ToDo;
            workItems.Add(existing);

            var incoming = CreateIncomingFor(existing, "Doing", StateCategories.Doing);

            workTrackingConnectorMock.Setup(x => x.GetWorkItemsForTeam(team.OnItsConnection(), CancellationToken.None)).ReturnsAsync([incoming]);

            var subject = CreateSubject();
            await subject.UpdateWorkItemsForTeam(team.OnItsConnection());

            domainEventDispatcherMock.Verify(
                x => x.PublishAsync(
                    It.Is<WorkItemTransitioned>(e => e.WorkItemId == existing.Id && e.FromState == "To Do" && e.ToState == "Doing"),
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Test]
        public async Task UpdateWorkItemsForTeam_StateUnchanged_PublishesNoWorkItemTransitioned()
        {
            var team = CreateTeam();
            var existing = CreateWorkItemWithTransitions(team, "Doing");
            existing.State = "Doing";
            existing.StateCategory = StateCategories.Doing;
            workItems.Add(existing);

            var incoming = CreateIncomingFor(existing, "Doing", StateCategories.Doing);

            workTrackingConnectorMock.Setup(x => x.GetWorkItemsForTeam(team.OnItsConnection(), CancellationToken.None)).ReturnsAsync([incoming]);

            var subject = CreateSubject();
            await subject.UpdateWorkItemsForTeam(team.OnItsConnection());

            domainEventDispatcherMock.Verify(
                x => x.PublishAsync(It.IsAny<WorkItemTransitioned>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Test]
        public async Task UpdateWorkItemsForTeam_StalenessThresholdCrossed_PublishesWorkItemBecameStaleOnceWithThreshold()
        {
            var team = CreateTeam();
            team.StalenessThresholdDays = 5;

            var enteredDoing = DateTime.UtcNow.AddDays(-30);
            var incoming = CreateWorkItemWithTransitions(team, "Doing", ("To Do", "Doing", enteredDoing));
            incoming.StateCategory = StateCategories.Doing;

            workTrackingConnectorMock.Setup(x => x.GetWorkItemsForTeam(team.OnItsConnection(), CancellationToken.None)).ReturnsAsync([incoming]);

            var subject = CreateSubject();
            await subject.UpdateWorkItemsForTeam(team.OnItsConnection());
            await subject.UpdateWorkItemsForTeam(team.OnItsConnection());

            domainEventDispatcherMock.Verify(
                x => x.PublishAsync(
                    It.Is<WorkItemBecameStale>(e => e.WorkItemId == incoming.Id && e.ThresholdDays == 5),
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Test]
        public async Task UpdateWorkItemsForTeam_ItemLeavesDoingThenReentersStale_ResetsFlagAndRepublishesOnSecondCrossing()
        {
            var team = CreateTeam();
            team.StalenessThresholdDays = 5;
            workTrackingConnectorMock.Setup(x => x.SupportsTransitionHistory(It.IsAny<WorkTrackingSystemConnection>())).Returns(true);

            var firstStaleEntered = DateTime.UtcNow.AddDays(-30);
            var existing = CreateWorkItemWithTransitions(team, "Doing", ("To Do", "Doing", firstStaleEntered));
            existing.StateCategory = StateCategories.Doing;
            workItems.Add(existing);

            workTrackingConnectorMock.Setup(x => x.GetWorkItemsForTeam(team.OnItsConnection(), CancellationToken.None)).ReturnsAsync([existing]);

            var subject = CreateSubject();
            await subject.UpdateWorkItemsForTeam(team.OnItsConnection());

            var movedToReview = CreateIncomingFor(existing, "Review", StateCategories.Doing, ("Doing", "Review", DateTime.UtcNow.AddDays(-1)));
            workTrackingConnectorMock.Setup(x => x.GetWorkItemsForTeam(team.OnItsConnection(), CancellationToken.None)).ReturnsAsync([movedToReview]);
            await subject.UpdateWorkItemsForTeam(team.OnItsConnection());

            var reenteredDoingStale = CreateIncomingFor(existing, "Doing", StateCategories.Doing, ("Review", "Doing", DateTime.UtcNow.AddDays(-20)));
            workTrackingConnectorMock.Setup(x => x.GetWorkItemsForTeam(team.OnItsConnection(), CancellationToken.None)).ReturnsAsync([reenteredDoingStale]);
            await subject.UpdateWorkItemsForTeam(team.OnItsConnection());

            domainEventDispatcherMock.Verify(
                x => x.PublishAsync(
                    It.Is<WorkItemBecameStale>(e => e.WorkItemId == existing.Id),
                    It.IsAny<CancellationToken>()),
                Times.Exactly(2));
        }

        [Test]
        public async Task UpdateWorkItemsForTeam_BlockTransition_PublishesWorkItemBlocked()
        {
            var team = CreateTeam();
            team.BlockedRuleSetJson = BlockedByStateRuleSetJson("Blocked");

            var existing = CreateWorkItemWithTransitions(team, "Doing");
            existing.State = "Doing";
            existing.StateCategory = StateCategories.Doing;
            workItems.Add(existing);

            var blocked = CreateIncomingFor(existing, "Blocked", StateCategories.Doing);
            workTrackingConnectorMock.Setup(x => x.GetWorkItemsForTeam(team.OnItsConnection(), CancellationToken.None)).ReturnsAsync([blocked]);

            var subject = CreateSubject();
            await subject.UpdateWorkItemsForTeam(team.OnItsConnection());

            domainEventDispatcherMock.Verify(
                x => x.PublishAsync(
                    It.Is<WorkItemBlocked>(e => e.WorkItemId == existing.Id && e.Reason == "Blocked"),
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Test]
        public async Task UpdateWorkItemsForTeam_NeverBlocked_PublishesNoWorkItemBlocked()
        {
            var team = CreateTeam();
            team.BlockedRuleSetJson = BlockedByStateRuleSetJson("Blocked");

            var existing = CreateWorkItemWithTransitions(team, "To Do");
            existing.State = "To Do";
            existing.StateCategory = StateCategories.ToDo;
            workItems.Add(existing);

            var incoming = CreateIncomingFor(existing, "Doing", StateCategories.Doing);
            workTrackingConnectorMock.Setup(x => x.GetWorkItemsForTeam(team.OnItsConnection(), CancellationToken.None)).ReturnsAsync([incoming]);

            var subject = CreateSubject();
            await subject.UpdateWorkItemsForTeam(team.OnItsConnection());

            domainEventDispatcherMock.Verify(
                x => x.PublishAsync(It.IsAny<WorkItemBlocked>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Test]
        public async Task UpdateWorkItemsForTeam_UnblockTransition_PublishesWorkItemUnblockedWhenBlockedItemLeavesBlockedState()
        {
            var team = CreateTeam();
            team.BlockedRuleSetJson = BlockedByStateRuleSetJson("Blocked");

            var existing = CreateWorkItemWithTransitions(team, "Blocked");
            existing.State = "Blocked";
            existing.StateCategory = StateCategories.Doing;
            workItems.Add(existing);

            var unblocked = CreateIncomingFor(existing, "Doing", StateCategories.Doing);
            workTrackingConnectorMock.Setup(x => x.GetWorkItemsForTeam(team.OnItsConnection(), CancellationToken.None)).ReturnsAsync([unblocked]);

            var theOpenSpell = new Dictionary<int, WorkItemBlockedTransition> { [existing.Id] = new() };
            var openSpells = Mock.Of<IWorkItemBlockedTransitionRepository>(repository => repository.GetOpenSpellsOfLeafUnit(team.Id) == theOpenSpell);

            var subject = TheRefreshBuilder(new FakeLighthouseClock(DateTimeOffset.UtcNow)).WithBlockedSpells(openSpells).BuildTeamRefresh();
            await subject.UpdateWorkItemsForTeam(team.OnItsConnection());

            domainEventDispatcherMock.Verify(
                x => x.PublishAsync(
                    It.Is<WorkItemUnblocked>(e => e.WorkItemId == existing.Id),
                    It.IsAny<CancellationToken>()),
                Times.Once);
            domainEventDispatcherMock.Verify(
                x => x.PublishAsync(It.IsAny<WorkItemBlocked>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Test]
        public async Task A_blocked_item_without_a_spell_is_reached_by_a_refresh_that_downloads_only_what_changed()
        {
            const string theRecordThatMoved = "ITEM-A";
            var team = CreateTeam();
            team.BlockedRuleSetJson = BlockedByStateRuleSetJson("To Do");
            fetchStates.Hold(team, FetchFingerprint.For(team.OnItsConnection()));
            AddStampedWorkItemForTeam(team, theRecordThatMoved, TheFirstReadingDay.AddDays(-1));
            AddStampedWorkItemForTeam(team, TheRecordThatSatStill, TheFirstReadingDay.AddDays(-1));
            var quiet = workItems.Single(item => item.ReferenceId == TheRecordThatSatStill);
            TheTrackerCanBeScanned();
            var tracker = workTrackingConnectorMock.As<IIncrementalSource>();
            tracker.Setup(connector => connector.SweepWorkItemsForTeam(team.OnItsConnection(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([new RemoteRecordStamp(theRecordThatMoved, TheFirstReadingDay), new RemoteRecordStamp(TheRecordThatSatStill, TheFirstReadingDay.AddDays(-1))]);
            tracker.Setup(connector => connector.GetWorkItemsForTeam(team.OnItsConnection(), It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([ARecordWithNoLinks(theRecordThatMoved, TheFirstReadingDay)]);

            var outcome = await CreateSubject().UpdateWorkItemsForTeam(team.OnItsConnection());

            using (Assert.EnterMultipleScope())
            {
                Assert.That((outcome.Mode, outcome.RecordsFetched), Is.EqualTo((SyncMode.Delta, 1)), "The refresh must not download the quiet item, or this proves nothing.");
                domainEventDispatcherMock.Verify(x => x.PublishAsync(new WorkItemBlocked(quiet.Id, "To Do"), It.IsAny<CancellationToken>()), Times.Once);
            }
        }

        private static readonly DateTime WhenItMovedOn = new(2026, 2, 3, 14, 0, 0, DateTimeKind.Utc);

        [Test]
        public async Task A_Work_Item_read_with_its_whole_history_replaces_its_stored_transitions()
        {
            var team = CreateTeam();
            var stored = AStoredItemThatEntered(team, "In Progress", TheShiftedTime);

            await RefreshTheTeamWith(team, ItsWholeHistory(CreateIncomingFor(stored, "In Progress", StateCategories.Doing, ("To Do", "In Progress", TheCorrectedTime))));

            var transitionsLeft = TransitionsStoredFor(stored);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(transitionsLeft, Has.Count.EqualTo(1));
                Assert.That(transitionsLeft[0].TransitionedAt, Is.EqualTo(TheCorrectedTime));
                Assert.That(stored.CurrentStateEnteredAt, Is.EqualTo(TheCorrectedTime));
            }
        }

        [Test]
        public async Task A_Work_Item_read_without_its_whole_history_never_loses_a_stored_transition()
        {
            var team = CreateTeam();
            var stored = AStoredItemThatEntered(team, "In Progress", TheShiftedTime);

            await RefreshTheTeamWith(team, CreateIncomingFor(stored, "In Progress", StateCategories.Doing, ("To Do", "In Progress", TheCorrectedTime)));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(TransitionsStoredFor(stored).Select(t => t.TransitionedAt), Is.EquivalentTo(new[] { TheShiftedTime, TheCorrectedTime }));
                stateTransitionRepositoryMock.Verify(x => x.Remove(It.IsAny<WorkItemStateTransition?>()), Times.Never);
            }
        }

        [Test]
        public async Task A_Work_Item_whose_whole_history_reads_as_empty_keeps_its_stored_transitions()
        {
            var team = CreateTeam();
            var stored = AStoredItemThatEntered(team, "In Progress", TheShiftedTime);

            await RefreshTheTeamWith(team, ItsWholeHistory(CreateIncomingFor(stored, "In Progress", StateCategories.Doing)));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(TransitionsStoredFor(stored).Select(t => t.TransitionedAt), Is.EqualTo(new[] { TheShiftedTime }));
                Assert.That(stored.CurrentStateEnteredAt, Is.EqualTo(TheShiftedTime));
            }
        }

        [Test]
        public async Task A_stored_transition_the_whole_history_still_names_keeps_its_row()
        {
            var team = CreateTeam();
            var stored = AStoredItemThatEntered(team, "In Review", TheShiftedTime, fromState: "In Progress");
            var theRowStillNamed = StoreTransition(stored, "To Do", "In Progress", TheFirstReadingDay);

            await RefreshTheTeamWith(team, ItsWholeHistory(CreateIncomingFor(stored, "In Review", StateCategories.Doing,
                ("To Do", "In Progress", TheFirstReadingDay),
                ("In Progress", "In Review", TheCorrectedTime))));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(TransitionsStoredFor(stored), Has.Count.EqualTo(2));
                Assert.That(TransitionsStoredFor(stored), Does.Contain(theRowStillNamed));
                stateTransitionRepositoryMock.Verify(x => x.Remove(It.IsAny<WorkItemStateTransition?>()), Times.Once);
                stateTransitionRepositoryMock.Verify(x => x.Remove(theRowStillNamed), Times.Never);
                stateTransitionRepositoryMock.Verify(x => x.Add(It.IsAny<WorkItemStateTransition>()), Times.Once);
                stateTransitionRepositoryMock.Verify(x => x.Add(It.Is<WorkItemStateTransition>(t => t.TransitionedAt == TheCorrectedTime && t.ToState == "In Review")), Times.Once);
            }
        }

        [Test]
        public async Task A_corrected_time_is_not_a_state_change_and_raises_no_WorkItemTransitioned()
        {
            var team = CreateTeam();
            var stored = AStoredItemThatEntered(team, "In Progress", TheShiftedTime);

            await RefreshTheTeamWith(team, ItsWholeHistory(CreateIncomingFor(stored, "In Progress", StateCategories.Doing, ("To Do", "In Progress", TheCorrectedTime))));

            domainEventDispatcherMock.Verify(
                x => x.PublishAsync(It.IsAny<WorkItemTransitioned>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Test]
        public async Task A_genuinely_new_transition_read_beside_a_correction_raises_exactly_its_one_WorkItemTransitioned()
        {
            var team = CreateTeam();
            var stored = AStoredItemThatEntered(team, "In Progress", TheShiftedTime);

            await RefreshTheTeamWith(team, ItsWholeHistory(CreateIncomingFor(stored, "In Review", StateCategories.Doing,
                ("To Do", "In Progress", TheCorrectedTime),
                ("In Progress", "In Review", WhenItMovedOn))));

            using (Assert.EnterMultipleScope())
            {
                domainEventDispatcherMock.Verify(
                    x => x.PublishAsync(It.IsAny<WorkItemTransitioned>(), It.IsAny<CancellationToken>()),
                    Times.Once);
                domainEventDispatcherMock.Verify(
                    x => x.PublishAsync(
                        It.Is<WorkItemTransitioned>(e => e.WorkItemId == stored.Id && e.FromState == "In Progress" && e.ToState == "In Review"),
                        It.IsAny<CancellationToken>()),
                    Times.Once);
            }
        }

        [Test]
        public async Task A_move_into_the_same_state_from_another_state_is_not_taken_for_a_correction()
        {
            var team = CreateTeam();
            var stored = AStoredItemThatEntered(team, "In Progress", TheShiftedTime);

            await RefreshTheTeamWith(team, ItsWholeHistory(CreateIncomingFor(stored, "In Progress", StateCategories.Doing, ("Blocked", "In Progress", WhenItMovedOn))));

            domainEventDispatcherMock.Verify(
                x => x.PublishAsync(
                    It.Is<WorkItemTransitioned>(e => e.FromState == "Blocked" && e.ToState == "In Progress"),
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Test]
        public async Task One_dropped_row_stands_in_for_only_one_of_two_moves_between_the_same_states()
        {
            var team = CreateTeam();
            var stored = AStoredItemThatEntered(team, "In Progress", TheShiftedTime);

            await RefreshTheTeamWith(team, ItsWholeHistory(CreateIncomingFor(stored, "In Progress", StateCategories.Doing,
                ("To Do", "In Progress", TheCorrectedTime),
                ("To Do", "In Progress", WhenItMovedOn))));

            domainEventDispatcherMock.Verify(
                x => x.PublishAsync(It.IsAny<WorkItemTransitioned>(), It.IsAny<CancellationToken>()),
                Times.Once);
        }

        private WorkItem AStoredItemThatEntered(Team team, string state, DateTime enteredAt, string fromState = "To Do")
        {
            var stored = CreateWorkItemWithTransitions(team, state);
            workItems.Add(stored);
            StoreTransition(stored, fromState, state, enteredAt);
            stored.CurrentStateEnteredAt = enteredAt;
            return stored;
        }

        private WorkItemStateTransition StoreTransition(WorkItem workItem, string fromState, string toState, DateTime transitionedAt)
        {
            var transition = new WorkItemStateTransition { WorkItemId = workItem.Id, FromState = fromState, ToState = toState, TransitionedAt = transitionedAt };
            storedTransitions.Add(transition);
            return transition;
        }

        private List<WorkItemStateTransition> TransitionsStoredFor(WorkItem workItem)
            => [.. storedTransitions.Where(t => t.WorkItemId == workItem.Id)];

        private static WorkItem ItsWholeHistory(WorkItem incoming)
        {
            incoming.TransitionsAreItsWholeHistory = true;
            return incoming;
        }

        [Test]
        public async Task UpdateWorkItemsForTeam_TrackerKeepsNoHistory_RecordsTheStateChangeAtTheClocksInstant()
        {
            var theRefreshInstant = new DateTimeOffset(2025, 3, 14, 9, 30, 0, TimeSpan.Zero);
            var team = CreateTeam();
            var stored = CreateWorkItemWithTransitions(team, "To Do");
            workItems.Add(stored);
            var incoming = CreateIncomingFor(stored, "Doing", StateCategories.Doing);

            workTrackingConnectorMock.Setup(x => x.SupportsTransitionHistory(It.IsAny<WorkTrackingSystemConnection>())).Returns(false);
            workTrackingConnectorMock.Setup(x => x.GetWorkItemsForTeam(team.OnItsConnection(), It.IsAny<CancellationToken>())).ReturnsAsync([incoming]);

            await CreateSubject(new FakeLighthouseClock(theRefreshInstant)).UpdateWorkItemsForTeam(team.OnItsConnection());

            Assert.That(
                TransitionsStoredFor(stored).Select(t => (t.FromState, t.ToState, t.TransitionedAt)),
                Is.EqualTo(new[] { ("To Do", "Doing", theRefreshInstant.UtcDateTime) }));
        }

        private async Task RefreshTheTeamWith(Team team, WorkItem incoming)
        {
            workTrackingConnectorMock.Setup(x => x.SupportsTransitionHistory(It.IsAny<WorkTrackingSystemConnection>())).Returns(true);
            workTrackingConnectorMock.Setup(x => x.GetWorkItemsForTeam(team.OnItsConnection(), It.IsAny<CancellationToken>())).ReturnsAsync([incoming]);

            await CreateSubject().UpdateWorkItemsForTeam(team.OnItsConnection());
        }

        private static WorkItem CreateIncomingFor(WorkItem existing, string newState, StateCategories stateCategory, params (string fromState, string toState, DateTime transitionedAt)[] transitions)
        {
            var syncedTransitions = transitions
                .Select(t => new WorkItemStateTransition { FromState = t.fromState, ToState = t.toState, TransitionedAt = t.transitionedAt })
                .ToList();

            return new WorkItem
            {
                ReferenceId = existing.ReferenceId,
                State = newState,
                StateCategory = stateCategory,
                Team = existing.Team,
                TeamId = existing.TeamId,
                SyncedTransitions = syncedTransitions,
            };
        }

        private List<WorkItem> CreateSameItemReturnedTwice(Team team, string state, DateTime enteredState)
        {
            var template = CreateWorkItemWithTransitions(team, state, ("To Do", state, enteredState));

            return
            [
                CreateIncomingFor(template, state, template.StateCategory, ("To Do", state, enteredState)),
                CreateIncomingFor(template, state, template.StateCategory, ("To Do", state, enteredState)),
            ];
        }

        // The database assigns identities on Save; without that, two rows for the same ReferenceId would
        // both keep Id 0 and their duplicated transitions would collapse instead of being observable.
        private void AssignIdentitiesOnSave()
        {
            workItemRepositoryMock.Setup(x => x.Save())
                .Callback(() =>
                {
                    foreach (var unpersisted in workItems.Where(wi => wi.Id == 0).ToList())
                    {
                        unpersisted.Id = idCounter++;
                    }
                })
                .Returns(Task.CompletedTask);
        }

        private WorkItem CreateWorkItemWithTransitions(Team team, string currentState, params (string fromState, string toState, DateTime transitionedAt)[] transitions)
        {
            var syncedTransitions = transitions
                .Select(t => new WorkItemStateTransition { FromState = t.fromState, ToState = t.toState, TransitionedAt = t.transitionedAt })
                .ToList();

            return new WorkItem
            {
                Id = idCounter++,
                ReferenceId = Guid.NewGuid().ToString(),
                State = currentState,
                StateCategory = StateCategories.Doing,
                Team = team,
                TeamId = team.Id,
                SyncedTransitions = syncedTransitions,
            };
        }

        private void AddWorkItemForTeam(Team team)
        {
            var workItem = new WorkItem
            {
                Id = idCounter++,
                ReferenceId = Guid.NewGuid().ToString(),
                StateCategory = StateCategories.ToDo,
                State = "To Do",
                Team = team,
                TeamId = team.Id
            };

            workItems.Add(workItem);
        }

        /// <summary>
        /// A stored record the tracker has already given a change stamp for. Without one on every stored
        /// record there is nothing to compare against, and the refresh falls back to downloading the whole
        /// query.
        /// </summary>
        private void AddStampedWorkItemForTeam(Team team, string referenceId, DateTime lastChangedRemote)
        {
            workItems.Add(new WorkItem
            {
                Id = idCounter++,
                ReferenceId = referenceId,
                State = "To Do",
                StateCategory = StateCategories.ToDo,
                Team = team,
                TeamId = team.Id,
                LastChangedRemote = lastChangedRemote,
            });
        }

        /// <summary>
        /// What a connector hands back for a record whose links named more than one issue to hang it
        /// under: the record itself, carrying every issue its links named. None of them is a Feature this
        /// instance holds, so the refresh cannot place it.
        /// </summary>
        private static WorkItem ADownloadThatNobodyCouldPlace(string referenceId, DateTime lastChangedRemote)
            => new()
            {
                ReferenceId = referenceId,
                State = "To Do",
                StateCategory = StateCategories.ToDo,
                LastChangedRemote = lastChangedRemote,
                ParentReadings = ReadingsOf(TwoIssuesNobodyHoldsAsAFeature),
            };

        private static WorkItem ARecordWithNoLinks(string referenceId, DateTime lastChangedRemote)
            => new()
            {
                ReferenceId = referenceId,
                State = "To Do",
                StateCategory = StateCategories.ToDo,
                LastChangedRemote = lastChangedRemote,
            };

        private static string BlockedByStateRuleSetJson(string state)
        {
            var ruleSet = new WorkItemRuleSet
            {
                Mode = WorkItemRuleSet.ModeOr,
                Conditions = [new WorkItemRuleCondition { FieldKey = "workitem.state", Operator = RuleOperators.Equals, Value = state }],
            };

            return JsonSerializer.Serialize(ruleSet);
        }

        private LeafUnitRefresh CreateSubject()
        {
            return CreateSubject(new FakeLighthouseClock(DateTimeOffset.UtcNow));
        }

        private LeafUnitRefresh CreateSubject(ILighthouseClock clock)
        {
            return TheRefreshBuilder(clock).BuildTeamRefresh();
        }
    }
}
