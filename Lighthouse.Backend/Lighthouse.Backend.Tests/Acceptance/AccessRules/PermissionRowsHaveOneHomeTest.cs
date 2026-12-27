using System.Collections.Concurrent;
using System.Data.Common;
using System.Security.Claims;
using System.Text.RegularExpressions;
using Lighthouse.Backend.API;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Access.Domain;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.Architecture;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.AccessRules
{
    /// <summary>
    /// What the rows stored for one person or one API key allow. A key with no rows acts with everything its owner may do,
    /// so a key asked for with limits stays limited even when no limit gives it anything. Giving or taking a role touches
    /// only the rows in question: the rest stay as they were, with the time they were given, also rows no longer allowed.
    /// </summary>
    [TestFixture]
    public class PermissionRowsHaveOneHomeTest
    {
        private const string AccessDomainNamespace = "Lighthouse.Backend.Modules.Access.Domain";

        private const string ReachesEverything = "System Admin, writes Team 5, writes Team 6, writes Portfolio 5";

        private const int UnitFive = 5;

        private const int UnitSix = 6;

        private const int TwentyFive = 25;

        private static readonly StoredRow SystemAdmin = new(PermissionScopeType.System, null, UserRole.SystemAdmin);

        private static readonly StoredRow SystemAdminWithAUnitNumber = new(PermissionScopeType.System, UnitFive, UserRole.SystemAdmin);

        private AccessScenario scenario = null!;

        [SetUp]
        public void GiveTheScenarioItsOwnDatabase() => scenario = new AccessScenario();

        [TearDown]
        public void Dispose() => scenario.Dispose();

        [TestCase("UserWithPermissions", typeof(RbacAdministrationService), TestName = "What a person's rows allow has a home in the Access Domain and whoever needs it asks there")]
        [TestCase("ApiKeyWithPermissions", typeof(RbacAdministrationService), typeof(ApiKeyManagement), typeof(ApiKeyController), TestName = "What a key's rows allow has a home in the Access Domain and whoever needs it asks there")]
        public void What_the_rows_allow_has_a_home_in_the_Access_Domain_and_whoever_needs_it_asks_there(string homeName, params Type[] whoAsks)
        {
            var home = $"{AccessDomainNamespace}.{homeName}";
            var product = typeof(RbacAdministrationService).Assembly;
            var namespacesOfTheAskers = string.Join('|', whoAsks.Select(asker => Regex.Escape(asker.Namespace!)).Distinct());
            var askers = IlDependencies
                .DependentsIn(IlDependencies.ReadModule(product), $"^({namespacesOfTheAskers})$", type => type.FullName == home)
                .Select(asker => asker.TypeName);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(product.GetType(home), Is.Not.Null,
                    $"WHAT: the compiled code holds no type {home}. WHY: what the rows allow is decided in one small type that needs no database. HOW: create the type there.");
                Assert.That(AccessAndLicensingMembership.AccessDomain, Does.Contain(homeName),
                    $"WHAT: {homeName} is not on the list of Access Domain types. WHY: only a listed type is held to reaching Models and the base library alone. HOW: put it on AccessAndLicensingMembership.AccessDomain.");
                Assert.That(whoAsks.Select(asker => asker.FullName).Except(askers), Is.Empty,
                    $"WHAT: these do not reach {home}. WHY: a reading of their own would drift from the one home. HOW: ask {homeName} and drop their own reading.");
            }
        }

        [TestCaseSource(nameof(KeysOfASystemAdmin))]
        public async Task A_System_Admins_key_reaches(string expected, StoredRow[] limits)
        {
            var key = await scenario.IsIssuedAKey(AccessScenario.AlexTheSystemAdmin, limits);

            Assert.That(await scenario.WhatItReaches(key), Is.EqualTo(expected),
                "WHAT: the key reaches the wrong things. WHY: only a key asked for without limits acts with all its owner's rights; one asked for with limits that give nothing must reach nothing, or it would turn into a System Admin key. HOW: store every limit sent, and read no rows, and only no rows, as the owner's full access.");
        }

        [TestCase("   ", AccessScenario.AlexTheSystemAdmin, TestName = "A key named with spaces only is refused and not stored")]
        [TestCase(null, null, TestName = "A key without a name is refused for its name before anyone asks who wants it")]
        public async Task A_key_without_a_name(string? name, string? whoAsks)
        {
            var answer = await scenario.AsksForAKeyNamed(name, whoAsks);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer, Is.EqualTo("400 'API key name is required.'"),
                    "WHAT: the wrong answer to a key without a name. WHY: the page shows this text, and the name is looked at first. HOW: ask for the name before anything else, and answer 400 with that text.");
                Assert.That(scenario.StoredKeys(), Is.Zero, "WHAT: a key without a name was stored. WHY: a refusal stores nothing. HOW: refuse before storing.");
            }
        }

        [TestCase(PermissionScopeType.Team, UserRole.TeamAdmin, TestName = "Someone who is both Admin and Viewer of a Team is only its Viewer once made its Viewer")]
        [TestCase(PermissionScopeType.Portfolio, UserRole.PortfolioAdmin, TestName = "Someone who is both Admin and Viewer of a Portfolio is only its Viewer once made its Viewer")]
        public async Task Being_made_a_Viewer(PermissionScopeType unitKind, UserRole itsAdmin)
        {
            string[] rowsThatStay = [Earlier(UserRole.Viewer, unitKind, UnitFive), .. SamHoldsBothRolesAndMoreBeside(unitKind, itsAdmin)];

            var answer = await scenario.IsMade(UserRole.Viewer, unitKind, UnitFive);

            AssertTheRowsAre(answer, rowsThatStay);
        }

        [TestCase(PermissionScopeType.Team, UserRole.TeamAdmin, TestName = "Someone who leaves a Team loses both its roles and nothing else")]
        [TestCase(PermissionScopeType.Portfolio, UserRole.PortfolioAdmin, TestName = "Someone who leaves a Portfolio loses both its roles and nothing else")]
        public async Task Leaving(PermissionScopeType unitKind, UserRole itsAdmin)
        {
            var rowsThatStay = SamHoldsBothRolesAndMoreBeside(unitKind, itsAdmin);

            var answer = await scenario.Leaves(scenario.Sam, unitKind, UnitFive);

            AssertTheRowsAre(answer, rowsThatStay);
        }

        [TestCase(PermissionScopeType.Team)]
        [TestCase(PermissionScopeType.Portfolio)]
        public async Task Someone_nobody_knows_can_be_taken_off_a_unit(PermissionScopeType unitKind)
        {
            Assert.That(await scenario.Leaves(AccessScenario.SomeoneNeverStored, unitKind, UnitFive), Is.EqualTo("accepted"),
                "WHAT: taking an unknown person off a unit was refused. WHY: they are not on it afterwards, which is what was asked for. HOW: look at the rows alone, never whether the person is known.");
        }

        [TestCaseSource(nameof(WhatSomeoneMadeSystemAdminHolds))]
        public async Task Being_made_System_Admin(StoredRow[] held, string[] expected)
        {
            scenario.Holds(scenario.Sam, held);

            var answer = await scenario.IsMadeSystemAdmin();

            AssertTheRowsAre(answer, expected);
        }

        [TestCase("is made System Admin", 2)]
        [TestCase("is made Admin of Team 5", 2)]
        // A Portfolio route reads the upper unit's level once, whatever the person holds, since the number alone does not
        // say on which level the unit sits.
        [TestCase("is made Admin of Portfolio 5", 3)]
        [TestCase("leaves Team 5", 1)]
        [TestCase("leaves Portfolio 5", 2)]
        public async Task Someone_with_many_rows_is_read_no_more_often_than_with_one(string step, int mostReads)
        {
            scenario.Holds(scenario.Sam, [.. ViewerOnManyUnits(PermissionScopeType.Team), .. ViewerOnManyUnits(PermissionScopeType.Portfolio)]);

            var reads = await scenario.Reads.DuringAsync(() => step switch
            {
                "is made System Admin" => scenario.IsMadeSystemAdmin(),
                "is made Admin of Team 5" => scenario.IsMade(UserRole.TeamAdmin, PermissionScopeType.Team, UnitFive),
                "is made Admin of Portfolio 5" => scenario.IsMade(UserRole.PortfolioAdmin, PermissionScopeType.Portfolio, UnitFive),
                "leaves Team 5" => scenario.Leaves(scenario.Sam, PermissionScopeType.Team, UnitFive),
                _ => scenario.Leaves(scenario.Sam, PermissionScopeType.Portfolio, UnitFive),
            });

            AssertTheReadsAreNoMoreThan(mostReads, reads);
        }

        [Test]
        public async Task A_key_with_many_rows_is_read_once_to_tell_whether_it_is_limited()
        {
            var key = await scenario.IsIssuedAKey(AccessScenario.AlexTheSystemAdmin, [.. ViewerOnManyUnits(PermissionScopeType.Team)]);

            var reads = await scenario.Reads.DuringAsync(() => scenario.IsLimited(key));

            AssertTheReadsAreNoMoreThan(1, reads);
        }

        [Test]
        public async Task Asking_what_a_key_may_read_reads_its_many_rows_once()
        {
            var key = await scenario.IsIssuedAKey(AccessScenario.AlexTheSystemAdmin, [.. ViewerOnManyUnits(PermissionScopeType.Team)]);

            var reads = await scenario.Reads.DuringAsync(() => scenario.IsSystemAdmin(key));

            AssertTheReadsAreNoMoreThan(1, [.. reads.Where(read => read.Contains("ApiKeyPermissions", StringComparison.Ordinal))]);
        }

        private static IEnumerable<TestCaseData> KeysOfASystemAdmin()
        {
            var viewerOfTeamFive = new StoredRow(PermissionScopeType.Team, UnitFive, UserRole.Viewer);
            var adminOfPortfolioFive = new StoredRow(PermissionScopeType.Portfolio, UnitFive, UserRole.PortfolioAdmin);
            var portfolioRoleOnATeam = new StoredRow(PermissionScopeType.Team, UnitFive, UserRole.PortfolioAdmin);

            yield return AKey("A System Admin's key with no limits reaches everything", $"full: {ReachesEverything}");
            yield return AKey("A System Admin's key limited to viewing one Team reads that Team only", "limited: reads Team 5", viewerOfTeamFive);
            yield return AKey("A System Admin's key with two limits reaches both and nothing else", "limited: reads Team 5, writes Portfolio 5", viewerOfTeamFive, adminOfPortfolioFive);
            yield return AKey("A System Admin's key limited to System Admin reaches everything and is still limited", $"limited: {ReachesEverything}", SystemAdmin);
            yield return AKey("A System Admin's key limited to a role that gives nothing there reaches nothing", "limited: nothing", portfolioRoleOnATeam);

            static TestCaseData AKey(string name, string expected, params StoredRow[] limits) => new TestCaseData(expected, limits).SetName(name);
        }

        private static IEnumerable<TestCaseData> WhatSomeoneMadeSystemAdminHolds()
        {
            var viewer = new StoredRow(PermissionScopeType.Team, UnitFive, UserRole.Viewer);
            var viewerEarlier = Earlier(UserRole.Viewer, PermissionScopeType.Team, UnitFive);
            var systemAdminEarlier = Earlier(UserRole.SystemAdmin, PermissionScopeType.System, null);

            yield return Someone("Someone made System Admin gets one row and keeps the roles they have", [viewer], [viewerEarlier, "SystemAdmin on System, now"]);
            yield return Someone("Someone made System Admin again keeps the rows they have", [SystemAdmin, SystemAdmin], [systemAdminEarlier, systemAdminEarlier]);
            yield return Someone("Someone whose System Admin row carries a unit number gets no second one", [SystemAdminWithAUnitNumber], [Earlier(UserRole.SystemAdmin, PermissionScopeType.System, UnitFive)]);

            static TestCaseData Someone(string name, StoredRow[] held, string[] expected) => new TestCaseData(held, expected).SetName(name);
        }

        /// <summary>The rows beside Sam's two roles on unit 5, as shown, which no change of those two roles may touch.</summary>
        /// <summary>A row as the database stores it: the kind of its scope, its number and its role.</summary>
        public sealed record StoredRow(PermissionScopeType ScopeType, int? ScopeId, UserRole Role);

        private string[] SamHoldsBothRolesAndMoreBeside(PermissionScopeType unitKind, UserRole itsAdmin)
        {
            var (otherKind, adminOfTheOtherKind) = unitKind == PermissionScopeType.Team
                ? (PermissionScopeType.Portfolio, UserRole.PortfolioAdmin)
                : (PermissionScopeType.Team, UserRole.TeamAdmin);
            StoredRow[] beside =
            [
                SystemAdmin,
                new(unitKind, UnitSix, itsAdmin),
                new(unitKind, UnitSix, UserRole.Viewer),
                new(otherKind, UnitFive, adminOfTheOtherKind),
                new(otherKind, UnitFive, UserRole.Viewer),
                new(unitKind, UnitFive, adminOfTheOtherKind),
            ];

            scenario.Holds(scenario.Sam, [new(unitKind, UnitFive, itsAdmin), new(unitKind, UnitFive, UserRole.Viewer), .. beside]);
            return [.. beside.Select(row => Earlier(row.Role, row.ScopeType, row.ScopeId))];
        }

        private static IEnumerable<StoredRow> ViewerOnManyUnits(PermissionScopeType unitKind)
            => Enumerable.Range(1, TwentyFive).Select(unit => new StoredRow(unitKind, unit, UserRole.Viewer));

        private static string Earlier(UserRole role, PermissionScopeType scope, int? unit) => $"{Shown(role, scope, unit)}, earlier";

        private static string Shown(UserRole role, PermissionScopeType scope, int? unit) => unit is null ? $"{role} on {scope}" : $"{role} on {scope} {unit}";

        private void AssertTheRowsAre(string answer, string[] expectedOfSam)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer, Is.EqualTo("accepted"), "WHAT: the request was refused. WHY: the person is known and the role fits. HOW: accept it.");
                Assert.That(scenario.RowsOf(scenario.Sam), Is.EquivalentTo(expectedOfSam),
                    "WHAT: the wrong rows are stored. WHY: only the rows asked about come or go; every other row stays with the time it was given, also one whose role does not fit its unit. HOW: pick the rows by role, kind of unit and number, and add a role only when it is missing.");
                Assert.That(scenario.RowsOf(scenario.Alex), Is.EquivalentTo(AccessScenario.WhatAlexHolds),
                    "WHAT: another person's rows changed. WHY: the request was about one person. HOW: pick the rows of that person alone.");
            }
        }

        private static void AssertTheReadsAreNoMoreThan(int most, IReadOnlyList<string> reads)
            => Assert.That(reads, Has.Count.LessThanOrEqualTo(most),
                $"WHAT: more than {most} reads:\n{string.Join("\n", reads)}\nWHY: the rows are read once, however many there are. HOW: read them in one query and hand them over together.");

        /// <summary>
        /// Access built as the product builds it over a database of the scenario's own, with access control switched on.
        /// Alex is System Admin and Viewer of Team 5 and Portfolio 5; Sam holds nothing until the scenario says so. Rows
        /// stored beforehand were given earlier than the clock says now.
        /// </summary>
        private sealed class AccessScenario : IDisposable
        {
            public const string AlexTheSystemAdmin = "oidc|alex-chen";

            public const int SomeoneNeverStored = 9999;

            public static readonly string[] WhatAlexHolds =
            [
                Earlier(UserRole.SystemAdmin, PermissionScopeType.System, null),
                Earlier(UserRole.Viewer, PermissionScopeType.Team, UnitFive),
                Earlier(UserRole.Viewer, PermissionScopeType.Portfolio, UnitFive),
            ];

            private readonly ServicePortHarness harness;

            public AccessScenario()
            {
                harness = new ServicePortHarness(services =>
                {
                    services.AddSingleton(Options.Create(new AuthorizationConfiguration { Enabled = true }));
                    services.AddSingleton(Mock.Of<ILicenseService>(licence => licence.CanUsePremiumFeatures()));
                    services.AddSingleton<TimeProvider>(new FakeTimeProvider(TestToday.FrozenNow));
                    services.AddScoped<IApiKeyRepository, ApiKeyRepository>();
                    services.ConfigureDbContext<LighthouseAppContext>(options => options.AddInterceptors(Reads));
                    services.AddAccess();
                });

                Alex = IsKnown(AlexTheSystemAdmin);
                Sam = IsKnown("oidc|sam-rivera");
                Holds(Alex, SystemAdmin, new StoredRow(PermissionScopeType.Team, UnitFive, UserRole.Viewer), new StoredRow(PermissionScopeType.Portfolio, UnitFive, UserRole.Viewer));
            }

            public ReadsSent Reads { get; } = new();

            public int Alex { get; }

            public int Sam { get; }

            public void Holds(int person, params StoredRow[] rows)
            {
                using var scope = harness.NewScope();
                var context = Context(scope);
                context.UserPermissions.AddRange(rows.Select(row => new UserPermission
                {
                    UserProfileId = person,
                    Role = row.Role,
                    ScopeType = row.ScopeType,
                    ScopeId = row.ScopeId,
                    GrantedAt = TestToday.FrozenNow.UtcDateTime.AddDays(-30),
                }));
                context.SaveChanges();
            }

            public Task<string> IsMadeSystemAdmin() => TheAnswer(port => port.GrantSystemAdminAsync(Sam));

            public Task<string> IsMade(UserRole role, PermissionScopeType unitKind, int unit)
                => TheAnswer(port => unitKind == PermissionScopeType.Team
                    ? port.SetTeamMemberRoleAsync(Sam, unit, role)
                    : port.SetPortfolioMemberRoleAsync(Sam, unit, role));

            public Task<string> Leaves(int person, PermissionScopeType unitKind, int unit)
                => TheAnswer(port => unitKind == PermissionScopeType.Team
                    ? port.RemoveTeamMemberAsync(person, unit)
                    : port.RemovePortfolioMemberAsync(person, unit));

            public List<string> RowsOf(int person)
            {
                using var scope = harness.NewScope();
                return
                [
                    .. Context(scope).UserPermissions.AsNoTracking().Where(row => row.UserProfileId == person).ToList()
                        .Select(row => $"{Shown(row.Role, row.ScopeType, row.ScopeId)}, {(row.GrantedAt == TestToday.FrozenNow.UtcDateTime ? "now" : "earlier")}"),
                ];
            }

            /// <summary>The key is issued as the server issues it once it was asked for, and signed in as that key.</summary>
            public async Task<ClaimsPrincipal> IsIssuedAKey(string owner, IEnumerable<StoredRow> limits)
            {
                using var scope = harness.NewScope();
                var issued = await scope.ServiceProvider.GetRequiredService<IApiKeyManagement>().CreateApiKeyAsync(
                    "report", string.Empty, owner, owner,
                    [.. limits.Select(limit => new ApiKeyScopeDto { Role = limit.Role, ScopeType = limit.ScopeType, ScopeId = limit.ScopeId })]);

                var signIn = new ApiKeyValidationResult { IsValid = true, ApiKeyId = issued.Id, OwnerResolutionState = ApiKeyOwnerResolutionState.Resolved, OwnerSubject = owner };
                return ApiKeyPrincipalFactory.Create(signIn, "ApiKey");
            }

            public async Task<string> WhatItReaches(ClaimsPrincipal key)
            {
                using var scope = harness.NewScope();
                var port = Port(scope);
                var reached = new List<string>();
                if (await port.CanManageRbacAsync(key))
                {
                    reached.Add("System Admin");
                }

                await Note("Team 5", unit => port.CanReadTeamAsync(key, unit), unit => port.CanWriteTeamAsync(key, unit), UnitFive);
                await Note("Team 6", unit => port.CanReadTeamAsync(key, unit), unit => port.CanWriteTeamAsync(key, unit), UnitSix);
                await Note("Portfolio 5", unit => port.CanReadPortfolioAsync(key, unit), unit => port.CanWritePortfolioAsync(key, unit), UnitFive);

                var limited = await port.IsRestrictedApiKeyAsync(key) ? "limited" : "full";
                return $"{limited}: {(reached.Count == 0 ? "nothing" : string.Join(", ", reached))}";

                async Task Note(string unit, Func<int, Task<bool>> reads, Func<int, Task<bool>> writes, int number)
                {
                    var mayRead = await reads(number);
                    if (await writes(number))
                    {
                        reached.Add($"writes {unit}");
                    }
                    else if (mayRead)
                    {
                        reached.Add($"reads {unit}");
                    }
                }
            }

            public async Task<bool> IsLimited(ClaimsPrincipal key)
            {
                using var scope = harness.NewScope();
                return await Port(scope).IsRestrictedApiKeyAsync(key);
            }

            public async Task<bool> IsSystemAdmin(ClaimsPrincipal key)
            {
                using var scope = harness.NewScope();
                return await Port(scope).CanManageRbacAsync(key);
            }

            public async Task<string> AsksForAKeyNamed(string? name, string? person)
            {
                using var scope = harness.NewScope();
                Claim[] claims = person is null ? [] : [new Claim("sub", person)];
                var controller = new ApiKeyController(scope.ServiceProvider.GetRequiredService<IApiKeyManagement>(), Port(scope))
                {
                    ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "oidc")) } },
                };

                return await controller.CreateApiKey(new CreateApiKeyRequest { Name = name! }) is ObjectResult told
                    ? $"{told.StatusCode} '{told.Value}'"
                    : "refused without a word";
            }

            public int StoredKeys()
            {
                using var scope = harness.NewScope();
                return Context(scope).ApiKeys.Count();
            }

            public void Dispose() => harness.Dispose();

            private async Task<string> TheAnswer(Func<IRbacAdministrationService, Task<RbacOperationResult>> step)
            {
                using var scope = harness.NewScope();
                var result = await step(Port(scope));
                return result.Succeeded ? "accepted" : $"{result.ErrorCode} '{result.Message}'";
            }

            private int IsKnown(string subject)
            {
                using var scope = harness.NewScope();
                var context = Context(scope);
                var person = new UserProfile { Subject = subject, SubjectClaimType = "sub", DisplayName = subject };
                context.UserProfiles.Add(person);
                context.SaveChanges();
                return person.Id;
            }

            private static IRbacAdministrationService Port(IServiceScope scope) => scope.ServiceProvider.GetRequiredService<IRbacAdministrationService>();

            private static LighthouseAppContext Context(IServiceScope scope) => scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
        }

        /// <summary>The queries sent to the database while a step ran; what a save sends is not a read.</summary>
        private sealed class ReadsSent : DbCommandInterceptor
        {
            private readonly ConcurrentQueue<string> sent = new();

            private bool counting;

            public async Task<IReadOnlyList<string>> DuringAsync(Func<Task> step)
            {
                counting = true;
                await step();
                counting = false;
                return [.. sent];
            }

            public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
            {
                Note(command);
                return result;
            }

            public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
            {
                Note(command);
                return ValueTask.FromResult(result);
            }

            private void Note(DbCommand command)
            {
                if (counting && command.CommandText.TrimStart().StartsWith("SELECT", StringComparison.Ordinal))
                {
                    sent.Enqueue(command.CommandText);
                }
            }
        }
    }
}
