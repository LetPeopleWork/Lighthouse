using System.Reflection;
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
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.Architecture;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.AccessRules
{
    /// <summary>
    /// Which role fits which scope is decided in one place for the members of a Team or Portfolio, the rules of an SSO
    /// group and the entries of an API key. Each of them takes a different set of scopes and words its refusal itself, so
    /// what each one accepts, and the answer to everything else, is written out here per caller.
    /// </summary>
    [TestFixture]
    public class RoleInScopeHasOneHomeTest
    {
        private const string TheOneHomeName = "RoleInScope";

        private const string TheOneHome = $"Lighthouse.Backend.Modules.Access.Domain.{TheOneHomeName}";

        private const string KeyEntryRefused = "400 'API key scope entry is invalid.'";

        private const string KeyNotTheirsToGive = "403 'Cannot issue API key with broader scope than your own permissions.'";

        private const string GroupRuleRefused = "InvalidScopeForRole 'Role is invalid for the provided scope.'";

        private const string TeamMemberRefused = "InvalidRoleForScope 'Role is invalid for team scope.'";

        private const string PortfolioMemberRefused = "InvalidRoleForScope 'Role is invalid for portfolio scope.'";

        private const string StoredNothing = ", stored nothing";

        private const UserRole ARoleNobodyKnows = (UserRole)99;

        private const PermissionScopeType AScopeNobodyKnows = (PermissionScopeType)99;

        private const int UnitFive = 5;

        private static readonly UserRole[] EveryRole = [.. Enum.GetValues<UserRole>(), ARoleNobodyKnows];

        private static readonly PermissionScopeType[] EveryScope = [.. Enum.GetValues<PermissionScopeType>(), AScopeNobodyKnows];

        private static readonly int?[] WithAndWithoutANumber = [null, UnitFive];

        private AccessScenario scenario = null!;

        [SetUp]
        public void GiveTheScenarioItsOwnDatabase() => scenario = new AccessScenario();

        [TearDown]
        public void Dispose() => scenario.Dispose();

        [Test]
        public void The_rule_of_which_role_fits_which_scope_has_a_home_of_its_own_in_the_Access_Domain()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(TheHomeInTheCompiledCode(), Is.Not.Null,
                    $"WHAT: the compiled code holds no type {TheOneHome}. WHY: which role fits which scope has one home, a small type that needs no database. HOW: create the type there.");
                Assert.That(AccessAndLicensingMembership.AccessDomain, Does.Contain(TheOneHomeName),
                    $"WHAT: {TheOneHomeName} is not on the list of Access Domain types. WHY: only a listed Domain type is held to reaching Models and the base library alone. HOW: put it on AccessAndLicensingMembership.AccessDomain.");
            }
        }

        [TestCase(typeof(RbacAdministrationService), "members and group rules")]
        [TestCase(typeof(CallerApiKeyRights), "the entries of an API key")]
        public void Whoever_gives_out_a_role_asks_the_one_home(Type whoGivesItOut, string toWhom)
        {
            var askers = IlDependencies
                .DependentsIn(
                    IlDependencies.ReadModule(whoGivesItOut.Assembly),
                    $"^{Regex.Escape(whoGivesItOut.Namespace!)}$",
                    type => type.FullName == TheOneHome)
                .Select(asker => asker.TypeName);

            Assert.That(askers, Does.Contain(whoGivesItOut.FullName),
                $"WHAT: {whoGivesItOut.Name} does not reach {TheOneHome}. WHY: it gives out roles to {toWhom}, and a check of its own would drift from the others. HOW: ask {TheOneHomeName} and drop the check.");
        }

        [Test]
        public void A_role_in_a_scope_it_does_not_fit_cannot_be_built()
        {
            var home = TheHomeInTheCompiledCode();
            Assert.That(home, Is.Not.Null, $"WHAT: the compiled code holds no type {TheOneHome}. WHY: a role is only held with a scope it fits. HOW: create the type there.");

            const BindingFlags onAnInstance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var waysAroundTheQuestion = home!.GetConstructors(onAnInstance).Where(constructor => !constructor.IsPrivate).Select(constructor => $"constructor {constructor}")
                .Concat(home.GetProperties(onAnInstance).Where(property => property.SetMethod is { IsPrivate: false }).Select(property => $"setter of {property.Name}"))
                .Concat(home.IsValueType ? ["its default value"] : []);

            Assert.That(waysAroundTheQuestion, Is.Empty,
                $"WHAT: a {TheOneHomeName} can be built without asking whether the role fits. WHY: whoever holds one relies on the role fitting the scope. HOW: make it a class with private constructors and no setters, handed out only by its questions.");
        }

        [TestCase(PermissionScopeType.System, "SystemAdmin on System")]
        [TestCase(PermissionScopeType.Team, "TeamAdmin on Team 5", "Viewer on Team 5", "UnitAdmin on Team 5")]
        [TestCase(PermissionScopeType.Portfolio, "PortfolioAdmin on Portfolio 5", "Viewer on Portfolio 5", "UnitAdmin on Portfolio 5")]
        [TestCase(PermissionScopeType.AllUnits)]
        [TestCase(AScopeNobodyKnows)]
        public async Task An_API_key_on_this_scope_takes_exactly_these_entries_and_stores_them_as_sent(PermissionScopeType scope, params string[] accepted)
        {
            var refusals = new List<string>();
            foreach (var entry in EveryEntryOn(scope))
            {
                var answer = await scenario.AsksForAKey(AccessScenario.Alex, entry);
                if (answer != "201")
                {
                    refusals.Add($"{Shown(entry)}: {answer}");
                }
            }

            var stored = scenario.TheStoredKeys();
            var everyOtherEntry = EveryEntryOn(scope).Select(Shown).Except(accepted).Select(entry => $"{entry}: {KeyEntryRefused}");
            using (Assert.EnterMultipleScope())
            {
                Assert.That(stored, Is.EquivalentTo(accepted.Select(StoredAs)),
                    $"WHAT: the keys stored for {scope} are not the ones allowed. WHY: a key is limited to one unit, or is a System Admin key; a key on all units would reach every Team and Portfolio, and a System Admin entry with a unit number names nothing. HOW: refuse every other entry before storing, and store an accepted one as sent, Admin of a unit as the old admin role of its kind of unit.");
                Assert.That(refusals, Is.EquivalentTo(everyOtherEntry),
                    "WHAT: an entry that does not fit was not refused with the text for API keys. WHY: the caller is told what to mend. HOW: answer 400 with that text for every entry that does not fit.");
            }
        }

        [TestCaseSource(nameof(KeysWithTwoEntries))]
        public async Task The_first_API_key_entry_that_cannot_be_given_decides_the_answer(ApiKeyScopeDto first, ApiKeyScopeDto second, string expected)
        {
            var answer = await scenario.AsksForAKey(AccessScenario.RobinWhoIsAdminOfTeamFive, first, second);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer, Is.EqualTo(expected),
                    "WHAT: a later entry decided the answer. WHY: entries are judged one by one: does it fit, then is it theirs to give. HOW: answer for an entry before looking at the next.");
                Assert.That(scenario.TheStoredKeys(), Is.Empty, "WHAT: a refused key was stored. WHY: a refusal stores nothing. HOW: judge every entry before storing.");
            }
        }

        [Test]
        public async Task A_Team_Admin_is_not_given_a_System_Admin_key_by_naming_their_own_Team()
        {
            var answer = await scenario.AsksForAKey(AccessScenario.RobinWhoIsAdminOfTeamFive, Entry(UserRole.SystemAdmin, PermissionScopeType.System, UnitFive));

            Assert.That(answer, Is.EqualTo(KeyEntryRefused),
                "WHAT: a Team Admin was not refused a System Admin key. WHY: a System Admin entry with a unit number names nothing, so it is refused before any right on the unit numbered is asked. HOW: read the entry through PermissionScope.FromStored.");
        }

        [TestCase(PermissionScopeType.System, UserRole.SystemAdmin)]
        [TestCase(PermissionScopeType.Team, UserRole.TeamAdmin, UserRole.Viewer, UserRole.UnitAdmin)]
        [TestCase(PermissionScopeType.Portfolio, UserRole.PortfolioAdmin, UserRole.Viewer, UserRole.UnitAdmin)]
        [TestCase(PermissionScopeType.AllUnits, UserRole.Viewer, UserRole.UnitAdmin)]
        public async Task A_group_rule_on_this_scope_changes_to_exactly_these_roles(PermissionScopeType scope, params UserRole[] accepted)
        {
            int? unit = scope is PermissionScopeType.Team or PermissionScopeType.Portfolio ? UnitFive : null;

            var changes = new List<string>();
            foreach (var role in EveryRole)
            {
                changes.Add($"{role}: {await scenario.ChangesAGroupRule(Entry(accepted[0], scope, unit), role)}");
            }

            var everyChange = EveryRole.Select(role => accepted.Contains(role)
                ? $"{role}: accepted, rule holds {StoredRoleOf(role, scope)}"
                : $"{role}: {GroupRuleRefused}, rule holds {accepted[0]}");
            Assert.That(changes, Is.EqualTo(everyChange),
                $"WHAT: a rule on {scope} changed to a role it may not hold, or was refused another way. WHY: a rule holds only roles that fit where it applies, and a refusal leaves it as it was. HOW: ask whether the role fits before changing the rule.");
        }

        [Test]
        public async Task A_group_rule_whose_role_does_not_fit_is_refused_with_the_text_for_group_rules()
        {
            string[] accepted =
            [
                "SystemAdmin on System",
                "TeamAdmin on Team 5", "Viewer on Team 5", "UnitAdmin on Team 5",
                "PortfolioAdmin on Portfolio 5", "Viewer on Portfolio 5", "UnitAdmin on Portfolio 5",
                "Viewer on AllUnits", "UnitAdmin on AllUnits",
            ];

            var answers = new List<string>();
            var thatDoNotFit = EveryScope.SelectMany(EveryEntryOn).Where(rule => !accepted.Contains(Shown(rule))).ToList();
            foreach (var rule in thatDoNotFit)
            {
                answers.Add($"{Shown(rule)}: {await scenario.AddsAGroupRule(rule)}");
            }

            Assert.That(answers, Is.EqualTo(thatDoNotFit.Select(rule => $"{Shown(rule)}: {GroupRuleRefused}")),
                "WHAT: a group rule that does not fit was accepted or refused another way. WHY: the System Admin is told that the role does not fit the scope. HOW: answer with that code and text.");
        }

        [TestCase(PermissionScopeType.Team, UserRole.TeamAdmin, TeamMemberRefused)]
        [TestCase(PermissionScopeType.Portfolio, UserRole.PortfolioAdmin, PortfolioMemberRefused)]
        public async Task A_member_of_a_unit_is_made_its_admin_or_a_Viewer_of_it_and_nothing_else(PermissionScopeType unitKind, UserRole itsAdmin, string refusal)
        {
            var answers = new List<string>();
            foreach (var role in EveryRole)
            {
                answers.Add($"{role}: {await scenario.MakesSomeoneNewAMember(unitKind, UnitFive, role)}");
            }

            string[] everyAnswer =
            [
                .. EveryRole.Select(role => role == itsAdmin || role == UserRole.Viewer || role == UserRole.UnitAdmin
                    ? $"{role}: accepted, stored {StoredRoleOf(role, unitKind)} on {unitKind} {UnitFive}"
                    : $"{role}: {refusal}{StoredNothing}"),
            ];
            Assert.That(answers, Is.EqualTo(everyAnswer),
                $"WHAT: a member of a {unitKind} was given a role they may not hold, or was refused another way. WHY: a member holds one of two roles on that one unit; any other, Admin on all above all, would reach further. HOW: refuse before storing, with the text for this kind of unit.");
        }

        [TestCase(PermissionScopeType.Team, TeamMemberRefused)]
        [TestCase(PermissionScopeType.Portfolio, PortfolioMemberRefused)]
        public async Task A_role_no_member_can_hold_is_refused_before_the_person_is_looked_up(PermissionScopeType unitKind, string refusal)
        {
            var answer = await scenario.MakesAStrangerAMember(unitKind, UnitFive, UserRole.SystemAdmin);

            Assert.That(answer, Is.EqualTo(refusal),
                "WHAT: the person was looked up first. WHY: whether a role fits needs nothing stored, so it is answered before any read. HOW: ask it first.");
        }

        // Admin of a unit is stored as the old admin role of its kind of unit, so the release before reads the row unchanged.
        private static UserRole StoredRoleOf(UserRole role, PermissionScopeType scope) => (role, scope) switch
        {
            (UserRole.UnitAdmin, PermissionScopeType.Team) => UserRole.TeamAdmin,
            (UserRole.UnitAdmin, PermissionScopeType.Portfolio) => UserRole.PortfolioAdmin,
            _ => role,
        };

        private static string StoredAs(string shownEntry)
            => shownEntry.Replace("UnitAdmin on Team", "TeamAdmin on Team", StringComparison.Ordinal).Replace("UnitAdmin on Portfolio", "PortfolioAdmin on Portfolio", StringComparison.Ordinal);

        private static IEnumerable<TestCaseData> KeysWithTwoEntries()
        {
            var fitsButIsNotTheirs = Entry(UserRole.Viewer, PermissionScopeType.Team, UnitFive + 1);
            var fitsAndIsTheirs = Entry(UserRole.TeamAdmin, PermissionScopeType.Team, UnitFive);
            var doesNotFit = Entry(UserRole.Viewer, PermissionScopeType.AllUnits, null);

            yield return new TestCaseData(fitsButIsNotTheirs, doesNotFit, KeyNotTheirsToGive).SetArgDisplayNames("not theirs to give", "does not fit", "403");
            yield return new TestCaseData(doesNotFit, fitsButIsNotTheirs, KeyEntryRefused).SetArgDisplayNames("does not fit", "not theirs to give", "400");
            yield return new TestCaseData(fitsAndIsTheirs, doesNotFit, KeyEntryRefused).SetArgDisplayNames("theirs to give", "does not fit", "400");
        }

        private static Type? TheHomeInTheCompiledCode() => typeof(RbacAdministrationService).Assembly.GetType(TheOneHome);

        private static IEnumerable<ApiKeyScopeDto> EveryEntryOn(PermissionScopeType scope)
            => from role in EveryRole
               from number in WithAndWithoutANumber
               select Entry(role, scope, number);

        private static ApiKeyScopeDto Entry(UserRole role, PermissionScopeType scope, int? number)
            => new() { Role = role, ScopeType = scope, ScopeId = number };

        private static string Shown(ApiKeyScopeDto entry) => Shown(entry.Role, entry.ScopeType, entry.ScopeId);

        private static string Shown(UserRole role, PermissionScopeType scope, int? number)
            => number is null ? $"{role} on {scope}" : $"{role} on {scope} {number}";

        private static string Shown(RbacOperationResult result)
            => result.Succeeded ? "accepted" : $"{result.ErrorCode} '{result.Message}'";

        /// <summary>
        /// Access built as the product builds it over a database of the scenario's own, with access control switched on:
        /// Alex is System Admin and Robin is admin of one Team. Each answer is told in words.
        /// </summary>
        private sealed class AccessScenario : IDisposable
        {
            public const string Alex = "oidc|alex-chen";

            public const string RobinWhoIsAdminOfTeamFive = "oidc|robin-lee";

            private const int SomeoneNeverStored = 9999;

            private readonly ServicePortHarness harness;

            public AccessScenario()
            {
                harness = new ServicePortHarness(services =>
                {
                    services.AddSingleton(Options.Create(new AuthorizationConfiguration { Enabled = true }));
                    services.AddSingleton(Mock.Of<ILicenseService>(licence => licence.CanUsePremiumFeatures()));
                    services.AddSingleton<TimeProvider>(new FakeTimeProvider(TestToday.FrozenNow));
                    services.AddScoped<IApiKeyRepository, ApiKeyRepository>();
                    services.AddAccess();
                });

                using var scope = harness.NewScope();
                var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                context.UserPermissions.Add(new UserPermission { UserProfileId = IsKnown(context, Alex), Role = UserRole.SystemAdmin, ScopeType = PermissionScopeType.System });
                context.UserPermissions.Add(new UserPermission { UserProfileId = IsKnown(context, RobinWhoIsAdminOfTeamFive), Role = UserRole.TeamAdmin, ScopeType = PermissionScopeType.Team, ScopeId = UnitFive });
                context.SaveChanges();
            }

            public async Task<string> AsksForAKey(string person, params ApiKeyScopeDto[] entries)
            {
                using var scope = harness.NewScope();
                var controller = new ApiKeyController(
                    scope.ServiceProvider.GetRequiredService<IApiKeyManagement>(),
                    scope.ServiceProvider.GetRequiredService<IRbacAdministrationService>())
                {
                    ControllerContext = new ControllerContext
                    {
                        HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", person)], "oidc")) },
                    },
                };

                var answer = (ObjectResult)await controller.CreateApiKey(new CreateApiKeyRequest { Name = "report", Scope = entries });
                return answer.StatusCode == StatusCodes.Status201Created ? "201" : $"{answer.StatusCode} '{answer.Value}'";
            }

            /// <summary>What each stored key is limited to; a key limited to nothing shows as full access.</summary>
            public List<string> TheStoredKeys()
            {
                using var scope = harness.NewScope();
                var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                var limits = context.ApiKeyPermissions.AsNoTracking().ToList().ToLookup(row => row.ApiKeyId);
                return
                [
                    .. context.ApiKeys.AsNoTracking().ToList().Select(key => limits[key.Id].Any()
                        ? string.Join(" and ", limits[key.Id].Select(row => Shown(row.Role, row.ScopeType, row.ScopeId)))
                        : "full access"),
                ];
            }

            public Task<string> AddsAGroupRule(ApiKeyScopeDto rule) => TheAnswer(port => port.CreateGroupMappingAsync("any-group", rule.Role, rule.ScopeType, rule.ScopeId));

            public async Task<string> ChangesAGroupRule(ApiKeyScopeDto rule, UserRole newRole)
            {
                var group = $"group changing to {newRole}";
                int id;
                using (var scope = harness.NewScope())
                {
                    var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                    var stored = new RbacGroupMapping { GroupValue = group, Role = rule.Role, ScopeType = rule.ScopeType, ScopeId = rule.ScopeId };
                    context.RbacGroupMappings.Add(stored);
                    await context.SaveChangesAsync();
                    id = stored.Id;
                }

                var answer = await TheAnswer(port => port.UpdateGroupMappingRoleAsync(id, newRole, null));

                using var afterwards = harness.NewScope();
                var holds = afterwards.ServiceProvider.GetRequiredService<LighthouseAppContext>().RbacGroupMappings.AsNoTracking().Single(mapping => mapping.Id == id).Role;
                return $"{answer}, rule holds {holds}";
            }

            public async Task<string> MakesSomeoneNewAMember(PermissionScopeType unitKind, int unit, UserRole role)
            {
                int someone;
                using (var scope = harness.NewScope())
                {
                    someone = IsKnown(scope.ServiceProvider.GetRequiredService<LighthouseAppContext>(), $"oidc|asked to be {role}");
                }

                var answer = await MakesAMember(someone, unitKind, unit, role);

                using var afterwards = harness.NewScope();
                var rows = await afterwards.ServiceProvider.GetRequiredService<LighthouseAppContext>().UserPermissions.AsNoTracking().Where(row => row.UserProfileId == someone).ToListAsync();
                return rows.Count == 0
                    ? $"{answer}{StoredNothing}"
                    : $"{answer}, stored {string.Join(" and ", rows.Select(row => Shown(row.Role, row.ScopeType, row.ScopeId)))}";
            }

            public Task<string> MakesAStrangerAMember(PermissionScopeType unitKind, int unit, UserRole role) => MakesAMember(SomeoneNeverStored, unitKind, unit, role);

            public void Dispose() => harness.Dispose();

            private Task<string> MakesAMember(int someone, PermissionScopeType unitKind, int unit, UserRole role)
                => TheAnswer(port => unitKind == PermissionScopeType.Team
                    ? port.SetTeamMemberRoleAsync(someone, unit, role)
                    : port.SetPortfolioMemberRoleAsync(someone, unit, role));

            private async Task<string> TheAnswer(Func<IRbacAdministrationService, Task<RbacOperationResult>> step)
            {
                using var scope = harness.NewScope();
                return Shown(await step(scope.ServiceProvider.GetRequiredService<IRbacAdministrationService>()));
            }

            private static int IsKnown(LighthouseAppContext context, string subject)
            {
                var person = new UserProfile { Subject = subject, SubjectClaimType = "sub", DisplayName = subject };
                context.UserProfiles.Add(person);
                context.SaveChanges();
                return person.Id;
            }
        }
    }
}
