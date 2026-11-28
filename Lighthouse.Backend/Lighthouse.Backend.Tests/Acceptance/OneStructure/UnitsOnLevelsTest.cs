using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.OrganisationSetup;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Services.Implementation;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Implementation.Seeding;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Services.Interfaces.Update;
using Lighthouse.Backend.Services.Implementation.BackgroundServices.Update;
using Lighthouse.Backend.Tests.Architecture;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.OneStructure
{
    /// <summary>
    /// Every Team is a unit on the Team level and every Portfolio a unit on the Portfolio level, numbered as before.
    /// Creating one puts its unit on its level and announces it; deleting one removes the unit, announces which other
    /// units referred to it, and cleans up after it as today: its reports and its refresh history go, the Portfolios
    /// that depended on a deleted Team forecast again, and nothing of a unit with the same number on the other level
    /// is touched. The scenarios ask Organisation set-up directly, with no web host; the reactions to a deleted unit
    /// are registered exactly as the start-up code registers them.
    /// </summary>
    [TestFixture]
    public class UnitsOnLevelsTest
    {
        private const string TeamLevel = "Team";

        private const string PortfolioLevel = "Portfolio";

        private const string Jira = "letpeoplework.atlassian.net";

        private const string AzureDevOps = "dev.azure.com/letpeoplework";

        private const string Linear = "linear.app/letpeoplework";

        private const string ServiceNow = "letpeoplework.service-now.com";

        private const string CsvUpload = "Weekly upload";

        private static readonly DateOnly Today = new(2026, 11, 28);

        private static IReadOnlyList<ServiceDescriptor> reactionsToADeletedUnit = [];

        private ServicePortHarness harness = null!;

        private QueueThatRunsAtOnce queue = null!;

        private EventsSeen seen = null!;

        private ForecastsAskedFor forecastsAskedFor = null!;

        [OneTimeSetUp]
        public static void ReadTheReactionsTheStartUpCodeRegisters()
            => reactionsToADeletedUnit = StartUpDomainEventHandlers.RegistrationsOf(typeof(UnitDeleted));

        [SetUp]
        public void GiveTheScenarioItsOwnDatabase()
        {
            queue = new QueueThatRunsAtOnce();
            seen = new EventsSeen();
            forecastsAskedFor = new ForecastsAskedFor();
            harness = new ServicePortHarness(RegisterOrganisationSetUpAsTheProductBuildsIt);
            queue.RunIn(harness);
        }

        [TearDown]
        public void RemoveTheScenariosDatabase() => harness.Dispose();

        [Test]
        public async Task Every_Team_is_a_unit_on_the_Team_level_and_every_Portfolio_on_the_Portfolio_level_with_its_number_name_and_connection()
        {
            await GivenAnUpgradedInstallationShapedLikeTheOnesPeopleUpgradeFrom();

            var (teams, portfolios) = await WhenTheUnitsOfBothLevelsAreListed();

            ThenTheUnitsAre(TeamLevel, teams,
                ATeamUnit(1, "Payments", Jira), ATeamUnit(2, "Platform", AzureDevOps), ATeamUnit(3, "Mobile", Linear),
                ATeamUnit(4, "Service Desk", ServiceNow), ATeamUnit(5, "Data", CsvUpload));
            ThenTheUnitsAre(PortfolioLevel, portfolios, APortfolioUnit(1, "Checkout", Jira), APortfolioUnit(2, "Roadmap", AzureDevOps));
        }

        [Test]
        public async Task Creating_a_Team_puts_its_unit_on_the_Team_level_and_announces_it()
        {
            await GivenAnUpgradedInstallationShapedLikeTheOnesPeopleUpgradeFrom();

            var outcome = await WhenATeamIsCreated("Search", Jira);

            ThenTheUnitWasSaved(outcome, UnitId.ForTeam(6));
            ThenOnlyTheCreationOfThisUnitWasAnnounced(UnitId.ForTeam(6));
            ThenTheUnitsAre(TeamLevel, await TheUnitsOn(TeamLevel),
                ATeamUnit(1, "Payments", Jira), ATeamUnit(2, "Platform", AzureDevOps), ATeamUnit(3, "Mobile", Linear),
                ATeamUnit(4, "Service Desk", ServiceNow), ATeamUnit(5, "Data", CsvUpload), ATeamUnit(6, "Search", Jira));
        }

        [Test]
        public async Task Creating_a_Portfolio_puts_its_unit_on_the_Portfolio_level_and_announces_it()
        {
            await GivenAnUpgradedInstallationShapedLikeTheOnesPeopleUpgradeFrom();

            var outcome = await WhenAPortfolioIsCreated("Checkout Revamp", Jira);

            ThenTheUnitWasSaved(outcome, UnitId.ForPortfolio(3));
            ThenOnlyTheCreationOfThisUnitWasAnnounced(UnitId.ForPortfolio(3));
            ThenTheUnitsAre(PortfolioLevel, await TheUnitsOn(PortfolioLevel),
                APortfolioUnit(1, "Checkout", Jira), APortfolioUnit(2, "Roadmap", AzureDevOps), APortfolioUnit(3, "Checkout Revamp", Jira));
        }

        [Test]
        public async Task Deleting_Team_3_cleans_up_after_it_reforecasts_the_Portfolio_it_owned_and_leaves_Portfolio_3_as_it_was()
        {
            await GivenAnUpgradedInstallationShapedLikeTheOnesPeopleUpgradeFrom();
            await GivenAPortfolioIsCreated("Checkout Revamp", Jira);
            await GivenTeamMobileOwnsPortfolioRoadmap();
            await GivenReportsFor(UnitId.ForTeam(3), UnitId.ForPortfolio(3));
            await GivenRefreshHistoryFor(UnitId.ForTeam(1), UnitId.ForTeam(3), UnitId.ForPortfolio(3));

            var outcome = await WhenTheUnitIsDeleted(UnitId.ForTeam(3));

            ThenTheUnitWasDeleted(outcome, UnitId.ForTeam(3), referencedBy: [UnitId.ForPortfolio(2)]);
            ThenOnlyTheDeletionOfThisUnitWasAnnounced(UnitId.ForTeam(3), referencedBy: [UnitId.ForPortfolio(2)]);
            ThenTheUnitNumbersAre(TeamLevel, await TheUnitsOn(TeamLevel), 1, 2, 4, 5);
            ThenTheUnitNumbersAre(PortfolioLevel, await TheUnitsOn(PortfolioLevel), 1, 2, 3);
            ThenTheRefreshHistoryHoldsOnlyEntriesFor(UnitId.ForTeam(1), UnitId.ForPortfolio(3));
            ThenTheReportsBelongOnlyTo(UnitId.ForPortfolio(3));
            ThenThePortfoliosForecastAgainAre(2);
        }

        [Test]
        public async Task Deleting_Portfolio_3_removes_its_refresh_history_and_leaves_Team_3s()
        {
            await GivenAnUpgradedInstallationShapedLikeTheOnesPeopleUpgradeFrom();
            await GivenAPortfolioIsCreated("Checkout Revamp", Jira);
            await GivenRefreshHistoryFor(UnitId.ForTeam(3), UnitId.ForPortfolio(1), UnitId.ForPortfolio(3));

            var outcome = await WhenTheUnitIsDeleted(UnitId.ForPortfolio(3));

            ThenTheUnitWasDeleted(outcome, UnitId.ForPortfolio(3), referencedBy: []);
            ThenOnlyTheDeletionOfThisUnitWasAnnounced(UnitId.ForPortfolio(3), referencedBy: []);
            ThenTheUnitNumbersAre(PortfolioLevel, await TheUnitsOn(PortfolioLevel), 1, 2);
            ThenTheRefreshHistoryHoldsOnlyEntriesFor(UnitId.ForTeam(3), UnitId.ForPortfolio(1));
        }

        [Test]
        public async Task Deleting_a_Portfolio_that_does_not_exist_is_refused_announces_nothing_and_keeps_every_Portfolio()
        {
            await GivenAnUpgradedInstallationShapedLikeTheOnesPeopleUpgradeFrom();

            var outcome = await WhenTheUnitIsDeleted(UnitId.ForPortfolio(9));

            ThenTheUnitWasNotFound(outcome, UnitId.ForPortfolio(9));
            ThenNothingWasAnnounced();
            ThenTheUnitNumbersAre(PortfolioLevel, await TheUnitsOn(PortfolioLevel), 1, 2);
        }

        // --- Given ---

        private async Task GivenAnUpgradedInstallationShapedLikeTheOnesPeopleUpgradeFrom()
        {
            using (var scope = harness.NewScope())
            {
                UpgradeFixture.WriteTheInstallation(scope.ServiceProvider, Today);
            }

            using (var scope = harness.NewScope())
            {
                foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
                {
                    await seeder.Seed();
                }
            }

            seen.Forget();
        }

        private async Task GivenAPortfolioIsCreated(string name, string connection)
        {
            await WhenAPortfolioIsCreated(name, connection);
            seen.Forget();
        }

        private async Task GivenTeamMobileOwnsPortfolioRoadmap()
        {
            using var scope = harness.NewScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            dbContext.Portfolios.Single(portfolio => portfolio.Name == "Roadmap").OwningTeamId = dbContext.Teams.Single(team => team.Name == "Mobile").Id;
            await dbContext.SaveChangesAsync();
        }

        private async Task GivenReportsFor(params UnitId[] units)
        {
            using var scope = harness.NewScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            foreach (var unit in units)
            {
                dbContext.Set<Report>().Add(new Report
                {
                    TeamId = unit.Level == TeamLevel ? unit.Number : null,
                    PortfolioId = unit.Level == PortfolioLevel ? unit.Number : null,
                    TemplateKey = "flow-overview",
                    Name = $"Weekly flow of {unit.Level} {unit.Number}",
                    CreatedAt = Today.ToDateTime(new TimeOnly(9, 0), DateTimeKind.Utc),
                    PayloadSchemaVersion = Report.CurrentPayloadSchemaVersion,
                });
            }

            await dbContext.SaveChangesAsync();
        }

        private async Task GivenRefreshHistoryFor(params UnitId[] units)
        {
            using var scope = harness.NewScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            foreach (var unit in units)
            {
                dbContext.Set<RefreshLog>().Add(new RefreshLog
                {
                    Type = unit.Level == TeamLevel ? RefreshType.Team : RefreshType.Portfolio,
                    EntityId = unit.Number,
                    EntityName = $"{unit.Level} {unit.Number}",
                    ItemCount = 4,
                    ExecutedAt = Today.ToDateTime(new TimeOnly(8, 0), DateTimeKind.Utc),
                    Success = true,
                });
            }

            await dbContext.SaveChangesAsync();
        }

        // --- When ---

        private async Task<(IReadOnlyList<UnitView> Teams, IReadOnlyList<UnitView> Portfolios)> WhenTheUnitsOfBothLevelsAreListed()
            => (await TheUnitsOn(TeamLevel), await TheUnitsOn(PortfolioLevel));

        private async Task<UnitSaveOutcome> WhenATeamIsCreated(string name, string connection)
        {
            using var scope = harness.NewScope();
            var team = new Team
            {
                Name = name,
                WorkTrackingSystemConnectionId = ConnectionNamed(scope, connection),
                DataRetrievalValue = $"project = {name.ToUpperInvariant()}",
                WorkItemTypes = ["User Story", "Bug"],
                ToDoStates = ["To Do"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
                ThroughputHistory = 30,
            };

            return await scope.ServiceProvider.GetRequiredService<IUnitLifecycle>().CreateTeam(team, CancellationToken.None);
        }

        private async Task<UnitSaveOutcome> WhenAPortfolioIsCreated(string name, string connection)
        {
            using var scope = harness.NewScope();
            var portfolio = new Portfolio
            {
                Name = name,
                WorkTrackingSystemConnectionId = ConnectionNamed(scope, connection),
                DataRetrievalValue = $"project = {name.Replace(' ', '_').ToUpperInvariant()}",
                WorkItemTypes = ["Epic"],
                ToDoStates = ["To Do"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
            };

            return await scope.ServiceProvider.GetRequiredService<IUnitLifecycle>().CreatePortfolio(portfolio, CancellationToken.None);
        }

        private async Task<DeletionOutcome> WhenTheUnitIsDeleted(UnitId unit)
        {
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<IUnitLifecycle>().Delete(unit, CancellationToken.None);
        }

        // --- Then ---

        private static void ThenTheUnitsAre(string level, IReadOnlyList<UnitView> listed, params UnitView[] expected)
            => Assert.That(listed, Is.EqualTo(expected),
                $"The {level} level lists [{Describe(listed)}], expected [{Describe(expected)}]. Every unit of a level is listed by its number on that level, which is the id it had as a Team or Portfolio, with its name and its connection, in the order of the numbers.");

        private static void ThenTheUnitNumbersAre(string level, IReadOnlyList<UnitView> listed, params int[] expected)
            => Assert.That(listed.Select(unit => unit.Id), Is.EqualTo(expected.Select(number => new UnitId(level, number))),
                $"The {level} level lists [{Describe(listed)}], expected the units numbered [{string.Join(", ", expected)}]. A deleted unit leaves its level and every other unit stays where it was, under its number.");

        private static void ThenTheUnitWasSaved(UnitSaveOutcome outcome, UnitId expected)
            => Assert.That(outcome, Is.EqualTo(new UnitSaveOutcome.UnitSaved(expected)),
                $"Creating the unit answered {outcome}, expected it saved as {expected}. A new Team takes the next Team number and a new Portfolio the next Portfolio number.");

        private void ThenOnlyTheCreationOfThisUnitWasAnnounced(UnitId unit)
            => Assert.That(seen.Announcements, Is.EqualTo(new[] { $"created {unit}" }),
                $"Creating {unit} announced [{string.Join("; ", seen.Announcements)}]. Creating a unit announces once, after it is stored, that this unit was created, so the other parts of Lighthouse can react to it.");

        private static void ThenTheUnitWasDeleted(DeletionOutcome outcome, UnitId unit, UnitId[] referencedBy)
        {
            var answered = outcome is DeletionOutcome.Deleted deleted
                ? $"deleted {deleted.Unit} referred to by [{string.Join(", ", InOrder(deleted.UnitsThatReferencedIt))}]"
                : $"{outcome}";
            var expected = $"deleted {unit} referred to by [{string.Join(", ", InOrder(referencedBy))}]";

            Assert.That(answered, Is.EqualTo(expected),
                $"Deleting {unit} answered [{answered}], expected [{expected}]. An existing unit can be deleted, and the answer names the deleted unit and every unit that depended on it.");
        }

        private void ThenOnlyTheDeletionOfThisUnitWasAnnounced(UnitId unit, UnitId[] referencedBy)
        {
            var expected = $"deleted {unit} referred to by [{string.Join(", ", InOrder(referencedBy))}]";
            Assert.That(seen.Announcements, Is.EqualTo(new[] { expected }),
                $"Deleting {unit} announced [{string.Join("; ", seen.Announcements)}], expected only [{expected}]. Deleting a unit announces once, after it is gone, which unit it was, keyed by its level and number, and which units referred to it, so that each part of Lighthouse cleans up after that unit and no other.");
        }

        private static void ThenTheUnitWasNotFound(DeletionOutcome outcome, UnitId unit)
            => Assert.That(outcome, Is.EqualTo(new DeletionOutcome.UnitNotFound(unit)),
                $"Deleting {unit}, which does not exist, answered {outcome}. A unit that is not there cannot be deleted, and the answer says so.");

        private void ThenNothingWasAnnounced()
            => Assert.That(seen.Announcements, Is.Empty,
                $"A refused deletion announced [{string.Join("; ", seen.Announcements)}]. Nothing was deleted, so nothing may be cleaned up after it.");

        private void ThenTheRefreshHistoryHoldsOnlyEntriesFor(params UnitId[] units)
        {
            using var scope = harness.NewScope();
            var held = scope.ServiceProvider.GetRequiredService<IRefreshLogService>().GetRefreshLogs()
                .Select(entry => $"{entry.Type} {entry.EntityId}").Order().ToList();
            var expected = units.Select(unit => $"{unit.Level} {unit.Number}").Order().ToList();

            Assert.That(held, Is.EqualTo(expected),
                $"The refresh history holds entries for [{string.Join(", ", held)}], expected only [{string.Join(", ", expected)}]. Deleting a unit removes its own refresh history, on either level, and leaves the history of every other unit, including a unit with the same number on the other level.");
        }

        private void ThenTheReportsBelongOnlyTo(params UnitId[] units)
        {
            using var scope = harness.NewScope();
            var owners = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Set<Report>().ToList()
                .Select(report => report.TeamId is { } team ? $"{TeamLevel} {team}" : $"{PortfolioLevel} {report.PortfolioId}").Order().ToList();
            var expected = units.Select(unit => $"{unit.Level} {unit.Number}").Order().ToList();

            Assert.That(owners, Is.EqualTo(expected),
                $"The reports belong to [{string.Join(", ", owners)}], expected [{string.Join(", ", expected)}]. A deleted unit's reports go with it; the reports of a unit with the same number on the other level stay.");
        }

        private void ThenThePortfoliosForecastAgainAre(params int[] portfolioIds)
            => Assert.That(forecastsAskedFor.Portfolios.Order(), Is.EqualTo(portfolioIds),
                $"After the deletion the Portfolios [{string.Join(", ", forecastsAskedFor.Portfolios)}] were asked to forecast again, expected [{string.Join(", ", portfolioIds)}]. Each Portfolio that depended on a deleted Team forecasts again, once, and no other.");

        // --- Reading ---

        private async Task<IReadOnlyList<UnitView>> TheUnitsOn(string level)
        {
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<IUnitDirectory>().UnitsOn(level, CancellationToken.None);
        }

        private UnitView ATeamUnit(int number, string name, string connection) => new(UnitId.ForTeam(number), name, ConnectionNamed(connection));

        private UnitView APortfolioUnit(int number, string name, string connection) => new(UnitId.ForPortfolio(number), name, ConnectionNamed(connection));

        private int ConnectionNamed(string connection)
        {
            using var scope = harness.NewScope();
            return ConnectionNamed(scope, connection);
        }

        private static int ConnectionNamed(IServiceScope scope, string connection)
            => scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().WorkTrackingSystemConnections.Single(stored => stored.Name == connection).Id;

        private static List<UnitId> InOrder(IEnumerable<UnitId> units)
            => [.. units.OrderBy(unit => unit.Level, StringComparer.Ordinal).ThenBy(unit => unit.Number)];

        private static string Describe(IEnumerable<UnitView> units)
            => string.Join(", ", units.Select(unit => $"{unit.Id.Level} {unit.Id.Number} {unit.Name} on connection {unit.ConnectionId}"));

        // --- Organisation set-up as the product builds it, with the update queue and the forecast trigger as doubles ---

        private void RegisterOrganisationSetUpAsTheProductBuildsIt(IServiceCollection services)
        {
            services.AddScoped<IRepository<Team>, TeamRepository>();
            services.AddScoped<IPortfolioRepository, PortfolioRepository>();
            services.AddScoped<IRepository<Portfolio>>(provider => provider.GetRequiredService<IPortfolioRepository>());
            services.AddScoped<IRepository<TerminologyEntry>, TerminologyRepository>();
            services.AddScoped<IRepository<RefreshLog>, RefreshLogRepository>();
            services.AddScoped<IRepository<WorkTrackingSystemConnection>, WorkTrackingSystemConnectionRepository>();
            services.AddScoped<TerminologySeeder>();

            services.AddOrganisationSetup();
            services.AddOrganisationStructure();

            services.AddScoped(_ => new Mock<IAppSettingService>().Object);
            services.AddScoped<IRefreshLogService, RefreshLogService>();
            services.AddSingleton<IOrphanedFeatureCleanupService, OrphanedFeatureCleanupService>();
            services.AddSingleton<IPortfolioUpdater>(forecastsAskedFor);
            services.AddSingleton<IUpdateQueueService>(queue);
            services.AddSingleton<IDomainEventDispatcher, DomainEventDispatcher>();

            foreach (var reaction in reactionsToADeletedUnit)
            {
                services.Add(reaction);
            }

            services.AddSingleton<IDomainEventHandler<UnitCreated>>(seen);
            services.AddSingleton<IDomainEventHandler<UnitDeleted>>(seen);
        }

        /// <summary>What Organisation set-up announced, in the order it did.</summary>
        private sealed class EventsSeen : IDomainEventHandler<UnitCreated>, IDomainEventHandler<UnitDeleted>
        {
            private readonly List<string> announcements = [];

            public IReadOnlyList<string> Announcements => announcements;

            public void Forget() => announcements.Clear();

            public Task HandleAsync(UnitCreated domainEvent, CancellationToken cancellationToken)
            {
                ArgumentNullException.ThrowIfNull(domainEvent);
                announcements.Add($"created {domainEvent.Unit}");
                return Task.CompletedTask;
            }

            public Task HandleAsync(UnitDeleted domainEvent, CancellationToken cancellationToken)
            {
                ArgumentNullException.ThrowIfNull(domainEvent);
                ArgumentNullException.ThrowIfNull(domainEvent.UnitsThatReferencedIt);
                announcements.Add($"deleted {domainEvent.Unit} referred to by [{string.Join(", ", InOrder(domainEvent.UnitsThatReferencedIt))}]");
                return Task.CompletedTask;
            }
        }

        /// <summary>The Portfolios asked to forecast again; the forecast itself does not run here.</summary>
        private sealed class ForecastsAskedFor : IPortfolioUpdater
        {
            private readonly List<int> portfolios = [];

            public IReadOnlyList<int> Portfolios => portfolios;

            public void TriggerUpdate(int id)
            {
                ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);
                portfolios.Add(id);
            }
        }

        /// <summary>
        /// The product's queue runs each update in a scope of its own, one at a time, and the caller of an awaited
        /// update continues once it is done. This one runs it at once, in a fresh scope of the scenario's container,
        /// and lets whatever it throws reach the caller. The container is built after the queue is registered, so it
        /// is handed over once it exists.
        /// </summary>
        private sealed class QueueThatRunsAtOnce : IUpdateQueueService
        {
            private ServicePortHarness? harness;

            public void RunIn(ServicePortHarness scenarioHarness) => harness = scenarioHarness;

            public void EnqueueUpdate(UpdateType updateType, int id, Func<IServiceProvider, Task> updateTask)
                => EnqueueAndAwaitAsync(updateType, id, updateTask).GetAwaiter().GetResult();

            public async Task EnqueueAndAwaitAsync(UpdateType updateType, int id, Func<IServiceProvider, Task> updateTask, CancellationToken cancellationToken = default)
            {
                ArgumentNullException.ThrowIfNull(updateTask);
                ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);
                var scenarioHarness = harness ?? throw new InvalidOperationException("An update was queued before the scenario's container existed.");

                using var scope = scenarioHarness.NewScope();
                await updateTask(scope.ServiceProvider);
            }

            public void HoldUntilQueuedWorkClears(UpdateKey heldFor, IReadOnlyCollection<UpdateKey> waitingOn, Action onQueuedWorkCleared)
                => throw new InvalidOperationException("Creating or deleting a unit never waits for queued work.");

            public bool IsHeld(UpdateKey heldFor) => false;

            public Task CancelAsync(UpdateKey key) => Task.CompletedTask;

            public Task CancelAllAsync() => Task.CompletedTask;

            public Task DrainAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        }
    }
}
