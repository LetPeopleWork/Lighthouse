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
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Tests.Architecture;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.AccessRules
{
    /// <summary>
    /// The last stored System Admin stays, whether someone takes the role away or removes the person; the first System
    /// Admin can only be claimed while there is none; and a group has one role on one scope only once. Admins are counted
    /// as persons: the database lets one person hold the System Admin role in two rows, and that is still one admin.
    /// </summary>
    [TestFixture]
    public class SystemAdminAndGroupRulePoliciesTest
    {
        private const string AccessDomainNamespace = "Lighthouse.Backend.Modules.Access.Domain";

        private const string TheLastOneStays = "Cannot remove the last System Admin.";

        private const string RefusedAsTheLastOne = $"LastSystemAdmin '{TheLastOneStays}'";

        private const string RefusedAsADuplicate = "DuplicateGroupMapping 'This group already has this role here.'";

        private const int ThreeRows = 3;

        private const int TwentyOthers = 20;

        private const int UnitFive = 5;

        private const int UnitSix = 6;

        private AccessScenario scenario = null!;

        [SetUp]
        public void GiveTheScenarioItsOwnDatabase() => scenario = new AccessScenario();

        [TearDown]
        public void Dispose() => scenario.Dispose();

        [TestCase(1, 0, RefusedAsTheLastOne, "Sam: SystemAdmin, TeamAdmin of 5", TestName = "Removing the only System Admin is refused and nothing of theirs is removed")]
        [TestCase(2, 0, RefusedAsTheLastOne, "Sam: SystemAdmin, SystemAdmin, TeamAdmin of 5", TestName = "Removing the only System Admin is refused although they hold the role in two rows")]
        [TestCase(2, 1, "accepted", "Alex: SystemAdmin", TestName = "Removing a System Admin with two rows takes all their rows when another person is System Admin")]
        [TestCase(1, 2, "accepted", "Alex: SystemAdmin, SystemAdmin", TestName = "Removing a System Admin is fine when another person is System Admin in two rows")]
        [TestCase(0, 1, "accepted", "Alex: SystemAdmin", TestName = "Removing someone who is no System Admin is fine while only one is stored")]
        public async Task Removing_a_person(int rowsSamIsSystemAdminIn, int rowsAlexIsSystemAdminIn, string expectedAnswer, string expectedStored)
        {
            var sam = scenario.SamIsStored(rowsSamIsSystemAdminIn);
            scenario.AlexIsStored(rowsAlexIsSystemAdminIn);

            var answer = await scenario.Removes(sam);

            AssertTheLastSystemAdminStays(answer, expectedAnswer, expectedStored);
        }

        [TestCase(1, 0, RefusedAsTheLastOne, "Sam: SystemAdmin, TeamAdmin of 5", TestName = "Taking System Admin from the only one is refused with its text")]
        [TestCase(2, 0, RefusedAsTheLastOne, "Sam: SystemAdmin, SystemAdmin, TeamAdmin of 5", TestName = "Taking System Admin from the only one is refused although they hold it in two rows")]
        [TestCase(2, 1, "accepted", "Alex: SystemAdmin; Sam: TeamAdmin of 5", TestName = "Taking System Admin from someone with two rows takes both and leaves the rest when another person is System Admin")]
        [TestCase(1, 2, "accepted", "Alex: SystemAdmin, SystemAdmin; Sam: TeamAdmin of 5", TestName = "Taking System Admin from someone is fine when another person is System Admin in two rows")]
        [TestCase(0, 1, "accepted", "Alex: SystemAdmin; Sam: TeamAdmin of 5", TestName = "Taking System Admin from someone who is none changes nothing while only one is stored")]
        public async Task Taking_System_Admin_from_a_person(int rowsSamIsSystemAdminIn, int rowsAlexIsSystemAdminIn, string expectedAnswer, string expectedStored)
        {
            var sam = scenario.SamIsStored(rowsSamIsSystemAdminIn);
            scenario.AlexIsStored(rowsAlexIsSystemAdminIn);

            var answer = await scenario.TakesSystemAdminFrom(sam);

            AssertTheLastSystemAdminStays(answer, expectedAnswer, expectedStored);
        }

        [TestCase(AccessScenario.Sam, TestName = "The only System Admin asking to remove themselves is told they are the last one")]
        [TestCase(AccessScenario.TaylorAdminThroughAGroup, TestName = "A System Admin through an SSO group asking to remove the only stored one is told it is the last one")]
        [TestCase(AccessScenario.ErinEmergencyAdmin, TestName = "An emergency admin asking to remove the only stored System Admin is told it is the last one")]
        public async Task Asking_to_remove_the_only_stored_System_Admin(string whoAsks)
        {
            var sam = scenario.SamIsStored(rowsSystemAdminIn: 1);

            var answer = await scenario.AsksToRemove(sam, whoAsks);

            AssertTheLastSystemAdminStays(answer, $"400 '{TheLastOneStays}'", "Sam: SystemAdmin, TeamAdmin of 5");
        }

        [Test]
        public async Task Asking_to_remove_one_of_two_System_Admins_succeeds()
        {
            var sam = scenario.SamIsStored(rowsSystemAdminIn: 1);
            scenario.AlexIsStored(rowsSystemAdminIn: 1);

            var answer = await scenario.AsksToRemove(sam, AccessScenario.Sam);

            AssertTheLastSystemAdminStays(answer, "204", "Alex: SystemAdmin");
        }

        [TestCase(true, 3, TestName = "Removing a person reads no more when there are many System Admins")]
        [TestCase(false, 2, TestName = "Taking System Admin from a person reads no more when there are many System Admins")]
        public async Task Reading_with_many_System_Admins(bool thePersonIsRemoved, int mostReads)
        {
            var sam = scenario.SamIsStored(ThreeRows);
            for (var other = 1; other <= TwentyOthers; other++)
            {
                scenario.IsStored($"Other {other}", rowsSystemAdminIn: 2);
            }

            var answer = string.Empty;
            var reads = await scenario.Reads.DuringAsync(async () => answer = thePersonIsRemoved
                ? await scenario.Removes(sam)
                : await scenario.TakesSystemAdminFrom(sam));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer, Is.EqualTo("accepted"), "WHAT: the request was refused. WHY: twenty other people are System Admin. HOW: refuse only when no other person is.");
                Assert.That(reads, Has.Count.LessThanOrEqualTo(mostReads),
                    $"WHAT: more than {mostReads} reads:\n{string.Join("\n", reads)}\nWHY: the System Admins are read once, with the person and their rows beside them, however many rows there are. HOW: read the people behind all System Admin rows in one query.");
            }
        }

        [TestCase(true, false, "Alex: SystemAdmin", TestName = "The first System Admin cannot be claimed once one is stored")]
        [TestCase(false, true, "", TestName = "The first System Admin cannot be claimed once an emergency admin is configured")]
        [TestCase(true, true, "Alex: SystemAdmin", TestName = "The first System Admin cannot be claimed once one is stored and another configured")]
        public async Task Claiming_to_be_the_first_System_Admin(bool oneIsStored, bool oneIsConfigured, string expectedStored)
        {
            using var instance = new AccessScenario(withAnEmergencyAdmin: oneIsConfigured);
            instance.AlexIsStored(oneIsStored ? 1 : 0);

            var answer = await instance.ClaimsToBeTheFirstSystemAdmin("oidc|nora-signs-in-first");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer, Is.EqualTo("AlreadyBootstrapped 'A System Admin already exists.'"),
                    "WHAT: someone claimed the first System Admin role, or was refused another way. WHY: it is open only while none is stored and none is configured, and the page shows this text. HOW: refuse with that code and text otherwise.");
                Assert.That(instance.WhoHoldsWhat(), Is.EqualTo(expectedStored), "WHAT: a refused claim changed who holds which role. WHY: a refusal grants nothing. HOW: refuse before granting.");
            }
        }

        [Test]
        public async Task Adding_a_rule_the_group_already_has_on_all_units_is_refused()
        {
            scenario.HasARule("readers", UserRole.Viewer, PermissionScopeType.AllUnits, null);

            var answer = await scenario.AddsARule(" readers ", UserRole.Viewer, PermissionScopeType.AllUnits, null);

            Assert.That(answer, Is.EqualTo(RefusedAsADuplicate),
                "WHAT: an equal rule was added, or refused another way. WHY: the group already has the role there, spaces around its name or not, and the database does not catch it on all units. HOW: compare with the rules stored for the trimmed group name.");
        }

        [Test]
        public async Task Changing_a_rule_to_a_role_the_group_already_has_on_all_units_is_refused()
        {
            scenario.HasARule("readers", UserRole.UnitAdmin, PermissionScopeType.AllUnits, null);
            var rule = scenario.HasARule("readers", UserRole.Viewer, PermissionScopeType.AllUnits, null);

            var answer = await scenario.ChangesTheRole(rule, UserRole.UnitAdmin);

            Assert.That(answer, Is.EqualTo($"{RefusedAsADuplicate}, rule holds Viewer"),
                "WHAT: a rule became equal to another, or was refused another way. WHY: two equal rules would show and go as one. HOW: compare with the other rules of the group, and leave the rule as it was.");
        }

        [TestCase("readers", null, PermissionScopeType.AllUnits, null, UserRole.Viewer, TestName = "A rule stored twice can be saved with its own role")]
        [TestCase("readers", UnitSix, PermissionScopeType.Team, UnitFive, UserRole.TeamAdmin, TestName = "A rule can be changed to a role its group has on another Team")]
        [TestCase("writers", UnitFive, PermissionScopeType.Team, UnitFive, UserRole.TeamAdmin, TestName = "A rule can be changed to a role another group has here")]
        public async Task Changing_a_Viewer_rule_beside_another(string otherGroup, int? otherUnit, PermissionScopeType ruleScope, int? unit, UserRole newRole)
        {
            scenario.HasARule(otherGroup, newRole, ruleScope, otherUnit);
            var rule = scenario.HasARule("readers", UserRole.Viewer, ruleScope, unit);

            var answer = await scenario.ChangesTheRole(rule, newRole);

            Assert.That(answer, Is.EqualTo($"accepted, rule holds {newRole}"),
                "WHAT: a change was refused or not stored. WHY: only a different rule of the same group with that role on that same scope stands in the way, and a rule keeps its own role even beside a twin. HOW: compare group, role, scope and unit, and let a rule keep its role.");
        }

        [TestCase("LastSystemAdminPolicy")]
        [TestCase("BootstrapPolicy")]
        [TestCase("GroupRuleUniquenessPolicy")]
        public void The_rule_has_a_home_of_its_own_in_the_Access_Domain_and_the_service_asks_it(string homeName)
        {
            var home = $"{AccessDomainNamespace}.{homeName}";
            var service = typeof(RbacAdministrationService);
            var askers = IlDependencies
                .DependentsIn(IlDependencies.ReadModule(service.Assembly), $"^{Regex.Escape(service.Namespace!)}$", type => type.FullName == home)
                .Select(asker => asker.TypeName);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(service.Assembly.GetType(home), Is.Not.Null,
                    $"WHAT: the compiled code holds no type {home}. WHY: the rule has one home, a small type tested without a database. HOW: create the type there.");
                Assert.That(AccessAndLicensingMembership.AccessDomain, Does.Contain(homeName),
                    $"WHAT: {homeName} is not on the list of Access Domain types. WHY: only a listed type is held to reaching Models and the base library alone. HOW: put it on AccessAndLicensingMembership.AccessDomain.");
                Assert.That(askers, Does.Contain(service.FullName),
                    $"WHAT: {service.Name} does not reach {home}. WHY: a check of its own would drift from the rule. HOW: ask {homeName} and drop the check.");
            }
        }

        private void AssertTheLastSystemAdminStays(string answer, string expectedAnswer, string expectedStored)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer, Is.EqualTo(expectedAnswer),
                    "WHAT: the wrong answer. WHY: with no System Admin stored, anyone who signs in could claim the role, so the last person holding it stays, and everyone else may go. HOW: refuse only when the person holds the role and no other person does.");
                Assert.That(scenario.WhoHoldsWhat(), Is.EqualTo(expectedStored),
                    "WHAT: the wrong people or roles are stored. WHY: a refusal changes nothing, and an accepted request changes that one person only. HOW: ask before removing anything, and remove every row in question of that person alone.");
            }
        }

        /// <summary>
        /// Access built as the product builds it over a database of the scenario's own, with access control switched on,
        /// an emergency admin configured and an SSO group that gives System Admin. No System Admin is stored until the
        /// scenario says so. Each answer is told in words.
        /// </summary>
        private sealed class AccessScenario : IDisposable
        {
            public const string Sam = "Sam";

            public const string TaylorAdminThroughAGroup = "oidc|taylor-in-the-admins-group";

            public const string ErinEmergencyAdmin = "oidc|erin-emergency-admin";

            private const string GroupClaim = "groups";

            private const string AdminsGroup = "lighthouse-admins";

            private readonly ServicePortHarness harness;

            public AccessScenario(bool withAnEmergencyAdmin = true)
            {
                var configured = new AuthorizationConfiguration
                {
                    Enabled = true,
                    GroupClaimName = GroupClaim,
                    EmergencySystemAdminSubjects = withAnEmergencyAdmin ? [ErinEmergencyAdmin] : [],
                };
                harness = new ServicePortHarness(services =>
                {
                    services.AddSingleton(Options.Create(configured));
                    services.AddSingleton(Mock.Of<ILicenseService>(licence => licence.CanUsePremiumFeatures()));
                    services.AddSingleton<TimeProvider>(new FakeTimeProvider(TestToday.FrozenNow));
                    services.ConfigureDbContext<LighthouseAppContext>(options => options.AddInterceptors(Reads));
                    services.AddAccess();
                });

                HasARule(AdminsGroup, UserRole.SystemAdmin, PermissionScopeType.System, null);
            }

            public ReadsSent Reads { get; } = new();

            /// <summary>Sam always administers one Team as well, so that what else a person holds is seen to stay or go.</summary>
            public int SamIsStored(int rowsSystemAdminIn)
                => IsStored(Sam, rowsSystemAdminIn, new UserPermission { Role = UserRole.TeamAdmin, ScopeType = PermissionScopeType.Team, ScopeId = UnitFive });

            public void AlexIsStored(int rowsSystemAdminIn)
            {
                if (rowsSystemAdminIn > 0)
                {
                    IsStored("Alex", rowsSystemAdminIn);
                }
            }

            public int IsStored(string name, int rowsSystemAdminIn, params UserPermission[] otherRows)
            {
                using var scope = harness.NewScope();
                var context = Context(scope);
                var person = new UserProfile { Subject = name, SubjectClaimType = "sub", DisplayName = name };
                context.UserProfiles.Add(person);
                context.SaveChanges();

                UserPermission[] rows = [.. Enumerable.Range(0, rowsSystemAdminIn).Select(_ => new UserPermission { Role = UserRole.SystemAdmin, ScopeType = PermissionScopeType.System }), .. otherRows];
                foreach (var row in rows)
                {
                    row.UserProfileId = person.Id;
                }

                context.UserPermissions.AddRange(rows);
                context.SaveChanges();
                return person.Id;
            }

            public Task<string> Removes(int person) => TheAnswer(port => port.DeleteUserAsync(person));

            public Task<string> TakesSystemAdminFrom(int person) => TheAnswer(port => port.RevokeSystemAdminAsync(person));

            public async Task<string> AsksToRemove(int person, string whoAsks)
            {
                using var scope = harness.NewScope();
                var controller = new AuthorizationController(
                    scope.ServiceProvider.GetRequiredService<IRbacAdministrationService>(),
                    scope.ServiceProvider.GetRequiredService<ICurrentUserProfileService>(),
                    NullLogger<AuthorizationController>.Instance)
                {
                    ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = SignedIn(whoAsks) } },
                };

                return await controller.DeleteUser(person, CancellationToken.None) switch
                {
                    ObjectResult told => $"{told.StatusCode} '{told.Value}'",
                    StatusCodeResult status => $"{status.StatusCode}",
                    var other => other.GetType().Name,
                };
            }

            public Task<string> ClaimsToBeTheFirstSystemAdmin(string whoAsks) => TheAnswer(port => port.BootstrapCurrentUserAsSystemAdminAsync(SignedIn(whoAsks)));

            /// <summary>Everyone stored who holds a role, and Sam even without one, by name with their roles.</summary>
            public string WhoHoldsWhat()
            {
                using var scope = harness.NewScope();
                var context = Context(scope);
                var rows = context.UserPermissions.AsNoTracking().ToList().ToLookup(row => row.UserProfileId);
                return string.Join("; ", context.UserProfiles.AsNoTracking().OrderBy(person => person.Subject).ToList()
                    .Where(person => rows[person.Id].Any() || person.Subject == Sam)
                    .Select(person => $"{person.Subject}: {string.Join(", ", rows[person.Id].OrderBy(row => row.ScopeType).Select(Shown))}"));
            }

            public int HasARule(string group, UserRole role, PermissionScopeType ruleScope, int? unit)
            {
                using var scope = harness.NewScope();
                var context = Context(scope);
                var rule = new RbacGroupMapping { GroupValue = group, Role = role, ScopeType = ruleScope, ScopeId = unit };
                context.RbacGroupMappings.Add(rule);
                context.SaveChanges();
                return rule.Id;
            }

            public Task<string> AddsARule(string group, UserRole role, PermissionScopeType ruleScope, int? unit)
                => TheAnswer(port => port.CreateGroupMappingAsync(group, role, ruleScope, unit));

            public async Task<string> ChangesTheRole(int rule, UserRole newRole)
            {
                var answer = await TheAnswer(port => port.UpdateGroupMappingRoleAsync(rule, newRole, null));

                using var scope = harness.NewScope();
                return $"{answer}, rule holds {Context(scope).RbacGroupMappings.AsNoTracking().Single(mapping => mapping.Id == rule).Role}";
            }

            public void Dispose() => harness.Dispose();

            private async Task<string> TheAnswer(Func<IRbacAdministrationService, Task<RbacOperationResult>> step)
            {
                using var scope = harness.NewScope();
                var result = await step(scope.ServiceProvider.GetRequiredService<IRbacAdministrationService>());
                return result.Succeeded ? "accepted" : $"{result.ErrorCode} '{result.Message}'";
            }

            private static ClaimsPrincipal SignedIn(string subject)
            {
                Claim[] groups = subject == TaylorAdminThroughAGroup ? [new Claim(GroupClaim, AdminsGroup)] : [];
                return new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", subject), .. groups], "oidc"));
            }

            private static string Shown(UserPermission row) => row.ScopeId is null ? $"{row.Role}" : $"{row.Role} of {row.ScopeId}";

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
