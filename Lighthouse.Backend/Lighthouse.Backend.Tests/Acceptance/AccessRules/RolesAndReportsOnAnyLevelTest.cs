using System.Collections;
using System.Data.Common;
using System.Globalization;
using System.Security.Claims;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.Reports.Application;
using Lighthouse.Backend.Modules.Reports.Application.Metrics;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Tests.API.Integration.Reports;
using Lighthouse.Backend.Tests.StoredData;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.AccessRules
{
    /// <summary>
    /// Roles and reports on every level, at the application services with no web host. The organization has three
    /// levels: the Team Atlas, the Initiatives Checkout and Payments, and the Programs Digital and Growth above them.
    /// A report on a Program saves and reads back under the Program; reports an earlier release stored name their owner
    /// by level and unit once upgraded; the access summary names each administered unit by level and number while the
    /// old lists stay filled; and a role on one unit gives nothing on any other unit, below or above.
    /// </summary>
    [TestFixture]
    public class RolesAndReportsOnAnyLevelTest
    {
        private const string LastMigrationBeforeReportOwnersByUnit = "20261214111035_RelaxUpperUnitLevelChecks";

        private const string Alex = "oidc|alex-chen";

        private const string Ines = "oidc|ines-moreau";

        private static readonly DateOnly Today = new(2026, 10, 2);

        private static readonly LevelId Initiatives = LevelId.Portfolio;

        private static readonly LevelId Programs = LevelId.FromNumber(3);

        private static readonly string[] CycleTimeShown = [CycleTimeReportMetric.MetricKey];

        private ServicePortHarness? harness;

        private string? upgradedDatabase;

        [TearDown]
        public void RemoveTheScenariosDatabase()
        {
            harness?.Dispose();
            if (upgradedDatabase is not null)
            {
                SqliteConnection.ClearAllPools();
                File.Delete(upgradedDatabase);
            }
        }

        [Test]
        public async Task A_report_created_on_a_Program_saves_and_reads_back_under_that_Program()
        {
            GivenTheReportServices();
            var digital = GivenAnUpperUnit(Programs, "Digital");

            var created = await WhenAReportIsCreatedFor(digital, "Digital at engagement start");

            ThenTheReportReadsBackUnder(digital, created, "Digital at engagement start");
        }

        [Test]
        public async Task Reports_stored_before_the_upgrade_name_their_owner_by_level_and_unit_once_upgraded()
        {
            var stored = await GivenATeamReportAndAPortfolioReportStoredByTheReleaseBefore();

            await WhenTheInstallationIsUpgraded(stored);

            await ThenTheReportsNameTheirOwnerByLevelAndUnit(stored);
        }

        [Test]
        public async Task Admin_on_a_Program_and_an_Initiative_is_listed_by_level_and_number_and_reaches_no_other_unit()
        {
            var organization = GivenTheThreeLevelOrganization();
            await GivenInesIsMadeAdminOf(organization.Digital, organization.Checkout);

            var summary = await WhenInesReadsHerAccessSummary();

            await ThenTheSummaryNamesExactlyTheAdministeredUnits(summary, organization);
        }

        /// <summary>
        /// L3: no rule on one unit gives anything on another unit, below or above. Organizations of 2 to 4 levels, 1 to 3
        /// units per level, up to 6 unit grants of Viewer or Admin, with a fixed seed printed on failure; a failing case is
        /// shrunk by dropping grants, then units, then levels. The first case is a grant on a Program with Initiatives below
        /// it, the case a role reaching the units one level below would break.
        /// </summary>
        [Test]
        public async Task L3_a_role_on_one_unit_gives_nothing_on_any_other_unit_of_any_level()
        {
            const int seed = 6854;
            var random = new Random(seed);
            var cases = new List<AnOrganization> { new([1, 2, 1], [new AGrant(3, 0, true)]) };
            for (var i = 0; i < 12; i++)
            {
                cases.Add(AnOrganization.Generate(random));
            }

            foreach (var organization in cases)
            {
                if ((await WhereAccessDiffersFromTheGrants(organization)).Count == 0)
                {
                    continue;
                }

                var smallest = await Shrunk(organization);
                Assert.Fail($"WHAT: with seed {seed}, the organization {smallest} gives access that differs from its grants: "
                    + $"{string.Join("; ", await WhereAccessDiffersFromTheGrants(smallest))}. WHY: a role on one unit reaches neither "
                    + "the units below it nor the units above it. HOW: decide access on a unit from the roles held on exactly that unit.");
            }
        }

        // --- Given ---

        private void GivenTheReportServices()
        {
            harness = new ServicePortHarness(services =>
            {
                foreach (var registration in ReportsAtThePortTest.WhatItRegisters)
                {
                    services.Add(registration);
                }
            });
        }

        private void GivenTheAccessServices()
        {
            harness = new ServicePortHarness(services =>
            {
                services.AddSingleton(Options.Create(new AuthorizationConfiguration { Enabled = true, GroupClaimName = "groups" }));
                services.AddSingleton(AValidPremiumLicence());
                services.AddSingleton(TimeProvider.System);
                services.AddScoped<ICurrentUserProfileService, PeopleWhoSignedInBefore>();
                services.AddScoped<IRbacAdministrationService, RbacAdministrationService>();
            });

            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var alex = new UserProfile { Subject = Alex, SubjectClaimType = "sub", DisplayName = "Alex Chen" };
            context.UserProfiles.AddRange(alex, new UserProfile { Subject = Ines, SubjectClaimType = "sub", DisplayName = "Ines Moreau" });
            context.SaveChanges();

            // Until a System Admin exists, every signed-in person may set the installation up, so no role on a unit would matter.
            context.UserPermissions.Add(new UserPermission { UserProfileId = alex.Id, Role = UserRole.SystemAdmin, ScopeType = PermissionScopeType.System, ScopeId = null });
            context.SaveChanges();
        }

        private ThreeLevels GivenTheThreeLevelOrganization()
        {
            GivenTheAccessServices();
            return new ThreeLevels(
                GivenATeam("Atlas"),
                GivenAnUpperUnit(Initiatives, "Checkout"),
                GivenAnUpperUnit(Initiatives, "Payments"),
                GivenAnUpperUnit(Programs, "Digital"),
                GivenAnUpperUnit(Programs, "Growth"));
        }

        private UnitId GivenATeam(string name)
        {
            using var scope = TheHarness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var team = new Team
            {
                Name = name,
                StoredOn = AConnection(name),
                DataRetrievalValue = $"team = {name}",
                WorkItemTypes = ["User Story", "Bug"],
                ToDoStates = ["To Do"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
            };
            context.Teams.Add(team);
            context.SaveChanges();
            return UnitId.ForTeam(team.Id);
        }

        private UnitId GivenAnUpperUnit(LevelId level, string name)
        {
            using var scope = TheHarness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var unit = new Portfolio
            {
                Name = name,
                StoredOn = AConnection(name),
                DataRetrievalValue = $"project = PAY AND unit = {name}",
                WorkItemTypes = ["Epic"],
                ToDoStates = ["To Do"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
            };
            if (level != Initiatives)
            {
                unit.PlaceOnUpperLevel(level);
            }

            context.Portfolios.Add(unit);
            context.SaveChanges();
            return new UnitId(level, unit.Id);
        }

        private async Task GivenInesIsMadeAdminOf(params UnitId[] units)
        {
            foreach (var unit in units)
            {
                var given = await GivenInesHolds(unit, admin: true);
                Assert.That(given.Succeeded, Is.True, $"WHAT: making Ines Admin of {unit} was refused ({given.Message}). WHY: the scenario needs her to administer that unit. HOW: let a unit's role be set on any level.");
            }
        }

        private Task<RbacOperationResult> GivenInesHolds(UnitId unit, bool admin)
        {
            var profile = InesProfileId();
            return unit.IsTeam
                ? Port(port => port.SetTeamMemberRoleAsync(profile, unit.Number, admin ? UserRole.TeamAdmin : UserRole.Viewer))
                : Port(port => port.SetPortfolioMemberRoleAsync(profile, unit.Number, admin ? UserRole.PortfolioAdmin : UserRole.Viewer));
        }

        private async Task<StoredBeforeTheUpgrade> GivenATeamReportAndAPortfolioReportStoredByTheReleaseBefore()
        {
            upgradedDatabase = Path.Combine(Path.GetTempPath(), $"report-owners-{Guid.NewGuid():N}.db");
            var services = TheUpgradeServices(upgradedDatabase);
            using (var scope = services.CreateScope())
            {
                await scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().GetService<IMigrator>().MigrateAsync(LastMigrationBeforeReportOwnersByUnit);
            }

            var schema = new StoredSchema(services);
            await schema.Insert("WorkTrackingSystemConnections", new() { ["Id"] = 1, ["Name"] = "Jira Cloud", ["WorkTrackingSystem"] = (int)WorkTrackingSystems.Jira, ["AuthenticationMethodKey"] = "jira.cloud", ["ConcurrencyToken"] = Guid.NewGuid() });
            await schema.Insert("OrganisationStructures", new() { ["Id"] = 1, ["ConcurrencyToken"] = Guid.NewGuid() });
            await schema.Insert("Levels", new() { ["Key"] = 1, ["Ordinal"] = 1, ["OrganisationStructureId"] = 1, ["UnitSingular"] = "Team", ["UnitPlural"] = "Teams", ["ItemSingular"] = "Work Item", ["ItemPlural"] = "Work Items" });
            await schema.Insert("Levels", new() { ["Key"] = 2, ["Ordinal"] = 2, ["OrganisationStructureId"] = 1, ["UnitSingular"] = "Portfolio", ["UnitPlural"] = "Portfolios", ["ItemSingular"] = "Feature", ["ItemPlural"] = "Features" });
            await schema.Insert("Units", AStoredUnit(1, 7, "Team", "Atlas"));
            await schema.Insert("Units", AStoredUnit(2, 5, "Portfolio", "Checkout"));
            await schema.Insert("Reports", AStoredReport(1, "TeamId", 7));
            await schema.Insert("Reports", AStoredReport(2, "PortfolioId", 5));
            await services.DisposeAsync();
            return new StoredBeforeTheUpgrade(upgradedDatabase, TeamReport: 1, Team: 7, PortfolioReport: 2, Portfolio: 5);
        }

        // --- When ---

        private async Task<ReportOutcome<ReportRead>> WhenAReportIsCreatedFor(UnitId unit, string name)
        {
            var owner = TheOwnerOf(unit);
            using var scope = TheHarness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<IReportCommands>().Create(
                owner, new NewReport(ThenAndNowTemplate.TemplateKey, name, CycleTimeShown, new NewThenAndNow(Today.AddDays(-30), 30, null)));
        }

        private static async Task WhenTheInstallationIsUpgraded(StoredBeforeTheUpgrade stored)
        {
            await using var services = TheUpgradeServices(stored.DatabaseFile);
            using var scope = services.CreateScope();
            await scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Database.MigrateAsync();
        }

        private Task<UserAuthorizationSummary> WhenInesReadsHerAccessSummary() => Port(port => port.GetAuthorizationSummaryAsync(InesSignedIn()));

        // --- Then ---

        private void ThenTheReportReadsBackUnder(UnitId unit, ReportOutcome<ReportRead> created, string name)
        {
            Assert.That(created.Status, Is.EqualTo(ReportOutcomeStatus.Done), $"WHAT: creating a report on the Program {unit} answered {created.Status} {created.Code}. WHY: a unit on any level above the Teams has a Reports tab that works as on level 2. HOW: store the report under its owner's level and number, with no check that the owner sits on level 2.");
            var read = TheReport(unit, created.Value!.Id);
            var row = TheStoredOwnerColumnsOf(created.Value.Id);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(read.Name, Is.EqualTo(name), "WHAT: the report read back has another name. WHY: it is the report just created. HOW: read the report the create stored.");
                Assert.That(ValueOf(read, "OwnerLevel"), Is.EqualTo(3), "WHAT: the report read back does not say its owner sits on level 3. WHY: clients tell a Program's report from an Initiative's by the owner's level, since both kinds are upper units. HOW: answer OwnerLevel, the owner's level number.");
                Assert.That(read.OwnerId, Is.EqualTo(unit.Number), "WHAT: the report read back names another unit number. WHY: the report belongs to the Program it was created on. HOW: answer the owner's unit number.");
#pragma warning disable CS0618 // The old owner kind is still served to clients that do not read the owner's level yet.
                Assert.That(read.OwnerKind, Is.EqualTo(ReportOwnerKind.Portfolio), "WHAT: the old owner kind of a Program's report is not Portfolio. WHY: clients that read only the old kind take every upper unit for a Portfolio. HOW: fill the old kind by leaf or upper unit.");
#pragma warning restore CS0618
                Assert.That(row, Is.EqualTo($"owner (3, {unit.Number}), old Team none, old Portfolio {unit.Number} on level 3"), "WHAT: the stored report does not name its owner by level and unit, or leaves the old owner columns empty. WHY: the report must be found under its unit on any level, and a rollback to the release before still reads the reports it knows. HOW: write the owner's level and number, and the old Portfolio column with the unit's level for an upper unit.");
            }
        }

        private static async Task ThenTheReportsNameTheirOwnerByLevelAndUnit(StoredBeforeTheUpgrade stored)
        {
            await using var connection = new SqliteConnection($"Data Source={stored.DatabaseFile};Pooling=False");
            await connection.OpenAsync();
            var hasTheColumns = (long)Scalar(connection, "SELECT COUNT(*) FROM pragma_table_info('Reports') WHERE name IN ('OwnerLevelId', 'OwnerUnitId')")! == 2;
            Assert.That(hasTheColumns, Is.True, "WHAT: after the upgrade the reports have no owner level and owner unit columns. WHY: a report names its owner by level and unit, so a unit on any level can hold one. HOW: add OwnerLevelId and OwnerUnitId to the reports and fill them from the old owner columns.");

            var owners = new List<string>();
            await using (var command = connection.CreateCommand())
            {
                command.CommandText = """SELECT "Id", "OwnerLevelId", "OwnerUnitId" FROM "Reports" ORDER BY "Id" """;
                await using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    owners.Add($"report {reader.GetInt32(0)}: owner ({reader.GetInt32(1)}, {reader.GetInt32(2)})");
                }
            }

            Assert.That(owners, Is.EqualTo(new[] { $"report {stored.TeamReport}: owner (1, {stored.Team})", $"report {stored.PortfolioReport}: owner (2, {stored.Portfolio})" }), "WHAT: a report stored before the upgrade names another owner than its Team or its Portfolio. WHY: an upgrade keeps every report with the unit it was created for. HOW: fill the owner from the Team column with the Teams' level, else from the Portfolio column with its stored level.");
        }

        private async Task ThenTheSummaryNamesExactlyTheAdministeredUnits(UserAuthorizationSummary summary, ThreeLevels organization)
        {
            var reach = await WhatInesMayDoOn(organization.All);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(AdminUnitsOf(summary), Is.EquivalentTo(new[] { $"(3, {organization.Digital.Number})", $"(2, {organization.Checkout.Number})" }), "WHAT: the access summary does not list Digital on level 3 and Checkout on level 2 as administered units. WHY: the browser shows a unit's Settings and Access tabs from this list, and a number alone cannot say on which level the unit sits. HOW: answer AdminUnits, each with its level and number.");
#pragma warning disable CS0618 // The old lists are still served to clients that do not read the admin units yet.
                Assert.That(summary.AdminPortfolioIds, Is.EquivalentTo(new[] { organization.Digital.Number, organization.Checkout.Number }), "WHAT: the old list of administered Portfolios does not hold both upper units. WHY: old clients still read it until the deprecated routes go. HOW: derive it from the admin units on every upper level.");
                Assert.That(summary.AdminTeamIds, Is.Empty, "WHAT: the old list of administered Teams holds a Team. WHY: Ines administers no Team. HOW: derive it from the admin units on the Teams level.");
#pragma warning restore CS0618
                Assert.That(reach, Is.EqualTo(new[]
                {
                    $"Atlas {organization.Atlas}: nothing",
                    $"Checkout {organization.Checkout}: change",
                    $"Payments {organization.Payments}: nothing",
                    $"Digital {organization.Digital}: change",
                    $"Growth {organization.Growth}: nothing",
                }), "WHAT: Ines's reach differs from the two units she administers. WHY: a role on one unit gives nothing on the units below it, above it or beside it. HOW: decide access on a unit from the roles held on exactly that unit.");
            }
        }

        // --- The law's cases ---

        private async Task<IReadOnlyList<string>> WhereAccessDiffersFromTheGrants(AnOrganization organization)
        {
            harness?.Dispose();
            GivenTheAccessServices();
            var units = new List<UnitId>();
            for (var level = 1; level <= organization.UnitsPerLevel.Count; level++)
            {
                for (var place = 0; place < organization.UnitsPerLevel[level - 1]; place++)
                {
                    units.Add(level == 1 ? GivenATeam($"Team {place}") : GivenAnUpperUnit(LevelId.FromNumber(level), $"Unit {level}.{place}"));
                }
            }

            UnitId UnitAt(AGrant grant) => units.Where(unit => unit.Level == LevelId.FromNumber(grant.Level)).ElementAt(grant.Place);
            var differences = new List<string>();
            foreach (var grant in organization.Grants)
            {
                var given = await GivenInesHolds(UnitAt(grant), grant.Admin);
                if (!given.Succeeded)
                {
                    differences.Add($"{UnitAt(grant)}: the role was refused ({given.Message})");
                }
            }

            foreach (var unit in units)
            {
                var held = organization.Grants.Where(grant => UnitAt(grant) == unit).ToList();
                var expected = held.Any(grant => grant.Admin) ? "change" : held.Count > 0 ? "read" : "nothing";
                var actual = await WhatInesMayDoOn(unit);
                if (actual != expected)
                {
                    differences.Add($"{unit}: expected {expected}, got {actual}");
                }
            }

            return differences;
        }

        private async Task<AnOrganization> Shrunk(AnOrganization failing)
        {
            var current = failing;
            var shrinking = true;
            while (shrinking)
            {
                shrinking = false;
                foreach (var smaller in current.Smaller())
                {
                    if ((await WhereAccessDiffersFromTheGrants(smaller)).Count > 0)
                    {
                        current = smaller;
                        shrinking = true;
                        break;
                    }
                }
            }

            return current;
        }

        // --- Reading what the services answer ---

        private ServicePortHarness TheHarness => harness ?? throw new InvalidOperationException("The scenario builds its services first.");

        private async Task<IReadOnlyList<string>> WhatInesMayDoOn(IReadOnlyList<(string Name, UnitId Unit)> units)
        {
            var reach = new List<string>();
            foreach (var (name, unit) in units)
            {
                reach.Add($"{name} {unit}: {await WhatInesMayDoOn(unit)}");
            }

            return reach;
        }

        private async Task<string> WhatInesMayDoOn(UnitId unit)
        {
            var ines = InesSignedIn();
            var writes = unit.IsTeam ? await Port(port => port.CanWriteTeamAsync(ines, unit.Number)) : await Port(port => port.CanWritePortfolioAsync(ines, unit.Number));
            var reads = unit.IsTeam ? await Port(port => port.CanReadTeamAsync(ines, unit.Number)) : await Port(port => port.CanReadPortfolioAsync(ines, unit.Number));
            return writes ? "change" : reads ? "read" : "nothing";
        }

        private ReportRead TheReport(UnitId unit, int reportId)
        {
            var owner = TheOwnerOf(unit);
            using var scope = TheHarness.NewScope();
            var read = scope.ServiceProvider.GetRequiredService<IReportQueries>().Get(owner, reportId);
            Assert.That(read.Status, Is.EqualTo(ReportOutcomeStatus.Done), $"WHAT: the report just created on {unit} could not be read back ({read.Status} {read.Code}). WHY: a report is read under the unit that owns it. HOW: find reports by their owner's level and number.");
            return read.Value!;
        }

        private string TheStoredOwnerColumnsOf(int reportId)
        {
            using var scope = TheHarness.NewScope();
            var connection = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Database.GetDbConnection();
            connection.Open();
            var hasTheColumns = (long)Scalar(connection, "SELECT COUNT(*) FROM pragma_table_info('Reports') WHERE name IN ('OwnerLevelId', 'OwnerUnitId')")! == 2;
            if (!hasTheColumns)
            {
                return "the reports have no owner level and owner unit columns";
            }

            using var command = connection.CreateCommand();
            command.CommandText = $"""SELECT "OwnerLevelId", "OwnerUnitId", "TeamId", "PortfolioId", "PortfolioLevelId" FROM "Reports" WHERE "Id" = {reportId.ToString(CultureInfo.InvariantCulture)}""";
            using var reader = command.ExecuteReader();
            reader.Read();
            string Number(int column) => reader.IsDBNull(column) ? "none" : Convert.ToString(reader.GetValue(column), CultureInfo.InvariantCulture)!;
            return $"owner ({Number(0)}, {Number(1)}), old Team {Number(2)}, old Portfolio {Number(3)} on level {Number(4)}";
        }

        /// <summary>The report owner named by its unit, so an owner type that cannot name a unit yet is a failed expectation, not a build error.</summary>
        private static ReportOwner TheOwnerOf(UnitId unit)
        {
            var byUnit = typeof(ReportOwner).GetConstructor([typeof(UnitId)]);
            Assert.That(byUnit, Is.Not.Null, $"WHAT: a report owner cannot be named by its unit {unit}. WHY: a report belongs to a unit on any level, and a Team or Portfolio kind cannot name a unit above level 2. HOW: let the report owner carry the unit's level and number.");
            return (ReportOwner)byUnit!.Invoke([unit]);
        }

        /// <summary>A field of an answer by its wire name, so a field the answer does not have yet is a failed expectation, not a build error.</summary>
        private static object? ValueOf(object answer, string field) => answer.GetType().GetProperty(field)?.GetValue(answer);

        private static IReadOnlyList<string> AdminUnitsOf(UserAuthorizationSummary summary)
        {
            if (ValueOf(summary, "AdminUnits") is not IEnumerable units)
            {
                return ["the summary has no admin units"];
            }

            return [.. units.Cast<object>().Select(unit => $"({ValueOf(unit, "Level")}, {ValueOf(unit, "Number")})")];
        }

        private int InesProfileId()
        {
            using var scope = TheHarness.NewScope();
            return scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().UserProfiles.Single(profile => profile.Subject == Ines).Id;
        }

        private static ClaimsPrincipal InesSignedIn() => new(new ClaimsIdentity([new Claim("sub", Ines)], "oidc"));

        private async Task<T> Port<T>(Func<IRbacAdministrationService, Task<T>> step)
        {
            using var scope = TheHarness.NewScope();
            return await step(scope.ServiceProvider.GetRequiredService<IRbacAdministrationService>());
        }

        private static ServiceProvider TheUpgradeServices(string databaseFile)
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton<ICryptoService, FakeCryptoService>();
            services.AddSingleton<ILighthouseClock>(new FakeLighthouseClock(TestToday.FrozenNow));
            services.AddDbContext<LighthouseAppContext>(options => options.UseSqlite($"Data Source={databaseFile};Pooling=False", DatabaseConfigurator.ConfigureSqlite));
            return services.BuildServiceProvider();
        }

        private static Dictionary<string, object?> AStoredUnit(int level, int number, string kind, string name) => new()
        {
            ["LevelId"] = level, ["Id"] = number, ["Kind"] = kind, ["Name"] = name, ["DataRetrievalValue"] = $"project = {name.ToUpperInvariant()}", ["WorkTrackingSystemConnectionId"] = 1, ["ConcurrencyToken"] = Guid.NewGuid(), ["UpdateTime"] = TestToday.FrozenNow.UtcDateTime,
        };

        private static Dictionary<string, object?> AStoredReport(int id, string ownerColumn, int owner) => new()
        {
            ["Id"] = id, [ownerColumn] = owner, ["TemplateKey"] = ThenAndNowTemplate.TemplateKey, ["Name"] = $"Report {id}", ["CreatedAt"] = TestToday.FrozenNow.UtcDateTime, ["ShownMetricKeysJson"] = "[]", ["TemplatePayloadJson"] = "{}", ["PayloadSchemaVersion"] = 1, ["ConcurrencyToken"] = Guid.NewGuid(),
        };

        private static object? Scalar(DbConnection connection, string sql)
        {
            using var command = connection.CreateCommand();
            command.CommandText = sql;
            return command.ExecuteScalar();
        }

        private static WorkTrackingSystemConnection AConnection(string name)
            => new() { Name = $"{name} connection {Guid.NewGuid():N}", WorkTrackingSystem = WorkTrackingSystems.Jira };

        private static ILicenseService AValidPremiumLicence()
        {
            var licence = new Mock<ILicenseService>();
            licence.Setup(service => service.CanUsePremiumFeatures()).Returns(true);
            return licence.Object;
        }

        private sealed record ThreeLevels(UnitId Atlas, UnitId Checkout, UnitId Payments, UnitId Digital, UnitId Growth)
        {
            public IReadOnlyList<(string Name, UnitId Unit)> All => [("Atlas", Atlas), ("Checkout", Checkout), ("Payments", Payments), ("Digital", Digital), ("Growth", Growth)];
        }

        private sealed record StoredBeforeTheUpgrade(string DatabaseFile, int TeamReport, int Team, int PortfolioReport, int Portfolio);

        /// <summary>One role of Ines on the unit at this place of this level: Admin, or Viewer when not.</summary>
        private sealed record AGrant(int Level, int Place, bool Admin);

        /// <summary>How many units each level holds, the Teams first, and the roles Ines holds on them.</summary>
        private sealed record AnOrganization(IReadOnlyList<int> UnitsPerLevel, IReadOnlyList<AGrant> Grants)
        {
            public static AnOrganization Generate(Random random)
            {
                var unitsPerLevel = Enumerable.Range(0, random.Next(2, 5)).Select(_ => random.Next(1, 4)).ToList();
                var grants = Enumerable.Range(0, random.Next(1, 7)).Select(_ =>
                {
                    var level = random.Next(1, unitsPerLevel.Count + 1);
                    return new AGrant(level, random.Next(0, unitsPerLevel[level - 1]), random.Next(2) == 0);
                }).DistinctBy(grant => (grant.Level, grant.Place)).ToList();
                return new AnOrganization(unitsPerLevel, grants);
            }

            public IEnumerable<AnOrganization> Smaller()
            {
                for (var i = 0; i < Grants.Count; i++)
                {
                    yield return this with { Grants = [.. Grants.Where((_, index) => index != i)] };
                }

                for (var level = 1; level <= UnitsPerLevel.Count; level++)
                {
                    var count = UnitsPerLevel[level - 1];
                    if (count > 1)
                    {
                        var fewer = UnitsPerLevel.Select((units, index) => index == level - 1 ? units - 1 : units).ToList();
                        yield return new AnOrganization(fewer, [.. Grants.Where(grant => grant.Level != level || grant.Place < count - 1)]);
                    }
                }

                if (UnitsPerLevel.Count > 2)
                {
                    yield return new AnOrganization([.. UnitsPerLevel.Take(UnitsPerLevel.Count - 1)], [.. Grants.Where(grant => grant.Level < UnitsPerLevel.Count)]);
                }
            }

            public override string ToString()
                => $"units per level [{string.Join(", ", UnitsPerLevel)}], grants [{string.Join(", ", Grants.Select(grant => $"{(grant.Admin ? "Admin" : "Viewer")} on level {grant.Level} unit {grant.Place}"))}]";
        }

        /// <summary>Finds the person a principal speaks for among those who signed in before; a stranger is nobody.</summary>
        private sealed class PeopleWhoSignedInBefore(LighthouseAppContext context) : ICurrentUserProfileService
        {
            public async Task<UserProfile?> GetOrCreateFromPrincipalAsync(ClaimsPrincipal principal, CancellationToken cancellationToken = default)
            {
                ArgumentNullException.ThrowIfNull(principal);
                var subject = principal.FindFirst("sub")?.Value;
                return string.IsNullOrWhiteSpace(subject)
                    ? null
                    : await context.UserProfiles.SingleOrDefaultAsync(profile => profile.Subject == subject, cancellationToken);
            }
        }
    }
}
