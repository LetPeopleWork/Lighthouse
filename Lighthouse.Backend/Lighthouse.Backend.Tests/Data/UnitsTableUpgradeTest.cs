using System.Data.Common;
using System.Globalization;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Persistence;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.Acceptance.OneStructure;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.StoredData
{
    /// <summary>
    /// An installation written by the previous release starts on this one: its Teams and Portfolios become units in
    /// one table keyed by level and number, everything that named a Team or a Portfolio still names the same unit,
    /// and a unit created afterwards takes a number no row ever named. The database is built through the previous
    /// release's migrations and seeded with plain SQL, as that release left it, so this release's model cannot
    /// soften what is stored. The same scenarios run on Postgres in <c>UnitsTableUpgradeOnPostgresTests</c>.
    /// </summary>
    [TestFixture]
    public class UnitsTableUpgradeTest
    {
        private static string TheLastMigrationOfThePreviousRelease => "20261212062102_AddLevelIdToUnitRows";

        private string databaseFile = null!;

        private UnitsUpgradeScenario scenario = null!;

        [SetUp]
        public void GiveTheScenarioItsOwnDatabaseFile()
        {
            databaseFile = Path.Combine(Path.GetTempPath(), $"lighthouse-units-upgrade-{Guid.NewGuid():N}.db");
            scenario = UnitsUpgradeScenario.OnSqlite(databaseFile, TheLastMigrationOfThePreviousRelease);
        }

        [TearDown]
        public async Task RemoveTheDatabaseFile()
        {
            await scenario.DisposeAsync();
            foreach (var file in new[] { databaseFile, $"{databaseFile}-wal", $"{databaseFile}-shm", $"{databaseFile}-journal" })
            {
                if (File.Exists(file))
                {
                    File.Delete(file);
                }
            }
        }

        [Test]
        public async Task After_the_upgrade_every_Team_and_Portfolio_and_everything_that_named_one_still_names_the_same_unit()
        {
            await scenario.GivenThePreviousReleaseStoredTeamsPortfoliosAndEverythingThatNamesThem();

            await scenario.WhenThisReleaseStartsOnTheDatabase();

            using (Assert.EnterMultipleScope())
            {
                await scenario.ThenEveryTeamAndPortfolioIsAUnitOnItsLevelWithItsNameAndSettings();
                await scenario.ThenEveryStoredReferenceNamesTheSameUnitAndNothingDangles();
                await scenario.ThenEachUnitsRefreshStateIsKeptInARecordOfItsOwn();
                await scenario.ThenTheConnectionStillMapsEachLevelsItemTypesToThatLevel();
            }
        }

        [Test]
        public async Task A_Team_and_a_Portfolio_created_at_once_after_the_upgrade_take_two_numbers_no_row_ever_named()
        {
            await scenario.GivenThePreviousReleaseStoredTeamsPortfoliosAndEverythingThatNamesThem();
            await scenario.GivenThisReleaseStartedOnTheDatabase();

            var created = await scenario.WhenTwoPeopleCreateATeamAndAPortfolioAtOnce();

            scenario.ThenTheNewUnitsTakeTwoDifferentNumbersAboveEveryNumberAnyRowEverNamed(created);
        }

        [Test]
        public async Task On_an_installation_that_never_had_a_unit_the_first_Team_and_Portfolio_created_at_once_take_two_different_numbers()
        {
            await scenario.GivenThePreviousReleaseStoredNoUnitsAtAll();
            await scenario.GivenThisReleaseStartedOnTheDatabase();

            var created = await scenario.WhenTwoPeopleCreateATeamAndAPortfolioAtOnce();

            scenario.ThenTheNewUnitsTakeTwoDifferentNumbersAboveEveryNumberAnyRowEverNamed(created);
        }
    }

    /// <summary>What the two writers got: the number of the new Team and of the new Portfolio.</summary>
    internal sealed record NewUnits(int TeamNumber, int PortfolioNumber);

    /// <summary>One stored row that names a unit: the table, the row's own key, and which unit it names.</summary>
    internal sealed record UnitReference(string Table, string Row, string Names)
    {
        public override string ToString() => $"{Table} row {Row} names {Names}";
    }

    /// <summary>
    /// The steps of the upgrade scenarios, on either provider. The installation is the one a previous release could
    /// have left: Teams 1 to 3 and Portfolios 1 to 3 with the same numbers, Team 9 deleted while a role and a snapshot
    /// still name it, and Work Items, Features, Deliveries, reports, forecasts, roles, snapshots and refresh history
    /// naming the units.
    /// </summary>
    internal sealed class UnitsUpgradeScenario : IAsyncDisposable
    {
        private const int TheDeletedTeam = 9;

        private static readonly DateTime Recorded = new(2026, 11, 20, 8, 0, 0, DateTimeKind.Utc);

        private static readonly (int Number, string Name, int DoneCutoff, int Staleness, string? Fingerprint)[] TheTeams =
        [
            (1, "Payments", 30, 7, "fetched-payments-with-project-pay"),
            (2, "Platform", 45, 10, null),
            (3, "Mobile", 60, 14, null),
        ];

        private static readonly (int Number, string Name, int DoneCutoff, int Staleness, string? Fingerprint)[] ThePortfolios =
        [
            (1, "Checkout", 90, 21, "fetched-checkout-with-project-chk"),
            (2, "Roadmap", 120, 28, null),
            (3, "Growth", 150, 35, null),
        ];

        // Rows naming a unit by its level and number with no foreign key: the table and the column holding the number.
        private static readonly (string Table, string NumberColumn)[] RowsNamingAUnitWithoutAForeignKey =
        [
            ("UserPermissions", "ScopeId"),
            ("BlockedCountSnapshots", "OwnerId"),
            ("RefreshLogs", "EntityId"),
        ];

        private static readonly string[] TheKeptSnapshotTables = ["Teams", "Portfolios"];

        private static readonly string[] TheTeamItemTypes = ["User Story", "Bug"];

        private static readonly string[] ThePortfolioItemTypes = ["Epic"];

        private static readonly string[] NoTags = [];

        private static string TheUnitsTable => "Units";

        private readonly ServiceProvider services;

        private readonly StoredSchema schema;

        private readonly string lastMigrationOfThePreviousRelease;

        private IReadOnlyList<UnitReference> referencesBeforeTheUpgrade = [];

        private IReadOnlyList<UnitReference> rowsNamingAUnitWithoutAForeignKeyBeforeTheUpgrade = [];

        private int highestNumberAnyRowEverNamed;

        private HashSet<string> tablesBeforeTheUpgrade = [];

        private UnitsUpgradeScenario(ServiceProvider services, string lastMigrationOfThePreviousRelease)
        {
            this.services = services;
            this.lastMigrationOfThePreviousRelease = lastMigrationOfThePreviousRelease;
            schema = new StoredSchema(services);
        }

        public static UnitsUpgradeScenario OnSqlite(string databaseFile, string lastMigrationOfThePreviousRelease)
            => new(Compose(options => options.UseSqlite($"Data Source={databaseFile};Pooling=False", DatabaseConfigurator.ConfigureSqlite)), lastMigrationOfThePreviousRelease);

        public static UnitsUpgradeScenario OnPostgres(string connectionString, string lastMigrationOfThePreviousRelease)
            => new(Compose(options => options.UseNpgsql(connectionString, npgsql => npgsql.MigrationsAssembly("Lighthouse.Migrations.Postgres"))), lastMigrationOfThePreviousRelease);

        public ValueTask DisposeAsync() => services.DisposeAsync();

        // --- Given ---

        /// <summary>An installation with a connection and its item types, and no Team or Portfolio ever created.</summary>
        public async Task GivenThePreviousReleaseStoredNoUnitsAtAll()
        {
            using (var scope = services.CreateScope())
            {
                await scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().GetService<IMigrator>().MigrateAsync(lastMigrationOfThePreviousRelease);
            }

            await schema.Insert("WorkTrackingSystemConnections", new() { ["Id"] = 1, ["Name"] = "Jira Cloud", ["WorkTrackingSystem"] = (int)WorkTrackingSystems.Jira, ["AuthenticationMethodKey"] = "jira.cloud", ["ConcurrencyToken"] = Guid.NewGuid() });

            await schema.Insert("ConnectionMappings", new() { ["ConnectionId"] = 1 });
            await schema.Insert("ConnectionLevelMappings", new() { ["ConnectionId"] = 1, ["LevelKey"] = "Team", ["ItemTypes"] = TheTeamItemTypes, ["Origin"] = "FilledFromUnits", ["ConcurrencyToken"] = Guid.NewGuid() });
            await schema.Insert("ConnectionLevelMappings", new() { ["ConnectionId"] = 1, ["LevelKey"] = "Portfolio", ["ItemTypes"] = ThePortfolioItemTypes, ["Origin"] = "FilledFromUnits", ["ConcurrencyToken"] = Guid.NewGuid() });
            highestNumberAnyRowEverNamed = 0;
        }

        public async Task GivenThePreviousReleaseStoredTeamsPortfoliosAndEverythingThatNamesThem()
        {
            await GivenThePreviousReleaseStoredNoUnitsAtAll();

            foreach (var team in TheTeams.Append((TheDeletedTeam, "Archive", 30, 7, null)))
            {
                await schema.Insert("Teams", AUnitRow(team.Number, team.Name, team.DoneCutoff, team.Staleness, team.Fingerprint));
            }

            foreach (var portfolio in ThePortfolios)
            {
                var row = AUnitRow(portfolio.Number, portfolio.Name, portfolio.DoneCutoff, portfolio.Staleness, portfolio.Fingerprint);
                row["OwningTeamId"] = portfolio.Number == 2 ? 3 : null;
                await schema.Insert("Portfolios", row);
            }

            await schema.Insert("UserProfiles", new() { ["Id"] = 1, ["Subject"] = "ada", ["SubjectClaimType"] = "sub", ["ConcurrencyToken"] = Guid.NewGuid(), ["CreatedAt"] = Recorded, ["LastSeenAt"] = Recorded });
            await schema.Insert("UserPermissions", ARole(1, scopeType: 1, level: 1, unit: 2));
            await schema.Insert("UserPermissions", ARole(2, scopeType: 2, level: 2, unit: 2));
            await schema.Insert("UserPermissions", ARole(3, scopeType: 1, level: 1, unit: TheDeletedTeam));

            await schema.Insert("BlockedCountSnapshots", ASnapshot(1, ownerType: 0, level: 1, unit: 1));
            await schema.Insert("BlockedCountSnapshots", ASnapshot(2, ownerType: 1, level: 2, unit: 1));
            await schema.Insert("BlockedCountSnapshots", ASnapshot(3, ownerType: 0, level: 1, unit: TheDeletedTeam));

            await schema.Insert("RefreshLogs", new() { ["Id"] = 1, ["Type"] = 0, ["LevelId"] = 1, ["EntityId"] = 3, ["EntityName"] = "Mobile", ["ExecutedAt"] = Recorded, ["Success"] = true });
            await schema.Insert("RefreshLogs", new() { ["Id"] = 2, ["Type"] = 1, ["LevelId"] = 2, ["EntityId"] = 3, ["EntityName"] = "Growth", ["ExecutedAt"] = Recorded, ["Success"] = true });

            foreach (var team in TheTeams)
            {
                await schema.Insert("WorkItems", new() { ["Id"] = team.Number, ["TeamId"] = team.Number, ["ReferenceId"] = $"PAY-{team.Number}", ["ParentReferenceId"] = "", ["Name"] = $"Story of {team.Name}", ["Type"] = "User Story", ["State"] = "To Do", ["Order"] = "a", ["Tags"] = NoTags, ["AdditionalFieldValues"] = "{}" });
                await schema.Insert("LeafCapacities", new() { ["TeamId"] = team.Number, ["FeatureWip"] = 1, ["ThroughputHistoryDays"] = 30 });
            }

            await schema.Insert("Features", AFeature(1, "One-click checkout"));
            await schema.Insert("Features", AFeature(2, "Dark mode"));
            await schema.Insert("FeaturePortfolio", new() { ["FeaturesId"] = 1, ["PortfoliosId"] = 1 });
            await schema.Insert("FeaturePortfolio", new() { ["FeaturesId"] = 1, ["PortfoliosId"] = 3 });
            await schema.Insert("FeaturePortfolio", new() { ["FeaturesId"] = 2, ["PortfoliosId"] = 2 });
            await schema.Insert("FeatureWork", new() { ["Id"] = 1, ["FeatureId"] = 1, ["TeamId"] = 3, ["RemainingWorkItems"] = 4, ["TotalWorkItems"] = 6 });
            await schema.Insert("FeatureWork", new() { ["Id"] = 2, ["FeatureId"] = 2, ["TeamId"] = 1, ["RemainingWorkItems"] = 2, ["TotalWorkItems"] = 2 });
            await schema.Insert("ForecastBase", new() { ["Id"] = 1, ["Discriminator"] = "WhenForecast", ["FeatureId"] = 1, ["TeamId"] = 3, ["TotalTrials"] = 10000, ["CreationTime"] = Recorded });

            await schema.Insert("Deliveries", new() { ["Id"] = 1, ["Name"] = "Spring release", ["Date"] = Recorded.AddDays(90), ["PortfolioId"] = 3, ["ConcurrencyToken"] = Guid.NewGuid() });
            await schema.Insert("Reports", AReport(1, "TeamId", 2));
            await schema.Insert("Reports", AReport(2, "PortfolioId", 2));

            foreach (var portfolio in ThePortfolios)
            {
                await schema.Insert("DefaultSizeGuesses", new() { ["PortfolioId"] = portfolio.Number, ["DefaultAmountOfWorkItemsPerFeature"] = 5, ["DefaultWorkItemPercentile"] = 85 });
            }

            await schema.Insert("ForecastFingerprints", new() { ["PortfolioId"] = 1, ["Fingerprint"] = "forecast-inputs-of-checkout" });

            await schema.SetSequencesToTheHighestNumberStored();
            await schema.Execute($"""DELETE FROM "Teams" WHERE "Id" = {TheDeletedTeam}""");
            await schema.ForgetDeletedNumbersAsATableRebuildDoesOnSqlite("Teams");

            tablesBeforeTheUpgrade = [.. await schema.Tables()];
            referencesBeforeTheUpgrade = await ReferencesThroughForeignKeys(afterTheUpgrade: false);
            rowsNamingAUnitWithoutAForeignKeyBeforeTheUpgrade = await ReferencesWithoutAForeignKey();
            highestNumberAnyRowEverNamed = referencesBeforeTheUpgrade.Concat(rowsNamingAUnitWithoutAForeignKeyBeforeTheUpgrade)
                .Select(reference => NumberIn(reference.Names))
                .Concat(TheTeams.Select(team => team.Number))
                .Concat(ThePortfolios.Select(portfolio => portfolio.Number))
                .Max();
        }

        public Task GivenThisReleaseStartedOnTheDatabase() => WhenThisReleaseStartsOnTheDatabase();

        // --- When ---

        public Task WhenThisReleaseStartsOnTheDatabase()
        {
            using var scope = services.CreateScope();
            DatabaseConfigurator.ApplyMigrations(scope.ServiceProvider);
            return Task.CompletedTask;
        }

        public async Task<NewUnits> WhenTwoPeopleCreateATeamAndAPortfolioAtOnce()
        {
            using var firstWriter = services.CreateScope();
            using var secondWriter = services.CreateScope();
            var team = new Team
            {
                Name = "Search",
                WorkTrackingSystemConnectionId = 1,
                DataRetrievalValue = "project = SEARCH",
                WorkItemTypes = ["User Story", "Bug"],
                ToDoStates = ["To Do"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
            };
            var portfolio = new Portfolio
            {
                Name = "Checkout Revamp",
                WorkTrackingSystemConnectionId = 1,
                DataRetrievalValue = "project = REVAMP",
                WorkItemTypes = ["Epic"],
                ToDoStates = ["To Do"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
            };

            var outcomes = await Task.WhenAll(
                Task.Run(() => firstWriter.ServiceProvider.GetRequiredService<IUnitLifecycle>().CreateTeam(team, CancellationToken.None)),
                Task.Run(() => secondWriter.ServiceProvider.GetRequiredService<IUnitLifecycle>().CreatePortfolio(portfolio, CancellationToken.None)));

            Assert.That(outcomes, Has.All.InstanceOf<UnitSaveOutcome.UnitSaved>(),
                $"WHAT: creating a Team and a Portfolio at once answered [{string.Join(", ", outcomes.Select(outcome => outcome.ToString()))}], expected both saved. WHY: two people adding units at the same time must both succeed. HOW: take each number from the counter inside the insert's own transaction, so the second writer waits rather than fails.");

            return new NewUnits(team.Id, portfolio.Id);
        }

        // --- Then ---

        public async Task ThenEveryTeamAndPortfolioIsAUnitOnItsLevelWithItsNameAndSettings()
        {
            var expectedUnits = TheTeams.Select(team => Unit(1, team.Number)).Concat(ThePortfolios.Select(portfolio => Unit(2, portfolio.Number))).Order().ToList();
            var storedUnits = await schema.UnitsIn(TheUnitsTable);
            var keptSnapshot = (await schema.NumbersIn("Teams")).Select(number => Unit(1, number))
                .Concat((await schema.NumbersIn("Portfolios")).Select(number => Unit(2, number))).Order().ToList();

            using var scope = services.CreateScope();
            var units = scope.ServiceProvider.GetRequiredService<IUnitReader>();
            var teamsRead = TheTeams.Select(team => Described(units.FindTeam(team.Number))).ToList();
            var portfoliosRead = ThePortfolios.Select(portfolio => Described(units.FindPortfolio(portfolio.Number))).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(storedUnits.Order().ToList(), Is.EqualTo(expectedUnits),
                    $"WHAT: the units table holds [{string.Join(", ", storedUnits)}], expected [{string.Join(", ", expectedUnits)}]. WHY: Team n becomes unit (1, n) and Portfolio n unit (2, n), every one of them, and no other. HOW: fill the units table from the Teams with level 1 and from the Portfolios with level 2, keeping each number.");
                Assert.That(keptSnapshot, Is.EqualTo(expectedUnits),
                    $"WHAT: the kept Teams and Portfolios tables hold [{string.Join(", ", keptSnapshot)}]. WHY: the old tables stay as they were, so going back a release with the backup is the only way back and nothing in them is lost. HOW: remove the generated drop of Teams and Portfolios from the migration.");
                Assert.That(teamsRead, Is.EqualTo(TheTeams.Select(team => Expected(team)).ToList()),
                    $"WHAT: the Teams read through the unit services are [{string.Join("; ", teamsRead)}]. WHY: after the upgrade every Team keeps its number, name, query, connection, done cut-off and staleness. HOW: map Team onto the level 1 rows of the units table.");
                Assert.That(portfoliosRead, Is.EqualTo(ThePortfolios.Select(portfolio => Expected(portfolio)).ToList()),
                    $"WHAT: the Portfolios read through the unit services are [{string.Join("; ", portfoliosRead)}]. WHY: after the upgrade every Portfolio keeps its number, name, query, connection, done cut-off and staleness, even where a Team has the same number. HOW: map Portfolio onto the level 2 rows of the units table.");
            }
        }

        public async Task ThenEveryStoredReferenceNamesTheSameUnitAndNothingDangles()
        {
            var after = await ReferencesThroughForeignKeys(afterTheUpgrade: true);
            var withoutAForeignKey = await ReferencesWithoutAForeignKey();
            var storedUnits = (await schema.UnitsIn(TheUnitsTable)).ToHashSet();
            var dangling = after.Where(reference => reference.Names.StartsWith("unit", StringComparison.Ordinal) && !storedUnits.Contains(reference.Names)).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Sorted(after), Is.EqualTo(Sorted(referencesBeforeTheUpgrade)),
                    $"WHAT: after the upgrade the stored references are [{string.Join("; ", Sorted(after))}], expected [{string.Join("; ", Sorted(referencesBeforeTheUpgrade))}]. WHY: every Work Item, Feature, Delivery, report, forecast and setting that named Team n must name unit (1, n), and what named Portfolio n unit (2, n), through a key into the units table. HOW: give every foreign key into Teams or Portfolios a level column, fill it with 1 or 2 by the table it pointed at, and point the key at the units table.");
                Assert.That(dangling, Is.Empty,
                    $"WHAT: these references name no stored unit: [{string.Join("; ", dangling)}]. WHY: a reference into the units table must name a unit that is there. HOW: fill each level column from the table the old key pointed at.");
                Assert.That(Sorted(withoutAForeignKey), Is.EqualTo(Sorted(rowsNamingAUnitWithoutAForeignKeyBeforeTheUpgrade)),
                    $"WHAT: roles, snapshots and refresh history name [{string.Join("; ", Sorted(withoutAForeignKey))}] after the upgrade, expected [{string.Join("; ", Sorted(rowsNamingAUnitWithoutAForeignKeyBeforeTheUpgrade))}]. WHY: no role, snapshot or history entry changes in the upgrade, including those of a deleted unit. HOW: leave the level and number of these rows as they are.");
            }
        }

        public async Task ThenEachUnitsRefreshStateIsKeptInARecordOfItsOwn()
        {
            var fingerprints = TheTeams.Where(team => team.Fingerprint is not null).Select(team => (Unit: Unit(1, team.Number), Fingerprint: team.Fingerprint!))
                .Concat(ThePortfolios.Where(portfolio => portfolio.Fingerprint is not null).Select(portfolio => (Unit: Unit(2, portfolio.Number), Fingerprint: portfolio.Fingerprint!)))
                .ToList();

            var missing = new List<string>();
            foreach (var (unit, fingerprint) in fingerprints)
            {
                if (!await schema.SomeRecordOfTheUnitHolds(unit, fingerprint, TheUnitsTable, TheKeptSnapshotTables.Append(TheUnitsTable).ToArray()))
                {
                    missing.Add($"{unit} with '{fingerprint}'");
                }
            }

            Assert.That(missing, Is.Empty,
                $"WHAT: no record keyed by its unit holds the refresh state of [{string.Join("; ", missing)}] after the upgrade. WHY: the next refresh compares against that state; lost, every unit refetches all its items as if its query had changed. HOW: copy each unit's fetch fingerprint into the Work Items' own refresh-state table, keyed by level and number.");
        }

        public async Task ThenTheConnectionStillMapsEachLevelsItemTypesToThatLevel()
        {
            using var scope = services.CreateScope();
            var mappings = await scope.ServiceProvider.GetRequiredService<IOrganisationStructureQuery>().Mappings(CancellationToken.None);
            var typesByLevel = mappings.Where(mapping => mapping.ConnectionId == 1)
                .SelectMany(mapping => mapping.TypesByLevel)
                .Select(level => $"level {LevelNumberOf(level.Key)}: {string.Join(", ", level.Value.Order(StringComparer.Ordinal))}")
                .Order(StringComparer.Ordinal)
                .ToList();
            var expected = new[] { $"level 1: {string.Join(", ", TheTeamItemTypes.Order(StringComparer.Ordinal))}", $"level 2: {string.Join(", ", ThePortfolioItemTypes.Order(StringComparer.Ordinal))}" };

            Assert.That(typesByLevel, Is.EqualTo(expected),
                $"WHAT: after the upgrade connection 1 maps [{string.Join("; ", typesByLevel)}], expected [{string.Join("; ", expected)}]. WHY: the item types a connection gives each level decide which units can be created and what a refresh reads; a lost or swapped row refuses new units or reads the wrong items. HOW: convert each stored level key of the connection's item types to its level number in the same migration, Team to 1 and Portfolio to 2.");
        }

        // The level a mapping names, whether it is written as the stored key of the previous release or as the level number.
        private static string LevelNumberOf(string level) => level switch
        {
            "Team" => "1",
            "Portfolio" => "2",
            _ => level,
        };

        public void ThenTheNewUnitsTakeTwoDifferentNumbersAboveEveryNumberAnyRowEverNamed(NewUnits created)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(created.TeamNumber, Is.Not.EqualTo(created.PortfolioNumber),
                    $"WHAT: the new Team and the new Portfolio both got number {created.TeamNumber}. WHY: a number names one unit on any level, since many places still pass a unit as a bare number. HOW: take every new number from the one counter for all levels, in one update that returns it.");
                Assert.That(new[] { created.TeamNumber, created.PortfolioNumber }, Has.All.GreaterThan(highestNumberAnyRowEverNamed),
                    $"WHAT: the new Team got {created.TeamNumber} and the new Portfolio {created.PortfolioNumber}, expected both above {highestNumberAnyRowEverNamed}, the highest number any row ever named (a deleted Team that a role and a snapshot still name). WHY: a new unit that reuses a number inherits the roles and history of the unit that had it. HOW: start the counter above both old sequences, both tables and every row that names a unit without a foreign key.");
            }
        }

        // --- Reading what is stored ---

        private async Task<IReadOnlyList<UnitReference>> ReferencesThroughForeignKeys(bool afterTheUpgrade)
        {
            var references = new List<UnitReference>();
            // A table the upgrade creates holds no reference the previous release stored; each such record has a check of its own.
            var tables = (await schema.Tables()).Where(table => !afterTheUpgrade || table == TheUnitsTable || tablesBeforeTheUpgrade.Contains(table)).ToList();
            foreach (var table in tables)
            {
                var ownKey = await schema.PrimaryKeyOf(table);
                // An item's holder is a reference a later upgrade adds and fills from the claims; the one-holder scenario checks it.
                foreach (var foreignKey in (await schema.ForeignKeysOf(table)).Where(key => !key.Columns.Any(column => column.Child == "HolderUnitId")))
                {
                    references.AddRange(await ReferencesThrough(table, ownKey, foreignKey, afterTheUpgrade));
                }
            }

            // A row can name its unit through two keys at once (an old database may keep a legacy key beside the
            // current one); it is still one reference.
            return [.. references.Distinct()];
        }

        // Before the upgrade a key into Teams names a level 1 unit and a key into Portfolios a level 2 unit, and the
        // Portfolios' own owning Team is a reference held by a unit. After it, only a key into the units table names a
        // unit; a key still pointing at the kept old tables is reported as such, since nothing reads them any more.
        private async Task<IEnumerable<UnitReference>> ReferencesThrough(string table, IReadOnlyList<string> ownKey, ForeignKey foreignKey, bool afterTheUpgrade)
        {
            var isAKeptSnapshot = TheKeptSnapshotTables.Contains(table);
            var pointsAtTheUnits = foreignKey.Parent == TheUnitsTable;
            var pointsAtASnapshot = TheKeptSnapshotTables.Contains(foreignKey.Parent);
            if ((!pointsAtTheUnits && !pointsAtASnapshot) || (isAKeptSnapshot && afterTheUpgrade))
            {
                return [];
            }

            var isTheUnitsTable = table == TheUnitsTable;
            var rowKey = isTheUnitsTable || isAKeptSnapshot
                ? (isTheUnitsTable ? ["LevelId", "Id"] : ["Id"])
                : ownKey.Where(column => foreignKey.Columns.All(pair => pair.Child != column)).ToList();
            var columns = rowKey.Concat(foreignKey.Columns.Select(pair => pair.Child)).Distinct().ToList();
            var references = new List<UnitReference>();
            foreach (var row in await schema.Rows(table, columns))
            {
                var values = foreignKey.Columns.ToDictionary(pair => pair.Parent, pair => row[pair.Child]);
                if (values.Values.Any(value => value is null))
                {
                    continue;
                }

                var rowName = isAKeptSnapshot ? Unit(table == "Teams" ? 1 : 2, Number(row["Id"]))
                    : isTheUnitsTable ? Unit(Number(row["LevelId"]), Number(row["Id"]))
                    : string.Join("/", rowKey.Select(column => Convert.ToString(row[column], CultureInfo.InvariantCulture)));
                var names = foreignKey.Parent switch
                {
                    "Teams" when !afterTheUpgrade => Unit(1, Number(values["Id"])),
                    "Portfolios" when !afterTheUpgrade => Unit(2, Number(values["Id"])),
                    "Teams" or "Portfolios" => $"row {values["Id"]} of the kept {foreignKey.Parent} table, which nothing reads",
                    _ => Unit(Number(values["LevelId"]), Number(values["Id"])),
                };
                references.Add(new UnitReference(isAKeptSnapshot ? TheUnitsTable : table, rowName, names));
            }

            return references;
        }

        private static int Number(object? stored) => Convert.ToInt32(stored, CultureInfo.InvariantCulture);

        private async Task<IReadOnlyList<UnitReference>> ReferencesWithoutAForeignKey()
        {
            var references = new List<UnitReference>();
            foreach (var (table, numberColumn) in RowsNamingAUnitWithoutAForeignKey)
            {
                foreach (var row in await schema.Rows(table, ["Id", "LevelId", numberColumn]))
                {
                    if (row["LevelId"] is not null && row[numberColumn] is not null)
                    {
                        references.Add(new UnitReference(table, Convert.ToString(row["Id"], CultureInfo.InvariantCulture)!, Unit(Convert.ToInt32(row["LevelId"], CultureInfo.InvariantCulture), Convert.ToInt32(row[numberColumn], CultureInfo.InvariantCulture))));
                    }
                }
            }

            return references;
        }

        // --- Building blocks ---

        private static ServiceProvider Compose(Action<DbContextOptionsBuilder> useTheDatabase)
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton<ICryptoService, FakeCryptoService>();
            services.AddSingleton<ILighthouseClock>(new FakeLighthouseClock(TestToday.FrozenNow));
            services.AddDbContext<LighthouseAppContext>(useTheDatabase);
            services.AddScoped<IRepository<WorkTrackingSystemConnection>, WorkTrackingSystemConnectionRepository>();
            services.AddScoped<IConnectionReader, ConnectionReader>();
            var queue = new QueueThatRunsAtOnce();
            UnitServicesAsTheProductBuildsThem.Register(services, [], queue, new UnitEventsSeen(), new ForecastsAskedFor());

            var provider = services.BuildServiceProvider();
            queue.RunIn(provider.CreateScope);
            return provider;
        }

        private static Dictionary<string, object?> AUnitRow(int number, string name, int doneCutoff, int staleness, string? fingerprint) => new()
        {
            ["Id"] = number,
            ["Name"] = name,
            ["DataRetrievalValue"] = $"project = {name.ToUpperInvariant()}",
            ["WorkTrackingSystemConnectionId"] = 1,
            ["ConcurrencyToken"] = Guid.NewGuid(),
            ["UpdateTime"] = Recorded,
            ["DoneItemsCutoffDays"] = doneCutoff,
            ["StalenessThresholdDays"] = staleness,
            ["FetchFingerprint"] = fingerprint,
        };

        private static Dictionary<string, object?> ARole(int id, int scopeType, int level, int unit) => new()
        {
            ["Id"] = id, ["UserProfileId"] = 1, ["Role"] = 1, ["ScopeType"] = scopeType, ["LevelId"] = level, ["ScopeId"] = unit, ["GrantedAt"] = Recorded,
        };

        private static Dictionary<string, object?> ASnapshot(int id, int ownerType, int level, int unit) => new()
        {
            ["Id"] = id, ["OwnerId"] = unit, ["OwnerType"] = ownerType, ["LevelId"] = level, ["RecordedAt"] = Recorded.AddDays(id), ["BlockedCount"] = 2,
        };

        private static Dictionary<string, object?> AFeature(int id, string name) => new()
        {
            ["Id"] = id, ["Name"] = name, ["ReferenceId"] = $"CHK-{id}", ["ParentReferenceId"] = "", ["OwningTeam"] = "", ["Type"] = "Epic", ["State"] = "In Progress", ["Order"] = "a", ["Tags"] = NoTags, ["AdditionalFieldValues"] = "{}", ["EstimatedSize"] = 0,
        };

        private static Dictionary<string, object?> AReport(int id, string ownerColumn, int owner) => new()
        {
            ["Id"] = id, [ownerColumn] = owner, ["TemplateKey"] = "flow-overview", ["Name"] = $"Report {id}", ["CreatedAt"] = Recorded, ["ShownMetricKeysJson"] = "[]", ["TemplatePayloadJson"] = "{}", ["PayloadSchemaVersion"] = 1, ["ConcurrencyToken"] = Guid.NewGuid(),
        };

        private static string Described(Team? team)
            => team is null ? "not found" : Described(team.Id, team.Name, team.DataRetrievalValue, team.WorkTrackingSystemConnectionId, team.DoneItemsCutoffDays, team.StalenessThresholdDays);

        private static string Described(Portfolio? portfolio)
            => portfolio is null ? "not found" : Described(portfolio.Id, portfolio.Name, portfolio.DataRetrievalValue, portfolio.WorkTrackingSystemConnectionId, portfolio.DoneItemsCutoffDays, portfolio.StalenessThresholdDays);

        private static string Described(int number, string name, string query, int connection, int doneCutoff, int staleness)
            => $"{number} {name} [{query}] connection {connection} done cut-off {doneCutoff} staleness {staleness}";

        private static string Expected((int Number, string Name, int DoneCutoff, int Staleness, string? Fingerprint) unit)
            => Described(unit.Number, unit.Name, $"project = {unit.Name.ToUpperInvariant()}", 1, unit.DoneCutoff, unit.Staleness);

        private static string Unit(int level, int number) => $"unit ({level}, {number})";

        private static int NumberIn(string names)
        {
            var inner = names[(names.IndexOf(',', StringComparison.Ordinal) + 1)..].TrimEnd(')').Trim();
            return int.TryParse(inner, CultureInfo.InvariantCulture, out var number) ? number : 0;
        }

        private static List<string> Sorted(IEnumerable<UnitReference> references) => references.Select(reference => reference.ToString()).Order(StringComparer.Ordinal).ToList();
    }

    internal sealed record ForeignKey(string Parent, IReadOnlyList<(string Child, string Parent)> Columns);

    /// <summary>
    /// Reads and writes the stored tables in plain SQL on either provider, so a table the model no longer maps is
    /// still seen as it is. Missing values of a column that cannot be empty are filled with a neutral value of its
    /// type, so a seed names only what the scenario is about.
    /// </summary>
    internal sealed class StoredSchema(ServiceProvider services)
    {
        private static readonly DateTime Neutral = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        private readonly Dictionary<string, int> highestIdInserted = [];

        private HashSet<string> tablesSeen = [];

        private bool? onSqlite;

        public bool KnowsTable(string table) => tablesSeen.Contains(table);

        public async Task<IReadOnlyList<string>> Tables()
        {
            var tables = await Scalars(await IsSqlite()
                ? """SELECT name FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite_%' AND name NOT LIKE '__EF%'"""
                : """SELECT table_name::text FROM information_schema.tables WHERE table_schema = current_schema() AND table_type = 'BASE TABLE' AND table_name NOT LIKE '__EF%'""");
            tablesSeen = tables.Select(table => (string)table!).ToHashSet();
            return [.. tablesSeen.Order(StringComparer.Ordinal)];
        }

        public async Task<IReadOnlyList<string>> PrimaryKeyOf(string table)
        {
            var columns = await Scalars(await IsSqlite()
                ? $"SELECT name FROM pragma_table_info('{table}') WHERE pk > 0 ORDER BY pk"
                : $"""
                   SELECT a.attname::text FROM pg_index i JOIN pg_class t ON t.oid = i.indrelid JOIN pg_namespace n ON n.oid = t.relnamespace
                   CROSS JOIN LATERAL unnest(i.indkey) WITH ORDINALITY AS k(attnum, ord) JOIN pg_attribute a ON a.attrelid = t.oid AND a.attnum = k.attnum
                   WHERE i.indisprimary AND t.relname = '{table}' AND n.nspname = current_schema() ORDER BY k.ord
                   """);
            return [.. columns.Select(column => (string)column!)];
        }

        public async Task<IReadOnlyList<ForeignKey>> ForeignKeysOf(string table)
        {
            var rows = await Query(await IsSqlite()
                ? $"""SELECT id, "table", "from", "to" FROM pragma_foreign_key_list('{table}') ORDER BY id, seq"""
                : $"""
                   SELECT c.conname::text, p.relname::text, a.attname::text, pa.attname::text FROM pg_constraint c
                   JOIN pg_class t ON t.oid = c.conrelid JOIN pg_class p ON p.oid = c.confrelid JOIN pg_namespace n ON n.oid = t.relnamespace
                   CROSS JOIN LATERAL unnest(c.conkey, c.confkey) WITH ORDINALITY AS k(child, parent, ord)
                   JOIN pg_attribute a ON a.attrelid = c.conrelid AND a.attnum = k.child JOIN pg_attribute pa ON pa.attrelid = c.confrelid AND pa.attnum = k.parent
                   WHERE c.contype = 'f' AND t.relname = '{table}' AND n.nspname = current_schema() ORDER BY c.conname, k.ord
                   """);
            var foreignKeys = new List<ForeignKey>();
            foreach (var group in rows.GroupBy(row => Convert.ToString(row[0], CultureInfo.InvariantCulture)))
            {
                var parent = (string)group.First()[1]!;
                var parentKey = await PrimaryKeyOf(parent);
                var pairs = group.Select((row, position) => ((string)row[2]!, row[3] as string ?? parentKey[position])).ToList();
                foreignKeys.Add(new ForeignKey(parent, pairs));
            }

            return foreignKeys;
        }

        public async Task<IReadOnlyList<Dictionary<string, object?>>> Rows(string table, IReadOnlyList<string> columns)
        {
            var rows = await Query($"""SELECT {string.Join(", ", columns.Select(column => $"\"{column}\""))} FROM "{table}" """);
            return [.. rows.Select(row => columns.Select((column, position) => (column, row[position])).ToDictionary(pair => pair.column, pair => pair.Item2))];
        }

        public async Task<IReadOnlyList<int>> NumbersIn(string table)
            => [.. (await Rows(table, ["Id"])).Select(row => Convert.ToInt32(row["Id"], CultureInfo.InvariantCulture))];

        /// <summary>The units stored in the units table, or none when there is no such table.</summary>
        public async Task<IReadOnlyList<string>> UnitsIn(string unitsTable)
        {
            if (!(await Tables()).Contains(unitsTable))
            {
                return [];
            }

            return [.. (await Rows(unitsTable, ["LevelId", "Id"])).Select(row => $"unit ({Convert.ToInt32(row["LevelId"], CultureInfo.InvariantCulture)}, {Convert.ToInt32(row["Id"], CultureInfo.InvariantCulture)})")];
        }

        /// <summary>Whether a table outside the excluded ones, keyed into the units table, holds a row for this unit with this value.</summary>
        public async Task<bool> SomeRecordOfTheUnitHolds(string unit, string value, string unitsTable, IReadOnlyCollection<string> excluded)
        {
            foreach (var table in (await Tables()).Where(table => !excluded.Contains(table)))
            {
                foreach (var foreignKey in (await ForeignKeysOf(table)).Where(key => key.Parent == unitsTable))
                {
                    var allColumns = await ColumnsOf(table);
                    var rows = await Rows(table, [.. allColumns.Select(column => column.Name)]);
                    var level = foreignKey.Columns.First(pair => pair.Parent == "LevelId").Child;
                    var number = foreignKey.Columns.First(pair => pair.Parent == "Id").Child;
                    if (rows.Any(row => $"unit ({Convert.ToInt32(row[level], CultureInfo.InvariantCulture)}, {Convert.ToInt32(row[number], CultureInfo.InvariantCulture)})" == unit
                                        && row.Values.Any(stored => stored is string text && text == value)))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public async Task Insert(string table, Dictionary<string, object?> given)
        {
            var sqlite = await IsSqlite();
            var columns = await ColumnsOf(table);
            var values = new List<(string Column, object? Value, string Type)>();
            foreach (var column in columns)
            {
                if (given.TryGetValue(column.Name, out var value))
                {
                    values.Add((column.Name, value, column.Type));
                }
                else if (column.NotNull && !column.HasDefault)
                {
                    values.Add((column.Name, NeutralValueOf(column.Type, sqlite), column.Type));
                }
            }

            var unknown = given.Keys.Except(columns.Select(column => column.Name)).ToList();
            if (unknown.Count > 0)
            {
                throw new InvalidOperationException($"The seed names columns that {table} does not have in the previous release: {string.Join(", ", unknown)}.");
            }

            using var scope = services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = await Opened(context);
            await using var command = connection.CreateCommand();
            command.CommandText = $"""INSERT INTO "{table}" ({string.Join(", ", values.Select(value => $"\"{value.Column}\""))}) VALUES ({string.Join(", ", values.Select((value, position) => Placeholder(position, value.Type, sqlite)))})""";
            for (var position = 0; position < values.Count; position++)
            {
                var parameter = command.CreateParameter();
                parameter.ParameterName = $"@p{position}";
                parameter.Value = Bound(values[position].Value, values[position].Type, sqlite) ?? DBNull.Value;
                command.Parameters.Add(parameter);
            }

            await command.ExecuteNonQueryAsync();

            if (given.TryGetValue("Id", out var id) && id is int number)
            {
                highestIdInserted[table] = Math.Max(number, highestIdInserted.GetValueOrDefault(table));
            }
        }

        /// <summary>Where the database had given the ids itself, its sequence would stand at the highest one; Postgres does not move it for an id given in the insert.</summary>
        public async Task SetSequencesToTheHighestNumberStored()
        {
            if (await IsSqlite())
            {
                return;
            }

            foreach (var (table, highest) in highestIdInserted)
            {
                await Execute($"""SELECT setval(pg_get_serial_sequence('"{table}"', 'Id'), {highest}) WHERE pg_get_serial_sequence('"{table}"', 'Id') IS NOT NULL""");
            }
        }

        /// <summary>
        /// An earlier release rebuilt tables on SQLite, and a rebuild restarts the table's sequence from the rows left in
        /// it: a deleted unit that roles or snapshots still name is then no longer remembered by the sequence. Postgres
        /// keeps its sequence, so there the deleted number is still remembered.
        /// </summary>
        public async Task ForgetDeletedNumbersAsATableRebuildDoesOnSqlite(string table)
        {
            if (await IsSqlite())
            {
                await Execute($"""UPDATE sqlite_sequence SET seq = (SELECT MAX("Id") FROM "{table}") WHERE name = '{table}'""");
            }
        }

        public async Task Execute(string sql)
        {
            using var scope = services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = await Opened(context);
            await using var command = connection.CreateCommand();
            command.CommandText = sql;
            await command.ExecuteNonQueryAsync();
        }

        private async Task<IReadOnlyList<(string Name, string Type, bool NotNull, bool HasDefault)>> ColumnsOf(string table)
        {
            var rows = await Query(await IsSqlite()
                ? $"SELECT name, type, \"notnull\", dflt_value FROM pragma_table_info('{table}')"
                : $"""SELECT column_name::text, data_type::text, CASE WHEN is_nullable = 'NO' THEN 1 ELSE 0 END, COALESCE(column_default, CASE WHEN is_identity = 'YES' THEN 'identity' END) FROM information_schema.columns WHERE table_schema = current_schema() AND table_name = '{table}' ORDER BY ordinal_position""");
            return [.. rows.Select(row => ((string)row[0]!, ((string)row[1]!).ToUpperInvariant(), Convert.ToInt64(row[2], CultureInfo.InvariantCulture) == 1, row[3] is not null))];
        }

        private static object NeutralValueOf(string type, bool sqlite)
        {
            if (sqlite)
            {
                return type.Contains("INT", StringComparison.Ordinal) ? 0L : type is "REAL" or "NUMERIC" ? 0.0 : "[]";
            }

            return type switch
            {
                "INTEGER" or "BIGINT" or "SMALLINT" => 0,
                "DOUBLE PRECISION" or "REAL" or "NUMERIC" => 0.0,
                "BOOLEAN" => false,
                "UUID" => Guid.NewGuid(),
                "TIMESTAMP WITH TIME ZONE" or "TIMESTAMP WITHOUT TIME ZONE" or "DATE" => Neutral,
                "INTERVAL" => TimeSpan.Zero,
                "BYTEA" => Array.Empty<byte>(),
                "ARRAY" => Array.Empty<string>(),
                _ => "[]",
            };
        }

        private static string Placeholder(int position, string type, bool sqlite)
            => !sqlite && type is "JSON" or "JSONB" ? $"CAST(@p{position} AS {type.ToLowerInvariant()})" : $"@p{position}";

        private static object? Bound(object? value, string type, bool sqlite) => value switch
        {
            Guid guid when sqlite => guid.ToString().ToUpperInvariant(),
            string[] list when sqlite => System.Text.Json.JsonSerializer.Serialize(list),
            // A seed shared with SQLite gives a list as SQLite stores it, JSON text; Postgres stores it as an array.
            string json when !sqlite && (type.Equals("ARRAY", StringComparison.OrdinalIgnoreCase) || type.EndsWith("[]", StringComparison.Ordinal)) => System.Text.Json.JsonSerializer.Deserialize<string[]>(json),
            DateTime date when sqlite => date.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
            DateTime date when type == "TIMESTAMP WITHOUT TIME ZONE" => DateTime.SpecifyKind(date, DateTimeKind.Unspecified),
            DateTime date when type == "DATE" => DateOnly.FromDateTime(date),
            int number when !sqlite && type == "BOOLEAN" => number != 0,
            bool flag when !sqlite && type is "INTEGER" or "SMALLINT" or "BIGINT" => flag ? 1 : 0,
            _ => value,
        };

        private async Task<IReadOnlyList<object?>> Scalars(string sql) => [.. (await Query(sql)).Select(row => row[0])];

        private async Task<IReadOnlyList<object?[]>> Query(string sql)
        {
            using var scope = services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = await Opened(context);
            await using var command = connection.CreateCommand();
            command.CommandText = sql;
            await using var reader = await command.ExecuteReaderAsync();
            var rows = new List<object?[]>();
            while (await reader.ReadAsync())
            {
                var row = new object?[reader.FieldCount];
                for (var position = 0; position < reader.FieldCount; position++)
                {
                    row[position] = reader.IsDBNull(position) ? null : reader.GetValue(position);
                }

                rows.Add(row);
            }

            return rows;
        }

        private async Task<bool> IsSqlite()
        {
            if (onSqlite is null)
            {
                using var scope = services.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                onSqlite = context.Database.IsSqlite();
            }

            return onSqlite.Value;
        }

        private static async Task<DbConnection> Opened(LighthouseAppContext context)
        {
            var connection = context.Database.GetDbConnection();
            if (connection.State != System.Data.ConnectionState.Open)
            {
                await connection.OpenAsync();
            }

            return connection;
        }
    }
}
