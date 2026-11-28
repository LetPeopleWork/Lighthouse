using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.FlowMetrics;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Tests.Integration.Containers;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.Acceptance.OneStructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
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

        private UnitEventsSeen seen = null!;

        private ForecastsAskedFor forecastsAskedFor = null!;

        [OneTimeSetUp]
        public static void ReadTheReactionsTheStartUpCodeRegisters()
            => reactionsToADeletedUnit = StartUpDomainEventHandlers.RegistrationsOf(typeof(UnitDeleted));

        [SetUp]
        public void GiveTheScenarioItsOwnDatabase()
        {
            queue = new QueueThatRunsAtOnce();
            seen = new UnitEventsSeen();
            forecastsAskedFor = new ForecastsAskedFor();
            harness = new ServicePortHarness(RegisterOrganisationSetUpAsTheProductBuildsIt);
            queue.RunIn(harness.NewScope);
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

        [Test]
        public async Task Deleting_Team_3_removes_its_members_keys_reports_and_snapshots_and_narrows_the_keys_it_shared()
        {
            await GivenAnUpgradedInstallationShapedLikeTheOnesPeopleUpgradeFrom();
            await GivenAPortfolioIsCreated("Checkout Revamp", Jira);
            await GivenMembersReportsSnapshotsAndKeysFor(UnitId.ForTeam(3), UnitId.ForPortfolio(3), UnitId.ForTeam(1));
            await GivenKeysSharedBy([UnitId.ForTeam(3), UnitId.ForTeam(1)], [UnitId.ForTeam(3), UnitId.ForPortfolio(3)]);

            await WhenTheUnitIsDeleted(UnitId.ForTeam(3));

            ThenWhatIsKeyedToUnitsIs(
                [.. UnitKeyedRows.EverythingOf(UnitId.ForTeam(1)), .. UnitKeyedRows.EverythingOf(UnitId.ForPortfolio(3)),
                 UnitKeyedRows.KeyLimitedTo([UnitId.ForTeam(3), UnitId.ForTeam(1)], UnitId.ForTeam(1)),
                 UnitKeyedRows.KeyLimitedTo([UnitId.ForTeam(3), UnitId.ForPortfolio(3)], UnitId.ForPortfolio(3))]);
        }

        [Test]
        public async Task Deleting_Portfolio_3_after_Team_3_removes_its_rows_and_deletes_the_key_the_two_shared()
        {
            await GivenAnUpgradedInstallationShapedLikeTheOnesPeopleUpgradeFrom();
            await GivenAPortfolioIsCreated("Checkout Revamp", Jira);
            await GivenMembersReportsSnapshotsAndKeysFor(UnitId.ForTeam(3), UnitId.ForPortfolio(3), UnitId.ForTeam(1));
            await GivenKeysSharedBy([UnitId.ForTeam(3), UnitId.ForTeam(1)], [UnitId.ForTeam(3), UnitId.ForPortfolio(3)]);
            await GivenTheUnitIsDeleted(UnitId.ForTeam(3));

            await WhenTheUnitIsDeleted(UnitId.ForPortfolio(3));

            ThenWhatIsKeyedToUnitsIs(
                [.. UnitKeyedRows.EverythingOf(UnitId.ForTeam(1)),
                 UnitKeyedRows.KeyLimitedTo([UnitId.ForTeam(3), UnitId.ForTeam(1)], UnitId.ForTeam(1))]);
        }

        private async Task GivenMembersReportsSnapshotsAndKeysFor(params UnitId[] units)
        {
            using var scope = harness.NewScope();
            await UnitKeyedRows.GiveEverythingTo(scope.ServiceProvider, units);
        }

        private async Task GivenKeysSharedBy(params UnitId[][] sharers)
        {
            using var scope = harness.NewScope();
            foreach (var units in sharers)
            {
                await UnitKeyedRows.AKeyLimitedTo(scope.ServiceProvider, units);
            }
        }

        private async Task GivenTheUnitIsDeleted(UnitId unit) => await WhenTheUnitIsDeleted(unit);

        private void ThenWhatIsKeyedToUnitsIs(IReadOnlyList<string> expected)
        {
            using var scope = harness.NewScope();
            var held = UnitKeyedRows.WhatIsKeyedToUnits(scope.ServiceProvider);

            Assert.That(held, Is.EqualTo(expected.Order(StringComparer.Ordinal).ToList()),
                $"What is kept for units:{Environment.NewLine}  {string.Join($"{Environment.NewLine}  ", held)}{Environment.NewLine}expected:{Environment.NewLine}  {string.Join($"{Environment.NewLine}  ", expected.Order(StringComparer.Ordinal))}{Environment.NewLine}Deleting a unit removes its user permissions, group mappings, reports, snapshots and its rows on API keys; a key left with no unit is deleted, never widened to its owner's full access; a key that still names another unit stays limited to it; nothing of a unit with the same number on the other level, or of any other unit, is touched.");
        }

        // --- Organisation set-up as the product builds it, with the update queue and the forecast trigger as doubles ---

        private void RegisterOrganisationSetUpAsTheProductBuildsIt(IServiceCollection services)
            => UnitServicesAsTheProductBuildsThem.Register(services, reactionsToADeletedUnit, queue, seen, forecastsAskedFor);
    }
}

namespace Lighthouse.Backend.Tests.Acceptance.OneStructure
{
    /// <summary>
    /// Organisation set-up as the product builds it, with the reactions to a deleted unit as the start-up code
    /// registers them. The update queue, the forecast trigger, the licence and the signed-in person are doubles.
    /// </summary>
    internal static class UnitServicesAsTheProductBuildsThem
    {
        private static readonly DateTimeOffset Now = new(2026, 11, 28, 9, 0, 0, TimeSpan.Zero);

        public static void Register(IServiceCollection services, IReadOnlyList<ServiceDescriptor> reactionsToADeletedUnit, QueueThatRunsAtOnce queue, UnitEventsSeen seen, ForecastsAskedFor forecastsAskedFor)
        {
            services.AddOptions();
            services.AddSingleton<TimeProvider>(new FakeTimeProvider(Now));

            services.AddScoped<IRepository<Team>, TeamRepository>();
            services.AddScoped<IPortfolioRepository, PortfolioRepository>();
            services.AddScoped<IRepository<Portfolio>>(provider => provider.GetRequiredService<IPortfolioRepository>());
            services.AddScoped<IRepository<TerminologyEntry>, TerminologyRepository>();
            services.AddScoped<IRepository<RefreshLog>, RefreshLogRepository>();
            services.AddScoped<IRepository<WorkTrackingSystemConnection>, WorkTrackingSystemConnectionRepository>();
            services.AddScoped<IApiKeyRepository, ApiKeyRepository>();
            services.AddScoped<IRepository<UserProfile>, UserProfileRepository>();
            services.AddScoped<IRepository<ApiKeyPermission>, ApiKeyPermissionRepository>();
            services.AddScoped<TerminologySeeder>();

            services.AddOrganisationSetup();
            services.AddOrganisationStructure();
            services.AddAccess();
            services.AddFlowMetrics();

            services.AddScoped(_ => new Mock<IAppSettingService>().Object);
            services.AddScoped(_ => new Mock<ILicenseService>().Object);
            services.AddScoped(_ => new Mock<ICurrentUserProfileService>().Object);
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
    }

    /// <summary>
    /// Everything stored against a unit outside its own row: who may see or administer it, through a person, an SSO
    /// group or an API key, its reports and its rows in the four snapshot tables. Each key is named after the units it
    /// is limited to.
    /// </summary>
    internal static class UnitKeyedRows
    {
        private static readonly DateTime At = new(2026, 11, 28, 8, 0, 0, DateTimeKind.Utc);

        private static readonly DateOnly Day = new(2026, 11, 27);

        public static IReadOnlyList<string> EverythingOf(UnitId unit) =>
        [
            $"user permission on {Named(unit)}",
            $"group mapping on {Named(unit)}",
            $"report of {Named(unit)}",
            $"blocked count snapshot of {Named(unit)}",
            $"percentiles snapshot of {Named(unit)}",
            $"process behaviour snapshot of {Named(unit)}",
            $"within SLE snapshot of {Named(unit)}",
            KeyLimitedTo([unit], unit),
        ];

        public static string KeyLimitedTo(IReadOnlyList<UnitId> keyFor, params UnitId[] stillLimitedTo)
            => $"key {KeyName(keyFor)} limited to [{string.Join(", ", stillLimitedTo.Select(Named).Order(StringComparer.Ordinal))}]";

        public static async Task GiveEverythingTo(IServiceProvider services, params UnitId[] units)
        {
            var dbContext = services.GetRequiredService<LighthouseAppContext>();
            var person = new UserProfile { Subject = "ada@letpeoplework.com", SubjectClaimType = "email", DisplayName = "Ada", CreatedAt = At };
            dbContext.UserProfiles.Add(person);
            await dbContext.SaveChangesAsync();

            foreach (var unit in units)
            {
                var onTeam = unit.Level == "Team";
                var owner = onTeam ? OwnerType.Team : OwnerType.Portfolio;
                dbContext.UserPermissions.Add(new UserPermission { UserProfileId = person.Id, Role = AdminOf(unit), ScopeType = ScopeOf(unit), ScopeId = unit.Number, GrantedAt = At });
                dbContext.RbacGroupMappings.Add(new RbacGroupMapping { GroupValue = $"admins of {Named(unit)}", Role = AdminOf(unit), ScopeType = ScopeOf(unit), ScopeId = unit.Number });
                dbContext.Set<Report>().Add(new Report
                {
                    TeamId = onTeam ? unit.Number : null,
                    PortfolioId = onTeam ? null : unit.Number,
                    TemplateKey = "flow-overview",
                    Name = $"Weekly flow of {Named(unit)}",
                    CreatedAt = At,
                    PayloadSchemaVersion = Report.CurrentPayloadSchemaVersion,
                });
                dbContext.Set<BlockedCountSnapshot>().Add(new BlockedCountSnapshot { OwnerId = unit.Number, OwnerType = owner, RecordedAt = Day, BlockedCount = 2 });
                dbContext.Set<PercentilesOverTimeSnapshot>().Add(new PercentilesOverTimeSnapshot { OwnerId = unit.Number, OwnerType = owner, RecordedAt = Day, Horizon = PercentilesOverTimeSnapshot.NoHorizon });
                dbContext.Set<ProcessBehaviorSnapshot>().Add(new ProcessBehaviorSnapshot { OwnerId = unit.Number, OwnerType = owner, RecordedAt = Day, Unpl = 9, Average = 5, Lnpl = 1 });
                dbContext.Set<WithinSleSnapshot>().Add(new WithinSleSnapshot { OwnerId = unit.Number, OwnerType = owner, RecordedAt = Day, Horizon = 30, ClosedCount = 4, WithinCount = 3, SlePercentile = 85, SleDays = 10 });
            }

            await dbContext.SaveChangesAsync();

            foreach (var unit in units)
            {
                await AKeyLimitedTo(services, unit);
            }
        }

        public static async Task<int> AKeyLimitedTo(IServiceProvider services, params UnitId[] units)
        {
            var created = await services.GetRequiredService<IApiKeyService>().CreateApiKeyAsync(
                KeyName(units), "Reads the units it is limited to", "Ada", "ada@letpeoplework.com",
                [.. units.Select(unit => new ApiKeyScopeDto { Role = UserRole.Viewer, ScopeType = ScopeOf(unit), ScopeId = unit.Number })]);
            return created.Id;
        }

        /// <summary>One line per row kept against a unit, and one per API key with the units it is still limited to.</summary>
        public static IReadOnlyList<string> WhatIsKeyedToUnits(IServiceProvider services)
        {
            var dbContext = services.GetRequiredService<LighthouseAppContext>();
            var lines = new List<string>();

            lines.AddRange(dbContext.UserPermissions.AsNoTracking().Where(row => row.ScopeType != PermissionScopeType.System).ToList()
                .Select(row => $"user permission on {Named(row.ScopeType, row.ScopeId)}"));
            lines.AddRange(dbContext.RbacGroupMappings.AsNoTracking().Where(row => row.ScopeType != PermissionScopeType.System).ToList()
                .Select(row => $"group mapping on {Named(row.ScopeType, row.ScopeId)}"));
            lines.AddRange(dbContext.Set<Report>().AsNoTracking().ToList()
                .Select(report => $"report of {(report.TeamId is { } team ? Named(UnitId.ForTeam(team)) : Named(UnitId.ForPortfolio(report.PortfolioId!.Value)))}"));
            lines.AddRange(dbContext.Set<BlockedCountSnapshot>().AsNoTracking().ToList().Select(row => $"blocked count snapshot of {Named(row.OwnerType, row.OwnerId)}"));
            lines.AddRange(dbContext.Set<PercentilesOverTimeSnapshot>().AsNoTracking().ToList().Select(row => $"percentiles snapshot of {Named(row.OwnerType, row.OwnerId)}"));
            lines.AddRange(dbContext.Set<ProcessBehaviorSnapshot>().AsNoTracking().ToList().Select(row => $"process behaviour snapshot of {Named(row.OwnerType, row.OwnerId)}"));
            lines.AddRange(dbContext.Set<WithinSleSnapshot>().AsNoTracking().ToList().Select(row => $"within SLE snapshot of {Named(row.OwnerType, row.OwnerId)}"));
            lines.AddRange(dbContext.ApiKeys.AsNoTracking().ToList().Select(key => KeyState(dbContext, key.Id)!));

            return [.. lines.Order(StringComparer.Ordinal)];
        }

        /// <summary>A key as access reads it: gone, limited to the units it still names, or with no row at all, which means its owner's full access.</summary>
        public static string? KeyState(LighthouseAppContext dbContext, int keyId)
        {
            var key = dbContext.ApiKeys.AsNoTracking().SingleOrDefault(stored => stored.Id == keyId);
            if (key is null)
            {
                return null;
            }

            var limitedTo = dbContext.ApiKeyPermissions.AsNoTracking().Where(row => row.ApiKeyId == keyId).ToList()
                .Select(row => Named(row.ScopeType, row.ScopeId)).Order(StringComparer.Ordinal).ToList();

            return limitedTo.Count == 0
                ? $"key {key.Name} with no unit, so with its owner's full access"
                : $"key {key.Name} limited to [{string.Join(", ", limitedTo)}]";
        }

        private static string KeyName(IEnumerable<UnitId> units) => $"for {string.Join(" and ", units.Select(Named))}";

        private static string Named(UnitId unit) => $"{unit.Level} {unit.Number}";

        private static string Named(PermissionScopeType scope, int? id) => $"{scope} {id}";

        private static string Named(OwnerType owner, int id) => $"{owner} {id}";

        private static PermissionScopeType ScopeOf(UnitId unit) => unit.Level == "Team" ? PermissionScopeType.Team : PermissionScopeType.Portfolio;

        private static UserRole AdminOf(UnitId unit) => unit.Level == "Team" ? UserRole.TeamAdmin : UserRole.PortfolioAdmin;
    }

    /// <summary>What Organisation set-up announced, in the order it did.</summary>
    internal sealed class UnitEventsSeen : IDomainEventHandler<UnitCreated>, IDomainEventHandler<UnitDeleted>
    {
        private readonly List<string> announcements = [];

        private readonly Lock guard = new();

        public IReadOnlyList<string> Announcements
        {
            get
            {
                lock (guard)
                {
                    return [.. announcements];
                }
            }
        }

        public void Forget()
        {
            lock (guard)
            {
                announcements.Clear();
            }
        }

        public Task HandleAsync(UnitCreated domainEvent, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(domainEvent);
            Note($"created {domainEvent.Unit}");
            return Task.CompletedTask;
        }

        public Task HandleAsync(UnitDeleted domainEvent, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(domainEvent);
            ArgumentNullException.ThrowIfNull(domainEvent.UnitsThatReferencedIt);
            var referredBy = domainEvent.UnitsThatReferencedIt.OrderBy(unit => unit.Level, StringComparer.Ordinal).ThenBy(unit => unit.Number);
            Note($"deleted {domainEvent.Unit} referred to by [{string.Join(", ", referredBy)}]");
            return Task.CompletedTask;
        }

        private void Note(string announcement)
        {
            lock (guard)
            {
                announcements.Add(announcement);
            }
        }
    }

    /// <summary>The Portfolios asked to forecast again; the forecast itself does not run here.</summary>
    internal sealed class ForecastsAskedFor : IPortfolioUpdater
    {
        private readonly List<int> portfolios = [];

        private readonly Lock guard = new();

        public IReadOnlyList<int> Portfolios
        {
            get
            {
                lock (guard)
                {
                    return [.. portfolios];
                }
            }
        }

        public void TriggerUpdate(int id)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);
            lock (guard)
            {
                portfolios.Add(id);
            }
        }
    }

    /// <summary>
    /// The product's queue runs each update in a scope of its own and the caller of an awaited update continues once
    /// it is done. This one runs it at once, in a fresh scope of the scenario's container, and lets whatever it throws
    /// reach the caller. Two callers run their updates side by side, as two requests do. The container is built after
    /// the queue is registered, so it is handed over once it exists.
    /// </summary>
    internal sealed class QueueThatRunsAtOnce : IUpdateQueueService
    {
        private Func<IServiceScope>? newScope;

        public void RunIn(Func<IServiceScope> scopes) => newScope = scopes;

        public void EnqueueUpdate(UpdateType updateType, int id, Func<IServiceProvider, Task> updateTask)
            => EnqueueAndAwaitAsync(updateType, id, updateTask).GetAwaiter().GetResult();

        public async Task EnqueueAndAwaitAsync(UpdateType updateType, int id, Func<IServiceProvider, Task> updateTask, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(updateTask);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);
            var scopes = newScope ?? throw new InvalidOperationException("An update was queued before the scenario's container existed.");

            using var scope = scopes();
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

// Deletions that race each other run on Postgres, in a container, where two transactions really overlap. The test
// tier guard knows a container fixture by this namespace, so the fast loop leaves it out.
namespace Lighthouse.Backend.Tests.Integration.Containers.Acceptance.OneStructure
{
    /// <summary>
    /// A deleted unit never leaves an API key without a unit, because such a key would read with its owner's full
    /// access: not when a Team and a Portfolio that share a key are deleted at the same moment, and not when a key for
    /// a Team is saved while that Team is being deleted. One migrated database serves the class; each scenario creates
    /// units and keys of its own in it.
    /// </summary>
    [TestFixture]
    public class UnitsOnLevelsDeletedTogetherTest : IntegrationFixture
    {
        private SharedPostgresContainer postgres = null!;

        private ServiceProvider services = null!;

        private QueueThatRunsAtOnce queue = null!;

        private int connectionId;

        [OneTimeSetUp]
        public async Task MigrateOnePostgresDatabase()
        {
            postgres = await SharedPostgresContainer.StartAsync();
            var connectionString = await postgres.ConnectionStringToANewCreatedDatabaseAsync();
            queue = new QueueThatRunsAtOnce();

            var collection = new ServiceCollection();
            collection.AddLogging();
            collection.AddSingleton<ICryptoService, FakeCryptoService>();
            collection.AddSingleton<ILighthouseClock>(new FakeLighthouseClock(TestToday.FrozenNow));
            collection.AddDbContext<LighthouseAppContext>(options => options.UseNpgsql(connectionString, npgsql => npgsql.MigrationsAssembly("Lighthouse.Migrations.Postgres")));
            UnitServicesAsTheProductBuildsThem.Register(collection, StartUpDomainEventHandlers.RegistrationsOf(typeof(UnitDeleted)), queue, new UnitEventsSeen(), new ForecastsAskedFor());
            services = collection.BuildServiceProvider();
            queue.RunIn(services.CreateScope);

            using var scope = services.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            await dbContext.Database.MigrateAsync();
            var jira = new WorkTrackingSystemConnection { Name = "letpeoplework.atlassian.net", WorkTrackingSystem = WorkTrackingSystems.Jira };
            dbContext.WorkTrackingSystemConnections.Add(jira);
            await dbContext.SaveChangesAsync();
            connectionId = jira.Id;
        }

        [OneTimeTearDown]
        public async Task StopPostgres()
        {
            await services.DisposeAsync();
            await postgres.DisposeAsync();
        }

        [Test]
        public async Task A_Team_and_a_Portfolio_sharing_one_key_deleted_at_the_same_time_leave_the_key_deleted()
        {
            var team = await GivenATeam("Payments");
            var portfolio = await GivenAPortfolio("Checkout");
            var shared = await GivenAKeyLimitedTo(team, portfolio);

            await WhenTheseUnitsAreDeletedAtTheSameTime(team, portfolio);

            ThenTheKeyIsDeleted(shared, $"limited to {team} and {portfolio}, both deleted at once");
        }

        [Test]
        public async Task A_key_saved_for_a_Team_while_the_Team_is_deleted_ends_deleted_or_still_limited_to_that_Team()
        {
            var team = await GivenATeam("Platform");
            var earlier = await GivenAKeyLimitedTo(team);

            var late = await WhenAKeyIsSavedForTheTeamWhileItIsDeleted(team);

            ThenNoKeyIsLeftWithoutAUnit(team, earlier, late);
        }

        private async Task<UnitId> GivenATeam(string name)
        {
            using var scope = services.CreateScope();
            var outcome = await scope.ServiceProvider.GetRequiredService<IUnitLifecycle>().CreateTeam(new Team
            {
                Name = $"{name} {Guid.NewGuid():N}",
                WorkTrackingSystemConnectionId = connectionId,
                DataRetrievalValue = $"project = {name.ToUpperInvariant()}",
                WorkItemTypes = ["User Story", "Bug"],
                ToDoStates = ["To Do"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
                ThroughputHistory = 30,
            }, CancellationToken.None);
            return ((UnitSaveOutcome.UnitSaved)outcome).Unit;
        }

        private async Task<UnitId> GivenAPortfolio(string name)
        {
            using var scope = services.CreateScope();
            var outcome = await scope.ServiceProvider.GetRequiredService<IUnitLifecycle>().CreatePortfolio(new Portfolio
            {
                Name = $"{name} {Guid.NewGuid():N}",
                WorkTrackingSystemConnectionId = connectionId,
                DataRetrievalValue = $"project = {name.ToUpperInvariant()}",
                WorkItemTypes = ["Epic"],
                ToDoStates = ["To Do"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
            }, CancellationToken.None);
            return ((UnitSaveOutcome.UnitSaved)outcome).Unit;
        }

        private async Task<int> GivenAKeyLimitedTo(params UnitId[] units)
        {
            using var scope = services.CreateScope();
            return await UnitKeyedRows.AKeyLimitedTo(scope.ServiceProvider, units);
        }

        private async Task WhenTheseUnitsAreDeletedAtTheSameTime(params UnitId[] units)
            => await Task.WhenAll(units.Select(unit => Task.Run(() => Delete(unit))));

        private async Task<int> WhenAKeyIsSavedForTheTeamWhileItIsDeleted(UnitId team)
        {
            var deletion = Task.Run(() => Delete(team));
            var saving = Task.Run(() => GivenAKeyLimitedTo(team));
            await Task.WhenAll(deletion, saving);
            return await saving;
        }

        private async Task Delete(UnitId unit)
        {
            using var scope = services.CreateScope();
            await scope.ServiceProvider.GetRequiredService<IUnitLifecycle>().Delete(unit, CancellationToken.None);
        }

        private void ThenTheKeyIsDeleted(int keyId, string what)
        {
            var state = KeyState(keyId);

            Assert.That(state, Is.Null,
                $"The key {what} is still there: {state}. A key whose units are all deleted is deleted with the last of them, however the deletions overlap; left with no unit it would read with its owner's full access.");
        }

        private void ThenNoKeyIsLeftWithoutAUnit(UnitId team, int earlierKey, int lateKey)
        {
            var earlier = KeyState(earlierKey);
            var late = KeyState(lateKey);
            var lateStillLimitedToTheTeam = $"key for {team.Level} {team.Number} limited to [{team.Level} {team.Number}]";

            using (Assert.EnterMultipleScope())
            {
                Assert.That(earlier, Is.Null,
                    $"The key that was limited to {team} before the deletion is still there: {earlier}. Its only unit was deleted, so the key is deleted with it.");
                Assert.That(late, Is.Null.Or.EqualTo(lateStillLimitedToTheTeam),
                    $"The key saved for {team} while it was being deleted ended as: {late}. It may be deleted with the Team, or keep its row on the deleted Team, which grants nothing; it may never be left with no unit, which reads as its owner's full access.");
            }
        }

        private string? KeyState(int keyId)
        {
            using var scope = services.CreateScope();
            return UnitKeyedRows.KeyState(scope.ServiceProvider.GetRequiredService<LighthouseAppContext>(), keyId);
        }
    }
}
