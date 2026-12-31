using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestDoubles;
using Microsoft.Extensions.Logging;
using Moq;
using Lighthouse.Backend.Modules.WorkItems.Domain.Dependencies;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Modules.WorkItems.Application.Dependencies;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Tests.TestHelpers
{
    /// <summary>
    /// The one place that knows how to construct the two refreshes. Seven fixtures used to
    /// spell out every constructor argument each, so a single new dependency had to be added in seven
    /// files - which is how a collaborator no test cares about becomes seven diffs.
    ///
    /// A fixture names only the seams its own assertions read; everything else takes the value all seven
    /// call sites already passed verbatim. <see cref="FeatureOrderingTestHelper.FollowingTheTracker"/> in
    /// particular is the real seam rather than a mock, because a bare mock hands back an empty sequence
    /// and quietly guts the caller.
    /// </summary>
    public sealed class WorkItemRefreshTestBuilder
    {
        private IWorkTrackingConnectorFactory workTrackingConnectorFactory = Mock.Of<IWorkTrackingConnectorFactory>();
        private IFeatureRepository featureRepository = HoldingNoFeatures(Mock.Of<IFeatureRepository>());
        private IWorkItemRepository workItemRepository = Mock.Of<IWorkItemRepository>(repository =>
            repository.ItemsOfTeam(It.IsAny<int>()) == new List<WorkItem>() &&
            repository.ItemsWithParent(It.IsAny<string>()) == new List<WorkItem>());
        private IUpperUnitItems upperUnitItems = Mock.Of<IUpperUnitItems>();
        private IRepository<Team> teamRepository = Mock.Of<IRepository<Team>>();

        private readonly IFeatureWorkReader featureWork = NoPortfolioTheTeamDeliversInto();
        private readonly IRepository<Portfolio> storedPortfolios = Mock.Of<IRepository<Portfolio>>();
        private IWorkItemStateTransitionRepository stateTransitionRepository = Mock.Of<IWorkItemStateTransitionRepository>(repository =>
            repository.TransitionsOfWorkItems(It.IsAny<IReadOnlyCollection<int>>()) == new List<WorkItemStateTransition>());
        private IFeatureStateTransitionRepository featureStateTransitionRepository = Mock.Of<IFeatureStateTransitionRepository>(repository =>
            repository.TransitionsOfFeatures(It.IsAny<IReadOnlyCollection<int>>()) == new List<FeatureStateTransition>());
        private IWorkItemBlockedTransitionRepository blockedSpells = Mock.Of<IWorkItemBlockedTransitionRepository>(repository =>
            repository.GetOpenSpellsOfLeafUnit(It.IsAny<int>()) == new Dictionary<int, WorkItemBlockedTransition>());
        private IDomainEventDispatcher domainEventDispatcher = Mock.Of<IDomainEventDispatcher>();
        private ILogger logger = Mock.Of<ILogger>();
        private SharedParts? shared;
        private ILighthouseClock clock = new FakeLighthouseClock(DateTimeOffset.UtcNow);

        private Lighthouse.Backend.Modules.WorkItems.Contracts.IDefaultSizeGuessStore? defaultSizeGuessStore;

        private Lighthouse.Backend.Modules.WorkItems.Contracts.IUnitFetchStateStore fetchStates = new FetchStatesHeldInMemory();

        /// <summary>What each unit's last completed refresh asked for, which the refresh compares against and records.</summary>
        public WorkItemRefreshTestBuilder WithFetchStates(Lighthouse.Backend.Modules.WorkItems.Contracts.IUnitFetchStateStore states)
        {
            fetchStates = states;
            return this;
        }

        /// <summary>The default-size guess the refresh sizes Features without children from.</summary>
        public WorkItemRefreshTestBuilder WithDefaultSizeGuessStore(Lighthouse.Backend.Modules.WorkItems.Contracts.IDefaultSizeGuessStore store)
        {
            defaultSizeGuessStore = store;
            return this;
        }

        /// <summary>
        /// The connector the refresh is to talk to. Wrapping it in a factory is what every call site did by
        /// hand, and no fixture has ever cared which factory answered - only which connector it handed back.
        /// </summary>
        public WorkItemRefreshTestBuilder WithConnector(IWorkTrackingConnector connector)
        {
            var factoryMock = new Mock<IWorkTrackingConnectorFactory>();
            factoryMock
                .Setup(factory => factory.GetWorkTrackingConnector(It.IsAny<WorkTrackingSystems>()))
                .Returns(connector);

            workTrackingConnectorFactory = factoryMock.Object;
            return this;
        }

        public WorkItemRefreshTestBuilder WithFeatureRepository(IFeatureRepository repository)
        {
            featureRepository = HoldingNoFeatures(repository);
            return this;
        }

        public WorkItemRefreshTestBuilder WithWorkItemRepository(IWorkItemRepository repository)
        {
            workItemRepository = repository;
            return this;
        }

        public WorkItemRefreshTestBuilder WithUpperUnitItems(IUpperUnitItems service)
        {
            upperUnitItems = service;
            return this;
        }

        internal WorkItemRefreshTestBuilder WithTeamRepository(IRepository<Team> repository)
        {
            teamRepository = repository;
            return this;
        }

        public WorkItemRefreshTestBuilder WithStateTransitionRepository(IWorkItemStateTransitionRepository repository)
        {
            stateTransitionRepository = repository;
            return this;
        }

        public WorkItemRefreshTestBuilder WithFeatureStateTransitionRepository(IFeatureStateTransitionRepository repository)
        {
            featureStateTransitionRepository = repository;
            return this;
        }

        public WorkItemRefreshTestBuilder WithBlockedSpells(IWorkItemBlockedTransitionRepository repository)
        {
            blockedSpells = repository;
            return this;
        }

        public WorkItemRefreshTestBuilder WithDomainEventDispatcher(IDomainEventDispatcher dispatcher)
        {
            domainEventDispatcher = dispatcher;
            return this;
        }

        public WorkItemRefreshTestBuilder WithClock(ILighthouseClock lighthouseClock)
        {
            clock = lighthouseClock;
            return this;
        }

        public WorkItemRefreshTestBuilder WithLogger(ILogger serviceLogger)
        {
            logger = serviceLogger;
            return this;
        }

        /// <summary>
        /// A refresh reads the Features a Portfolio holds before it changes them, and a bare mock hands back
        /// null for a list. A mock that answers nothing for that read holds no Feature, as an empty database does;
        /// a fixture that sets the read up still wins.
        /// </summary>
        private static IFeatureRepository HoldingNoFeatures(IFeatureRepository repository)
        {
            if (repository is IMocked)
            {
                Mock.Get(repository).SetReturnsDefault<IReadOnlyList<Feature>>([]);
            }

            return repository;
        }

        /// <summary>The refresh of one Portfolio's Features, as the Portfolio updater asks for it.</summary>
        // These fixtures read one upper unit at a time, so it holds every item its query returns.
        private static IItemHolders EveryItemTakenByTheRefreshingUnit()
        {
            var holders = new Mock<IItemHolders>();
            holders.Setup(store => store.TakeIfUnheld(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
            return holders.Object;
        }

        public UpperUnitRefresh BuildPortfolioRefresh()
        {
            var parts = TheSharedParts();
            var featureDownload = new FeatureDownload(new TheServiceLog<FeatureDownload>(logger), parts.CancellationContext, workTrackingConnectorFactory, parts.ParentPlacement, parts.RefreshFindings);
            var storedFeatureUpdate = new StoredFeatureUpdate(new TheServiceLog<StoredFeatureUpdate>(logger), featureRepository, new DependencyReconciler());

            return new UpperUnitRefresh(
                new TheServiceLog<UpperUnitRefresh>(logger),
                new FeatureSync(
                    featureRepository,
                    new UpperUnitHolding(featureRepository, FeatureOrderingTestHelper.FollowingTheTracker(), EveryItemTakenByTheRefreshingUnit()),
                    featureDownload,
                    new FeatureTransitionWriter(featureStateTransitionRepository),
                    new FeatureBlockedEvents(new BlockedItemService(new RuleEvaluator<WorkItem>(), new WorkItemFieldProvider()), NoOpenBlockedSpells(), domainEventDispatcher),
                    storedFeatureUpdate),
                parts.RemainingWork,
                // The real one: it only reads what the refresh already holds and writes a log line, so a
                // fixture that faked it would be hiding the one thing it does.
                new DependencyRefreshReporter(
                    new DependencyDecision(new DependencyHonourPolicy(), ALicensedInstance()),
                    ForecastsArrangedForTheFeatures.AnsweringFrom(() => featureRepository.GetAll()),
                    UnitsOfTheTeams.Of([]),
                    Mock.Of<ILogger<DependencyRefreshReporter>>(),
                    new FeaturesHeldByTheUpperUnits(id => featureRepository.GetAll().Where(feature => feature.UpperUnits.Exists(owner => owner.Id == id)))),
                parts.FetchShapes);
        }

        /// <summary>The refresh of one Team's Work Items, as the Team data service asks for it.</summary>
        public LeafUnitRefresh BuildTeamRefresh()
        {
            var parts = TheSharedParts();

            return new LeafUnitRefresh(
                new TheServiceLog<LeafUnitRefresh>(logger),
                new LeafItemSync(
                    new TheServiceLog<LeafItemSync>(logger),
                    clock,
                    workItemRepository,
                    new LeafItemDownload(new TheServiceLog<LeafItemDownload>(logger), parts.CancellationContext, workTrackingConnectorFactory, parts.ParentPlacement, parts.RefreshFindings),
                    new WorkItemTransitionWriter(stateTransitionRepository),
                    new WorkItemRefreshEvents(new BlockedItemService(new RuleEvaluator<WorkItem>(), new WorkItemFieldProvider()), blockedSpells, clock, domainEventDispatcher)),
                new PortfoliosFedByTeam(featureWork, parts.UnitReader, ConnectionsOfTheUnitsRead.Of(), parts.RemainingWork),
                new UnitStore(teamRepository, storedPortfolios),
                parts.FetchShapes);
        }

        /// <summary>
        /// What both refreshes use, built once per builder, so a fixture that asks for both from one builder
        /// sees one remaining-work step, one set of fetch shapes and one cancellation context, as one
        /// container scope would hand them out.
        /// </summary>
        private SharedParts TheSharedParts()
        {
            if (shared is not null)
            {
                return shared;
            }

            var unitReader = new UnitReader(UnitRepositoryDoubles.TeamsReadFrom(teamRepository), UnitRepositoryDoubles.PortfoliosReadFrom(storedPortfolios), Moq.Mock.Of<Lighthouse.Backend.Modules.OrganisationSetup.Contracts.IOrganisationStructureQuery>());
            var cancellationContext = new UpdateCancellationContext();

            shared = new SharedParts(
                unitReader,
                cancellationContext,
                new RemainingWorkRefresh(
                    Mock.Of<ILogger<RemainingWorkRefresh>>(),
                    featureRepository,
                    workItemRepository,
                    unitReader,
                    new DefaultFeatureSize(
                        Mock.Of<ILogger<DefaultFeatureSize>>(),
                        clock,
                        cancellationContext,
                        defaultSizeGuessStore ?? new SizeGuessFromTheColumns(id => storedPortfolios.GetById(id)),
                        upperUnitItems)),
                new FetchShapeStore(fetchStates, clock),
                new ParentPlacementPolicy(new TheServiceLog<ParentPlacementPolicy>(logger), featureRepository),
                new RefreshFindingsReporter(new TheServiceLog<RefreshFindingsReporter>(logger)));

            return shared;
        }

        private sealed record SharedParts(
            UnitReader UnitReader,
            UpdateCancellationContext CancellationContext,
            RemainingWorkRefresh RemainingWork,
            FetchShapeStore FetchShapes,
            ParentPlacementPolicy ParentPlacement,
            RefreshFindingsReporter RefreshFindings);

        /// <summary>
        /// The refresh writes through one logger per class, and a fixture reads them as the one log an
        /// operator sees, so every class of the refresh writes into the logger the fixture handed over.
        /// </summary>
        private sealed class TheServiceLog<T>(ILogger serviceLog) : ILogger<T>
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => serviceLog.BeginScope(state);

            public bool IsEnabled(LogLevel logLevel) => serviceLog.IsEnabled(logLevel);

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
                => serviceLog.Log(logLevel, eventId, state, exception, formatter);
        }

        /// <summary>
        /// Licensed, because these fixtures are about what a refresh stores and none of them is about what
        /// an instance has paid for. Unlicensed, every dependency they set up would read as held back and
        /// the fixture would be testing the licence instead of the refresh.
        /// </summary>
        private static ILicenseService ALicensedInstance()
            => Mock.Of<ILicenseService>(licence => licence.CanUsePremiumFeatures());

        /// <summary>The team works on nobody's features, which is the state every fixture assumed.</summary>
        private static IFeatureWorkReader NoPortfolioTheTeamDeliversInto()
            => Mock.Of<IFeatureWorkReader>(
                repository => repository.GetPortfolioIdsForTeam(It.IsAny<int>()) == new List<int>());

        /// <summary>No portfolio has a blocked spell already running, which is the state every fixture assumed.</summary>
        private static IFeatureBlockedTransitionRepository NoOpenBlockedSpells()
            => Mock.Of<IFeatureBlockedTransitionRepository>(
                repository => repository.GetOpenSpellsForPortfolio(It.IsAny<int>()) == new Dictionary<int, FeatureBlockedTransition>());
    }
}
