using Lighthouse.Backend.Modules.WorkItems.Contracts;
using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Jira;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Services.Interfaces.Update;
using Lighthouse.Backend.Tests.TestHelpers;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Moq;
using Moq.Protected;
using NUnit.Framework;

namespace Lighthouse.Backend.Tests.API.Integration.OnlyFeaturesAsParentCandidates
{
    /// <summary>
    /// Acceptance harness for what a refresh does with a record whose links name more than one issue to
    /// hang it under. A scenario describes a Jira instance - its Features, its Work Items, the links between
    /// them and when each link was made - and then refreshes a Team or a Portfolio through the running
    /// application, which is the only thing that ever writes a parent.
    ///
    /// The one thing faked is the transport to Jira. The connector, the work item service, the updaters and
    /// the refresh log are production code over a real database, and what a refresh recorded is read back
    /// through Refresh History, the way an administrator reads it. The Features a Team's items are placed
    /// under are stored the way they are in production, by refreshing the Portfolio that holds them, so a
    /// Feature's created date reaches the pick from the tracker and not from a fixture.
    ///
    /// The instance is answered by query: a Team's query asks for Stories, a Portfolio's for Epics, and a
    /// refresh that only downloads what moved asks by key. A cheap refresh therefore re-reads exactly the
    /// records a scenario made move, which is what lets a scenario say what a cheap refresh did.
    ///
    /// An issue's history is listed in the order the scenario describes it, which is usually oldest first.
    /// Jira Cloud writes newest first. No scenario depends on that order: the connector replays a history by
    /// when each entry happened, and the scenarios that reverse or shuffle a history are there to prove it.
    /// </summary>
    public abstract class ParentPlacementAcceptanceTest : IntegrationFixture
    {
        protected const string TheTeamName = "Payments";

        protected const string TheOtherTeamName = "Platform";

        protected const string ThePortfolioName = "Payments Q4";

        /// <summary>How the refresh log names each owner, as the administrator reads it.</summary>
        protected const string TheTeam = "Team \"Payments\"";

        protected const string ThePortfolio = "Portfolio \"Payments Q4\"";

        protected const string TheParentsOfThePortfoliosFeatures = "the parents of Portfolio \"Payments Q4\"'s Features";

        /// <summary>The phrase a Work Item reads its Feature through, and a Feature the level above it.</summary>
        protected const string TheUpwardPhrase = "is caused by";

        protected const string NoValueShown = "<the Parent sources shows nothing>";

        protected static readonly JiraLinkType CausedBy = new("Causes", TheUpwardPhrase, "causes");

        private static readonly JiraLinkType Relates = new("Relates", "relates to", "relates to");

        /// <summary>A Feature whose created date the scenario does not care about.</summary>
        protected static readonly DateTime SomeLongAgoDay = new(2025, 6, 1, 8, 0, 0, DateTimeKind.Utc);

        private const string RefreshLogRoute = "/api/latest/systeminfo/refreshlog";

        private const string WorkItemType = "Story";

        private const string FeatureType = "Epic";

        private const string TheLevelAboveType = "Initiative";

        private const string TheTeamsProject = "project = PAY";

        private const string TheOtherTeamsProject = "project = OPS";

        private const string KeyClause = "key = \"";

        private const int TheTeamsOverrideField = 4711;

        private const int TheOtherTeamsOverrideField = 4712;

        private const int ThePortfoliosOverrideField = 4713;

        private const int TheFirstFieldOfAParentSourceList = 4720;

        private static readonly DateTime TheDayEverythingWasLastTouched = new(2026, 9, 1, 8, 0, 0, DateTimeKind.Utc);

        private readonly Dictionary<string, AnIssueOnTheTracker> issues = new(StringComparer.Ordinal);

        private readonly List<string> requestsTheTrackerAnswered = [];

        // The host keeps the loggers it was handed, so they live as long as it does; a refresh reads only
        // the lines written after it began.
        private readonly RecordingLogger<ParentPlacementPolicy> whatThePlacementWrote = new();

        private readonly RecordingLogger<RefreshFindingsReporter> whatTheFindingsReportWrote = new();

        private readonly RecordingLogger<JiraWorkTrackingConnector> whatTheConnectorWrote = new();

        private List<string> warningsOfTheLastRefresh = [];

        private Team theTeam = null!;

        private Team theOtherTeam = null!;

        private Portfolio thePortfolio = null!;

        private TestWebApplicationFactory<Program> theHost = null!;

        private WebApplicationFactory<Program> theRunningLighthouse = null!;

        private JiraWorkTrackingConnector theConnector = null!;

        // Set once this scenario has filled the database; until then nothing was written to it.
        private bool theDatabaseIsFilled;

        // The custom fields the instance defines, by name, in the order it hands out their ids.
        private readonly List<string> customFieldsTheTrackerDefines = [];

        private int nextFieldOfAParentSourceList = TheFirstFieldOfAParentSourceList;

        private bool theInstanceIsJiraDataCenter;

        private bool theInstanceRefusesItsLinkTypeList;

        [OneTimeSetUp]
        public void StartTheLighthouseEveryScenarioRunsOn()
        {
            using var timing = FixtureSetupTimer.Measure(GetType().Name, FixtureSetupTimer.MeasurementKind.OneTimeSetUp);

            theHost = new TestWebApplicationFactory<Program>();

            // The host asks for the connector through this, and each scenario hands over its own.
            var connectorFactory = new Mock<IWorkTrackingConnectorFactory>();
            connectorFactory
                .Setup(factory => factory.GetWorkTrackingConnector(It.IsAny<WorkTrackingSystems>()))
                .Returns(() => theConnector);

            var licensed = new Mock<ILicenseService>();
            licensed.Setup(service => service.CanUsePremiumFeatures()).Returns(true);

            var placementLog = whatThePlacementWrote;
            var findingsLog = whatTheFindingsReportWrote;

            theRunningLighthouse = theHost.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            {
                services.RemoveAll<IWorkTrackingConnectorFactory>();
                services.AddScoped(_ => connectorFactory.Object);

                services.RemoveAll<ILicenseService>();
                services.AddScoped(_ => licensed.Object);

                services.RemoveAll<IForecastService>();
                services.AddScoped(_ => ForecastServiceDoubles.AnsweringComputed().Object);

                services.AddSingleton<ILogger<ParentPlacementPolicy>>(placementLog);
                services.AddSingleton<ILogger<RefreshFindingsReporter>>(findingsLog);
            }));

            _ = theRunningLighthouse.Services;
        }

        [OneTimeTearDown]
        public void StopTheLighthouse()
        {
            using var timing = FixtureSetupTimer.Measure(GetType().Name, FixtureSetupTimer.MeasurementKind.OneTimeTearDown);

            theRunningLighthouse?.Dispose();
            theHost?.Dispose();
        }

        [SetUp]
        public void ForgetTheInstanceTheLastScenarioDescribed()
        {
            theHost.Clock.Reset();
            theDatabaseIsFilled = false;

            issues.Clear();
            customFieldsTheTrackerDefines.Clear();
            nextFieldOfAParentSourceList = TheFirstFieldOfAParentSourceList;
            theInstanceIsJiraDataCenter = false;
            theInstanceRefusesItsLinkTypeList = false;
            requestsTheTrackerAnswered.Clear();
            warningsOfTheLastRefresh = [];

            theTeam = JiraConnectorTestSetup.ATeamOnJiraCloud();
            theTeam.Name = TheTeamName;
            theTeam.DataRetrievalValue = TheTeamsProject;

            theOtherTeam = JiraConnectorTestSetup.ATeamOnJiraCloud();
            theOtherTeam.Name = TheOtherTeamName;
            theOtherTeam.DataRetrievalValue = TheOtherTeamsProject;

            thePortfolio = JiraConnectorTestSetup.APortfolioOnJiraCloud();
            thePortfolio.Name = ThePortfolioName;
        }

        [TearDown]
        public async Task LeaveTheLighthouseIdle()
        {
            if (!theDatabaseIsFilled)
            {
                return;
            }

            var services = theRunningLighthouse.Services;

            try
            {
                await SharedHostTearDown.LeaveTheHostIdleOrFail(services);
            }
            finally
            {
                await SharedHostCleanup.ForgetOwners(services,
                [
                    (theTeam.Id, OwnerType.Team),
                    (theOtherTeam.Id, OwnerType.Team),
                    (thePortfolio.Id, OwnerType.Portfolio),
                ]);

                using var scope = services.CreateScope();
                await scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Database.EnsureDeletedAsync();
            }
        }

        /// <summary>A link made at a known moment, or removed at one, as the issue's history records it.</summary>
        protected sealed record LinkEvent(string Counterpart, DateTime At, bool Added, string Phrase)
        {
            public static LinkEvent Linked(string counterpart, DateTime at) => new(counterpart, at, true, TheUpwardPhrase);

            public static LinkEvent Unlinked(string counterpart, DateTime at) => new(counterpart, at, false, TheUpwardPhrase);

            /// <summary>A link of a type no parent is read from, which an issue can hold to its Feature as well.</summary>
            public static LinkEvent RelatedTo(string counterpart, DateTime at) => new(counterpart, at, true, Relates.Inward);
        }

        /// <summary>The two figures one refresh recorded, as Refresh History hands them to the screen.</summary>
        protected sealed record RefreshFigures(int? Placed, int NotPlaced, string Mode, IReadOnlyList<ShownFinding> Findings);

        protected sealed record ShownFinding(string Kind, string Setting, string Named, bool HadANextSource = false);

        protected static DateTime On(int year, int month, int day) => new(year, month, day, 9, 30, 0, DateTimeKind.Utc);

        // ----- What the administrator configured -----------------------------------------------------------

        protected void TheTeamReadsItsParentsFromTheCausedByLink()
            => TheOverrideNames(theTeam, TheTeamsOverrideField, TheUpwardPhrase);

        protected void TheOtherTeamReadsItsParentsFromTheCausedByLink()
            => TheOverrideNames(theOtherTeam, TheOtherTeamsOverrideField, TheUpwardPhrase);

        protected void ThePortfolioReadsItsFeaturesParentsFromTheCausedByLink()
            => TheOverrideNames(thePortfolio, ThePortfoliosOverrideField, TheUpwardPhrase);

        /// <summary>
        /// The link type's own name rather than the phrase one end reads, which reads its links from both
        /// ends, so a Feature in the middle of the hierarchy sees its children as well as its parent.
        /// </summary>
        protected void ThePortfolioReadsItsFeaturesParentsFromAPhraseBothEndsShare()
            => TheOverrideNames(thePortfolio, ThePortfoliosOverrideField, CausedBy.Name);

        // ----- Parent sources: an ordered list a Team or a Portfolio reads -------------------------------

        /// <summary>The Caused-by link, as an entry of the Team's list.</summary>
        protected ParentSourceEntry TheTeamsCausedByLink() => AnEntryNaming(theTeam, TheUpwardPhrase, isACustomField: false);

        /// <summary>A custom field the instance defines, as an entry of the Team's list.</summary>
        protected ParentSourceEntry TheTeamsCustomField(string name) => AnEntryNaming(theTeam, name, isACustomField: true);

        /// <summary>An entry naming something the instance has neither as a field nor as a link type.</summary>
        protected ParentSourceEntry TheTeamsEntryThatMatchesNothing(string reference) => AnEntryNaming(theTeam, reference, isACustomField: false);

        /// <summary>The same, for a field the connection shows under a name of its own.</summary>
        protected ParentSourceEntry TheTeamsEntryThatMatchesNothing(string reference, string shownAs)
            => AnEntryNaming(theTeam, reference, isACustomField: false, shownAs);

        protected ParentSourceEntry ThePortfoliosEntryThatMatchesNothing(string reference) => AnEntryNaming(thePortfolio, reference, isACustomField: false);

        /// <summary>Jira answers its issue link type list with a refusal, so whether a name is a link type cannot be told.</summary>
        protected void TheInstanceRefusesItsLinkTypeList() => theInstanceRefusesItsLinkTypeList = true;

        /// <summary>The instance is Jira Data Center, which keeps a Team's parent in the Epic Link field as well.</summary>
        protected void TheInstanceIsJiraDataCenter()
        {
            theInstanceIsJiraDataCenter = true;
            customFieldsTheTrackerDefines.Add("Epic Link");
        }

        protected ParentSourceEntry TheOtherTeamsCausedByLink() => AnEntryNaming(theOtherTeam, TheUpwardPhrase, isACustomField: false);

        protected ParentSourceEntry ThePortfoliosCausedByLink() => AnEntryNaming(thePortfolio, TheUpwardPhrase, isACustomField: false);

        /// <summary>
        /// The list the Team owns from now on. Before the first refresh it is part of the Team the scenario
        /// describes; afterwards it is saved the way a settings save leaves it, so the next refresh sees it.
        /// </summary>
        protected void TheTeamListsTheParentSources(params ParentSourceEntry[] sources)
            => TheOwnerListsTheParentSources<Team>(theTeam, sources);

        protected void ThePortfolioListsTheParentSources(params ParentSourceEntry[] sources)
            => TheOwnerListsTheParentSources<Portfolio>(thePortfolio, sources);

        /// <summary>
        /// The Team's query is reworded to mean the same thing. Nothing on the tracker moved, but what the Team
        /// asks for did, so its next refresh downloads the whole query.
        /// </summary>
        protected void TheTeamsQueryIsReworded()
        {
            using var scope = theRunningLighthouse.Services.CreateScope();
            var repository = scope.ServiceProvider.GetRequiredService<IRepository<Team>>();
            var stored = repository.GetById(theTeam.Id)!;
            stored.DataRetrievalValue = $"({TheTeamsProject})";
            repository.Update(stored);
            repository.Save().GetAwaiter().GetResult();
        }

        /// <summary>The Team reads whatever its connection's default lists.</summary>
        protected void TheTeamFollowsTheConnectionsList() => theTeam.FollowParentOverrideDefault();

        /// <summary>The default every Team on the Team's connection follows while it has no list of its own.</summary>
        protected void TheConnectionsListForTeamsIs(params ParentSourceEntry[] sources)
            => theTeam.StoredOn.SetParentSourcesDefaultForTeams(AValidList(sources));

        protected void TheOtherTeamFollowsTheConnectionsList() => theOtherTeam.FollowParentOverrideDefault();

        /// <summary>The Team as the database holds it, for what a scenario reads off the owner itself.</summary>
        protected Team TheStoredTeam()
        {
            using var scope = theRunningLighthouse.Services.CreateScope();

            return scope.ServiceProvider.GetRequiredService<IRepository<Team>>().GetById(theTeam.Id)!;
        }

        /// <summary>The Work Item carries this value in a custom field of the instance.</summary>
        protected void TheIssueHoldsInTheField(string key, string fieldName, string value)
            => TheIssue(key).CustomFieldValues[fieldName] = value;

        /// <summary>What the Additional Field behind a link entry shows on a Work Item once the refresh is done.</summary>
        protected string WhatTheLinkEntryShowsOnTheWorkItem(string key, ParentSourceEntry linkEntry)
            => ShownIn(TheStoredWorkItem(key), linkEntry.AdditionalFieldDefinitionId!.Value);

        private static ParentSources AValidList(ParentSourceEntry[] sources)
            => ParentSources.Of(sources).List ?? throw new AssertionException("The scenario describes a list the rules refuse.");

        private ParentSourceEntry AnEntryNaming(IWorkItemQueryOwner owner, string reference, bool isACustomField, string? shownAs = null)
        {
            var id = nextFieldOfAParentSourceList++;
            ((Unit)owner).StoredOn.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition
            {
                Id = id,
                DisplayName = shownAs ?? reference,
                Reference = reference,
            });

            if (isACustomField && !customFieldsTheTrackerDefines.Contains(reference))
            {
                customFieldsTheTrackerDefines.Add(reference);
            }

            return ParentSourceEntry.Field(id);
        }

        private void TheOwnerListsTheParentSources<TOwner>(TOwner described, ParentSourceEntry[] sources)
            where TOwner : Unit
        {
            var list = AValidList(sources);
            if (!theDatabaseIsFilled)
            {
                described.OwnParentSources(list);
                return;
            }

            using var scope = theRunningLighthouse.Services.CreateScope();
            var repository = scope.ServiceProvider.GetRequiredService<IRepository<TOwner>>();
            var stored = repository.GetById(described.Id)!;
            stored.OwnParentSources(list);
            repository.Update(stored);
            repository.Save().GetAwaiter().GetResult();
        }

        private string CustomFieldIdOf(string name) => JiraWireFormat.TheCustomFieldIdAt(customFieldsTheTrackerDefines.IndexOf(name));

        // ----- What the tracker holds ----------------------------------------------------------------------

        protected void ThePortfolioHoldsTheFeature(string key) => ThePortfolioHoldsTheFeature(key, SomeLongAgoDay);

        protected void ThePortfolioHoldsTheFeature(string key, DateTime createdOn)
            => TheTrackerHolds(key, FeatureType, JiraWireFormat.AnInstant(createdOn));

        /// <summary>Jira sends an empty created stamp for some migrated issues, and Lighthouse reads that as no date at all.</summary>
        protected void ThePortfolioHoldsTheFeatureWithNoCreatedDate(string key)
            => TheTrackerHolds(key, FeatureType, string.Empty);

        protected void TheTeamHoldsTheWorkItem(string key) => TheTrackerHolds(key, WorkItemType, JiraWireFormat.AnInstant(SomeLongAgoDay));

        protected void TheOtherTeamHoldsTheWorkItem(string key) => TheTrackerHolds(key, WorkItemType, JiraWireFormat.AnInstant(SomeLongAgoDay), TheOtherTeamsProject);

        /// <summary>
        /// An issue above the Portfolio's Features. No query of the Portfolio's own returns it, so it is read
        /// only when a Feature names it and the refresh fetches it by key.
        /// </summary>
        protected void TheTrackerHoldsTheIssueAbove(string key, DateTime createdOn)
            => TheTrackerHolds(key, TheLevelAboveType, JiraWireFormat.AnInstant(createdOn), owner: null);

        /// <summary>Links whose making the issue's history never recorded, as an import or an automation leaves them.</summary>
        protected void TheIssueIsCausedBy(string key, params string[] counterparts)
        {
            var issue = TheIssue(key);
            foreach (var counterpart in counterparts)
            {
                issue.UndatedLinks.Add(counterpart);
                issue.RememberTheOrderOf(counterpart);
            }
        }

        protected void TheIssueLosesItsLinkTo(string key, string counterpart)
        {
            var issue = TheIssue(key);
            issue.UndatedLinks.Remove(counterpart);
            issue.LinkHistory.Add(LinkEvent.Unlinked(counterpart, issue.Updated));
        }

        /// <summary>Links whose making, and unmaking, the issue's history recorded, in the order given.</summary>
        protected void TheIssueHasTheLinkHistory(string key, params LinkEvent[] events)
        {
            var issue = TheIssue(key);
            foreach (var linkEvent in events)
            {
                issue.LinkHistory.Add(linkEvent);
                issue.RememberTheOrderOf(linkEvent.Counterpart);
            }
        }

        /// <summary>Children reading this issue as their cause, which a reading from both ends sees as candidates too.</summary>
        protected void TheIssueCauses(string key, params string[] children)
            => TheIssue(key).DownwardLinks.AddRange(children);

        protected void TheTrackersOwnParentOf(string key, string parentKey) => TheIssue(key).OwnParent = parentKey;

        /// <summary>The same links, handed over in the opposite order, histories included, with nothing about them changed.</summary>
        protected void TheTrackerListsTheLinksInReverse(string key) => TheIssue(key).ListedInReverse = !TheIssue(key).ListedInReverse;

        /// <summary>
        /// A history long enough that the search's copy is not trusted, so the connector re-reads it on the
        /// issue's own changelog endpoint, as it already does for status changes.
        /// </summary>
        protected void TheIssuesHistoryIsTooLongForTheSearch(string key) => TheIssue(key).HistoryTooLongForTheSearch = true;

        /// <summary>The issue changed on the tracker, so the next cheap refresh downloads it again.</summary>
        protected void TheIssueMoves(string key) => TheIssue(key).Updated = TheIssue(key).Updated.AddHours(1);

        // ----- What somebody does ---------------------------------------------------------------------------

        protected Task ThePortfolioRefreshes()
            => TheRefreshRuns(provider => provider.GetRequiredService<IUnitRefresh>().TriggerUpdate(UnitId.ForPortfolio(thePortfolio.Id)));

        protected Task TheTeamRefreshes()
            => TheRefreshRuns(provider => provider.GetRequiredService<IUnitRefresh>().TriggerUpdate(UnitId.ForTeam(theTeam.Id)));

        /// <summary>
        /// A Team in steady use, so its next refresh only downloads what moved. The first refresh on a new
        /// connection also registers the fields Jira predefines, which changes what the next one asks for,
        /// so it takes two before the cheap path is in use.
        /// </summary>
        protected async Task TheTeamIsInSteadyUse()
        {
            await TheTeamRefreshes();
            await TheTeamRefreshes();
        }

        protected async Task ThePortfolioIsInSteadyUse()
        {
            await ThePortfolioRefreshes();
            await ThePortfolioRefreshes();
        }

        protected Task TheOtherTeamRefreshes()
            => TheRefreshRuns(provider => provider.GetRequiredService<IUnitRefresh>().TriggerUpdate(UnitId.ForTeam(theOtherTeam.Id)));

        // ----- What anybody can see afterwards -------------------------------------------------------------

        protected string TheStoredParentOfTheWorkItem(string key)
        {
            var item = TheStoredWorkItem(key);
            return item is null ? $"<{key} was never stored>" : item.ParentReferenceId ?? string.Empty;
        }

        protected string TheStoredParentOfTheFeature(string key)
        {
            var feature = TheStoredFeature(key);
            return feature is null ? $"<{key} was never stored>" : feature.ParentReferenceId ?? string.Empty;
        }

        /// <summary>What the Additional Field named as a parent source shows on the Work Item.</summary>
        protected string WhatTheParentOverrideFieldShowsOnTheWorkItem(string key)
            => ShownIn(TheStoredWorkItem(key), TheTeamsOverrideField);

        protected string WhatTheParentOverrideFieldShowsOnTheFeature(string key)
            => ShownIn(TheStoredFeature(key), ThePortfoliosOverrideField);

        protected Task<RefreshFigures> WhatRefreshHistoryShowsForTheTeam() => WhatRefreshHistoryShowsFor(RefreshType.Team, theTeam.Id);

        protected Task<RefreshFigures> WhatRefreshHistoryShowsForThePortfolio() => WhatRefreshHistoryShowsFor(RefreshType.Portfolio, thePortfolio.Id);

        /// <summary>Every warning the most recent refresh wrote, from the connector and from the placing alike.</summary>
        protected IReadOnlyList<string> WhatTheLastRefreshWarned() => warningsOfTheLastRefresh;

        /// <summary>
        /// The one line in which the most recent refresh named the records it placed for this owner. Each
        /// outcome costs one line per fetch, never one per record: a bulk edit that went wrong makes these by
        /// the hundred, and a line per record buries the rest of the refresh under them.
        /// </summary>
        protected string TheOneLineThatPlacedFor(string owner) => TheOneWarningStarting($"{owner} placed ");

        protected string TheOneLineThatCouldNotPlaceFor(string owner) => TheOneWarningStarting($"{owner} could not place ");

        protected int RequestsTheLastRefreshMade { get; private set; }

        // ----- The instance and the running application -----------------------------------------------------

        private static void TheOverrideNames(IWorkItemQueryOwner owner, int fieldId, string reference)
        {
            ((Unit)owner).StoredOn.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition
            {
                Id = fieldId,
                DisplayName = reference,
                Reference = reference,
            });

            ((Unit)owner).OwnParentOverride(fieldId);
        }

        private void TheTrackerHolds(string key, string issueType, string created, string? owner = TheTeamsProject)
            => issues[key] = new AnIssueOnTheTracker(key, issueType, created, owner, TheDayEverythingWasLastTouched);

        private AnIssueOnTheTracker TheIssue(string key)
        {
            if (!issues.TryGetValue(key, out var issue))
            {
                Assert.Fail($"The scenario describes {key}'s links before saying the tracker holds {key} at all.");
            }

            return issue!;
        }

        private string TheOneWarningStarting(string opening)
        {
            var lines = warningsOfTheLastRefresh.FindAll(line => line.StartsWith(opening, StringComparison.Ordinal));

            Assert.That(lines, Has.Count.EqualTo(1),
                $"The refresh owes exactly one line beginning '{opening}'. It warned: {string.Join(" | ", warningsOfTheLastRefresh)}");

            return lines[0];
        }

        private WorkItem? TheStoredWorkItem(string key)
        {
            using var scope = theRunningLighthouse.Services.CreateScope();

            return scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().WorkItems.SingleOrDefault(item => item.ReferenceId == key);
        }

        private Feature? TheStoredFeature(string key)
        {
            using var scope = theRunningLighthouse.Services.CreateScope();

            return scope.ServiceProvider.GetRequiredService<IFeatureRepository>().FeatureWithReferenceId(key);
        }

        private static string ShownIn(WorkItemBase? record, int fieldId)
            => record is not null && record.AdditionalFieldValues.TryGetValue(fieldId, out var shown) && !string.IsNullOrEmpty(shown)
                ? shown
                : NoValueShown;

        /// <summary>
        /// The newest row Refresh History holds for this owner, read through the endpoint the screen reads.
        /// A Portfolio refresh asks for a forecast, which writes a row of its own, so the row is found by what
        /// it refreshed and not by being the newest one there.
        /// </summary>
        private async Task<RefreshFigures> WhatRefreshHistoryShowsFor(RefreshType type, int entityId)
        {
            using var client = theRunningLighthouse.CreateClient().AsSystemAdmin();
            using var response = await client.GetAsync(new Uri(RefreshLogRoute, UriKind.Relative));
            var body = await response.Content.ReadAsStringAsync();

            using var rows = JsonDocument.Parse(body);
            var newest = rows.RootElement.ValueKind == JsonValueKind.Array
                ? rows.RootElement.EnumerateArray()
                    .Where(row => IsARowFor(row, type, entityId))
                    .OrderByDescending(row => row.GetProperty("id").GetInt32())
                    .FirstOrDefault()
                : default;

            Assert.That(newest.ValueKind, Is.EqualTo(JsonValueKind.Object),
                $"Refresh History holds no row for {type} {entityId}. It answered {(int)response.StatusCode}: {body}");

            return new RefreshFigures(
                newest.TryGetProperty("recordsPlacedFromLinksNamingMoreThanOneParent", out var placed) ? placed.GetInt32() : null,
                newest.GetProperty("recordsWhoseLinksNamedMoreThanOneParent").GetInt32(),
                newest.GetProperty("mode").ToString(),
                TheFindingsOf(newest));
        }

        private static List<ShownFinding> TheFindingsOf(JsonElement row)
        {
            if (!row.TryGetProperty("latestFullRunFindings", out var findings) || findings.ValueKind != JsonValueKind.Array)
            {
                return [];
            }

            return
            [
                .. findings.EnumerateArray().Select(finding => new ShownFinding(
                    finding.GetProperty("kind").ToString(),
                    finding.GetProperty("setting").ToString(),
                    finding.GetProperty("named").ToString(),
                    finding.TryGetProperty("hadANextSource", out var hadANextSource) && hadANextSource.GetBoolean())),
            ];
        }

        private static bool IsARowFor(JsonElement row, RefreshType type, int entityId)
        {
            var recordedType = row.GetProperty("type");
            var sameType = recordedType.ValueKind == JsonValueKind.String
                ? recordedType.GetString() == type.ToString()
                : recordedType.GetInt32() == (int)type;

            return sameType && row.GetProperty("entityId").GetInt32() == entityId;
        }

        /// <summary>
        /// Triggers one refresh and waits for the update queue to go idle, keeping what that refresh warned
        /// about and how many requests it sent. Admission is synchronous, so the work is already active by the
        /// time the polling starts.
        /// </summary>
        private async Task TheRefreshRuns(Action<IServiceProvider> trigger)
        {
            var services = TheRunningLighthouse();

            var placementWarningsBefore = whatThePlacementWrote.Warnings.Count;
            var findingsWarningsBefore = whatTheFindingsReportWrote.Warnings.Count;
            var connectorWarningsBefore = whatTheConnectorWrote.Warnings.Count;
            var requestsBefore = requestsTheTrackerAnswered.Count;

            trigger(services);

            if (!await SharedHostCleanup.WaitUntilTheQueueIsIdle(services, TimeSpan.FromSeconds(60)))
            {
                Assert.Fail("The update queue never went idle, so the refresh this scenario describes never finished.");
            }

            warningsOfTheLastRefresh = [
                .. whatThePlacementWrote.Warnings.Skip(placementWarningsBefore),
                .. whatTheFindingsReportWrote.Warnings.Skip(findingsWarningsBefore),
                .. whatTheConnectorWrote.Warnings.Skip(connectorWarningsBefore),
            ];
            RequestsTheLastRefreshMade = requestsTheTrackerAnswered.Count - requestsBefore;
        }

        /// <summary>
        /// The whole application over its own database, with the real Jira connector handed to it in place of
        /// the one the factory would build. The forecast is faked because Monte Carlo is not deterministic and
        /// nothing here is about a forecast; the licence is granted because a refresh nobody is licensed for
        /// reads no links at all. The loggers of the parent placement, the findings report and the connector are swapped
        /// for recording ones so a scenario reads the lines
        /// an administrator reads, in the words they were written.
        /// </summary>
        private IServiceProvider TheRunningLighthouse()
        {
            if (theDatabaseIsFilled)
            {
                return theRunningLighthouse.Services;
            }

            theConnector = JiraConnectorTestSetup.AConnectorOver(AJiraAnsweringForThatInstance(), whatTheConnectorWrote);

            theHost.UseFreshDatabase();
            theRunningLighthouse.ForgetTheCachedMetrics();

            using var setupScope = theRunningLighthouse.Services.CreateScope();
            var database = setupScope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            database.Database.EnsureCreated();

            foreach (var seeder in setupScope.ServiceProvider.GetServices<ISeeder>())
            {
                seeder.Seed().GetAwaiter().GetResult();
            }

            SeedIntoStorage(setupScope.ServiceProvider, theTeam);
            SeedIntoStorage(setupScope.ServiceProvider, theOtherTeam);
            SeedIntoStorage(setupScope.ServiceProvider, thePortfolio);

            theDatabaseIsFilled = true;

            return theRunningLighthouse.Services;
        }

        private static void SeedIntoStorage<TEntity>(IServiceProvider services, TEntity entity)
            where TEntity : class, IEntity
        {
            var repository = services.GetRequiredService<IRepository<TEntity>>();

            repository.Add(entity);
            repository.Save().GetAwaiter().GetResult();
        }

        private HttpMessageHandler AJiraAnsweringForThatInstance()
        {
            var mock = new Mock<HttpMessageHandler>();
            mock.Protected()
                .Setup<Task<HttpResponseMessage>>(
                    "SendAsync",
                    ItExpr.IsAny<HttpRequestMessage>(),
                    ItExpr.IsAny<CancellationToken>())
                .Returns<HttpRequestMessage, CancellationToken>((request, _) => Task.FromResult(AnAnswerTo(request)));

            return mock.Object;
        }

        private HttpResponseMessage AnAnswerTo(HttpRequestMessage request)
        {
            var path = request.RequestUri?.AbsolutePath ?? string.Empty;
            lock (requestsTheTrackerAnswered)
            {
                requestsTheTrackerAnswered.Add(path);
            }

            if (theInstanceRefusesItsLinkTypeList && path.EndsWith(JiraWireFormat.IssueLinkTypeEndpoint, StringComparison.Ordinal))
            {
                return new HttpResponseMessage(HttpStatusCode.Forbidden);
            }

            var body = path switch
            {
                _ when path.EndsWith(JiraWireFormat.ServerInfoEndpoint, StringComparison.Ordinal)
                    => theInstanceIsJiraDataCenter ? "{\"deploymentType\":\"Server\"}" : JiraWireFormat.ACloudDeployment,
                _ when JiraWireFormat.TheNameListAnsweredAt(path) is { } theNameList => theNameList,
                _ when path.EndsWith(JiraWireFormat.CredentialCheckEndpoint, StringComparison.Ordinal) => "{\"accountId\":\"someone\"}",
                _ when path.EndsWith(JiraWireFormat.FieldListEndpoint, StringComparison.Ordinal) => JiraWireFormat.TheFieldListDefining(customFieldsTheTrackerDefines),
                _ when path.EndsWith(JiraWireFormat.IssueLinkTypeEndpoint, StringComparison.Ordinal)
                    => JiraWireFormat.TheLinkTypeListDefining([JiraWireFormat.ALinkTypeDefinition(0, CausedBy)]),
                _ when path.EndsWith("/changelog", StringComparison.Ordinal) => TheFullHistoryAt(path),
                _ when path.Contains(JiraWireFormat.SearchEndpoint, StringComparison.Ordinal) => ThePageAnswering(JiraConnectorTestSetup.JqlOf(request)),
                _ => "{}",
            };

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json"),
            };
        }

        /// <summary>Data Center pages by offset, so its answer says how many there are where Cloud's says it is the last.</summary>
        private string ThePageAnswering(string jql)
        {
            var asked = TheIssuesAskedForBy(jql).ConvertAll(issue => issue.OnTheWire(CustomFieldIdOf));

            return theInstanceIsJiraDataCenter
                ? "{\"issues\":[" + string.Join(",", asked) + "],\"maxResults\":" + (asked.Count + 1) + ",\"total\":" + asked.Count + "}"
                : JiraWireFormat.OnePageOf(asked);
        }

        private List<AnIssueOnTheTracker> TheIssuesAskedForBy(string jql)
        {
            if (jql.Contains(KeyClause, StringComparison.Ordinal))
            {
                var keys = jql.Split(KeyClause, StringSplitOptions.None).Skip(1).Select(part => part[..part.IndexOf('"', StringComparison.Ordinal)]).ToHashSet(StringComparer.Ordinal);

                return [.. issues.Values.Where(issue => keys.Contains(issue.Key))];
            }

            if (jql.Contains($"\"{FeatureType}\"", StringComparison.Ordinal))
            {
                return [.. issues.Values.Where(issue => issue.IssueType == FeatureType)];
            }

            var project = jql.Contains(TheTeamsProject, StringComparison.Ordinal) ? TheTeamsProject : TheOtherTeamsProject;

            return [.. issues.Values.Where(issue => issue.IssueType == WorkItemType && issue.Owner == project)];
        }

        private string TheFullHistoryAt(string path)
        {
            var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
            var key = segments.Length >= 2 ? segments[^2] : string.Empty;

            return JiraWireFormat.AChangelogPageHolding(issues.TryGetValue(key, out var issue) ? issue.TheHistory() : []);
        }

        /// <summary>One issue as the scenario described it, rendered the way Jira serves it each time it is asked.</summary>
        private sealed class AnIssueOnTheTracker(string key, string issueType, string created, string? owner, DateTime updated)
        {
            private readonly List<string> orderTheLinksWereDescribedIn = [];

            public string Key { get; } = key;

            public string IssueType { get; } = issueType;

            public string? Owner { get; } = owner;

            public DateTime Updated { get; set; } = updated;

            public string OwnParent { get; set; } = string.Empty;

            public List<string> UndatedLinks { get; } = [];

            public List<LinkEvent> LinkHistory { get; } = [];

            public List<string> DownwardLinks { get; } = [];

            public bool ListedInReverse { get; set; }

            public bool HistoryTooLongForTheSearch { get; set; }

            public Dictionary<string, string> CustomFieldValues { get; } = new(StringComparer.Ordinal);

            public void RememberTheOrderOf(string counterpart)
            {
                if (!orderTheLinksWereDescribedIn.Contains(counterpart))
                {
                    orderTheLinksWereDescribedIn.Add(counterpart);
                }
            }

            public List<string> TheHistory()
            {
                var history = LinkHistory.ConvertAll(linkEvent => linkEvent.Added
                    ? JiraWireFormat.ALinkAddedAt(linkEvent.At, linkEvent.Counterpart, $"This issue {linkEvent.Phrase} {linkEvent.Counterpart}")
                    : JiraWireFormat.ALinkRemovedAt(linkEvent.At, linkEvent.Counterpart, $"This issue {linkEvent.Phrase} {linkEvent.Counterpart}"));

                if (ListedInReverse)
                {
                    history.Reverse();
                }

                return history;
            }

            public string OnTheWire(Func<string, string> customFieldIdOf)
            {
                var upward = orderTheLinksWereDescribedIn.Where(StillStands).Select(CausedBy.LinkWhoseInwardIssueIs);
                var downward = DownwardLinks.Select(CausedBy.LinkWhoseOutwardIssueIs);
                var related = LinkHistory.Where(linkEvent => linkEvent.Phrase == Relates.Inward).Select(linkEvent => Relates.LinkWhoseOutwardIssueIs(linkEvent.Counterpart));
                var links = upward.Concat(downward).Concat(related).ToList();

                if (ListedInReverse)
                {
                    links.Reverse();
                }

                var history = TheHistory();
                var ownParent = OwnParent.Length == 0 ? string.Empty : ", \"parent\": {\"key\": \"" + OwnParent + "\"}";
                var customFields = string.Concat(CustomFieldValues.Select(field => ", \"" + customFieldIdOf(field.Key) + "\": \"" + field.Value + "\""));

                return JiraWireFormat.AnIssueWithItsHistory(
                    Key,
                    IssueType,
                    created,
                    JiraWireFormat.AnInstant(Updated),
                    ownParent + customFields,
                    links,
                    HistoryTooLongForTheSearch ? [] : history,
                    HistoryTooLongForTheSearch ? 31 : null);
            }

            private bool StillStands(string counterpart)
            {
                if (UndatedLinks.Contains(counterpart))
                {
                    return true;
                }

                var latest = LinkHistory
                    .Where(linkEvent => linkEvent.Counterpart == counterpart && linkEvent.Phrase == TheUpwardPhrase)
                    .MaxBy(linkEvent => linkEvent.At);

                return latest is not null && latest.Added;
            }
        }

        /// <summary>Formats a day the way the refresh log names a link's date: the UTC calendar day, invariant.</summary>
        protected static string Day(DateTime at) => at.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
}
