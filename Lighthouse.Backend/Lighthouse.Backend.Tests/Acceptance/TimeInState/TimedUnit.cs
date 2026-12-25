using Lighthouse.Backend.Data;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.AppSettings;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Models.OptionalFeatures;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.OptionalFeatures;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Services.Implementation;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;

namespace Lighthouse.Backend.Tests.Acceptance.TimeInState
{
    public enum UnitLevel
    {
        Leaf,
        Upper,
    }

    internal sealed record Move(string To, DateTime At);

    /// <summary>
    /// A unit on either level with its own database and no web host. An item is described by the state it starts in
    /// and the moves it made; the unit answers through its metrics service.
    /// </summary>
    internal sealed class TimedUnit : IDisposable
    {
        public const string ToDo = "To Do";
        public const string InProgress = "In Progress";
        public const string Review = "Review";
        public const string Test = "Test";
        public const string Done = "Done";

        private readonly ServicePortHarness harness;
        private readonly TimeZoneInfo zone;
        private readonly Dictionary<string, int> idsByReference = [];
        private readonly UnitLevel level;
        private readonly int unitId;

        public TimedUnit(UnitLevel level, Action<Unit>? configure = null, TimeZoneInfo? zone = null)
        {
            this.level = level;
            this.zone = zone ?? TimeZoneInfo.Utc;
            harness = new ServicePortHarness(services => Register(services, this.zone));
            unitId = AddUnit(configure);
        }

        public static DateTime Start { get; } = new(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc);

        public static DateTime End { get; } = new(2026, 11, 30, 0, 0, 0, DateTimeKind.Utc);

        public static DateTime Day(int day) => Start.AddDays(day);

        public void Dispose() => harness.Dispose();

        public int IdOf(string reference) => idsByReference[reference];

        public int AddUnit(Action<Unit>? configure = null)
        {
            using var scope = harness.NewScope();
            var connection = new WorkTrackingSystemConnection
            {
                Name = $"Connection {Guid.NewGuid():N}",
                WorkTrackingSystem = WorkTrackingSystems.Jira,
            };
            Unit unit = level == UnitLevel.Leaf
                ? new Team { Name = $"Leaf {Guid.NewGuid():N}", WorkItemTypes = ["User Story"] }
                : new Portfolio { Name = $"Upper {Guid.NewGuid():N}" };
            unit.StoredOn = connection;
            unit.DataRetrievalValue = "project = TIMED";
            unit.ToDoStates = [ToDo];
            unit.DoingStates = [InProgress, Review, Test];
            unit.DoneStates = [Done];
            unit.DoneItemsCutoffDays = 0;
            configure?.Invoke(unit);

            if (unit is Team team)
            {
                var teams = scope.ServiceProvider.GetRequiredService<IRepository<Team>>();
                teams.Add(team);
                teams.Save().GetAwaiter().GetResult();
                return team.Id;
            }

            var portfolio = (Portfolio)unit;
            var portfolios = scope.ServiceProvider.GetRequiredService<IRepository<Portfolio>>();
            portfolios.Add(portfolio);
            portfolios.Save().GetAwaiter().GetResult();
            return portfolio.Id;
        }

        public void Item(string reference, DateTime startedIn, params Move[] moves)
            => Store(reference, InProgress, startedIn, moves, _ => { }, null);

        public void ItemStartingIn(string firstState, string reference, DateTime startedIn, params Move[] moves)
            => Store(reference, firstState, startedIn, moves, _ => { }, null);

        public void ItemWithStoredDates(string reference, DateTime startedIn, Action<WorkItemBase> change, params Move[] moves)
            => Store(reference, InProgress, startedIn, moves, change, null);

        public void ItemAlsoHeldBy(int otherUnitId, string reference, DateTime startedIn, params Move[] moves)
            => Store(reference, InProgress, startedIn, moves, _ => { }, otherUnitId);

        public CumulativeStateTimeDto Bars(IReadOnlyList<int>? itemIds = null, int? definitionId = null)
            => Ask(
                (service, team) => service.GetCumulativeStateTimeForTeam(team, Start, End, itemIds, definitionId),
                (service, portfolio) => service.GetCumulativeStateTimeForPortfolio(portfolio, Start, End, itemIds, definitionId));

        public CumulativeStateTimeItemsDto ItemsIn(string state)
            => Ask(
                (service, team) => service.GetCumulativeStateTimeItemsForTeam(team, state, Start, End),
                (service, portfolio) => service.GetCumulativeStateTimeItemsForPortfolio(portfolio, state, Start, End));

        public IReadOnlyList<string> Candidates()
            => [.. Ask(
                (service, team) => service.GetCumulativeStateTimeCandidatesForTeam(team, Start, End),
                (service, portfolio) => service.GetCumulativeStateTimeCandidatesForPortfolio(portfolio, Start, End)).Items.Select(item => item.ReferenceId)];

        public FlowEfficiencyInfoDto FlowEfficiency()
            => Ask(
                (service, team) => service.GetFlowEfficiencyInfoForTeam(team, Start, End),
                (service, portfolio) => service.GetFlowEfficiencyInfoForPortfolio(portfolio, Start, End));

        public IReadOnlyList<AgeInStatePercentilesDto> AgeInState()
            => [.. Ask(
                (service, team) => service.GetAgeInStatePercentilesForTeam(team, Start, End),
                (service, portfolio) => service.GetAgeInStatePercentilesForPortfolio(portfolio, Start, End))];

        /// <summary>The state an item in progress on <paramref name="day"/> is shown in when that day is asked about.</summary>
        public string StateOn(DateTime day, string reference)
            => Ask(
                (service, team) => service.GetWipSnapshotForTeam(team, day).Single(item => item.ReferenceId == reference).State,
                (service, portfolio) => service.GetFeatureStatesAsOf(
                    portfolio, [.. service.GetInProgressFeaturesForPortfolio(portfolio, day)], day)[IdOf(reference)].State);

        public IReadOnlyDictionary<string, IReadOnlyDictionary<int, int>> CycleTimeData(int? definitionId = null)
            => Ask<IReadOnlyDictionary<string, IReadOnlyDictionary<int, int>>>(
                (service, team) => service.GetCycleTimeDataForTeam(team, Start, End, definitionId)
                    .ToDictionary(entry => entry.WorkItem.ReferenceId, entry => (IReadOnlyDictionary<int, int>)DaysByDefinition(entry.NamedCycleTimes)),
                (service, portfolio) => service.GetNamedCycleTimeDataForPortfolio(portfolio, Start, End, definitionId)
                    .ToDictionary(entry => entry.Feature.ReferenceId, entry => (IReadOnlyDictionary<int, int>)DaysByDefinition(entry.NamedCycleTimes)));

        public IReadOnlyDictionary<string, int> DefaultCycleTimes()
            => Ask<IReadOnlyDictionary<string, int>>(
                (service, team) => service.GetCycleTimeDataForTeam(team, Start, End)
                    .ToDictionary(entry => entry.WorkItem.ReferenceId, entry => entry.WorkItem.CycleTime(zone)),
                (service, portfolio) => service.GetNamedCycleTimeDataForPortfolio(portfolio, Start, End)
                    .ToDictionary(entry => entry.Feature.ReferenceId, entry => entry.Feature.CycleTime(zone)));

        public Throughput Throughput()
            => Ask(
                (service, team) => service.GetThroughputForTeam(team, Start, End),
                (service, portfolio) => service.GetThroughputForPortfolio(portfolio, Start, End));

        public IReadOnlyList<int> CycleTimePercentiles(int? definitionId = null)
            => [.. Ask(
                (service, team) => definitionId.HasValue
                    ? service.GetNamedCycleTimePercentilesForTeam(team, Start, End, definitionId.Value)
                    : service.GetCycleTimePercentilesForTeam(team, Start, End),
                (service, portfolio) => definitionId.HasValue
                    ? service.GetNamedCycleTimePercentilesForPortfolio(portfolio, Start, End, definitionId.Value)
                    : service.GetCycleTimePercentilesForPortfolio(portfolio, Start, End)).Select(entry => entry.Value)];

        public CycleTimePercentilesInfoDto PercentilesInfo(int? definitionId = null, DateTime? from = null, DateTime? to = null)
            => Ask(
                (service, team) => service.GetCycleTimePercentilesInfoForTeam(team, from ?? Start, to ?? End, definitionId),
                (service, portfolio) => service.GetCycleTimePercentilesInfoForPortfolio(portfolio, from ?? Start, to ?? End, definitionId));

        public FeatureSizePercentilesInfoDto SizePercentilesInfo()
            => Ask(
                (service, team) => service.GetFeatureSizePercentilesInfoForTeam(team, Start, End),
                (service, portfolio) => service.GetFeatureSizePercentilesInfoForPortfolio(portfolio, Start, End));

        public void ClosedFeatureOfSize(string reference, DateTime closedAt, int size)
        {
            using var scope = harness.NewScope();
            var services = scope.ServiceProvider;
            var feature = new Feature
            {
                ReferenceId = reference,
                Name = $"Item {reference}",
                Type = "Epic",
                Url = $"https://example.test/{reference}",
                Order = reference,
                State = Done,
                StateCategory = StateCategories.Done,
                StartedDate = closedAt.AddDays(-5),
                ClosedDate = closedAt,
            };
            var teams = services.GetRequiredService<IRepository<Team>>();
            var holder = level == UnitLevel.Leaf ? teams.GetById(unitId)! : AnotherLeafUnit(teams);
            feature.FeatureWork.Add(new FeatureWork(holder, 0, size, feature));
            if (level == UnitLevel.Upper)
            {
                feature.UpperUnits.Add(services.GetRequiredService<IRepository<Portfolio>>().GetById(unitId)!);
            }

            var features = services.GetRequiredService<IFeatureRepository>();
            features.Add(feature);
            features.Save().GetAwaiter().GetResult();
            StoredItemHolders.GiveEachClaimedItemItsHolderNow(services.GetRequiredService<LighthouseAppContext>());
        }

        private static Team AnotherLeafUnit(IRepository<Team> teams)
        {
            var team = new Team
            {
                Name = $"Holder {Guid.NewGuid():N}",
                StoredOn = new WorkTrackingSystemConnection { Name = $"Connection {Guid.NewGuid():N}", WorkTrackingSystem = WorkTrackingSystems.Jira },
                DataRetrievalValue = "project = HOLDER",
            };
            teams.Add(team);
            teams.Save().GetAwaiter().GetResult();
            return team;
        }

        private static Dictionary<int, int> DaysByDefinition(IReadOnlyList<NamedCycleTimeValue> values)
            => values.ToDictionary(value => value.DefinitionId, value => value.Days);

        private TAnswer Ask<TAnswer>(
            Func<ITeamMetricsService, Team, TAnswer> leaf,
            Func<IUpperUnitMetricsService, Portfolio, TAnswer> upper)
        {
            using var scope = harness.NewScope();
            var services = scope.ServiceProvider;
            return level == UnitLevel.Leaf
                ? leaf(services.GetRequiredService<ITeamMetricsService>(), services.GetRequiredService<IRepository<Team>>().GetById(unitId)!)
                : upper(services.GetRequiredService<IUpperUnitMetricsService>(), services.GetRequiredService<IRepository<Portfolio>>().GetById(unitId)!);
        }

        private void Store(string reference, string firstState, DateTime startedIn, Move[] moves, Action<WorkItemBase> change, int? otherUnitId)
        {
            using var scope = harness.NewScope();
            var services = scope.ServiceProvider;
            var current = moves.Length == 0 ? firstState : moves[^1].To;
            var category = current switch
            {
                Done => StateCategories.Done,
                ToDo => StateCategories.ToDo,
                _ => StateCategories.Doing,
            };
            var from = firstState;
            var steps = new List<(string From, string To, DateTime At)>();
            foreach (var move in moves)
            {
                steps.Add((from, move.To, move.At));
                from = move.To;
            }

            WorkItemBase item = level == UnitLevel.Leaf ? new WorkItem() : new Feature();
            item.ReferenceId = reference;
            item.Name = $"Item {reference}";
            item.Type = "Story";
            item.Url = $"https://example.test/{reference}";
            item.Order = reference;
            item.State = current;
            item.StateCategory = category;
            item.CreatedDate = startedIn.AddDays(-3);
            item.StartedDate = startedIn;
            item.ClosedDate = category == StateCategories.Done ? moves[^1].At : null;
            item.CurrentStateEnteredAt = moves.Length == 0 ? startedIn : moves[^1].At;
            change(item);

            if (item is WorkItem workItem)
            {
                workItem.Team = services.GetRequiredService<IRepository<Team>>().GetById(unitId)!;
                workItem.TeamId = unitId;
                var items = services.GetRequiredService<IWorkItemRepository>();
                items.Add(workItem);
                items.Save().GetAwaiter().GetResult();

                var transitions = services.GetRequiredService<IWorkItemStateTransitionRepository>();
                steps.ForEach(step => transitions.Add(new WorkItemStateTransition { WorkItemId = workItem.Id, FromState = step.From, ToState = step.To, TransitionedAt = step.At }));
                transitions.Save().GetAwaiter().GetResult();
            }
            else if (item is Feature feature)
            {
                var portfolios = services.GetRequiredService<IRepository<Portfolio>>();
                feature.UpperUnits.Add(portfolios.GetById(unitId)!);
                if (otherUnitId.HasValue)
                {
                    feature.UpperUnits.Add(portfolios.GetById(otherUnitId.Value)!);
                }

                var features = services.GetRequiredService<IFeatureRepository>();
                features.Add(feature);
                features.Save().GetAwaiter().GetResult();
                StoredItemHolders.GiveEachClaimedItemItsHolderNow(services.GetRequiredService<LighthouseAppContext>());

                var featureTransitions = services.GetRequiredService<IFeatureStateTransitionRepository>();
                steps.ForEach(step => featureTransitions.Add(new FeatureStateTransition { FeatureId = feature.Id, FromState = step.From, ToState = step.To, TransitionedAt = step.At }));
                featureTransitions.Save().GetAwaiter().GetResult();
            }

            idsByReference[reference] = item.Id;
        }

        private static void Register(IServiceCollection services, TimeZoneInfo zone)
        {
            services.AddSingleton<ILighthouseClock>(new FakeLighthouseClock(new DateTimeOffset(2026, 12, 5, 12, 0, 0, TimeSpan.Zero), zone));
            services.AddSingleton(TimeProvider.System);
            services.AddScoped(_ => NoPremiumLicence());
            services.AddScoped(_ => RefreshSettingsOfTeamsAndPortfolios());
            services.AddSingleton<IDomainEventDispatcher, DomainEventDispatcher>();

            services.AddScoped<TeamRepository>();

            services.AddScoped<IRepository<Team>>(provider => provider.GetRequiredService<TeamRepository>());
            services.AddScoped<PortfolioRepository>();
            services.AddScoped<IPortfolioRepository>(provider => provider.GetRequiredService<PortfolioRepository>());
            services.AddScoped<IRepository<Portfolio>>(provider => provider.GetRequiredService<PortfolioRepository>());
            services.AddScoped<IFeatureRepository, FeatureRepository>();
            services.AddScoped<IFeatureOrdering, FeatureOrdering>();
            services.AddScoped<IFeatureOrderingPolicyProvider, FeatureOrderingPolicyProvider>();
            services.AddScoped<IOptionalFeatureReader, OptionalFeatureReader>();
            services.AddScoped<IOptionalFeatureStore, OptionalFeatureStore>();
            services.AddScoped<IRecurringBlackoutRuleService, RecurringBlackoutRuleService>();
            services.AddMetricsServices();
        }

        private static IAppSettingService RefreshSettingsOfTeamsAndPortfolios()
        {
            var refresh = new RefreshSettings { Interval = 60, RefreshAfter = 180, StartDelay = 10 };
            var settings = new Mock<IAppSettingService>(MockBehavior.Strict);
            settings.Setup(service => service.GetTeamDataRefreshSettings()).Returns(refresh);
            settings.Setup(service => service.GetFeatureRefreshSettings()).Returns(refresh);
            return settings.Object;
        }

        private static ILicenseService NoPremiumLicence()
        {
            var licence = new Mock<ILicenseService>();
            licence.Setup(service => service.CanUsePremiumFeatures()).Returns(false);
            return licence.Object;
        }
    }
}
