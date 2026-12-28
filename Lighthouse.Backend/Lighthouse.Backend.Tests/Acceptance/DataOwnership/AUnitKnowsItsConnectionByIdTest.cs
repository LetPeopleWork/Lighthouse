using Lighthouse.Backend.Modules.Forecasting;
using System.Data.Common;
using System.Security.Claims;
using System.Text.RegularExpressions;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Factories;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.WriteBack;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Adapters.Background;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Forecasting.Application.WriteBack;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.Promises.Application;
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
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Services.Implementation.BackgroundServices.Update;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.DataOwnership
{
    /// <summary>
    /// A Team and a Portfolio know their tracker connection by its id alone. Whoever needs the connection reads it by that
    /// id, once, next to the unit, and hands it on, so a refresh, a forecast or a page reads no more the more rows it handles.
    ///
    /// That no unit holds its connection is read from the database model of both databases. The reads are counted on the real
    /// refresh, settings, metrics and child-item entry points over a SQLite database of the scenario's own, with no web host:
    /// a read counts when the first table it reads from is the Teams, the Portfolios or the connections. The reactions to a
    /// finished refresh are left out, so a refresh has a lower limit here than the whole round has. What must not change is
    /// pinned beside it: what a tracker adds to the connection it is handed is stored, a connection save updates exactly the
    /// units it moved, and a connection takes its units with it when it is deleted.
    /// </summary>
    [TestFixture]
    public partial class AUnitKnowsItsConnectionByIdTest
    {
        private const string Sqlite = "SQLite";

        private const string Postgres = "PostgreSQL";

        private const int ReadsOfAUnit = 1;

        // The connection, its options, its additional fields, its write-back mappings and its level defaults, one read each.
        private const int ReadsOfAConnection = 5;

        private const int ReadsOfATeamsRefinementSettings = 1;

        private const int PointsField = 1001;

        private const int HoursField = 1002;

        private static readonly DateTimeOffset Now = TestToday.FrozenNow;

        private ReadsOfUnitsAndConnections reads = null!;

        private QueuedWork queuedWork = null!;

        private Mock<IRefreshLogService> refreshLog = null!;

        private Mock<IDomainEventDispatcher> announcements = null!;

        private Mock<IWriteBackCollector> writeBack = null!;

        private Mock<IWriteBackTriggerService> whatToWriteBack = null!;

        private Action<IServiceCollection> theTracker = null!;

        private ServicePortHarness harness = null!;

        [SetUp]
        public void GiveTheScenarioItsOwnDatabase()
        {
            reads = new ReadsOfUnitsAndConnections();
            queuedWork = new QueuedWork();
            refreshLog = new Mock<IRefreshLogService>();
            announcements = new Mock<IDomainEventDispatcher>();
            writeBack = new Mock<IWriteBackCollector>();
            whatToWriteBack = new Mock<IWriteBackTriggerService>();
            theTracker = services => services.AddScoped<IWorkTrackingConnectorFactory, WorkTrackingConnectorFactory>();
            harness = UnitPorts.NewHarness(RegisterTheEntryPoints);
        }

        [TearDown]
        public void RemoveTheScenariosDatabase() => harness.Dispose();

        // --- The database model ---

        [TestCase(Sqlite)]
        [TestCase(Postgres)]
        public void NoTeamOrPortfolioLeadsToItsConnectionAndNoConnectionToItsUnits(string database)
        {
            using var context = AContextFor(database);

            var navigations = context.Model.GetEntityTypes()
                .SelectMany(entity => entity.GetNavigations().Cast<INavigationBase>().Concat(entity.GetSkipNavigations()))
                .Where(navigation => IsAUnit(navigation.DeclaringEntityType.ClrType) && navigation.TargetEntityType.ClrType == typeof(WorkTrackingSystemConnection)
                    || navigation.DeclaringEntityType.ClrType == typeof(WorkTrackingSystemConnection) && IsAUnit(navigation.TargetEntityType.ClrType))
                .Select(navigation => $"{navigation.DeclaringEntityType.ClrType.Name}.{navigation.Name}");

            Assert.That(
                navigations,
                Is.Empty,
                $"WHAT: on {database} a Team or a Portfolio leads to its connection, or a connection to its units. WHY: a unit read without its connection then answers as if a setting were not set, with no error. HOW: let the unit keep the connection's id alone and map the foreign key with no navigation on either side.");
        }

        [TestCase(Sqlite, typeof(Team))]
        [TestCase(Sqlite, typeof(Portfolio))]
        [TestCase(Postgres, typeof(Team))]
        [TestCase(Postgres, typeof(Portfolio))]
        public void AConnectionHasManyUnitsAndTakesThemWithItWhenItIsDeleted(string database, Type unit)
        {
            using var context = AContextFor(database);

            var keys = context.Model.FindEntityType(unit)!.GetForeignKeys()
                .Where(key => key.PrincipalEntityType.ClrType == typeof(WorkTrackingSystemConnection))
                .Select(key => $"{string.Join('+', key.Properties.Select(property => property.Name))}, {(key.IsUnique ? "one unit" : "many units")}, {(key.IsRequired ? "required" : "optional")}, {key.DeleteBehavior}");

            Assert.That(
                string.Join("; ", keys),
                Is.EqualTo("WorkTrackingSystemConnectionId, many units, required, Cascade"),
                $"WHAT: on {database} the {unit.Name} is tied to its connection in another way than by one required id that deletes the {unit.Name} with the connection. WHY: without the navigation nothing states this any more, so deleting a connection would fail or leave units behind. HOW: map one connection to many units, with that foreign key and a cascading delete.");
        }

        [Test]
        public async Task DeletingAConnectionDeletesItsTeamsAndPortfoliosAndNoOthers()
        {
            var (doomed, kept) = await GivenTwoConnectionsEachWithATeamAndAPortfolio();

            await WhenTheConnectionIsDeleted(doomed.Id);

            Assert.That(
                EveryUnitStored(),
                Is.EquivalentTo(new[] { $"Crew on {kept.Id}", $"Roadmap on {kept.Id}" }),
                "WHAT: after a connection was deleted other units were stored than those of the connection that stayed. WHY: a unit left behind points at a tracker that is gone, and a unit deleted too much is data lost. HOW: keep the cascading delete on the connection's id.");
        }

        // --- A Team refresh ---

        [TestCase(1)]
        [TestCase(3)]
        public async Task ATeamRefreshReadsTheTeamsEachPortfolioAndTheConnectionOnce(int portfolios)
        {
            var teamId = await GivenATeamWorkingIn(Enumerable.Repeat(new APortfolioThat("the Team's"), portfolios));

            await WhenTheTeamIsRefreshed(teamId);

            ThenAtMostThisManyReadsWereSent(
                (2 * ReadsOfAUnit) + ReadsOfAConnection + (portfolios * ReadsOfAUnit),
                $"a Team refresh in {portfolios} Portfolios",
                "read the list of Teams, the Team and its connection once each, and each Portfolio once without its connection.");
        }

        [TestCase(1, "the Team's", "the Team's", "the Team's", Description = "Every Portfolio is on the connection the refresh was handed")]
        [TestCase(2, "another", "another", "the Team's", Description = "Two Portfolios share one further connection")]
        [TestCase(3, "another", "a third", "another", Description = "Two further connections, one of them asked for twice")]
        public async Task ATeamRefreshReadsEachConnectionOnceHoweverManyPortfoliosNeedItForTheDefaultSize(int connections, params string[] trackers)
        {
            var portfolios = trackers.Select(tracker => new APortfolioThat(tracker) { FeaturesOfDefaultSize = 2 }).ToList();
            var teamId = await GivenATeamWorkingIn(portfolios);

            await WhenTheTeamIsRefreshed(teamId);

            ThenThisManyFeaturesGotTheDefaultSize(2 * trackers.Length);
            ThenConnectionsWereRead(connections, $"a Team refresh whose Portfolios are on {connections} connections, the Team's own included",
                "start from the connection the refresh was handed and ask for each further one once, however many Portfolios and Features need it.");
        }

        [Test]
        public async Task ATeamRefreshDoesNotReadTheConnectionOfAPortfolioThatNeedsNoDefaultSize()
        {
            var teamId = await GivenATeamWorkingIn([new APortfolioThat("another"), new APortfolioThat("a third")]);

            await WhenTheTeamIsRefreshed(teamId);

            ThenThisManyFeaturesGotTheDefaultSize(0);
            ThenConnectionsWereRead(1, "a Team refresh in two Portfolios on other connections, none needing a default size",
                "ask for a Portfolio's connection only when one of its Features needs the default size.");
        }

        // --- A Portfolio refresh and a forecast ---

        [TestCase(1)]
        [TestCase(6)]
        public async Task APortfolioRefreshReadsThePortfoliosThePortfolioTheTeamsAndTheConnectionOnce(int features)
        {
            var portfolioId = await GivenAPortfolioWithFeaturesOfDefaultSize(features);

            await WhenThePortfolioIsRefreshed(portfolioId);

            ThenThisManyFeaturesGotTheDefaultSize(features);
            ThenAtMostThisManyReadsWereSent(
                (3 * ReadsOfAUnit) + ReadsOfAConnection,
                $"a Portfolio refresh of {features} Features",
                "read the list of Portfolios, the Portfolio, the Teams that share out the default size, and the connection once each.");
        }

        [TestCase(false)]
        [TestCase(true)]
        public async Task AForecastReadsThePortfolioAndItsConnectionOnce(bool theWriteBackCannotBeResolved)
        {
            var portfolioId = await GivenAPortfolioThatWritesItsForecastBack();
            GivenTheWriteBack(theWriteBackCannotBeResolved);

            await WhenThePortfolioIsForecast(portfolioId);

            ThenTheWriteBackWasResolvedOnceAndStaged(theWriteBackCannotBeResolved ? 0 : 1);
            ThenAtMostThisManyReadsWereSent(
                ReadsOfAUnit + ReadsOfAConnection,
                "a forecast",
                "read the Portfolio without its connection, and the connection once; with nothing to write back, stage nothing rather than read it again.");
        }

        // --- What the refresh is handed ---

        [TestCase("Team")]
        [TestCase("Portfolio")]
        public async Task AFieldTheTrackerAddsToTheConnectionItIsHandedIsStoredByTheRefresh(string level)
        {
            GivenATrackerThatAddsAFieldToTheConnectionItIsHanded();
            var unitId = await GivenAUnitOnItsOwnConnection(level);

            await WhenTheUnitIsRefreshed(level, unitId);

            Assert.That(
                string.Join(", ", EveryFieldStored()),
                Is.EqualTo("Flagged"),
                $"WHAT: the field the tracker added to its connection while the {level} was refreshed is not stored. WHY: the tracker's built-in fields would be missing from every list, without an error. HOW: hand the refresh the connection read for change, from the scope that saves the refresh.");
        }

        [TestCase("Team")]
        [TestCase("Portfolio")]
        public async Task AUnitWhoseConnectionIsGoneIsNotRefreshed(string level)
        {
            var unitId = await GivenAUnitOnItsOwnConnection(level);
            GivenEveryConnectionIsGoneAndItsUnitsAreNot();

            Assert.That(
                async () => await WhenTheUnitIsRefreshed(level, unitId),
                Throws.Nothing,
                $"WHAT: refreshing a {level} whose connection is gone failed. WHY: a connection deleted while its units wait to be refreshed would fill the log with errors nobody can act on. HOW: end the refresh when the connection is not found, as when the {level} itself is not found.");
            Assert.That(
                Passed<RefreshLog>(refreshLog),
                Is.Empty,
                $"WHAT: refreshing a {level} whose connection is gone was recorded as a refresh. WHY: nothing was fetched, so the history would show a refresh that never ran. HOW: end the refresh before it is recorded.");
        }

        // --- Settings, metrics and child items ---

        [TestCase("Team", false)]
        [TestCase("Team", true)]
        [TestCase("Portfolio", false)]
        [TestCase("Portfolio", true)]
        public async Task SavingTheSettingsOfAUnitHandsItsConnectionOn(string level, bool movedToAnotherConnection)
        {
            var (here, elsewhere) = await GivenTwoConnectionsEachWithATeamAndAPortfolio();

            var saved = await WhenTheSettingsAreSaved(level, here, movedToAnotherConnection ? elsewhere : here);

            Assert.That(saved.Name, Is.EqualTo("Renamed"), $"The {level}'s settings were not saved, so the reads counted are not those of a save.");
            ThenAtMostThisManyReadsWereSent(
                15 + (level == "Team" ? ReadsOfATeamsRefinementSettings : 0) + (movedToAnotherConnection ? ReadsOfAConnection : 0),
                $"saving the settings of a {level}{(movedToAnotherConnection ? " and moving it to another connection" : string.Empty)}",
                "read the connection once for the checks, the change and the answer; a move to another connection reads that one too.");
        }

        [TestCase(1)]
        [TestCase(6)]
        public async Task AMetricsPageWithEstimatesReadsTheTeamAndItsConnectionOnce(int items)
        {
            var teamId = await GivenATeamWithItemsThatInheritsItsEstimation(items);

            var rows = WhenTheWorkInProgressIsOpened(teamId);

            Assert.That(rows.Select(row => row.Estimate), Is.EqualTo(Enumerable.Repeat(new WorkItemEstimateDto(5, "5", "Points"), items)), "The page did not show the inherited estimate on each item, so the reads counted are not those of a page with estimates.");
            ThenAtMostThisManyReadsWereSent(
                ReadsOfAUnit + ReadsOfAConnection,
                $"a metrics page of {items} items",
                "read the Team and its connection once, before the rows.");
        }

        [TestCase(1)]
        [TestCase(2)]
        public async Task TheChildItemsOfTwoTeamsReadEachTeamAndEachConnectionOnce(int connections)
        {
            var estimates = await GivenAFeatureWithThreeItemsOfEachOfTwoTeamsOn(connections);

            var rows = await WhenTheChildItemsAreOpened();

            Assert.That(
                rows.ToDictionary(row => row.ReferenceId, row => row.Estimate),
                Is.EquivalentTo(estimates),
                "WHAT: a child item shows another estimate than its Team inherits from its own connection. WHY: people would read an estimate of another tracker, or none. HOW: pair each Team with the connection whose id it stores.");
            ThenUnitsWereRead(2, "the child items of two Teams", "read each distinct Team once, without its connection.");
            ThenConnectionsWereRead(connections, $"the child items of two Teams on {connections} connections", "read each distinct connection once, before the rows.");
        }

        // --- A connection save ---

        [TestCase("a field now reads another tracker field", "Crew, Own Crew, Roadmap")]
        [TestCase("Teams now take their parent from a field", "Crew")]
        [TestCase("the connection has a new name", "")]
        public async Task SavingAConnectionUpdatesExactlyTheUnitsWhoseFetchItChanged(string change, string updated)
        {
            var (here, _) = await GivenTwoConnectionsEachWithATeamAndAPortfolio();
            await GivenATeamWithItsOwnParentFieldOn(here);

            await WhenTheConnectionIsSaved(here.Id, change);

            Assert.That(
                string.Join(", ", TheUnitsToldToUpdate()),
                Is.EqualTo(updated),
                $"WHAT: a connection save in which {change} updated other units than expected. WHY: a unit left out keeps showing what it fetched the old way, and one updated for nothing downloads everything again. HOW: compare each unit's fetch on the connection as the database held it before the save and as it holds it after.");
        }

        // --- Given ---

        private sealed record APortfolioThat(string IsOn)
        {
            public int FeaturesOfDefaultSize { get; init; }
        }

        private async Task<int> GivenATeamWorkingIn(IEnumerable<APortfolioThat> portfolios)
        {
            var asked = portfolios.ToList();
            var trackers = new Dictionary<string, WorkTrackingSystemConnection> { ["the Team's"] = AnUpload("the Team's") };
            asked.ForEach(portfolio => trackers.TryAdd(portfolio.IsOn, AnUpload(portfolio.IsOn)));
            await Stored(context => context.AddRange(trackers.Values));

            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            context.AttachRange(trackers.Values);

            var team = ATeam(trackers["the Team's"]);
            var roadmaps = asked.Select((portfolio, index) => new Portfolio { Name = $"Roadmap {index}", StoredOn = trackers[portfolio.IsOn], InfersDefaultFeatureSize = true }).ToList();
            context.Add(team);
            context.AddRange(roadmaps);
            await context.SaveChangesAsync();

            var items = new List<string>();
            foreach (var (portfolio, roadmap) in asked.Zip(roadmaps))
            {
                var features = Enumerable.Range(1, Math.Max(1, portfolio.FeaturesOfDefaultSize)).Select(number => AnOpenFeature($"FTR-{roadmap.Id}-{number}")).ToList();
                features.ForEach(feature => feature.IsHeldBy(roadmap));
                features.ForEach(feature => feature.AddOrUpdateWorkForTeam(team, 1, 1));
                context.AddRange(features);
                items.AddRange(portfolio.FeaturesOfDefaultSize == 0 ? features.Select(feature => feature.ReferenceId) : ["ELSEWHERE"]);
                await scope.ServiceProvider.GetRequiredService<IDefaultSizeGuessStore>()
                    .Stage(UnitId.ForPortfolio(roadmap.Id), new DefaultSizeGuessValues(10, false, null, 85, []), CancellationToken.None);
            }

            team.DataRetrievalValue = AnUploadOfItemsUnder(items);
            await context.SaveChangesAsync();
            await StoredItemHolders.GiveEachClaimedItemItsHolder(context);

            return team.Id;
        }

        private async Task<int> GivenAPortfolioWithFeaturesOfDefaultSize(int features)
        {
            var connection = AnUpload("Upload");
            await Stored(context => context.Add(connection));

            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            context.Attach(connection);
            var portfolio = APortfolio(connection);
            portfolio.InfersDefaultFeatureSize = true;
            portfolio.DataRetrievalValue = string.Join('\n', ["ID,Name,State,Type,Started Date,Closed Date,Created Date,Parent Reference Id,Tags,Owning Team,Estimated Size", .. Enumerable.Range(1, features).Select(number => $"FEAT-{number},Feature {number},To Do,Feature,,,2026-09-20,,,,")]);
            context.AddRange(ATeam(connection), portfolio);
            await context.SaveChangesAsync();
            await scope.ServiceProvider.GetRequiredService<IDefaultSizeGuessStore>()
                .Stage(UnitId.ForPortfolio(portfolio.Id), new DefaultSizeGuessValues(10, false, null, 85, []), CancellationToken.None);
            await context.SaveChangesAsync();

            return portfolio.Id;
        }

        private async Task<int> GivenAPortfolioThatWritesItsForecastBack()
        {
            var connection = AnUpload("Upload");
            connection.WriteBackMappingDefinitions.Add(new WriteBackMappingDefinition { ValueSource = WriteBackValueSource.ForecastPercentile85, AppliesTo = WriteBackAppliesTo.Portfolio });

            return await StoredOnIt(connection, APortfolio);
        }

        private void GivenTheWriteBack(bool cannotBeResolved)
        {
            var resolving = whatToWriteBack.Setup(service => service.ResolveForecastWriteBackForPortfolio(It.IsAny<Portfolio>(), It.IsAny<WorkTrackingSystemConnection>(), It.IsAny<IReadOnlyList<Feature>>()));

            if (cannotBeResolved)
            {
                resolving.ThrowsAsync(new InvalidOperationException("The write-back cannot be read."));
            }
            else
            {
                resolving.ReturnsAsync([new WriteBackFieldUpdate { WorkItemId = "FEAT-1", TargetFieldReference = "due", Value = "2026-12-24" }]);
            }
        }

        private void GivenATrackerThatAddsAFieldToTheConnectionItIsHanded()
        {
            static void AddTheField(UnitOnItsConnection unit, CancellationToken _) => unit.Connection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { DisplayName = "Flagged", Reference = "flagged", IsPredefined = true });

            var tracker = new Mock<IWorkTrackingConnector>();
            tracker.Setup(connector => connector.GetWorkItemsForTeam(It.IsAny<TeamOnItsConnection>(), It.IsAny<CancellationToken>())).Callback(AddTheField).ReturnsAsync([]);
            var features = tracker.As<IFeatureSource>();
            features.Setup(source => source.GetFeaturesForPortfolio(It.IsAny<PortfolioOnItsConnection>(), It.IsAny<CancellationToken>())).Callback(AddTheField).ReturnsAsync([]);
            features.Setup(source => source.GetParentFeaturesDetails(It.IsAny<PortfolioOnItsConnection>(), It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);

            theTracker = services => services.AddSingleton(Mock.Of<IWorkTrackingConnectorFactory>(factory => factory.GetWorkTrackingConnector(It.IsAny<WorkTrackingSystems>()) == tracker.Object));
            harness.Dispose();
            harness = UnitPorts.NewHarness(RegisterTheEntryPoints);
        }

        private async Task<int> GivenAUnitOnItsOwnConnection(string level)
            => level == "Team" ? await StoredOnIt(AnUpload("Upload"), ATeam) : await StoredOnIt(AnUpload("Upload"), APortfolio);

        /// <summary>The database would not allow it, so its check is off for this one connection.</summary>
        private void GivenEveryConnectionIsGoneAndItsUnitsAreNot()
        {
            using var withoutTheCheck = new SqliteConnection($"Data Source={harness.DatabasePath};Pooling=False;Foreign Keys=False");
            withoutTheCheck.Open();
            using var delete = withoutTheCheck.CreateCommand();
            delete.CommandText = "DELETE FROM \"WorkTrackingSystemConnections\"";

            Assert.That(delete.ExecuteNonQuery(), Is.EqualTo(1), "The scenario could not take the connection away.");
        }

        private async Task<(WorkTrackingSystemConnection First, WorkTrackingSystemConnection Second)> GivenTwoConnectionsEachWithATeamAndAPortfolio()
        {
            var first = AnUpload("First");
            var second = AnUpload("Second");
            first.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { DisplayName = "Parent", Reference = "customfield_1" });
            await Stored(context => context.AddRange(first, second));
            await Stored(context =>
            {
                context.AttachRange(first, second);
                context.AddRange(ATeam(first), APortfolio(first), ATeam(second), APortfolio(second));
            });

            return (first, second);
        }

        private async Task GivenATeamWithItsOwnParentFieldOn(WorkTrackingSystemConnection connection)
            => await Stored(context =>
            {
                context.Attach(connection);
                var team = ATeam(connection).OwningParentOverride(connection.AdditionalFieldDefinitions.Single().Id);
                team.Name = "Own Crew";
                context.Add(team);
            });

        private async Task<int> GivenATeamWithItemsThatInheritsItsEstimation(int items)
        {
            var connection = AnUpload("Upload");
            connection.EstimationForTeams = new EstimationBundle(PointsField, "Points", false, []);
            var teamId = await StoredOnIt(connection, ATeam);
            await Stored(context =>
            {
                var team = context.Teams.Single(stored => stored.Id == teamId);
                context.AddRange(Enumerable.Range(1, items).Select(number => AnItemOf(team, $"WI-{number}")));
            });

            return teamId;
        }

        private async Task<Dictionary<string, WorkItemEstimateDto>> GivenAFeatureWithThreeItemsOfEachOfTwoTeamsOn(int connections)
        {
            var inPoints = AnUpload("In Points");
            inPoints.EstimationForTeams = new EstimationBundle(PointsField, "Points", false, []);
            var inHours = AnUpload("In Hours");
            inHours.EstimationForTeams = new EstimationBundle(HoursField, "Hours", false, []);
            var firstTeam = await StoredOnIt(inPoints, ATeam);
            var secondTeam = connections == 1 ? await StoredOnIt(inPoints, ATeam) : await StoredOnIt(inHours, ATeam);

            await Stored(context =>
            {
                foreach (var teamId in new[] { firstTeam, secondTeam })
                {
                    var team = context.Teams.Single(stored => stored.Id == teamId);
                    context.AddRange(Enumerable.Range(1, 3).Select(number => AnItemOf(team, $"T{teamId}-{number}")));
                }
            });

            var points = new WorkItemEstimateDto(5, "5", "Points");
            var hours = new WorkItemEstimateDto(8, "8", "Hours");
            return Enumerable.Range(1, 3)
                .SelectMany(number => new[] { ($"T{firstTeam}-{number}", points), ($"T{secondTeam}-{number}", connections == 1 ? points : hours) })
                .ToDictionary(item => item.Item1, item => item.Item2);
        }

        private static WorkTrackingSystemConnection AnUpload(string name)
        {
            var connection = new WorkTrackingSystemFactory(NullLogger<WorkTrackingSystemFactory>.Instance).CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.Csv);
            connection.Name = name;
            connection.Options.Single(option => option.Key == CsvWorkTrackingOptionNames.DateTimeFormat).Value = "yyyy-MM-dd";
            return connection;
        }

        private static string AnUploadOfItemsUnder(IEnumerable<string> features)
            => string.Join('\n', ["ID,Name,State,Type,Started Date,Closed Date,Created Date,Parent Reference Id,Tags", .. features.Select((feature, index) => $"WI-{index},Item {index},To Do,User Story,,,2026-10-01,{feature},")]);

        private static Team ATeam(WorkTrackingSystemConnection connection) => new()
        {
            Name = "Crew",
            StoredOn = connection,
            WorkItemTypes = ["User Story"],
            ToDoStates = ["To Do"],
            DoingStates = ["In Progress"],
            DoneStates = ["Done"],
        };

        private static Portfolio APortfolio(WorkTrackingSystemConnection connection) => new()
        {
            Name = "Roadmap",
            StoredOn = connection,
            WorkItemTypes = ["Feature"],
            ToDoStates = ["To Do"],
            DoingStates = ["In Progress"],
            DoneStates = ["Done"],
        };

        private static Feature AnOpenFeature(string reference) => new()
        {
            ReferenceId = reference,
            Name = reference,
            Order = "1",
            State = "To Do",
            StateCategory = StateCategories.ToDo,
        };

        private static WorkItem AnItemOf(Team team, string reference)
        {
            var item = new WorkItem { ReferenceId = reference, Name = reference, Order = reference, ParentReferenceId = "FTR-1", Team = team };
            item.AdditionalFieldValues[PointsField] = "5";
            item.AdditionalFieldValues[HoursField] = "8";
            return item;
        }

        /// <summary>The connection is stored first, so the unit finds its id on it. A connection already stored is used as it is.</summary>
        private async Task<int> StoredOnIt(WorkTrackingSystemConnection connection, Func<WorkTrackingSystemConnection, Unit> aUnitOn)
        {
            if (connection.Id == 0)
            {
                await Stored(context => context.Add(connection));
            }

            Unit unit = null!;
            await Stored(context =>
            {
                context.Attach(connection);
                unit = aUnitOn(connection);
                context.Add(unit);
            });

            return unit.Id;
        }

        private Task Stored(Action<LighthouseAppContext> add) => UnitPorts.Stored(harness, add);

        // --- When ---

        private async Task WhenTheUnitIsRefreshed(string level, int unitId)
            => await (level == "Team" ? WhenTheTeamIsRefreshed(unitId) : WhenThePortfolioIsRefreshed(unitId));

        private Task WhenTheTeamIsRefreshed(int teamId) => WhenItRuns<TeamUpdater>(updater => updater.TriggerUpdate(teamId));

        private Task WhenThePortfolioIsRefreshed(int portfolioId) => WhenItRuns<UpperUnitUpdater>(updater => updater.TriggerUpdate(portfolioId));

        private Task WhenThePortfolioIsForecast(int portfolioId) => WhenItRuns<ForecastUpdater>(updater => updater.TriggerImmediateUpdate(portfolioId));

        private async Task WhenItRuns<TUpdater>(Action<TUpdater> trigger)
            where TUpdater : class, IDisposable
        {
            using var scope = harness.NewScope();
            using var updater = ActivatorUtilities.CreateInstance<TUpdater>(scope.ServiceProvider);
            trigger(updater);

            reads.StartAfresh();
            await queuedWork.RunIn(scope.ServiceProvider);
            reads.Stop();
        }

        private async Task<SettingsOwnerDtoBase> WhenTheSettingsAreSaved(string level, WorkTrackingSystemConnection stored, WorkTrackingSystemConnection requested)
        {
            using var scope = harness.NewScope();

            return level == "Team"
                ? await WhenTheTeamsSettingsAreSaved(scope, stored, requested)
                : await WhenThePortfoliosSettingsAreSaved(scope, stored, requested);
        }

        private async Task<SettingsOwnerDtoBase> WhenTheTeamsSettingsAreSaved(IServiceScope scope, WorkTrackingSystemConnection stored, WorkTrackingSystemConnection requested)
        {
            var teamId = Read(context => context.Teams.Single(team => team.WorkTrackingSystemConnectionId == stored.Id).Id);
            var settings = new TeamSettingDto(ATeam(requested).OnItsConnection(), UnitSettingsForms.CapacityOf(ATeam(requested)), DateOnly.FromDateTime(Now.UtcDateTime), null) { Id = teamId, Name = "Renamed", WorkTrackingSystemConnectionId = requested.Id, ConcurrencyToken = null };
            var controller = UnitControllers.Of<TeamController>(scope.ServiceProvider);

            reads.StartAfresh();
            var answer = await controller.UpdateTeam(teamId, settings);
            reads.Stop();

            return Shown(answer);
        }

        private async Task<SettingsOwnerDtoBase> WhenThePortfoliosSettingsAreSaved(IServiceScope scope, WorkTrackingSystemConnection stored, WorkTrackingSystemConnection requested)
        {
            var portfolioId = Read(context => context.Portfolios.Single(portfolio => portfolio.WorkTrackingSystemConnectionId == stored.Id).Id);
            var settings = new PortfolioSettingDto(APortfolio(requested).OnItsConnection(), UnitSettingsForms.SizeGuessOf(APortfolio(requested)), [], OpenToTheReader.Nothing) { Id = portfolioId, Name = "Renamed", WorkTrackingSystemConnectionId = requested.Id, ConcurrencyToken = null };
            var controller = UnitControllers.Of<PortfolioController>(scope.ServiceProvider);

            reads.StartAfresh();
            var answer = await controller.UpdatePortfolio(portfolioId, settings);
            reads.Stop();

            return Shown(answer);
        }

        /// <summary>The rows are read through before the count stops, because the page makes a row only when it is read.</summary>
        private List<WorkItemDto> WhenTheWorkInProgressIsOpened(int teamId)
        {
            using var scope = harness.NewScope();
            var controller = ActivatorUtilities.CreateInstance<TeamMetricsController>(scope.ServiceProvider, OpenToTheReader.EveryUnitOf(scope.ServiceProvider));

            reads.StartAfresh();
            List<WorkItemDto> rows = [.. Shown(controller.GetCurrentWipForTeam(teamId, Now.UtcDateTime.Date))];
            reads.Stop();

            return rows;
        }

        private async Task<List<WorkItemDto>> WhenTheChildItemsAreOpened()
        {
            using var scope = harness.NewScope();
            var controller = ActivatorUtilities.CreateInstance<FeaturesController>(
                scope.ServiceProvider,
                AFeatureRepositoryHolding(new Feature { Id = 1, ReferenceId = "FTR-1", Name = "Checkout revamp" }),
                UpperItemReaders.Of(scope.ServiceProvider),
                OpenToTheReader.EveryUnitOf(scope.ServiceProvider),
                scope.ServiceProvider.GetService<Lighthouse.Backend.Modules.OrganisationSetup.Contracts.IOrganisationStructureQuery>() ?? Mock.Of<Lighthouse.Backend.Modules.OrganisationSetup.Contracts.IOrganisationStructureQuery>());

            reads.StartAfresh();
            List<WorkItemDto> rows = [.. Shown(await controller.GetFeatureWorkItems(1)).Items];
            reads.Stop();

            return rows;
        }

        private async Task WhenTheConnectionIsDeleted(int connectionId)
        {
            using var scope = harness.NewScope();
            UnitPorts.RemoveConnection(scope, connectionId);
            await UnitPorts.SaveConnectionChanges(scope);
        }

        private async Task WhenTheConnectionIsSaved(int connectionId, string change)
        {
            using var scope = harness.NewScope();
            var saves = ActivatorUtilities.CreateInstance<ConnectionSaveService>(scope.ServiceProvider);
            var opened = (await saves.Open(connectionId, CancellationToken.None))!;
            var field = opened.Connection.AdditionalFieldDefinitions.Single();

            switch (change)
            {
                case "a field now reads another tracker field":
                    field.Reference = "customfield_2";
                    break;
                case "Teams now take their parent from a field":
                    opened.Connection.ParentOverrideForTeams = field.Id;
                    break;
                default:
                    opened.Connection.Name = "A new name";
                    break;
            }

            var outcome = await saves.Commit(opened, null, true, CancellationToken.None);
            Assert.That(outcome.Refused, Is.False, "The connection save was refused, so it could update nothing.");
        }

        // --- Then ---

        private void ThenAtMostThisManyReadsWereSent(int most, string step, string how)
            => Assert.That(
                reads.Count,
                Is.InRange(1, most),
                $"WHAT: {step} read Teams, Portfolios and connections {reads.Count} times, and may {most} times: {reads}. WHY: each read runs on every refresh or page view, so on a large instance they add up. HOW: {how}");

        private void ThenUnitsWereRead(int times, string step, string how)
            => Assert.That(
                reads.OfUnits,
                Is.EqualTo(times),
                $"WHAT: {step} read the units {reads.OfUnits} times, not {times}: {reads}. WHY: a read per row or per item makes long lists slow. HOW: {how}");

        private void ThenConnectionsWereRead(int times, string step, string how)
            => Assert.That(
                reads.OfAConnection,
                Is.EqualTo(times),
                $"WHAT: {step} read a connection by its id {reads.OfAConnection} times, not {times}: {reads}. WHY: without it the connection still comes loaded with every unit, and read per Portfolio, Feature or row it makes the step slow. HOW: {how}");

        private void ThenThisManyFeaturesGotTheDefaultSize(int features)
            => Assert.That(
                Read(context => context.Features.Count(feature => feature.IsUsingDefaultFeatureSize)),
                Is.EqualTo(features),
                "The scenario did not bring about the Features of default size it counts reads for.");

        private void ThenTheWriteBackWasResolvedOnceAndStaged(int updates)
        {
            using (Assert.EnterMultipleScope())
            {
                whatToWriteBack.Verify(
                    service => service.ResolveForecastWriteBackForPortfolio(It.IsAny<Portfolio>(), It.IsAny<WorkTrackingSystemConnection>(), It.IsAny<IReadOnlyList<Feature>>()),
                    Times.Once,
                    "The forecast never got to its write-back, so the reads counted are not those of a whole round.");
                Assert.That(
                    Passed<IReadOnlyList<WriteBackFieldUpdate>>(writeBack).Sum(staged => staged.Count),
                    Is.EqualTo(updates),
                    "WHAT: the forecast staged another number of updates for the tracker than were resolved. WHY: forecast dates would not reach the tracker, or wrong ones would. HOW: stage what was resolved, and nothing when it could not be.");
            }
        }

        private List<string> TheUnitsToldToUpdate()
            => Read(context => Passed<ConnectionFetchShapeChanged>(announcements)
                .SelectMany(change => context.Teams.Where(team => change.TeamIds.Contains(team.Id)).Select(team => team.Name).ToList()
                    .Concat(context.Portfolios.Where(portfolio => change.PortfolioIds.Contains(portfolio.Id)).Select(portfolio => portfolio.Name).ToList()))
                .Order(StringComparer.Ordinal)
                .ToList());

        private List<string> EveryUnitStored()
            => Read(context => context.Teams.Select(team => $"{team.Name} on {team.WorkTrackingSystemConnectionId}").ToList()
                .Concat(context.Portfolios.Select(portfolio => $"{portfolio.Name} on {portfolio.WorkTrackingSystemConnectionId}").ToList())
                .ToList());

        private List<string> EveryFieldStored() => Read(context => context.WorkTrackingSystemConnections.SelectMany(connection => connection.AdditionalFieldDefinitions).Select(field => field.DisplayName).ToList());

        private T Read<T>(Func<LighthouseAppContext, T> query)
        {
            using var scope = harness.NewScope();
            return query(scope.ServiceProvider.GetRequiredService<LighthouseAppContext>());
        }

        private static IEnumerable<T> Passed<T>(Mock to) => to.Invocations.SelectMany(call => call.Arguments).OfType<T>();

        private static T Shown<T>(ActionResult<T> response) => (T)((ObjectResult)response.Result!).Value!;

        private static bool IsAUnit(Type type) => type == typeof(Team) || type == typeof(Portfolio);

        private static LighthouseAppContext AContextFor(string database)
        {
            var options = new DbContextOptionsBuilder<LighthouseAppContext>();
            _ = database == Sqlite ? options.UseSqlite("Data Source=not-opened.db") : options.UseNpgsql("Host=not-opened;Database=not-opened");

            return new LighthouseAppContext(options.Options, Mock.Of<ICryptoService>(), Mock.Of<ILogger<LighthouseAppContext>>());
        }

        // --- The entry points as the product builds them ---

        private void RegisterTheEntryPoints(IServiceCollection services)
        {
            services.ConfigureDbContext<LighthouseAppContext>(options => options.AddInterceptors(reads));
            services.AddOrganisationSetup();
            services.AddOrganisationStructure();
            services.AddDefaultSizeGuess();

            services.AddScoped<IFeatureRepository, FeatureRepository>();
            services.AddScoped<IFeatureListReader>(provider => provider.GetRequiredService<IFeatureRepository>());
            services.AddScoped<IWorkItemRepository, WorkItemRepository>();
            services.AddScoped<IWorkItemStateTransitionRepository, WorkItemStateTransitionRepository>();
            services.AddScoped<IFeatureStateTransitionRepository, FeatureStateTransitionRepository>();
            services.AddScoped<IWorkItemBlockedTransitionRepository, WorkItemBlockedTransitionRepository>();
            services.AddScoped<IFeatureBlockedTransitionRepository, FeatureBlockedTransitionRepository>();
            services.AddWorkItemRefresh();
            services.AddScoped<ITeamDataService, TeamDataService>();
            services.AddScoped<CsvWorkTrackingConnector>();
            services.AddScoped<OwnerSettingRefusals>();
            theTracker(services);

            services.AddSingleton<TimeProvider>(new FakeTimeProvider(Now));
            services.AddSingleton<UpdateCancellationContext>();
            services.AddSingleton(new ForecastSimulationLimits(1, 1) { CoresSeen = 1 });
            services.AddSingleton<ForecastLane>();
            services.AddSingleton(queuedWork.Queue);

            RegisterStandIns(services);
        }

        private void RegisterStandIns(IServiceCollection services)
        {
            services.AddSingleton(refreshLog.Object);
            services.AddSingleton(announcements.Object);
            services.AddSingleton(writeBack.Object);
            services.AddSingleton(whatToWriteBack.Object);
            services.AddSingleton(PortDoubles.PremiumLicence());
            services.AddSingleton(InTheOrderTheyCome());
            services.AddSingleton(NoNewForecast());
            services.AddSingleton(EveryoneMayReadEverything());
            services.AddSingleton(NoBlackoutDays());
            services.AddSingleton<IChartBlackoutDays, ChartBlackoutDays>();
            services.AddTheItemsPerDayOfAUnit();
            services.AddSingleton(Mock.Of<IThroughputViewQuery>());
            services.AddSingleton(Mock.Of<IUnitThroughput>());
            services.AddSingleton(Mock.Of<IUnitSizeMetrics>());
            services.AddSingleton(TestDoubles.ItemSizesWithoutLevels.Read());
            services.AddScoped<LeafUnitBlockedHistory>();
            services.AddScoped<UpperUnitBlockedHistory>();
            services.AddScoped<IBlockedHistoryQuery, BlockedHistoryQuery>();
            services.AddScoped<IOverTimeHistory, OverTimeHistory>();
            services.AddScoped(provider => EveryItemIsInProgress(provider.GetRequiredService<IWorkItemRepository>()));

            services.AddSingleton(Mock.Of<IBlockedItemService>());
            services.AddSingleton(Mock.Of<IBlockedCountSnapshotRepository>());
            services.AddSingleton(Mock.Of<IConnectionHealthCheck>());
            services.AddSingleton(Mock.Of<IDeliveryRepository>());
            services.AddSingleton(Mock.Of<IDeliveryRuleService>());
            services.AddSingleton(Mock.Of<IDeliverySourceSyncService>());
            services.AddSingleton(Mock.Of<IDependencyDecision>());
            services.AddSingleton(Mock.Of<IDependencyReconciler>());
            services.AddSingleton(Mock.Of<IDependencyRefreshReporter>());
            services.AddSingleton(Mock.Of<IFeatureMoveAuthorization>());
            services.AddSingleton(Mock.Of<IFeaturePositionMap>());
            services.AddSingleton(Mock.Of<IFeatureRankingService>());
            services.AddSingleton(Mock.Of<IForecastFilterRuleService>());
            services.AddSingleton(Mock.Of<IForecastInputFingerprintStore>());
            services.AddSingleton(Mock.Of<IForecastUpdater>());
            services.AddSingleton(Mock.Of<IItemForecastReader>());
            services.AddScoped<IFeatureForecastContext, FeatureForecastContextReader>();
            services.AddSingleton(Mock.Of<IItemForecastStore>());
            services.AddLeafCapacity();
            services.AddSingleton(Mock.Of<IOrphanedFeatureCleanupService>());
            services.AddSingleton(Mock.Of<IPercentilesOverTimeSeriesQuery>());
            services.AddSingleton(Mock.Of<IUpperUnitItems>());
            services.AddSingleton(Mock.Of<IUnitMetrics>());
            services.AddSingleton(Mock.Of<ISleRisk>());
            services.AddSingleton(Mock.Of<IWorkOnFeatures>());
            services.AddSingleton(Mock.Of<IProcessBehaviorSeriesQuery>());
            services.AddSingleton(Mock.Of<ITerminologyService>());
            services.AddSingleton(Mock.Of<ITrackedWorkItemCount>());
            services.AddSingleton(Mock.Of<IUnitLifecycle>());
            services.AddSingleton(Mock.Of<IUnitRefresh>());
            services.AddSingleton(Mock.Of<IUpdateStatusStore>());
            services.AddSingleton(Mock.Of<IWithinSleInfoQuery>());
            services.AddSingleton(Mock.Of<IWithinSleOverTimeSeriesQuery>());
        }

        private static IFeatureOrdering InTheOrderTheyCome()
        {
            var ordering = new Mock<IFeatureOrdering>();
            ordering.Setup(order => order.Order(It.IsAny<IEnumerable<Feature>>())).Returns((IEnumerable<Feature> features) => features);
            return ordering.Object;
        }

        private static IForecastService NoNewForecast()
        {
            var forecasts = new Mock<IForecastService>();
            forecasts
                .Setup(service => service.UpdateForecastsForPortfolio(It.IsAny<Portfolio>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ForecastRunOutcome.ConfirmedUnchanged([]));
            return forecasts.Object;
        }

        private static IRbacAdministrationService EveryoneMayReadEverything()
        {
            var rbac = new Mock<IRbacAdministrationService>();
            rbac
                .Setup(service => service.GetReadableUpperUnitIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IEnumerable<int> ids, CancellationToken _) => ids.Distinct().ToArray());
            return rbac.Object;
        }

        private static IBlackoutPeriodService NoBlackoutDays()
        {
            var blackouts = new Mock<IBlackoutPeriodService>();
            blackouts.Setup(service => service.GetEffectiveBlackoutDays(It.IsAny<DateTime>(), It.IsAny<DateTime>())).Returns([]);
            return blackouts.Object;
        }

        private static ILeafUnitItems EveryItemIsInProgress(IWorkItemRepository items)
        {
            var lists = new Mock<ILeafUnitItems>();
            lists
                .Setup(reader => reader.InProgressOn(It.IsAny<Team>(), It.IsAny<DateTime>()))
                .Returns((Team leafUnit, DateTime _) => items.ItemsOfTeam(leafUnit.Id));
            return lists.Object;
        }

        private static IFeatureRepository AFeatureRepositoryHolding(Feature feature)
            => Mock.Of<IFeatureRepository>(features => features.GetById(feature.Id) == feature);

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
                => work?.Invoke(services) ?? throw new InvalidOperationException("The updater queued no work.");
        }

        /// <summary>
        /// The statements that read Teams, Portfolios or connections, each by the first table it reads from. A connection read
        /// by its id comes with its options, fields and mappings, a statement each; the one that joins nothing is the read itself.
        /// </summary>
        private sealed partial class ReadsOfUnitsAndConnections : DbCommandInterceptor
        {
            private const string Connections = "WorkTrackingSystemConnections";

            private static readonly string[] Units = ["Units"];

            private readonly List<(string Table, bool JoinsAnother)> statements = [];

            private bool counting;

            public int Count => statements.Count;

            public int OfUnits => statements.Count(statement => Units.Contains(statement.Table));

            public int OfAConnection => statements.Count(statement => statement.Table == Connections && !statement.JoinsAnother);

            public void StartAfresh()
            {
                statements.Clear();
                counting = true;
            }

            public void Stop() => counting = false;

            public override string ToString() => string.Join(", ", statements.CountBy(statement => statement.Table).Select(table => $"{table.Value} from {table.Key}"));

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
                var table = TheFirstTableReadFrom().Match(command.CommandText).Groups["table"].Value;

                if (counting && command.CommandText.StartsWith("SELECT", StringComparison.Ordinal) && (table == Connections || Units.Contains(table)))
                {
                    statements.Add((table, command.CommandText.Contains(" JOIN ", StringComparison.Ordinal)));
                }
            }

            [GeneratedRegex("FROM \"(?<table>\\w+)\"")]
            private static partial Regex TheFirstTableReadFrom();
        }
    }
}
