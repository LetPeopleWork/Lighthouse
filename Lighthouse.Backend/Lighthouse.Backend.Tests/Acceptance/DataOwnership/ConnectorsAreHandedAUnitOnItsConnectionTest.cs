using System.Data.Common;
using System.Reflection;
using System.Text.RegularExpressions;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Factories;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Application.WriteBack;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Csv;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Application.ConnectionHealth;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Modules.WorkItems.Application.Dependencies;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Domain;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Services.Implementation.BackgroundServices.Update;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.Architecture;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Mono.Cecil;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.DataOwnership
{
    /// <summary>
    /// The trackers and the refresh are handed a Team or a Portfolio together with its tracker connection, as one value, and
    /// never walk from the unit to the connection. The value cannot pair a unit with a connection it is not stored on, and
    /// handing it on costs no read per Feature.
    ///
    /// What takes a bare unit and what reads the connection from one are found in the compiled code, and both lists are empty:
    /// code in a lambda, an async method or a nested type counts for the type that wrote it. Made-up types prove that each is
    /// seen. The connection of a unit and the new value types are named as text, because the first is on its way out and the
    /// second are on their way in. The reads are counted on a Team refresh asked of the Team updater over a database of the
    /// scenario's own, with no web host.
    /// </summary>
    [TestFixture]
    public class ConnectorsAreHandedAUnitOnItsConnectionTest
    {
        private const string TheGetter = "get_WorkTrackingSystemConnection";

        private const int FeaturesOfThePortfolio = 6;

        private const int DefaultSize = 10;

        private const int StoredConnection = 7;

        private const int AnotherConnection = 8;

        private const int NotSavedYet = 0;

        private static readonly DateTimeOffset RefreshAt = new(2026, 10, 18, 9, 30, 0, TimeSpan.Zero);

        private static readonly HashSet<string> TheUnits =
        [
            typeof(Team).FullName!,
            typeof(Portfolio).FullName!,
            typeof(Unit).FullName!,
            typeof(IWorkItemQueryOwner).FullName!,
            typeof(IWorkTrackingSystemOptionsOwner).FullName!,
        ];

        private static readonly HashSet<string> WhatTheRefreshCalls =
        [
            typeof(ILeafUnitRefresh).FullName!,
            typeof(IUpperUnitRefresh).FullName!,
            typeof(ITeamDataService).FullName!,
            typeof(FetchFingerprint).FullName!,
        ];

        private static readonly Lazy<ModuleDefinition> ProductionModule = new(() => IlDependencies.ReadModule(typeof(LighthouseAppContext).Assembly));

        private static readonly Lazy<ModuleDefinition> TestModule = new(() => IlDependencies.ReadModule(typeof(ConnectorsAreHandedAUnitOnItsConnectionTest).Assembly));

        [Test]
        public void NoTrackerPortAndNoRefreshStepTakesATeamOrAPortfolioWithoutItsConnection()
        {
            var takers = MembersThatTakeABareUnit(ProductionModule.Value, IsATrackerPortOrARefreshStep);

            InlineBaseline.AssertMatches(
                takers,
                [],
                "WHAT: these members take a Team or a Portfolio without its tracker connection. WHY: whoever they call has to walk from the unit to the connection, and a unit whose connection was not loaded then reads as a setting that is not set, with no error. HOW: take TeamOnItsConnection or PortfolioOnItsConnection instead, or UnitOnItsConnection where either may come.");
        }

        [Test]
        public void NoTrackerCodeAndNotTheFetchFingerprintReadsTheConnectionFromATeamOrAPortfolio()
        {
            var readers = TypesThatReadTheConnectionFromAUnit(ProductionModule.Value, IsTrackerCodeOrTheFetchFingerprint, TheUnits);

            InlineBaseline.AssertMatches(
                readers,
                [],
                "WHAT: these types read the tracker connection from a Team or a Portfolio. WHY: a unit cannot stop holding its connection while they do, and nothing says so when the connection was not loaded. HOW: read the connection from the unit on its connection that was handed in.");
        }

        [TestCase(nameof(MadeUpTrackers.ITakesABareUnit.OfATeam))]
        [TestCase(nameof(MadeUpTrackers.ITakesABareUnit.OfAPortfolio))]
        [TestCase(nameof(MadeUpTrackers.ITakesABareUnit.OfTheirSharedBase))]
        [TestCase(nameof(MadeUpTrackers.ITakesABareUnit.OfTheirSharedInterface))]
        [TestCase(nameof(MadeUpTrackers.ITakesABareUnit.OfSeveralTeams))]
        public void AMemberThatTakesATeamOrAPortfolioInAnyFormIsNamed(string member)
        {
            var takers = MembersThatTakeABareUnit(TestModule.Value, IsMadeUp);

            Assert.That(
                takers,
                Has.Some.StartsWith($"{nameof(MadeUpTrackers.ITakesABareUnit)}.{member}("),
                $"WHAT: the rule did not name {member}, which takes a unit without its connection (it named: {string.Join(", ", takers)}). WHY: a way of taking a unit that the rule cannot see lets a tracker keep one. HOW: look at every parameter of a member, the types inside a list included.");
        }

        [Test]
        public void AMemberThatTakesTheConnectionOrAnItemOfATeamIsNotNamed()
        {
            var takers = MembersThatTakeABareUnit(TestModule.Value, IsMadeUp);

            Assert.That(
                takers,
                Has.None.StartsWith(nameof(MadeUpTrackers.ITakesNoUnit)),
                $"WHAT: the rule named a member that takes no unit (it named: {string.Join(", ", takers)}). WHY: a rule that names these fails the build for what a tracker port may take. HOW: compare the parameter's own type, not what it can reach.");
        }

        [TestCase(nameof(MadeUpTrackers.ReadsItOnTheSpot))]
        [TestCase(nameof(MadeUpTrackers.ReadsItInsideALambda))]
        [TestCase(nameof(MadeUpTrackers.ReadsItAfterAnAwait))]
        [TestCase(nameof(MadeUpTrackers.ReadsItInALocalFunction))]
        public void AReadOfTheConnectionIsNamedForTheTypeThatWroteIt(string typeName)
        {
            var reader = $"{typeof(MadeUpTrackers.MadeUpUnit).Namespace}.{typeName}";

            var readers = TheMadeUpReaders();

            Assert.That(
                readers,
                Does.Contain(reader),
                $"WHAT: the rule did not name {reader}, which reads the connection from a unit (it named: {string.Join(", ", readers)}). WHY: a way of reading that the rule cannot see lets a connector keep walking from the unit to its connection. HOW: count every mention of the getter in a method body against the type that wrote it.");
        }

        [TestCase(nameof(MadeUpTrackers.OnlySetsIt))]
        [TestCase(nameof(MadeUpTrackers.ReadsTheSameNameElsewhere))]
        public void SettingTheConnectionAndReadingTheSameNameOnSomethingElseAreNotNamed(string typeName)
        {
            var readers = TheMadeUpReaders();

            Assert.That(
                readers,
                Does.Not.Contain($"{typeof(MadeUpTrackers.MadeUpUnit).Namespace}.{typeName}"),
                $"WHAT: the rule named {typeName}, which reads no connection from a unit. WHY: a rule that names these fails the build for what trackers may do. HOW: count only the getter that a unit declares.");
        }

        [TestCase("Team")]
        [TestCase("Portfolio")]
        public void ATeamOrAPortfolioCannotBePairedWithAConnectionItIsNotStoredOn(string level)
        {
            var pairType = PairTypeOf(level);
            var unit = AUnitStoredOn(level, AConnection(StoredConnection));

            var refusal = Assert.Catch(() => Paired(pairType, unit, AConnection(AnotherConnection)));

            Assert.That(
                refusal,
                Is.InstanceOf<ArgumentException>().With.Message.Contains($"{StoredConnection}").And.Message.Contains($"{AnotherConnection}"),
                $"WHAT: pairing a {level} stored on connection {StoredConnection} with connection {AnotherConnection} gave {refusal?.GetType().Name}: {refusal?.Message}. WHY: its settings would be read from, and its items fetched from, another tracker. HOW: refuse with an ArgumentException that names both connection ids.");
        }

        [TestCase("Team", StoredConnection)]
        [TestCase("Team", NotSavedYet)]
        [TestCase("Portfolio", StoredConnection)]
        [TestCase("Portfolio", NotSavedYet)]
        public void TwoPairsOfTheSameUnitAndConnectionAreBuiltAndEqual(string level, int connectionId)
        {
            var pairType = PairTypeOf(level);
            var connection = AConnection(connectionId);
            var unit = AUnitStoredOn(level, connection);

            var pair = Paired(pairType, unit, connection);

            Assert.That(
                pair,
                Is.EqualTo(Paired(pairType, unit, connection)),
                $"WHAT: two pairs of one {level} and one connection are not equal. WHY: code that was handed a pair cannot tell that it got the one it expected. HOW: compare pairs by the unit and the connection they hold.");
        }

        [TestCase("Team")]
        [TestCase("Portfolio")]
        public void ATeamOrAPortfolioOnItsConnectionCannotBePairedAnew(string level)
        {
            var changeable = PairTypeOf(level)
                .GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .Where(property => property.SetMethod is not null)
                .Select(property => property.Name)
                .ToList();

            Assert.That(
                changeable,
                Is.Empty,
                $"WHAT: {string.Join(", ", changeable)} of a {level} on its connection can be changed after it was built. WHY: a copy with another connection passes the check that refuses a wrong pair. HOW: give every property a getter only, no init either.");
        }

        [Test]
        public async Task ATeamRefreshReadsTeamsPortfoliosAndConnectionsAsOftenForSixFeaturesOfDefaultSizeAsForOne()
        {
            var readsForOne = await TheUnitAndConnectionReadsOfATeamRefresh(featuresOfDefaultSize: 1);
            var readsForSix = await TheUnitAndConnectionReadsOfATeamRefresh(featuresOfDefaultSize: FeaturesOfThePortfolio);

            Assert.That(
                readsForSix,
                Is.EqualTo(readsForOne).And.GreaterThan(0),
                $"WHAT: a Team refresh read Teams, Portfolios and connections {readsForOne} times with one Feature of default size and {readsForSix} times with six. WHY: a Portfolio with hundreds of Features would read them hundreds of times per refresh. HOW: pair the Portfolio with its connection once, before the loop over its Features.");
        }

        // --- What the rules look at ---

        private static readonly string TrackerIntegration = typeof(TrackerIntegrationModule).Namespace!;

        private static readonly string[] TrackerPorts = [typeof(IWorkTrackingConnector).Namespace!, typeof(DependencySourceSelector).Namespace!];

        private static bool IsATrackerPortOrARefreshStep(TypeDefinition type)
            => WhatTheRefreshCalls.Contains(type.FullName) || TrackerPorts.Any(port => LivesUnder(type, port));

        private static bool IsTrackerCodeOrTheFetchFingerprint(TypeDefinition type)
            => type.FullName == typeof(FetchFingerprint).FullName || LivesUnder(type, TrackerIntegration);

        private static bool IsMadeUp(TypeDefinition type) => LivesUnder(type, typeof(MadeUpTrackers.MadeUpUnit).Namespace!);

        private static bool LivesUnder(TypeDefinition type, string rootNamespace)
            => IlDependencies.ResidesInNamespaceMatching(type, $@"^{Regex.Escape(rootNamespace)}(\.|$)");

        private static List<string> TheMadeUpReaders()
            => TypesThatReadTheConnectionFromAUnit(TestModule.Value, IsMadeUp, [typeof(MadeUpTrackers.MadeUpUnit).FullName!]);

        private static List<string> MembersThatTakeABareUnit(ModuleDefinition module, Func<TypeDefinition, bool> isLookedAt)
            => [.. module.Types
                .Where(isLookedAt)
                .SelectMany(TypeAndItsNestedTypes)
                .SelectMany(type => type.Methods)
                .Where(method => !method.IsPrivate && method.Parameters.SelectMany(parameter => TypesIn(parameter.ParameterType)).Any(type => TheUnits.Contains(type.FullName)))
                .Select(method => $"{method.DeclaringType.Name}.{method.Name}({string.Join(", ", method.Parameters.Select(parameter => parameter.ParameterType.Name))})")
                .Order(StringComparer.Ordinal)];

        private static List<string> TypesThatReadTheConnectionFromAUnit(ModuleDefinition module, Func<TypeDefinition, bool> isLookedAt, HashSet<string> units)
            => [.. module.Types
                .Where(isLookedAt)
                .SelectMany(TypeAndItsNestedTypes)
                .Where(type => type.Methods.Any(method => method.HasBody && method.Body.Instructions.Any(instruction =>
                    instruction.Operand is MethodReference { Name: TheGetter } getter && units.Contains(getter.DeclaringType.FullName))))
                .Select(type => IlDependencies.DeclaringTypeOf(type.FullName.Replace('/', '+')))
                .Distinct(StringComparer.Ordinal)
                .Order(StringComparer.Ordinal)];

        private static IEnumerable<TypeDefinition> TypeAndItsNestedTypes(TypeDefinition type)
            => [type, .. type.NestedTypes.SelectMany(TypeAndItsNestedTypes)];

        private static IEnumerable<TypeReference> TypesIn(TypeReference type)
            => type switch
            {
                GenericInstanceType generic => generic.GenericArguments.SelectMany(TypesIn),
                TypeSpecification wrapper => TypesIn(wrapper.ElementType),
                _ => [type],
            };

        // --- The pair of a unit and its connection ---

        private static WorkTrackingSystemConnection AConnection(int id) => new() { Id = id, Name = $"Tracker {id}" };

        private static Unit AUnitStoredOn(string level, WorkTrackingSystemConnection connection)
            => level == "Team"
                ? new Team { Id = 3, Name = "Crew", StoredOn = connection }
                : new Portfolio { Id = 3, Name = "Roadmap", StoredOn = connection };

        private static Type PairTypeOf(string level)
        {
            var name = $"{typeof(Team).Namespace}.{level}OnItsConnection";
            var type = typeof(Team).Assembly.GetType(name);

            if (type is null)
            {
                Assert.Fail($"WHAT: there is no type {name}. WHY: without it a tracker is handed a {level} alone and has to walk from it to the connection. HOW: add the {level} on its connection as a value built from a {level} and a connection.");
            }

            return type!;
        }

        private static object Paired(Type pairType, Unit unit, WorkTrackingSystemConnection connection)
            => Activator.CreateInstance(pairType, BindingFlags.Instance | BindingFlags.Public | BindingFlags.DoNotWrapExceptions, null, [unit, connection], null)!;

        // --- A Team refresh, counted ---

        /// <summary>
        /// The Portfolio holds six Features either way, and the Team's upload holds the same Work Items; only how many of the
        /// Features have none of them, and so get the default size, differs.
        /// </summary>
        private static async Task<int> TheUnitAndConnectionReadsOfATeamRefresh(int featuresOfDefaultSize)
        {
            var reads = new ReadsOfUnitsAndConnections();
            using var harness = UnitPorts.NewHarness(services => RegisterTheTeamRefresh(services, reads));
            var teamId = await GivenATeamWorkingInAPortfolio(harness, featuresOfDefaultSize);

            reads.StartAfresh();
            await WhenTheTeamIsRefreshed(harness, teamId);
            var count = reads.Count;

            ThenTheDefaultSizeWentTo(harness, featuresOfDefaultSize);
            return count;
        }

        private static async Task<int> GivenATeamWorkingInAPortfolio(ServicePortHarness harness, int featuresOfDefaultSize)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

            var teamsTracker = AnUpload("The Team's upload");
            var portfoliosTracker = AnUpload("The Portfolio's upload");
            context.AddRange(teamsTracker, portfoliosTracker);
            await context.SaveChangesAsync();

            var team = new Team
            {
                Name = "Crew",
                DataRetrievalValue = TheWorkItemsUpload(featuresOfDefaultSize),
                StoredOn = teamsTracker,
                WorkItemTypes = ["User Story"],
                ToDoStates = ["To Do"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
            };
            var portfolio = new Portfolio { Name = "Roadmap", StoredOn = portfoliosTracker, InfersDefaultFeatureSize = true };
            context.AddRange(team, portfolio);
            await context.SaveChangesAsync();

            var features = Enumerable.Range(1, FeaturesOfThePortfolio).Select(AnOpenFeature).ToList();
            features.ForEach(feature => feature.IsHeldBy(portfolio));
            features.ForEach(feature => feature.AddOrUpdateWorkForTeam(team, 1, 1));
            context.AddRange(features);
            await scope.ServiceProvider.GetRequiredService<IDefaultSizeGuessStore>()
                .Stage(UnitId.ForPortfolio(portfolio.Id), new DefaultSizeGuessValues(DefaultSize, false, null, 85, []), CancellationToken.None);
            await context.SaveChangesAsync();
            await StoredItemHolders.GiveEachClaimedItemItsHolder(context);

            return team.Id;
        }

        private static string FeatureReference(int number) => $"FTR-{number}";

        private static Feature AnOpenFeature(int number) => new()
        {
            ReferenceId = FeatureReference(number),
            Name = $"Feature {number}",
            Order = $"{number}",
            State = "To Do",
            StateCategory = StateCategories.ToDo,
        };

        private static string TheWorkItemsUpload(int featuresOfDefaultSize)
        {
            var items = Enumerable.Range(1, FeaturesOfThePortfolio)
                .Select(number => $"WI-{number},Item {number},To Do,User Story,,,2026-10-01,{(number > featuresOfDefaultSize ? FeatureReference(number) : "ELSEWHERE")},");

            return string.Join('\n', ["ID,Name,State,Type,Started Date,Closed Date,Created Date,Parent Reference Id,Tags", .. items]);
        }

        private static WorkTrackingSystemConnection AnUpload(string name)
        {
            var connection = new WorkTrackingSystemFactory(NullLogger<WorkTrackingSystemFactory>.Instance)
                .CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.Csv);
            connection.Name = name;
            connection.Options.Single(option => option.Key == CsvWorkTrackingOptionNames.DateTimeFormat).Value = "yyyy-MM-dd";
            return connection;
        }

        private static async Task WhenTheTeamIsRefreshed(ServicePortHarness harness, int teamId)
        {
            using var scope = harness.NewScope();
            using var updater = ActivatorUtilities.CreateInstance<TeamUpdater>(scope.ServiceProvider);
            updater.TriggerUpdate(teamId);

            await scope.ServiceProvider.GetRequiredService<QueuedWork>().RunIn(scope.ServiceProvider);
        }

        private static void ThenTheDefaultSizeWentTo(ServicePortHarness harness, int featuresOfDefaultSize)
        {
            using var scope = harness.NewScope();
            var sized = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Features
                .AsNoTracking()
                .Where(feature => feature.IsUsingDefaultFeatureSize && feature.FeatureWork.Any(work => work.TotalWorkItems == DefaultSize))
                .Select(feature => feature.ReferenceId)
                .ToList();

            Assert.That(
                sized,
                Is.EquivalentTo(Enumerable.Range(1, featuresOfDefaultSize).Select(FeatureReference)),
                $"WHAT: the refresh gave the default size to {string.Join(", ", sized)}, not to the first {featuresOfDefaultSize} Features. WHY: the Features with no Work Item are what the refresh asks the Portfolio's settings for, so counting reads without them shows nothing. HOW: a refresh of a Team gives each Feature without Work Items, of each Portfolio the Team works in, the default size.");
        }

        private static void RegisterTheTeamRefresh(IServiceCollection services, ReadsOfUnitsAndConnections reads)
        {
            services.ConfigureDbContext<LighthouseAppContext>(options => options.AddInterceptors(reads));
            services.AddSingleton<TimeProvider>(new FakeTimeProvider(RefreshAt));
            services.AddSingleton<UpdateCancellationContext>();
            services.AddDefaultSizeGuess();

            services.AddScoped<IWorkTrackingConnectorFactory, WorkTrackingConnectorFactory>();
            services.AddScoped<CsvWorkTrackingConnector>();

            services.AddScoped<IFeatureRepository, FeatureRepository>();
            services.AddScoped<IWorkItemRepository, WorkItemRepository>();
            services.AddScoped<IWorkItemStateTransitionRepository, WorkItemStateTransitionRepository>();
            services.AddScoped<IFeatureStateTransitionRepository, FeatureStateTransitionRepository>();
            services.AddScoped<IFeatureBlockedTransitionRepository, FeatureBlockedTransitionRepository>();
            services.AddScoped<IWorkItemBlockedTransitionRepository, WorkItemBlockedTransitionRepository>();
            services.AddWorkItemRefresh();
            services.AddScoped<ITeamDataService, TeamDataService>();

            services.AddSingleton(new QueuedWork());
            services.AddSingleton(provider => provider.GetRequiredService<QueuedWork>().Queue);

            RegisterStandIns(services);
        }

        private static void RegisterStandIns(IServiceCollection services)
        {
            services.AddSingleton(InTheOrderTheyCome());
            services.AddSingleton(Mock.Of<IBlockedItemService>());
            services.AddSingleton(Mock.Of<IDependencyReconciler>());
            services.AddSingleton(Mock.Of<IDependencyRefreshReporter>());
            services.AddSingleton(Mock.Of<IDomainEventDispatcher>());
            services.AddSingleton(Mock.Of<IUpperUnitItems>());
            services.AddSingleton(Mock.Of<IRefreshLogService>());
            services.AddSingleton(Mock.Of<ITrackedWorkItemCount>());
            services.AddSingleton(Mock.Of<IWriteBackTriggerService>());
            services.AddSingleton(Mock.Of<IWriteBackCollector>());
            services.AddSingleton(Mock.Of<IConnectionHealthCheck>());
        }

        private static IFeatureOrdering InTheOrderTheyCome()
        {
            var ordering = new Mock<IFeatureOrdering>();
            ordering.Setup(order => order.Order(It.IsAny<IEnumerable<Feature>>())).Returns((IEnumerable<Feature> features) => features);
            return ordering.Object;
        }

        /// <summary>Keeps the update it is handed, so the scenario runs it and sees what it throws.</summary>
        private sealed class QueuedWork
        {
            private Func<IServiceProvider, Task>? work;

            public QueuedWork()
            {
                var queue = new Mock<IUpdateQueueService>();
                queue
                    .Setup(service => service.EnqueueUpdate(It.IsAny<UpdateType>(), It.IsAny<int>(), It.IsAny<Func<IServiceProvider, Task>>()))
                    .Callback((UpdateType _, int _, Func<IServiceProvider, Task> queued) => work = queued);
                Queue = queue.Object;
            }

            public IUpdateQueueService Queue { get; }

            public Task RunIn(IServiceProvider services)
                => work?.Invoke(services) ?? throw new InvalidOperationException("The Team updater queued no refresh.");
        }

        /// <summary>Counts each statement that reads a Team, a Portfolio or a connection, by the table's name in the database.</summary>
        private sealed class ReadsOfUnitsAndConnections : DbCommandInterceptor
        {
            private static readonly string[] Tables = ["\"Teams\"", "\"Portfolios\"", "\"WorkTrackingSystemConnections\""];

            private int count;

            public int Count => count;

            public void StartAfresh() => count = 0;

            public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
            {
                NoteItIfItReadsOne(command);
                return result;
            }

            public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
            {
                NoteItIfItReadsOne(command);
                return ValueTask.FromResult(result);
            }

            private void NoteItIfItReadsOne(DbCommand command)
            {
                if (command.CommandText.StartsWith("SELECT", StringComparison.Ordinal)
                    && Tables.Any(table => command.CommandText.Contains(table, StringComparison.Ordinal)))
                {
                    Interlocked.Increment(ref count);
                }
            }
        }
    }
}

namespace Lighthouse.Backend.Tests.Acceptance.DataOwnership.MadeUpTrackers
{
    internal interface ITakesABareUnit
    {
        void OfATeam(Team team);

        void OfAPortfolio(Portfolio portfolio);

        void OfTheirSharedBase(Unit unit);

        void OfTheirSharedInterface(IWorkItemQueryOwner unit);

        void OfSeveralTeams(IReadOnlyList<Team> teams);
    }

    internal interface ITakesNoUnit
    {
        void OfAConnection(WorkTrackingSystemConnection connection);

        void OfAnItemOfATeam(WorkItem item);
    }

    /// <summary>Stands for a Team or a Portfolio, whose own connection may one day be gone.</summary>
    internal sealed class MadeUpUnit
    {
        public string? WorkTrackingSystemConnection { get; set; }
    }

    internal sealed class SomethingElse
    {
        public string? WorkTrackingSystemConnection { get; set; }
    }

    internal sealed class ReadsItOnTheSpot
    {
        public string? ConnectionOf(MadeUpUnit unit) => unit.WorkTrackingSystemConnection;
    }

    internal sealed class ReadsItInsideALambda
    {
        public Func<MadeUpUnit, string?> Later() => unit => unit.WorkTrackingSystemConnection;
    }

    internal sealed class ReadsItAfterAnAwait
    {
        public async Task<string?> ConnectionOf(MadeUpUnit unit)
        {
            await Task.Yield();
            return unit.WorkTrackingSystemConnection;
        }
    }

    internal sealed class ReadsItInALocalFunction
    {
        public Func<string?> Later(MadeUpUnit unit)
        {
            return Read;

            string? Read() => unit.WorkTrackingSystemConnection;
        }
    }

    internal sealed class OnlySetsIt
    {
        public void Put(MadeUpUnit unit, string connection) => unit.WorkTrackingSystemConnection = connection;
    }

    internal sealed class ReadsTheSameNameElsewhere
    {
        public string? NameOf(SomethingElse something) => something.WorkTrackingSystemConnection;
    }
}
