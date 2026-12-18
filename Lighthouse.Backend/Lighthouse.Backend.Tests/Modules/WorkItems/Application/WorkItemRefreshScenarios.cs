using Lighthouse.Backend.Models;
using System.Globalization;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Models.WorkItemRules;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Jira;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.Logging;
using Moq;
using System.Text.Json;
using Lighthouse.Backend.Modules.WorkItems.Domain;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Tests.Modules.WorkItems.Application
{
    /// <summary>
    /// The set-up the refresh scenarios of one Team and of one Portfolio share: the mocked repositories and
    /// connector a refresh reads, and the builders of the Teams, Portfolios and Features it is asked about.
    /// </summary>
    public abstract class WorkItemRefreshScenarios
    {
        // A refresh reads each Portfolio's default-size guess by id; these fixtures hold no database, so the guess is
        // answered from the columns of the Portfolio the test hands to the refresh.
        private protected readonly Dictionary<int, Portfolio> portfoliosRefreshed = [];

        private protected readonly List<Feature> arrangedFeatures = [];

        private protected void Hold(Portfolio portfolio, Feature feature)
        {
            feature.IsHeldBy(portfolio);
            arrangedFeatures.Add(feature);
        }

        private protected Portfolio Known(Portfolio portfolio)
        {
            portfoliosRefreshed[portfolio.Id] = portfolio;
            featureRepositoryMock.Setup(x => x.EveryFeatureOfPortfolio(portfolio.Id)).Returns(() => [.. arrangedFeatures.Where(feature => feature.UpperUnits.Exists(owner => owner.Id == portfolio.Id)).Concat(FeaturesAddedFor(portfolio)).Distinct()]);
            featureRepositoryMock.Setup(x => x.EveryFeatureClaimedBy(portfolio.Id)).Returns(() => [.. arrangedFeatures.Where(feature => feature.UpperUnits.Exists(owner => owner.Id == portfolio.Id)).Concat(FeaturesAddedFor(portfolio)).Distinct()]);
            return portfolio;
        }

        // The refresh writes the join rows from the Feature side, so what a Portfolio holds afterwards is read
        // from the Features it arranged or added, by whom they name as their Portfolios.
        private protected List<Feature> FeaturesHeldBy(Portfolio portfolio)
            => [.. arrangedFeatures.Concat(FeaturesAddedFor(portfolio)).Distinct().Where(feature => feature.UpperUnits.Exists(owner => owner.Id == portfolio.Id))];

        private protected IEnumerable<Feature> FeaturesAddedFor(Portfolio portfolio)
            => featureRepositoryMock.TheFeaturesAddedFor(portfolio.Id);


        private protected static readonly ParentCandidate[] TwoIssuesNobodyHoldsAsAFeature =
            [new ParentCandidate("INC-5602", null), new ParentCandidate("INC-5610", null)];

        private protected const string TheStoredFeature = "FEAT-88";
        private protected const string TheLoneLink = "INC-5620";
        private protected const string TheTrackersOwnParent = "EPIC-7";
        private protected const int TheFieldThatNamesTheLinkType = 7;

        private protected static readonly DateTime TheFirstReadingDay = new(2026, 9, 1, 9, 0, 0, DateTimeKind.Utc);

        private protected static readonly ParentCandidate[] AStoredFeatureAndAnIncident =
            [new ParentCandidate(TheStoredFeature, null), new ParentCandidate("INC-5602", null)];

        private protected static readonly ParentCandidate[] OneIncident = [new ParentCandidate(TheLoneLink, null)];

        private protected Mock<IFeatureRepository> featureRepositoryMock;
        private protected Mock<IWorkItemRepository> workItemRepositoryMock;
        private protected Mock<IWorkTrackingConnector> workTrackingConnectorMock;
        private protected Mock<IUpperUnitMetricsService> projectMetricsServiceMock;
        private protected Mock<IRepository<Team>> teamRepositoryMock;
        private protected Mock<IWorkItemStateTransitionRepository> stateTransitionRepositoryMock;
        private protected Mock<IFeatureStateTransitionRepository> featureStateTransitionRepositoryMock;
        private protected Mock<IDomainEventDispatcher> domainEventDispatcherMock;
        private protected RecordingLogger<WorkItemRefreshScenarios> whatTheRefreshWrote;

        private protected int idCounter;
        private protected List<WorkItem> workItems;
        private protected List<Team> teams;
        private protected List<WorkItemStateTransition> storedTransitions;

        private protected FetchStatesHeldInMemory fetchStates = new();

        [SetUp]
        public void SetUp()
        {
            fetchStates = new FetchStatesHeldInMemory();
            arrangedFeatures.Clear();
            workTrackingConnectorMock = new Mock<IWorkTrackingConnector>();
            featureRepositoryMock = new Mock<IFeatureRepository>();
            workItemRepositoryMock = new Mock<IWorkItemRepository>();
            projectMetricsServiceMock = new Mock<IUpperUnitMetricsService>();
            teamRepositoryMock = new Mock<IRepository<Team>>();
            stateTransitionRepositoryMock = new Mock<IWorkItemStateTransitionRepository>();
            featureStateTransitionRepositoryMock = new Mock<IFeatureStateTransitionRepository>();
            domainEventDispatcherMock = new Mock<IDomainEventDispatcher>();
            whatTheRefreshWrote = new RecordingLogger<WorkItemRefreshScenarios>();

            featureStateTransitionRepositoryMock.Setup(x => x.TransitionsOfFeatures(It.IsAny<IReadOnlyCollection<int>>()))
                .Returns(new List<FeatureStateTransition>());

            workTrackingConnectorMock.As<IFeatureSource>().Setup(x => x.GetFeaturesForPortfolio(It.IsAny<PortfolioOnItsConnection>(), It.IsAny<CancellationToken>())).Returns(Task.FromResult(new List<Feature>()));

            workItems = [];
            teams = [];
            storedTransitions = [];

            workItemRepositoryMock.Setup(x => x.ItemsOfTeam(It.IsAny<int>()))
                .Returns((int teamId) => workItems.Where(item => item.TeamId == teamId).ToList());
            workItemRepositoryMock.Setup(x => x.ItemsWithParent(It.IsAny<string>()))
                .Returns((string parentReferenceId) => workItems.Where(item => item.ParentReferenceId == parentReferenceId).ToList());
            workItemRepositoryMock.Setup(x => x.Add(It.IsAny<WorkItem>()))
                .Callback((WorkItem item) => workItems.Add(item));
            teamRepositoryMock.Setup(x => x.GetAll()).Returns(() => teams);

            stateTransitionRepositoryMock.Setup(x => x.TransitionsOfWorkItems(It.IsAny<IReadOnlyCollection<int>>()))
                .Returns((IReadOnlyCollection<int> workItemIds) => storedTransitions.Where(transition => workItemIds.Contains(transition.WorkItemId)).ToList());
            stateTransitionRepositoryMock.Setup(x => x.Add(It.IsAny<WorkItemStateTransition>()))
                .Callback((WorkItemStateTransition transition) => storedTransitions.Add(transition));
            stateTransitionRepositoryMock.Setup(x => x.Remove(It.IsAny<WorkItemStateTransition?>()))
                .Callback((WorkItemStateTransition? transition) => storedTransitions.Remove(transition!));
        }

        private protected void TheStoredFeaturesAre(string referenceId)
            => featureRepositoryMock
                .Setup(repository => repository.GetStoredFeatureCreatedDates())
                .Returns(new StoredFeatures(new Dictionary<string, DateTime?> { [referenceId] = TheFirstReadingDay.AddYears(-1) }));

        /// <summary>
        /// What a connector hands back: the parent as it left the connector, what each position of the list
        /// read, and what the link entry's Additional Field shows. For a lone link the connector already
        /// hung the record under it at face value.
        /// </summary>
        private protected static ParentReadings ReadingsOf(ParentCandidate[] candidates)
            => ParentReadings.Of(
                ALinkEntryReading(candidates),
                new ParentReadingAt(ParentSourceEntry.TrackerParent, ParentReading.TrackersOwn(TheTrackersOwnParent)));

        private protected static ParentReadingAt ALinkEntryReading(ParentCandidate[] candidates)
            => new(ParentSourceEntry.Field(TheFieldThatNamesTheLinkType), ParentReading.LinkCandidates(ParentResolution.From(candidates)));

        private protected static readonly DateTime TheShiftedTime = new(2026, 2, 1, 10, 0, 0, DateTimeKind.Utc);
        private protected static readonly DateTime TheCorrectedTime = new(2026, 2, 1, 9, 0, 0, DateTimeKind.Utc);

        private protected void SetupWorkForFeature(Feature feature, int doneItems, int toDoItems)
        {
            SetupWorkForFeature(feature, doneItems, toDoItems, null);
        }

        private protected void SetupWorkForFeature(Feature feature, int totalItems, int remainingItems, Team? team)
        {
            var newWorkItems = new List<WorkItem>();

            for (var itemCount = 0; itemCount < totalItems; itemCount++)
            {
                var id = Guid.NewGuid().ToString();
                var workItem = new WorkItem
                {
                    Id = idCounter++,
                    StateCategory = StateCategories.Done,
                    ReferenceId = id,
                    ParentReferenceId = feature.ReferenceId,
                    Team = team,
                    TeamId = team?.Id ?? -1,
                };
                newWorkItems.Add(workItem);
            }

            newWorkItems.Take(remainingItems).ToList().ForEach(x => x.StateCategory = StateCategories.Doing);

            workItems.AddRange(newWorkItems);
        }

        private protected void TheTrackerCanBeScanned()
            => workTrackingConnectorMock
                .As<IIncrementalSource>().Setup(connector => connector.SupportsIncrementalSync(It.IsAny<WorkTrackingSystemConnection>()))
                .Returns(true);

        private protected void TheTrackerCannotBeScannedOnThisConnection()
            => workTrackingConnectorMock
                .As<IIncrementalSource>().Setup(connector => connector.SupportsIncrementalSync(It.IsAny<WorkTrackingSystemConnection>()))
                .Returns(false);

        private protected Team CreateTeam()
        {
            var team = new Team { Name = "Team", Id = idCounter++ };

            team.WorkItemTypes.Add("User Story");

            var workTrackingConnection = new WorkTrackingSystemConnection { WorkTrackingSystem = WorkTrackingSystems.Jira };
            team.StoredOn = workTrackingConnection;

            teams.Add(team);

            return team;
        }

        private protected Portfolio CreatePortfolio()
        {
            return CreatePortfolio(DateTime.UtcNow);
        }

        private protected Portfolio CreatePortfolio(DateTime lastUpdateTime)
        {
            var portfolio = new Portfolio
            {
                Id = idCounter++,
                Name = "Release 1",
                InfersDefaultFeatureSize = true,
            };

            portfolio.WorkItemTypes.Add("Feature");

            var workTrackingConnection = new WorkTrackingSystemConnection { WorkTrackingSystem = WorkTrackingSystems.Jira };
            portfolio.StoredOn = workTrackingConnection;

            portfolio.UpdateTime = lastUpdateTime;

            return portfolio;
        }

        /// <summary>The builder every scenario starts from: each seam answers from this fixture's mocks.</summary>
        private protected WorkItemRefreshTestBuilder TheRefreshBuilder(ILighthouseClock clock)
        {
            return new WorkItemRefreshTestBuilder()
                .WithFetchStates(fetchStates)
                .WithDefaultSizeGuessStore(new SizeGuessFromTheColumns(id => portfoliosRefreshed.GetValueOrDefault(id)))
                .WithClock(clock)
                .WithConnector(workTrackingConnectorMock.Object)
                .WithFeatureRepository(featureRepositoryMock.Object)
                .WithWorkItemRepository(workItemRepositoryMock.Object)
                .WithPortfolioMetricsService(projectMetricsServiceMock.Object)
                .WithTeamRepository(teamRepositoryMock.Object)
                .WithStateTransitionRepository(stateTransitionRepositoryMock.Object)
                .WithFeatureStateTransitionRepository(featureStateTransitionRepositoryMock.Object)
                .WithDomainEventDispatcher(domainEventDispatcherMock.Object)
                .WithLogger(whatTheRefreshWrote);
        }
    }
}
