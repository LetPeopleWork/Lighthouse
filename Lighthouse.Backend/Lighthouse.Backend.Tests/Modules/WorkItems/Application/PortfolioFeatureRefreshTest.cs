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
    /// A Portfolio that reads no item types is not refreshed: a query narrowed by no type finds nothing, and storing that
    /// answer would remove every Feature the Portfolio holds. The operator is told why.
    /// </summary>
    [TestFixture]
    public class PortfolioFeatureRefreshTest : WorkItemRefreshScenarios
    {
        [Test]
        public async Task A_Portfolio_that_reads_no_item_types_is_kept_as_it_is_and_the_operator_is_told()
        {
            var logger = new RecordingLogger<PortfolioFeatureRefresh>();
            var portfolio = new Portfolio { Id = 7, Name = "Release 1", NeedsItemTypes = true };

            // Every collaborator is left out on purpose: a refresh that went past the check would fail on the first one.
            var outcome = await new PortfolioFeatureRefresh(logger, null!, null!, null!, null!, null!)
                .UpdateFeaturesForPortfolio(new PortfolioOnItsConnection(portfolio, new WorkTrackingSystemConnection()));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.SameAs(SyncOutcome.KeptBecauseItNeedsItemTypes));
                Assert.That(logger.Written(Microsoft.Extensions.Logging.LogLevel.Information), Is.EqualTo(new List<string>
                {
                    "Not refreshing Release 1: it reads no item types, so its data is kept until one is ticked",
                }));
            }
        }

        private const string TheFeatureUnderAFeatureAndAnIncident = "FTR-1";
        private const string TheFeatureUnderTwoIncidents = "FTR-2";
        private const string TheFeatureWithOneLink = "FTR-3";
        private const string TheFeatureWithNoLink = "FTR-4";
        private const string TheFeatureThatSatStill = "FTR-5";
        private const string TheIssueAbove = "INIT-1";

        private static readonly string[] BothDependencyPhrases = ["depends on", "is depended on by"];

        // Every kind there is has a sentence of its own, so only a kind added later reaches the fallback.
        private const RefreshFindingKind AKindThisBuildDoesNotWord = (RefreshFindingKind)999;

        private static readonly string[] TheLinksSeenWhereNothingMatched = ["is blocked by", "relates to"];

        private static readonly string[] EveryKindOfFeature =
            [TheFeatureUnderAFeatureAndAnIncident, TheFeatureUnderTwoIncidents, TheFeatureWithOneLink, TheFeatureWithNoLink];

        [Test]
        public async Task UpdateFeaturesForPortfolio_StampsTheRefreshWithTheClockInstant()
        {
            var theRefreshInstant = new DateTimeOffset(2025, 3, 14, 9, 30, 0, TimeSpan.Zero);
            var portfolio = CreatePortfolio();
            workTrackingConnectorMock.As<IFeatureSource>().Setup(x => x.GetFeaturesForPortfolio(portfolio.OnItsConnection(), It.IsAny<CancellationToken>())).ReturnsAsync([]);

            await CreateSubject(new FakeLighthouseClock(theRefreshInstant)).UpdateFeaturesForPortfolio(Known(portfolio).OnItsConnection());

            Assert.That(portfolio.UpdateTime, Is.EqualTo(theRefreshInstant.UtcDateTime));
        }

        [Test]
        public async Task UpdateFeaturesForProject_SingleTeamInvolved_FindsFeauture()
        {
            var team = CreateTeam();

            var project = CreatePortfolio();
            var feature = new Feature(team, 12) { ReferenceId = "12" };

            SetupWorkForFeature(feature, 1, 0, team);

            workTrackingConnectorMock.As<IFeatureSource>().Setup(x => x.GetFeaturesForPortfolio(project.OnItsConnection(), CancellationToken.None)).Returns(Task.FromResult(new List<Feature> { feature }));

            var subject = CreateSubject();
            await subject.UpdateFeaturesForPortfolio(Known(project).OnItsConnection());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(FeaturesHeldBy(project).ToList(), Has.Count.EqualTo(1));

                var actualFeature = FeaturesHeldBy(project).Single();
                Assert.That(actualFeature.ReferenceId, Is.EqualTo(feature.ReferenceId));
                Assert.That(feature.IsUsingDefaultFeatureSize, Is.False);
            }
        }

        [Test]
        public async Task UpdateFeaturesForProject_GivenExistingFeatures_ClearsExistingFeatures()
        {
            var team = CreateTeam();
            var project = CreatePortfolio();

            var existingFeature = new Feature(team, 12) { Id = 12 };

            Hold(project, existingFeature);

            workTrackingConnectorMock.As<IFeatureSource>().Setup(x => x.GetFeaturesForPortfolio(project.OnItsConnection(), CancellationToken.None)).Returns(Task.FromResult(new List<Feature>()));

            var subject = CreateSubject();
            await subject.UpdateFeaturesForPortfolio(Known(project).OnItsConnection());

            Assert.That(FeaturesHeldBy(project), Is.Empty);
        }

        [Test]
        public async Task UpdateFeaturesForProject_FeatureHasParent_StoresParentAsFeature()
        {
            var team = CreateTeam();
            var project = CreatePortfolio();
            var feature = new Feature(team, 12) { ReferenceId = "12", ParentReferenceId = "1886" };
            var parentFeature = new Feature { ReferenceId = "1886" };

            featureRepositoryMock.Setup(x => x.FeatureWithReferenceId(It.IsAny<string>())).Returns((string _) => null);

            SetupWorkForFeature(feature, 1, 0, team);

            workTrackingConnectorMock.As<IFeatureSource>().Setup(x => x.GetFeaturesForPortfolio(project.OnItsConnection(), CancellationToken.None)).Returns(Task.FromResult(new List<Feature> { feature }));
            workTrackingConnectorMock.As<IFeatureSource>().Setup(x => x.GetParentFeaturesDetails(project.OnItsConnection(), new[] { feature.ParentReferenceId }, CancellationToken.None)).ReturnsAsync(
                [parentFeature]);

            var subject = CreateSubject();
            await subject.UpdateFeaturesForPortfolio(Known(project).OnItsConnection());

            featureRepositoryMock.Verify(x => x.Add(parentFeature));
            Assert.That(parentFeature.IsParentFeature, Is.True);
        }

        [Test]
        public async Task UpdateFeaturesForProject_FeatureHasParent_FeatureAlreadyExists_UpdatesParentFeature()
        {
            var team = CreateTeam();
            var project = CreatePortfolio();
            var feature = new Feature(team, 12) { ReferenceId = "12", ParentReferenceId = "1886" };
            var parentFeature = new Feature { ReferenceId = "1886" };

            featureRepositoryMock.Setup(x => x.FeatureWithReferenceId(It.IsAny<string>())).Returns((string referenceId) => new List<Feature> { parentFeature }.SingleOrDefault(feature => feature.ReferenceId == referenceId));

            SetupWorkForFeature(feature, 1, 0, team);

            workTrackingConnectorMock.As<IFeatureSource>().Setup(x => x.GetFeaturesForPortfolio(project.OnItsConnection(), CancellationToken.None)).Returns(Task.FromResult(new List<Feature> { feature }));
            workTrackingConnectorMock.As<IFeatureSource>().Setup(x => x.GetParentFeaturesDetails(project.OnItsConnection(), new[] { feature.ParentReferenceId }, CancellationToken.None)).ReturnsAsync(
                [parentFeature]);

            var subject = CreateSubject();
            await subject.UpdateFeaturesForPortfolio(Known(project).OnItsConnection());

            Assert.That(parentFeature.IsParentFeature, Is.True);
        }

        /// <summary>
        /// The portfolio half of the same thing, through its own door. Nothing is set aside at this level:
        /// the issues above a Feature are stored only once a refresh has read them, so setting aside what is
        /// not stored would throw away every parent the first time it is seen. The pick always ends
        /// somewhere: two incidents nobody stores fall to the lowest key. Its refresh history is a page of its
        /// own, read by people who never open a Team, so the placement is counted on its row.
        /// </summary>
        [Test]
        public async Task UpdateFeaturesForPortfolio_FullRefresh_PlacesAndCountsOnlyTheFeaturesWhoseLinksNameSeveralIssues()
        {
            var portfolio = CreatePortfolio();
            portfolio.OwnParentOverride(TheFieldThatNamesTheLinkType);
            var stored = TheFeaturesTheRefreshStores();

            workTrackingConnectorMock
                .As<IFeatureSource>().Setup(connector => connector.GetFeaturesForPortfolio(portfolio.OnItsConnection(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(ADownloadOfEveryKindOfFeature(TheFirstReadingDay));
            TheStoredFeaturesAre(TheStoredFeature);

            NothingAboveTheFeaturesIsDownloaded();

            var subject = CreateSubject();

            var outcome = await subject.UpdateFeaturesForPortfolio(Known(portfolio).OnItsConnection());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome.Mode, Is.EqualTo(SyncMode.Full),
                    "positive control: this fixture is about the whole-query path, so it has to have taken it.");
                ThePortfolioPlacedEveryFeatureWhoseLinksNameSeveralIssues(outcome, stored);
            }

            featureRepositoryMock.Verify(repository => repository.GetStoredFeatureCreatedDates(), Times.Once,
                "One read of the stored Features answers every Feature of the fetch; one per Feature would be a query per record.");
        }

        /// <summary>
        /// The cheap refresh places what it downloaded in exactly the same way, and counts nothing it did not
        /// download. It is the refresh an instance runs by default, so a count taken anywhere else would tell
        /// every operator on the cheap path nothing at all.
        /// </summary>
        [Test]
        public async Task UpdateFeaturesForPortfolio_CheaperRefresh_PlacesAndCountsOnlyTheFeaturesItDownloaded()
        {
            var whenEveryStoredRecordLastChanged = TheFirstReadingDay.AddDays(-30);

            var portfolio = CreatePortfolio();
            portfolio.OwnParentOverride(TheFieldThatNamesTheLinkType);
            fetchStates.Hold(portfolio, FetchFingerprint.For(portfolio.OnItsConnection()));
            Feature[] heldFeatures = [
                .. EveryKindOfFeature.Select(referenceId => AStampedFeature(referenceId, whenEveryStoredRecordLastChanged)),
                AStampedFeature(TheFeatureThatSatStill, whenEveryStoredRecordLastChanged)];
            foreach (var held in heldFeatures)
            {
                Hold(portfolio, held);
            }
            var stored = TheFeaturesTheRefreshStores();

            TheTrackerCanBeScanned();

            workTrackingConnectorMock
                .As<IIncrementalSource>().Setup(connector => connector.SweepFeaturesForPortfolio(portfolio.OnItsConnection(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([
                    .. EveryKindOfFeature.Select(referenceId => new RemoteRecordStamp(referenceId, TheFirstReadingDay)),
                    new RemoteRecordStamp(TheFeatureThatSatStill, whenEveryStoredRecordLastChanged)]);

            workTrackingConnectorMock
                .As<IIncrementalSource>().Setup(connector => connector.GetFeaturesForPortfolio(portfolio.OnItsConnection(), It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(ADownloadOfEveryKindOfFeature(TheFirstReadingDay));
            TheStoredFeaturesAre(TheStoredFeature);

            NothingAboveTheFeaturesIsDownloaded();

            var subject = CreateSubject();

            var outcome = await subject.UpdateFeaturesForPortfolio(Known(portfolio).OnItsConnection());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome.Mode, Is.EqualTo(SyncMode.Delta),
                    "positive control: three stored Features moved and one did not, so this refresh has to be the cheap one.");
                ThePortfolioPlacedEveryFeatureWhoseLinksNameSeveralIssues(outcome, stored);
                Assert.That(stored.Select(feature => feature.ReferenceId), Does.Not.Contain(TheFeatureThatSatStill),
                    "A Feature the refresh did not download is not read, so nothing about it can have changed.");
            }

            featureRepositoryMock.Verify(repository => repository.GetStoredFeatureCreatedDates(), Times.Once,
                "One read of the stored Features answers every Feature the cheap refresh downloaded.");
        }

        /// <summary>
        /// The Portfolio's Features follow the same answer: a connection the connector cannot sweep gets the
        /// whole Feature query, and no Feature is asked for by key.
        /// </summary>
        [Test]
        public async Task UpdateFeaturesForPortfolio_ConnectorCannotSweepThisConnection_DownloadsTheWholeQueryWithoutSweeping()
        {
            var whenEveryStoredRecordLastChanged = TheFirstReadingDay.AddDays(-30);

            var portfolio = CreatePortfolio();
            fetchStates.Hold(portfolio, FetchFingerprint.For(portfolio.OnItsConnection()));
            Feature[] heldFeatures = [AStampedFeature(TheFeatureThatSatStill, whenEveryStoredRecordLastChanged)];
            foreach (var held in heldFeatures)
            {
                Hold(portfolio, held);
            }

            TheTrackerCannotBeScannedOnThisConnection();

            var incrementalSource = workTrackingConnectorMock.As<IIncrementalSource>();
            incrementalSource
                .Setup(connector => connector.SweepFeaturesForPortfolio(portfolio.OnItsConnection(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([new RemoteRecordStamp(TheFeatureThatSatStill, whenEveryStoredRecordLastChanged)]);
            var featureSource = workTrackingConnectorMock.As<IFeatureSource>();
            featureSource
                .Setup(connector => connector.GetFeaturesForPortfolio(portfolio.OnItsConnection(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([AStampedFeature(TheFeatureThatSatStill, whenEveryStoredRecordLastChanged)]);

            NothingAboveTheFeaturesIsDownloaded();

            var outcome = await CreateSubject().UpdateFeaturesForPortfolio(Known(portfolio).OnItsConnection());

            Assert.That(outcome.Mode, Is.EqualTo(SyncMode.Full));
            incrementalSource.Verify(connector => connector.SweepFeaturesForPortfolio(It.IsAny<PortfolioOnItsConnection>(), It.IsAny<CancellationToken>()), Times.Never);
            incrementalSource.Verify(connector => connector.GetFeaturesForPortfolio(It.IsAny<PortfolioOnItsConnection>(), It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()), Times.Never);
            featureSource.Verify(connector => connector.GetFeaturesForPortfolio(portfolio.OnItsConnection(), It.IsAny<CancellationToken>()), Times.Once);
        }

        /// <summary>
        /// A Portfolio does not narrow, so a link naming one issue is taken as it is and does not ask the
        /// database which Features it holds.
        /// </summary>
        [Test]
        public async Task UpdateFeaturesForPortfolio_NoFeatureWhoseLinksNameSeveralIssues_NeverReadsTheStoredFeatures()
        {
            var portfolio = CreatePortfolio();
            portfolio.OwnParentOverride(TheFieldThatNamesTheLinkType);

            workTrackingConnectorMock
                .As<IFeatureSource>().Setup(connector => connector.GetFeaturesForPortfolio(portfolio.OnItsConnection(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([
                    ADownloadedFeature(TheFeatureWithOneLink, TheLoneLink, OneIncident, TheLoneLink, TheFirstReadingDay),
                    ADownloadedFeature(TheFeatureWithNoLink, TheTrackersOwnParent, [], string.Empty, TheFirstReadingDay)]);

            NothingAboveTheFeaturesIsDownloaded();

            var subject = CreateSubject();

            var outcome = await subject.UpdateFeaturesForPortfolio(Known(portfolio).OnItsConnection());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome.RecordsPlacedFromLinksNamingMoreThanOneParent, Is.Zero);
                Assert.That(outcome.RecordsWhoseLinksNamedMoreThanOneParent, Is.Zero);
            }

            featureRepositoryMock.Verify(repository => repository.GetStoredFeatureCreatedDates(), Times.Never,
                "Nothing needed placing, so a read of every stored Feature would be a query spent on no question.");
        }

        /// <summary>
        /// Paging over an unordered query can hand the same Feature over twice in one full download. It is
        /// one Feature, so it is placed, counted, named and stored once.
        /// </summary>
        [Test]
        public async Task UpdateFeaturesForPortfolio_FullRefreshSendsAFeatureTwice_PlacesCountsAndStoresItOnce()
        {
            var portfolio = CreatePortfolio();
            portfolio.OwnParentOverride(TheFieldThatNamesTheLinkType);
            var stored = TheFeaturesTheRefreshStores();

            workTrackingConnectorMock
                .As<IFeatureSource>().Setup(connector => connector.GetFeaturesForPortfolio(portfolio.OnItsConnection(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([
                    ADownloadedFeature(TheFeatureUnderTwoIncidents, TheTrackersOwnParent, TwoIssuesNobodyHoldsAsAFeature, string.Empty, TheFirstReadingDay),
                    ADownloadedFeature(TheFeatureUnderTwoIncidents, TheTrackersOwnParent, TwoIssuesNobodyHoldsAsAFeature, string.Empty, TheFirstReadingDay)]);
            TheStoredFeaturesAre(TheStoredFeature);

            NothingAboveTheFeaturesIsDownloaded();

            var subject = CreateSubject();

            var outcome = await subject.UpdateFeaturesForPortfolio(Known(portfolio).OnItsConnection());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome.Mode, Is.EqualTo(SyncMode.Full),
                    "positive control: the duplicate arrives on the whole-query path, so it has to have taken it.");
                Assert.That(outcome.RecordsPlacedFromLinksNamingMoreThanOneParent, Is.EqualTo(1),
                    "One Feature was placed, however many copies of it the tracker sent.");
                Assert.That(stored.FindAll(feature => feature.ReferenceId == TheFeatureUnderTwoIncidents), Has.Count.EqualTo(1),
                    "It is one Feature, so it is stored once.");
                Assert.That(TimesTheLinesName(TheFeatureUnderTwoIncidents), Is.EqualTo(1),
                    "The line names it once, so it agrees with the count beside it.");
            }
        }

        private int TimesTheLinesName(string referenceId)
            => whatTheRefreshWrote.Warnings.Sum(line => line.Split($"{referenceId} under ", StringSplitOptions.None).Length - 1);

        /// <summary>
        /// A Dependency Field naming a link type, or a phrase both its ends share, cannot say which end waits,
        /// so every Feature the refresh reads shows the same misconfiguration. The administrator is told once
        /// for the whole refresh, with the two phrases they have to choose between.
        /// </summary>
        [TestCase("Dependency", "depends on", "is depended on by")]
        [TestCase("relates to", "relates to", "relates to")]
        public async Task UpdateFeaturesForPortfolio_FullRefreshWhereTheDependencyFieldPointsBothWays_RecordsOneFindingAndOneWarning(
            string named, string inward, string outward)
        {
            var portfolio = CreatePortfolio();
            string[] bothPhrases = [inward, outward];

            workTrackingConnectorMock
                .As<IFeatureSource>().Setup(connector => connector.GetFeaturesForPortfolio(portfolio.OnItsConnection(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([.. EveryKindOfFeature.Select(referenceId => AFeatureWhoseDependencyFieldPointsBothWays(referenceId, named, bothPhrases, TheFirstReadingDay))]);

            NothingAboveTheFeaturesIsDownloaded();

            var subject = CreateSubject();

            var outcome = await subject.UpdateFeaturesForPortfolio(Known(portfolio).OnItsConnection());
            var theFinding = outcome.Findings.Count > 0 ? outcome.Findings[0] : null;
            var linesNamingIt = whatTheRefreshWrote.Warnings.Where(line => line.Contains($"'{named}'", StringComparison.Ordinal)).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome.Mode, Is.EqualTo(SyncMode.Full), "positive control: only the whole-query refresh judges a setting.");
                Assert.That(outcome.Findings, Has.Count.EqualTo(1), "One finding per refresh, never one per Feature.");
                Assert.That(theFinding?.Kind, Is.EqualTo(RefreshFindingKind.NamedLinkPointsBothWays));
                Assert.That(theFinding?.Setting, Is.EqualTo(RefreshFindingSetting.DependencyField));
                Assert.That(theFinding?.Named, Is.EqualTo(named));
                Assert.That(theFinding?.Seen, Is.EqualTo(bothPhrases));
                Assert.That(linesNamingIt, Has.Count.EqualTo(1), "One warning line for the whole refresh, never one per Feature.");
                Assert.That(linesNamingIt.FirstOrDefault() ?? string.Empty, Does.Contain(inward).And.Contain(outward));
            }
        }

        /// <summary>
        /// The line is read by an administrator, so it names the setting as the screen does and says in a
        /// plain sentence what is wrong and what to type instead.
        /// </summary>
        [Test]
        public async Task UpdateFeaturesForPortfolio_FullRefreshWhereTheDependencyFieldPointsBothWays_WarnsInPlainLanguage()
        {
            var portfolio = CreatePortfolio();

            workTrackingConnectorMock
                .As<IFeatureSource>().Setup(connector => connector.GetFeaturesForPortfolio(portfolio.OnItsConnection(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([AFeatureWhoseDependencyFieldPointsBothWays("FTR-1", "Dependency", BothDependencyPhrases, TheFirstReadingDay)]);

            NothingAboveTheFeaturesIsDownloaded();

            await CreateSubject().UpdateFeaturesForPortfolio(Known(portfolio).OnItsConnection());

            Assert.That(whatTheRefreshWrote.Warnings, Has.One.EqualTo(
                $"Portfolio {portfolio.Name}: its Dependency Field names 'Dependency', which points both ways. "
                + "Name one end: 'depends on' or 'is depended on by'."));
        }

        /// <summary>
        /// Several Features that lack the named link all carry the same misconfiguration, so the refresh
        /// records one finding and writes one line, never one per Feature.
        /// </summary>
        [Test]
        public async Task UpdateFeaturesForPortfolio_FullRefreshWhereSeveralFeaturesLackTheNamedLink_RecordsOneFindingAndOneWarning()
        {
            var portfolio = CreatePortfolio();

            workTrackingConnectorMock
                .As<IFeatureSource>().Setup(connector => connector.GetFeaturesForPortfolio(portfolio.OnItsConnection(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([.. EveryKindOfFeature.Select(referenceId => new Feature
                {
                    ReferenceId = referenceId,
                    LastChangedRemote = TheFirstReadingDay,
                    RefreshFindings = [new RefreshFinding(RefreshFindingKind.NamedLinkMatchedNothing, RefreshFindingSetting.DependencyField, "depends on", TheLinksSeenWhereNothingMatched)],
                })]);

            NothingAboveTheFeaturesIsDownloaded();

            var outcome = await CreateSubject().UpdateFeaturesForPortfolio(Known(portfolio).OnItsConnection());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome.Findings, Has.Count.EqualTo(1), "A finding per Feature buries the rest of the refresh under it.");
                Assert.That(whatTheRefreshWrote.Warnings.Where(line => line.Contains("'depends on'", StringComparison.Ordinal)), Has.Exactly(1).Items);
            }
        }

        [Test]
        public async Task UpdateFeaturesForPortfolio_FullRefreshWhereTheNamedLinkMatchedNothing_WarnsInPlainLanguage()
        {
            var portfolio = CreatePortfolio();

            workTrackingConnectorMock
                .As<IFeatureSource>().Setup(connector => connector.GetFeaturesForPortfolio(portfolio.OnItsConnection(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([new Feature
                {
                    ReferenceId = "FTR-1",
                    LastChangedRemote = TheFirstReadingDay,
                    RefreshFindings = [new RefreshFinding(RefreshFindingKind.NamedLinkMatchedNothing, RefreshFindingSetting.DependencyField, "depends on", TheLinksSeenWhereNothingMatched)],
                }]);

            NothingAboveTheFeaturesIsDownloaded();

            await CreateSubject().UpdateFeaturesForPortfolio(Known(portfolio).OnItsConnection());

            Assert.That(whatTheRefreshWrote.Warnings, Has.One.EqualTo(
                $"Portfolio {portfolio.Name}: its Dependency Field names 'depends on', and no Feature carries that link. "
                + "Links seen: is blocked by, relates to."));
        }

        [Test]
        public async Task UpdateFeaturesForPortfolio_FullRefreshWhereTheRelationTypeHasNoDirection_WarnsInPlainLanguage()
        {
            var portfolio = CreatePortfolio();

            workTrackingConnectorMock
                .As<IFeatureSource>().Setup(connector => connector.GetFeaturesForPortfolio(portfolio.OnItsConnection(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([new Feature
                {
                    ReferenceId = "FTR-1",
                    LastChangedRemote = TheFirstReadingDay,
                    RefreshFindings = [new RefreshFinding(RefreshFindingKind.RelationTypeHasNoDirection, RefreshFindingSetting.DependencyField, "System.LinkTypes.Related", [])],
                }]);

            NothingAboveTheFeaturesIsDownloaded();

            await CreateSubject().UpdateFeaturesForPortfolio(Known(portfolio).OnItsConnection());

            Assert.That(whatTheRefreshWrote.Warnings, Has.One.EqualTo(
                $"Portfolio {portfolio.Name}: its Dependency Field names 'System.LinkTypes.Related', which has no direction. "
                + "Name a relation type with two ends, such as 'System.LinkTypes.Dependency-Reverse'."));
        }

        [Test]
        public async Task UpdateFeaturesForPortfolio_FullRefreshWhereTheRelationTypeIsNamedWithoutItsEnd_WarnsInPlainLanguage()
        {
            var portfolio = CreatePortfolio();

            workTrackingConnectorMock
                .As<IFeatureSource>().Setup(connector => connector.GetFeaturesForPortfolio(portfolio.OnItsConnection(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([new Feature
                {
                    ReferenceId = "FTR-1",
                    LastChangedRemote = TheFirstReadingDay,
                    RefreshFindings = [new RefreshFinding(RefreshFindingKind.RelationTypeNamedWithoutItsEnd, RefreshFindingSetting.DependencyField, "Contoso.DependsOn", [])],
                }]);

            NothingAboveTheFeaturesIsDownloaded();

            await CreateSubject().UpdateFeaturesForPortfolio(Known(portfolio).OnItsConnection());

            Assert.That(whatTheRefreshWrote.Warnings, Has.One.EqualTo(
                $"Portfolio {portfolio.Name}: its Dependency Field names 'Contoso.DependsOn' without its end. "
                + "Name one end: 'Contoso.DependsOn-Forward' or 'Contoso.DependsOn-Reverse'."));
        }

        /// <summary>
        /// Each finding is worded once. A line for a named link that matched nothing is not followed by the
        /// catch-all line the kinds without a sentence of their own get.
        /// </summary>
        [Test]
        public async Task UpdateFeaturesForPortfolio_FullRefreshWhereTheNamedLinkMatchedNothing_WritesOnlyThatOneLine()
        {
            var portfolio = CreatePortfolio();

            workTrackingConnectorMock
                .As<IFeatureSource>().Setup(connector => connector.GetFeaturesForPortfolio(portfolio.OnItsConnection(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([new Feature
                {
                    ReferenceId = "FTR-1",
                    LastChangedRemote = TheFirstReadingDay,
                    RefreshFindings = [new RefreshFinding(RefreshFindingKind.NamedLinkMatchedNothing, RefreshFindingSetting.DependencyField, "depends on", TheLinksSeenWhereNothingMatched)],
                }]);

            NothingAboveTheFeaturesIsDownloaded();

            await CreateSubject().UpdateFeaturesForPortfolio(Known(portfolio).OnItsConnection());

            Assert.That(whatTheRefreshWrote.Warnings.Where(line => line.Contains("'depends on'", StringComparison.Ordinal)), Has.Exactly(1).Items);
        }

        /// <summary>
        /// A kind of finding with no sentence of its own still reaches the log, naming the setting, what was
        /// typed into it and what the refresh saw instead.
        /// </summary>
        [Test]
        public async Task UpdateFeaturesForPortfolio_FullRefreshWithAFindingOfAnotherKind_WarnsWhatTheRefreshSaw()
        {
            var portfolio = CreatePortfolio();

            workTrackingConnectorMock
                .As<IFeatureSource>().Setup(connector => connector.GetFeaturesForPortfolio(portfolio.OnItsConnection(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([new Feature
                {
                    ReferenceId = "FTR-1",
                    LastChangedRemote = TheFirstReadingDay,
                    RefreshFindings = [new RefreshFinding(AKindThisBuildDoesNotWord, RefreshFindingSetting.ParentOverrideField, "Contoso.DependsOn", BothDependencyPhrases)],
                }]);

            NothingAboveTheFeaturesIsDownloaded();

            await CreateSubject().UpdateFeaturesForPortfolio(Known(portfolio).OnItsConnection());

            Assert.That(whatTheRefreshWrote.Warnings, Has.One.EqualTo(
                $"Portfolio {portfolio.Name}: its Parent sources list names 'Contoso.DependsOn', which the refresh could not read as configured. "
                + "What it saw: 'depends on', 'is depended on by'"));
        }

        [Test]
        public async Task UpdateFeaturesForPortfolio_FullRefreshWhereARelationTypeIsNamedInASettingThatReadsAField_WarnsInPlainLanguage()
        {
            var portfolio = CreatePortfolio();

            workTrackingConnectorMock
                .As<IFeatureSource>().Setup(connector => connector.GetFeaturesForPortfolio(portfolio.OnItsConnection(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([new Feature
                {
                    ReferenceId = "FTR-1",
                    LastChangedRemote = TheFirstReadingDay,
                    RefreshFindings = [new RefreshFinding(RefreshFindingKind.RelationTypeCannotBeReadHere, RefreshFindingSetting.ParentOverrideField, "Contoso.DependsOn-Forward", [])],
                }]);

            NothingAboveTheFeaturesIsDownloaded();

            await CreateSubject().UpdateFeaturesForPortfolio(Known(portfolio).OnItsConnection());

            Assert.That(whatTheRefreshWrote.Warnings, Has.One.EqualTo(
                $"Portfolio {portfolio.Name}: its Parent sources list names 'Contoso.DependsOn-Forward', an Azure DevOps relation type, "
                + "which only the Dependency Field reads, so it was skipped."));
        }

        [TestCase(true, "Portfolio {0}: parent source 'Stale' matched no field and no link type. The next source in the list was read instead.")]
        [TestCase(false, "Portfolio {0}: parent source 'Stale' matched no field and no link type.")]
        public async Task UpdateFeaturesForPortfolio_AParentSourceThatMatchedNothing_WarnsOnceAndSaysWhetherTheNextSourceWasRead(bool hadANextSource, string warning)
        {
            var portfolio = CreatePortfolio();

            workTrackingConnectorMock
                .As<IFeatureSource>().Setup(connector => connector.GetFeaturesForPortfolio(portfolio.OnItsConnection(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([new Feature
                {
                    ReferenceId = "FTR-1",
                    LastChangedRemote = TheFirstReadingDay,
                    RefreshFindings = [new RefreshFinding(RefreshFindingKind.ParentSourceMatchedNothing, RefreshFindingSetting.ParentOverrideField, "Stale", [], hadANextSource)],
                }]);

            NothingAboveTheFeaturesIsDownloaded();

            await CreateSubject().UpdateFeaturesForPortfolio(Known(portfolio).OnItsConnection());

            Assert.That(
                whatTheRefreshWrote.Warnings.Where(written => written.StartsWith($"Portfolio {portfolio.Name}:", StringComparison.Ordinal)),
                Is.EqualTo(new[] { string.Format(CultureInfo.InvariantCulture, warning, portfolio.Name) }));
        }

        [TestCase(RefreshFindingKind.RelationTypeCannotBeReadHere)]
        [TestCase(RefreshFindingKind.RelationTypeHasNoDirection)]
        [TestCase(RefreshFindingKind.RelationTypeNamedWithoutItsEnd)]
        public async Task UpdateFeaturesForPortfolio_FullRefreshWithAFindingOfAWordedKind_WritesOnlyItsOwnLine(RefreshFindingKind kind)
        {
            var portfolio = CreatePortfolio();

            workTrackingConnectorMock
                .As<IFeatureSource>().Setup(connector => connector.GetFeaturesForPortfolio(portfolio.OnItsConnection(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([new Feature
                {
                    ReferenceId = "FTR-1",
                    LastChangedRemote = TheFirstReadingDay,
                    RefreshFindings = [new RefreshFinding(kind, RefreshFindingSetting.DependencyField, "Contoso.DependsOn", [])],
                }]);

            NothingAboveTheFeaturesIsDownloaded();

            await CreateSubject().UpdateFeaturesForPortfolio(Known(portfolio).OnItsConnection());

            Assert.That(whatTheRefreshWrote.Warnings.Where(line => line.Contains("'Contoso.DependsOn'", StringComparison.Ordinal)), Has.Exactly(1).Items,
                "A finding with a sentence of its own is not followed by the catch-all line as well.");
        }

        /// <summary>
        /// A Portfolio that ignores dependencies does not read its Dependency Field at all, so whatever that
        /// field matched or missed is nothing its administrator needs to act on.
        /// </summary>
        [Test]
        public async Task UpdateFeaturesForPortfolio_PortfolioIgnoringDependencies_RecordsAndWarnsNoDependencyFieldFinding()
        {
            var portfolio = CreatePortfolio();
            portfolio.IgnoreDependencies = true;

            workTrackingConnectorMock
                .As<IFeatureSource>().Setup(connector => connector.GetFeaturesForPortfolio(portfolio.OnItsConnection(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([new Feature
                {
                    ReferenceId = "FTR-1",
                    LastChangedRemote = TheFirstReadingDay,
                    RefreshFindings = [new RefreshFinding(RefreshFindingKind.NamedLinkMatchedNothing, RefreshFindingSetting.DependencyField, "depends on", TheLinksSeenWhereNothingMatched)],
                }]);

            NothingAboveTheFeaturesIsDownloaded();

            var outcome = await CreateSubject().UpdateFeaturesForPortfolio(Known(portfolio).OnItsConnection());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome.Findings, Is.Empty);
                Assert.That(whatTheRefreshWrote.Warnings, Has.None.Contains("Dependency Field"));
            }
        }

        /// <summary>
        /// The same misconfiguration in two different settings is two things for the administrator to fix,
        /// so each setting keeps its own finding.
        /// </summary>
        [Test]
        public async Task UpdateFeaturesForPortfolio_TwoSettingsShowTheSameKindOfFinding_RecordsOneFindingForEachSetting()
        {
            var portfolio = CreatePortfolio();
            var inTheDependencyField = new RefreshFinding(RefreshFindingKind.NamedLinkPointsBothWays, RefreshFindingSetting.DependencyField, "Dependency", BothDependencyPhrases);
            var inTheParentOverrideField = new RefreshFinding(RefreshFindingKind.NamedLinkPointsBothWays, RefreshFindingSetting.ParentOverrideField, "Dependency", BothDependencyPhrases);

            workTrackingConnectorMock
                .As<IFeatureSource>().Setup(connector => connector.GetFeaturesForPortfolio(portfolio.OnItsConnection(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([.. EveryKindOfFeature.Select(referenceId => new Feature
                {
                    ReferenceId = referenceId,
                    LastChangedRemote = TheFirstReadingDay,
                    RefreshFindings = [inTheDependencyField, inTheParentOverrideField],
                })]);

            NothingAboveTheFeaturesIsDownloaded();

            var outcome = await CreateSubject().UpdateFeaturesForPortfolio(Known(portfolio).OnItsConnection());

            Assert.That(outcome.Findings.Select(finding => finding.Setting),
                Is.EquivalentTo(new List<RefreshFindingSetting> { RefreshFindingSetting.DependencyField, RefreshFindingSetting.ParentOverrideField }));
        }

        /// <summary>
        /// A cheap refresh reads only the Features that moved, which says nothing about how the Portfolio is
        /// configured, so it records no finding and says nothing - the last whole-query refresh's word stands.
        /// </summary>
        [Test]
        public async Task UpdateFeaturesForPortfolio_CheaperRefreshWhereTheDependencyFieldPointsBothWays_RecordsNoFinding()
        {
            var whenEveryStoredRecordLastChanged = TheFirstReadingDay.AddDays(-30);

            var portfolio = CreatePortfolio();
            fetchStates.Hold(portfolio, FetchFingerprint.For(portfolio.OnItsConnection()));
            Feature[] heldFeatures = [.. EveryKindOfFeature.Select(referenceId => AStampedFeature(referenceId, whenEveryStoredRecordLastChanged))];
            foreach (var held in heldFeatures)
            {
                Hold(portfolio, held);
            }

            TheTrackerCanBeScanned();

            workTrackingConnectorMock
                .As<IIncrementalSource>().Setup(connector => connector.SweepFeaturesForPortfolio(portfolio.OnItsConnection(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([.. EveryKindOfFeature.Select(referenceId => new RemoteRecordStamp(referenceId, TheFirstReadingDay))]);

            workTrackingConnectorMock
                .As<IIncrementalSource>().Setup(connector => connector.GetFeaturesForPortfolio(portfolio.OnItsConnection(), It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([.. EveryKindOfFeature.Select(referenceId => AFeatureWhoseDependencyFieldPointsBothWays(referenceId, "Dependency", BothDependencyPhrases, TheFirstReadingDay))]);

            NothingAboveTheFeaturesIsDownloaded();

            var subject = CreateSubject();

            var outcome = await subject.UpdateFeaturesForPortfolio(Known(portfolio).OnItsConnection());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome.Mode, Is.EqualTo(SyncMode.Delta), "positive control: every stored Feature moved, so this refresh has to be the cheap one.");
                Assert.That(outcome.Findings, Is.Empty);
                Assert.That(whatTheRefreshWrote.Warnings, Has.None.Contains("'Dependency'"));
            }
        }

        private static Feature AFeatureWhoseDependencyFieldPointsBothWays(string referenceId, string named, string[] seen, DateTime lastChangedRemote)
            => new()
            {
                ReferenceId = referenceId,
                LastChangedRemote = lastChangedRemote,
                RefreshFindings = [new RefreshFinding(RefreshFindingKind.NamedLinkPointsBothWays, RefreshFindingSetting.DependencyField, named, seen)],
            };

        private static void ThePortfolioPlacedEveryFeatureWhoseLinksNameSeveralIssues(SyncOutcome outcome, List<Feature> stored)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome.RecordsPlacedFromLinksNamingMoreThanOneParent, Is.EqualTo(2),
                    "Two downloaded Features named several issues, and at this level the pick always ends somewhere, so both were placed.");
                Assert.That(outcome.RecordsWhoseLinksNamedMoreThanOneParent, Is.Zero,
                    "Nothing is set aside first at this level, so no Feature is left not placed.");
                Assert.That(WhatTheStoredFeatureShows(stored, TheFeatureUnderAFeatureAndAnIncident), Is.EqualTo((TheStoredFeature, (string?)TheStoredFeature)),
                    "The stored Feature has a created date and the incident does not, so the stored one wins, and the Additional Field shows the key that was used.");
                Assert.That(WhatTheStoredFeatureShows(stored, TheFeatureUnderTwoIncidents), Is.EqualTo(("INC-5602", (string?)"INC-5602")),
                    "Two incidents nobody stores fall to the lowest key, rather than being refused as a Team refuses them.");
                Assert.That(WhatTheStoredFeatureShows(stored, TheFeatureWithOneLink), Is.EqualTo((TheLoneLink, (string?)TheLoneLink)),
                    "A Portfolio does not narrow, so a lone link needs no stored Feature and the Feature keeps what the connector gave it.");
                Assert.That(WhatTheStoredFeatureShows(stored, TheFeatureWithNoLink), Is.EqualTo((TheTrackersOwnParent, (string?)string.Empty)),
                    "A Feature with no link is not a question: it keeps exactly what the tracker gave it.");
            }
        }

        private static (string Parent, string? Shown) WhatTheStoredFeatureShows(List<Feature> stored, string referenceId)
        {
            var feature = stored.Single(candidate => candidate.ReferenceId == referenceId);

            return (feature.ParentReferenceId, feature.AdditionalFieldValues.GetValueOrDefault(TheFieldThatNamesTheLinkType));
        }

        private void NothingAboveTheFeaturesIsDownloaded()
        {
            workTrackingConnectorMock
                .As<IIncrementalSource>().Setup(connector => connector.SweepParentFeatures(It.IsAny<PortfolioOnItsConnection>(), It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([]);
            workTrackingConnectorMock
                .As<IFeatureSource>().Setup(connector => connector.GetParentFeaturesDetails(It.IsAny<PortfolioOnItsConnection>(), It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([]);
        }

        private List<Feature> TheFeaturesTheRefreshStores()
        {
            var stored = new List<Feature>();
            featureRepositoryMock
                .Setup(repository => repository.Add(It.IsAny<Feature>()))
                .Callback((Feature feature) => stored.Add(feature));

            return stored;
        }

        private static List<Feature> ADownloadOfEveryKindOfFeature(DateTime lastChangedRemote)
            =>
            [
                ADownloadedFeature(TheFeatureUnderAFeatureAndAnIncident, TheTrackersOwnParent, AStoredFeatureAndAnIncident, string.Empty, lastChangedRemote),
                ADownloadedFeature(TheFeatureUnderTwoIncidents, TheTrackersOwnParent, TwoIssuesNobodyHoldsAsAFeature, string.Empty, lastChangedRemote),
                ADownloadedFeature(TheFeatureWithOneLink, TheLoneLink, OneIncident, TheLoneLink, lastChangedRemote),
                ADownloadedFeature(TheFeatureWithNoLink, TheTrackersOwnParent, [], string.Empty, lastChangedRemote),
            ];

        private static Feature ADownloadedFeature(string referenceId, string trackersOwnParent, ParentCandidate[] candidates, string shown, DateTime lastChangedRemote)
            => new()
            {
                ReferenceId = referenceId,
                LastChangedRemote = lastChangedRemote,
                ParentReferenceId = trackersOwnParent,
                ParentReadings = ReadingsOf(candidates),
                AdditionalFieldValues = { [TheFieldThatNamesTheLinkType] = shown },
            };

        /// <summary>
        /// The issues above a Portfolio's Features are downloaded in a sweep of their own, and their links can
        /// name several issues too, so they are placed by the same rule as the Features. They are not counted:
        /// the Portfolio's row counts its own Features. A tracker that sends the same issue twice in one
        /// download gets it placed and stored once.
        /// </summary>
        [Test]
        public async Task UpdateFeaturesForPortfolio_FullRefresh_PlacesTheIssuesAboveOnceAndCountsNoneOfThem()
        {
            var portfolio = CreatePortfolio();
            portfolio.OwnParentOverride(TheFieldThatNamesTheLinkType);
            var stored = TheFeaturesTheRefreshStores();

            workTrackingConnectorMock
                .As<IFeatureSource>().Setup(connector => connector.GetFeaturesForPortfolio(portfolio.OnItsConnection(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([AFeatureUnderTheIssueAbove(TheFirstReadingDay)]);
            workTrackingConnectorMock
                .As<IFeatureSource>().Setup(connector => connector.GetParentFeaturesDetails(portfolio.OnItsConnection(), It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([TheIssueAboveAsDownloaded(), TheIssueAboveAsDownloaded()]);
            TheStoredFeaturesAre(TheStoredFeature);

            var subject = CreateSubject();

            var outcome = await subject.UpdateFeaturesForPortfolio(Known(portfolio).OnItsConnection());

            var storedIssuesAbove = stored.FindAll(feature => feature.ReferenceId == TheIssueAbove);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome.Mode, Is.EqualTo(SyncMode.Full),
                    "positive control: this fixture is about the whole-query path, so it has to have taken it.");
                Assert.That(storedIssuesAbove, Has.Count.EqualTo(1),
                    "The tracker sent the issue above twice; it is one issue, so it is stored once.");
                Assert.That(TimesTheLinesName(TheIssueAbove), Is.EqualTo(1),
                    "The copies are dropped before anything is placed, so the line names the issue above once.");
                TheIssueAboveWasPlacedAndNotCounted(outcome, storedIssuesAbove[0]);
            }

            featureRepositoryMock.Verify(repository => repository.GetStoredFeatureCreatedDates(), Times.Once,
                "Only the issue above needed placing, so the stored Features are read once, for it.");
        }

        /// <summary>
        /// The cheap refresh downloads only the issues above that moved, and places them in the same way.
        /// </summary>
        [Test]
        public async Task UpdateFeaturesForPortfolio_CheaperRefresh_PlacesTheIssuesAboveItDownloadedAndCountsNoneOfThem()
        {
            var whenEveryStoredRecordLastChanged = TheFirstReadingDay.AddDays(-30);

            var portfolio = CreatePortfolio();
            portfolio.OwnParentOverride(TheFieldThatNamesTheLinkType);
            fetchStates.Hold(portfolio, FetchFingerprint.For(portfolio.OnItsConnection()));
            var theStoredFeature = AFeatureUnderTheIssueAbove(whenEveryStoredRecordLastChanged);
            Hold(portfolio, theStoredFeature);
            var theStoredIssueAbove = AStampedFeature(TheIssueAbove, whenEveryStoredRecordLastChanged);
            theStoredIssueAbove.IsParentFeature = true;
            List<Feature> everythingStored = [theStoredFeature, theStoredIssueAbove];
            featureRepositoryMock
                .Setup(repository => repository.FeatureWithReferenceId(It.IsAny<string>()))
                .Returns((string referenceId) => everythingStored.SingleOrDefault(feature => feature.ReferenceId == referenceId));

            TheTrackerCanBeScanned();

            workTrackingConnectorMock
                .As<IIncrementalSource>().Setup(connector => connector.SweepFeaturesForPortfolio(portfolio.OnItsConnection(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([new RemoteRecordStamp(TheFeatureWithOneLink, whenEveryStoredRecordLastChanged)]);
            workTrackingConnectorMock
                .As<IIncrementalSource>().Setup(connector => connector.SweepParentFeatures(portfolio.OnItsConnection(), It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([new RemoteRecordStamp(TheIssueAbove, TheFirstReadingDay)]);
            workTrackingConnectorMock
                .As<IFeatureSource>().Setup(connector => connector.GetParentFeaturesDetails(portfolio.OnItsConnection(), It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([TheIssueAboveAsDownloaded()]);
            TheStoredFeaturesAre(TheStoredFeature);

            var subject = CreateSubject();

            var outcome = await subject.UpdateFeaturesForPortfolio(Known(portfolio).OnItsConnection());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome.Mode, Is.EqualTo(SyncMode.Delta),
                    "positive control: nothing about the fetch changed and the tracker could be scanned, so this has to be the cheap refresh.");
                Assert.That(theStoredIssueAbove.LastChangedRemote, Is.EqualTo(TheFirstReadingDay),
                    "positive control: the issue above moved, so the cheap refresh downloaded it and updated the stored one.");
                TheIssueAboveWasPlacedAndNotCounted(outcome, theStoredIssueAbove);
            }
        }

        /// <summary>
        /// The issues above the Features follow the same answer. Their sweep would have said nothing moved
        /// and asked for nothing, so only a refresh that skips the sweep downloads the issue above again.
        /// </summary>
        [Test]
        public async Task UpdateFeaturesForPortfolio_ConnectorCannotSweepThisConnection_DownloadsEveryIssueAboveWithoutSweeping()
        {
            var whenEveryStoredRecordLastChanged = TheFirstReadingDay.AddDays(-30);

            var portfolio = CreatePortfolio();
            portfolio.OwnParentOverride(TheFieldThatNamesTheLinkType);
            fetchStates.Hold(portfolio, FetchFingerprint.For(portfolio.OnItsConnection()));
            var theStoredFeature = AFeatureUnderTheIssueAbove(whenEveryStoredRecordLastChanged);
            Hold(portfolio, theStoredFeature);
            var theStoredIssueAbove = AStampedFeature(TheIssueAbove, whenEveryStoredRecordLastChanged);
            theStoredIssueAbove.IsParentFeature = true;
            List<Feature> everythingStored = [theStoredFeature, theStoredIssueAbove];
            featureRepositoryMock
                .Setup(repository => repository.FeatureWithReferenceId(It.IsAny<string>()))
                .Returns((string referenceId) => everythingStored.SingleOrDefault(feature => feature.ReferenceId == referenceId));

            TheTrackerCannotBeScannedOnThisConnection();

            var incrementalSource = workTrackingConnectorMock.As<IIncrementalSource>();
            incrementalSource
                .Setup(connector => connector.SweepParentFeatures(portfolio.OnItsConnection(), It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([new RemoteRecordStamp(TheIssueAbove, whenEveryStoredRecordLastChanged)]);
            var featureSource = workTrackingConnectorMock.As<IFeatureSource>();
            featureSource
                .Setup(connector => connector.GetFeaturesForPortfolio(portfolio.OnItsConnection(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([AFeatureUnderTheIssueAbove(whenEveryStoredRecordLastChanged)]);
            featureSource
                .Setup(connector => connector.GetParentFeaturesDetails(portfolio.OnItsConnection(), It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([TheIssueAboveAsDownloaded()]);
            TheStoredFeaturesAre(TheStoredFeature);

            await CreateSubject().UpdateFeaturesForPortfolio(Known(portfolio).OnItsConnection());

            Assert.That(theStoredIssueAbove.LastChangedRemote, Is.EqualTo(TheFirstReadingDay),
                "The issue above was downloaded in full, so the stored one carries the downloaded stamp.");
            incrementalSource.Verify(connector => connector.SweepParentFeatures(It.IsAny<PortfolioOnItsConnection>(), It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()), Times.Never);
            featureSource.Verify(connector => connector.GetParentFeaturesDetails(portfolio.OnItsConnection(), new[] { TheIssueAbove }, It.IsAny<CancellationToken>()), Times.Once);
        }

        /// <summary>
        /// A Portfolio Feature that is also the issue above another of its Features is read by both halves of
        /// one refresh. The Feature half already placed and stored it, so the sweep for the issues above
        /// leaves it alone: placing it again, against Features this refresh has just stored, could pick
        /// another parent and save it over the one the counted line names.
        /// </summary>
        [Test]
        public async Task UpdateFeaturesForPortfolio_AFeatureIsAlsoTheIssueAboveAnother_IsPlacedOnceAndKeepsTheParentItsLineNames()
        {
            var portfolio = CreatePortfolio();
            portfolio.OwnParentOverride(TheFieldThatNamesTheLinkType);
            var stored = TheFeaturesTheRefreshStores();
            featureRepositoryMock
                .Setup(repository => repository.FeatureWithReferenceId(It.IsAny<string>()))
                .Returns((string referenceId) => stored.SingleOrDefault(feature => feature.ReferenceId == referenceId));
            featureRepositoryMock
                .SetupSequence(repository => repository.GetStoredFeatureCreatedDates())
                .Returns(new StoredFeatures(new Dictionary<string, DateTime?>()))
                .Returns(new StoredFeatures(new Dictionary<string, DateTime?> { ["INC-5610"] = TheFirstReadingDay.AddYears(-1) }));

            workTrackingConnectorMock
                .As<IFeatureSource>().Setup(connector => connector.GetFeaturesForPortfolio(portfolio.OnItsConnection(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([TheIssueAboveAsDownloaded(), AFeatureUnderTheIssueAbove(TheFirstReadingDay)]);
            workTrackingConnectorMock
                .As<IFeatureSource>().Setup(connector => connector.GetParentFeaturesDetails(portfolio.OnItsConnection(), It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((PortfolioOnItsConnection _, IEnumerable<string> keys, CancellationToken _) => keys.Contains(TheIssueAbove) ? [TheIssueAboveAsDownloaded()] : []);

            var subject = CreateSubject();

            var outcome = await subject.UpdateFeaturesForPortfolio(Known(portfolio).OnItsConnection());

            var theIssueAbove = stored.Single(feature => feature.ReferenceId == TheIssueAbove);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(theIssueAbove.ParentReferenceId, Is.EqualTo("INC-5602"),
                    "Nothing was stored when the Feature half placed it, so the lowest key decided, and that is the parent it keeps.");
                Assert.That(whatTheRefreshWrote.Warnings.Count(line => line.Contains($"{TheIssueAbove} under ", StringComparison.Ordinal)), Is.EqualTo(1),
                    "One refresh places a record once, so only one line names where it went.");
                Assert.That(outcome.RecordsPlacedFromLinksNamingMoreThanOneParent, Is.EqualTo(1),
                    "It is one of the Portfolio's own Features, so its row counts it, once.");
            }
        }

        private static void TheIssueAboveWasPlacedAndNotCounted(SyncOutcome outcome, Feature storedIssueAbove)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(storedIssueAbove.ParentReferenceId, Is.EqualTo("INC-5602"),
                    "Nothing is set aside above a Portfolio's Features, so two incidents nobody stores fall to the lowest key.");
                Assert.That(storedIssueAbove.AdditionalFieldValues.GetValueOrDefault(TheFieldThatNamesTheLinkType), Is.EqualTo("INC-5602"),
                    "The Additional Field shows the key that was used.");
                Assert.That(outcome.RecordsPlacedFromLinksNamingMoreThanOneParent, Is.Zero,
                    "The Portfolio's row counts its own Features, and none of them had more than one candidate.");
                Assert.That(outcome.RecordsWhoseLinksNamedMoreThanOneParent, Is.Zero,
                    "The issues above are not the Portfolio's own Features, so they are not counted as not placed either.");
            }
        }

        private static Feature AFeatureUnderTheIssueAbove(DateTime lastChangedRemote)
            => ADownloadedFeature(TheFeatureWithOneLink, TheIssueAbove, [new ParentCandidate(TheIssueAbove, null)], TheIssueAbove, lastChangedRemote);

        private static Feature TheIssueAboveAsDownloaded()
            => ADownloadedFeature(TheIssueAbove, TheTrackersOwnParent, TwoIssuesNobodyHoldsAsAFeature, string.Empty, TheFirstReadingDay);

        [Test]
        public void UpdateFeaturesForPortfolio_TrackerCouldNotBeAsked_KeepsTheFeaturesThePortfolioHolds()
        {
            var portfolio = CreatePortfolio();
            Feature[] heldFeatures = [new Feature { Id = idCounter++, ReferenceId = "FTR-1" }];
            foreach (var held in heldFeatures)
            {
                Hold(portfolio, held);
            }

            workTrackingConnectorMock.As<IFeatureSource>().Setup(x => x.GetFeaturesForPortfolio(portfolio.OnItsConnection(), CancellationToken.None))
                .ThrowsAsync(new InvalidOperationException("The tracker could not be asked."));

            var subject = CreateSubject();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(async () => await subject.UpdateFeaturesForPortfolio(Known(portfolio).OnItsConnection()), Throws.Exception);

                Assert.That(FeaturesHeldBy(portfolio), Has.Count.EqualTo(1),
                    "Membership is rebuilt from what the query still returns, so a fetch that threw would strip "
                    + "every claim - and a Feature no portfolio claims is deleted outright by the orphan cleanup.");
            }
        }

        [Test]
        public async Task A_Feature_read_with_its_whole_history_replaces_its_stored_transitions()
        {
            var team = CreateTeam();
            var portfolio = CreatePortfolio();
            var storedFeature = new Feature(team, 1) { Id = idCounter++, ReferenceId = "FTR-CORRECTED", State = "In Progress" };
            var storedFeatureTransitions = new List<FeatureStateTransition>
            {
                new() { FeatureId = storedFeature.Id, FromState = "To Do", ToState = "In Progress", TransitionedAt = TheShiftedTime },
            };
            GivenTheFeatureTransitionsStoredAre(storedFeatureTransitions);
            featureRepositoryMock.Setup(x => x.FeatureWithReferenceId(It.IsAny<string>()))
                .Returns((string referenceId) => new List<Feature> { storedFeature }.SingleOrDefault(feature => feature.ReferenceId == referenceId));

            var incoming = new Feature(team, 1)
            {
                ReferenceId = storedFeature.ReferenceId,
                State = "In Progress",
                SyncedTransitions = [new WorkItemStateTransition { FromState = "To Do", ToState = "In Progress", TransitionedAt = TheCorrectedTime }],
                TransitionsAreItsWholeHistory = true,
            };
            workTrackingConnectorMock.As<IFeatureSource>().Setup(x => x.GetFeaturesForPortfolio(portfolio.OnItsConnection(), It.IsAny<CancellationToken>())).ReturnsAsync([incoming]);

            await CreateSubject().UpdateFeaturesForPortfolio(Known(portfolio).OnItsConnection());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(storedFeatureTransitions.Select(t => t.TransitionedAt), Is.EqualTo(new[] { TheCorrectedTime }));
                Assert.That(storedFeature.CurrentStateEnteredAt, Is.EqualTo(TheCorrectedTime));
            }
        }

        [Test]
        public async Task A_Feature_read_without_its_whole_history_never_loses_a_stored_transition()
        {
            var storedFeatureTransitions = await RefreshAFeatureStoredAs(
                [("To Do", "In Progress", TheShiftedTime)],
                [("To Do", "In Progress", TheCorrectedTime)],
                transitionsAreItsWholeHistory: false);

            Assert.That(storedFeatureTransitions.Select(t => t.TransitionedAt), Is.EquivalentTo(new[] { TheShiftedTime, TheCorrectedTime }));
        }

        [Test]
        public async Task A_stored_Feature_transition_the_whole_history_still_names_keeps_its_row()
        {
            var storedFeatureTransitions = await RefreshAFeatureStoredAs(
                [("To Do", "In Progress", TheFirstReadingDay), ("In Progress", "In Review", TheShiftedTime)],
                [("To Do", "In Progress", TheFirstReadingDay), ("In Progress", "In Review", TheCorrectedTime)],
                transitionsAreItsWholeHistory: true);

            Assert.That(storedFeatureTransitions.Select(t => (t.ToState, t.TransitionedAt)),
                Is.EquivalentTo(new[] { ("In Progress", TheFirstReadingDay), ("In Review", TheCorrectedTime) }));
        }

        private async Task<List<FeatureStateTransition>> RefreshAFeatureStoredAs(
            (string FromState, string ToState, DateTime At)[] stored,
            (string FromState, string ToState, DateTime At)[] read,
            bool transitionsAreItsWholeHistory)
        {
            var team = CreateTeam();
            var portfolio = CreatePortfolio();
            var storedFeature = new Feature(team, 1) { Id = idCounter++, ReferenceId = "FTR-RECONCILED", State = read[^1].ToState };
            var storedFeatureTransitions = stored
                .Select(t => new FeatureStateTransition { FeatureId = storedFeature.Id, FromState = t.FromState, ToState = t.ToState, TransitionedAt = t.At })
                .ToList();
            GivenTheFeatureTransitionsStoredAre(storedFeatureTransitions);
            featureRepositoryMock.Setup(x => x.FeatureWithReferenceId(It.IsAny<string>()))
                .Returns((string referenceId) => new List<Feature> { storedFeature }.SingleOrDefault(feature => feature.ReferenceId == referenceId));

            var incoming = new Feature(team, 1)
            {
                ReferenceId = storedFeature.ReferenceId,
                State = storedFeature.State,
                SyncedTransitions = [.. read.Select(t => new WorkItemStateTransition { FromState = t.FromState, ToState = t.ToState, TransitionedAt = t.At })],
                TransitionsAreItsWholeHistory = transitionsAreItsWholeHistory,
            };
            workTrackingConnectorMock.As<IFeatureSource>().Setup(x => x.GetFeaturesForPortfolio(portfolio.OnItsConnection(), It.IsAny<CancellationToken>())).ReturnsAsync([incoming]);

            await CreateSubject().UpdateFeaturesForPortfolio(Known(portfolio).OnItsConnection());

            return storedFeatureTransitions;
        }

        private void GivenTheFeatureTransitionsStoredAre(List<FeatureStateTransition> storedFeatureTransitions)
        {
            featureStateTransitionRepositoryMock.Setup(x => x.TransitionsOfFeatures(It.IsAny<IReadOnlyCollection<int>>()))
                .Returns((IReadOnlyCollection<int> featureIds) => storedFeatureTransitions.Where(transition => featureIds.Contains(transition.FeatureId)).ToList());
            featureStateTransitionRepositoryMock.Setup(x => x.Add(It.IsAny<FeatureStateTransition>()))
                .Callback((FeatureStateTransition transition) => storedFeatureTransitions.Add(transition));
            featureStateTransitionRepositoryMock.Setup(x => x.Remove(It.IsAny<FeatureStateTransition?>()))
                .Callback((FeatureStateTransition? transition) => storedFeatureTransitions.Remove(transition!));
        }

        private Feature AStampedFeature(string referenceId, DateTime lastChangedRemote)
            => new()
            {
                Id = idCounter++,
                ReferenceId = referenceId,
                LastChangedRemote = lastChangedRemote,
            };

        private PortfolioFeatureRefresh CreateSubject()
        {
            return CreateSubject(new FakeLighthouseClock(DateTimeOffset.UtcNow));
        }

        private PortfolioFeatureRefresh CreateSubject(ILighthouseClock clock)
        {
            return TheRefreshBuilder(clock).BuildPortfolioRefresh();
        }
    }
}
