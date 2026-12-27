using System.Security.Claims;
using System.Text.Json;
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
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.ApiKeys
{
    /// <summary>
    /// The SSO groups a person had at their last sign-in are stored on their profile, and an API key they own reaches what
    /// the group rules give those groups, next to the rights stored for the person themselves. Run with the real key and
    /// access services over a database of the scenario's own and no web host.
    /// </summary>
    [TestFixture]
    public class GroupSnapshotInheritanceAtThePortTest
    {
        private const string Owner = "owner-subject";

        private const string SystemAdminSubject = "system-admin-subject";

        private const string GroupAlpha = "team-alpha-group";

        private const string GroupViewers = "viewers";

        private const int TeamAlphaId = 42;

        private static readonly string[] AlphaOnlyGroups = [GroupAlpha];

        private static readonly string[] ViewersOnlyGroups = [GroupViewers];

        private static readonly string[] AlphaAndViewersGroups = [GroupAlpha, GroupViewers];

        private ServicePortHarness harness = null!;

        [SetUp]
        public void BuildTheServices()
        {
            harness = new ServicePortHarness(services =>
            {
                services.AddSingleton(Options.Create(new AuthorizationConfiguration { Enabled = true, GroupClaimName = "groups" }));
                services.AddSingleton(Mock.Of<ILicenseService>(licence => licence.CanUsePremiumFeatures()));
                services.AddSingleton<TimeProvider>(new FakeTimeProvider(TestToday.FrozenNow));
                services.AddScoped<IApiKeyRepository, ApiKeyRepository>();
                services.AddAccess();
            });
            StoreTheSystemAdmin();
        }

        [TearDown]
        public void DisposeTheHarness() => harness.Dispose();

        [Test]
        public async Task The_groups_of_a_sign_in_are_stored_on_the_profile_as_a_list()
        {
            StoreAPerson(Owner, groups: null);

            using (var scope = harness.NewScope())
            {
                await scope.ServiceProvider.GetRequiredService<IOidcGroupSnapshotWriter>().WriteAsync(Owner, AlphaAndViewersGroups, CancellationToken.None);
            }

            Assert.That(StoredGroupsOf(Owner), Is.EqualTo(JsonSerializer.Serialize(AlphaAndViewersGroups)),
                "WHAT: the groups of the sign-in are not on the profile as the list they came in. WHY: key calls read them back to apply the group rules. HOW: store the list serialised on the person's profile.");
        }

        [Test]
        public async Task A_person_seen_for_the_first_time_gets_a_profile_stamped_with_the_clock_in_UTC()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

            await scope.ServiceProvider.GetRequiredService<IOidcGroupSnapshotWriter>().WriteAsync("newcomer-subject", AlphaOnlyGroups, CancellationToken.None);

            var created = context.UserProfiles.Single(profile => profile.Subject == "newcomer-subject");
            using (Assert.EnterMultipleScope())
            {
                Assert.That(created.CreatedAt, Is.EqualTo(TestToday.FrozenNow.UtcDateTime), "WHAT: the new profile was not created at the clock's instant. WHY: the time it was first seen is shown to administrators. HOW: stamp it from the injected clock.");
                Assert.That(created.CreatedAt.Kind, Is.EqualTo(DateTimeKind.Utc), "WHAT: the creation time is not UTC. WHY: it is shown in the reader's zone. HOW: take the UTC date time.");
                Assert.That(created.LastSeenAt, Is.EqualTo(TestToday.FrozenNow.UtcDateTime), "WHAT: the new profile was not seen at the clock's instant. WHY: creating it is the first sight of the person. HOW: stamp it from the injected clock.");
                Assert.That(created.LastSeenAt.Kind, Is.EqualTo(DateTimeKind.Utc), "WHAT: the last-seen time is not UTC. WHY: it is shown in the reader's zone. HOW: take the UTC date time.");
            }
        }

        [Test]
        public async Task A_key_reaches_a_Team_that_a_group_rule_gives_to_a_group_its_owner_was_in()
        {
            var owner = StoreAPerson(Owner, AlphaOnlyGroups);
            StoreARule(GroupAlpha, UserRole.Viewer, TeamAlphaId);
            var key = await CreateKeyFor(owner, scope: null);

            var readable = await ReadableTeamsOf(key);

            Assert.That(readable, Does.Contain(TeamAlphaId), "WHAT: a key was kept from a Team its owner reaches through a group. WHY: a key without limits carries its owner's rights, those of the groups of the last sign-in included. HOW: add the rules of the stored groups to the owner's rights.");
        }

        [Test]
        public async Task A_key_loses_the_Team_when_the_group_rule_is_deleted()
        {
            var owner = StoreAPerson(Owner, AlphaOnlyGroups);
            var rule = StoreARule(GroupAlpha, UserRole.Viewer, TeamAlphaId);
            var key = await CreateKeyFor(owner, scope: null);
            var readableWithTheRule = await ReadableTeamsOf(key);

            using (var scope = harness.NewScope())
            {
                await scope.ServiceProvider.GetRequiredService<IRbacAdministrationService>().RemoveGroupMappingAsync(rule);
            }

            var readableWithoutIt = await ReadableTeamsOf(key);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(readableWithTheRule, Does.Contain(TeamAlphaId), "WHAT: the rule gave nothing before it was deleted. WHY: the scenario needs the access to see it go. HOW: apply the rules of the stored groups.");
                Assert.That(readableWithoutIt, Does.Not.Contain(TeamAlphaId), "WHAT: a key still reaches the Team after the rule was deleted. WHY: the rules are read on every call, not copied onto the key. HOW: resolve the group rules at call time.");
            }
        }

        [Test]
        public async Task A_right_stored_for_the_person_beats_what_the_group_rule_gives()
        {
            var owner = StoreAPerson(Owner, ViewersOnlyGroups);
            StoreARule(GroupViewers, UserRole.Viewer, TeamAlphaId);
            StoreARight(owner.Id, UserRole.TeamAdmin, TeamAlphaId);
            var key = await CreateKeyFor(owner, scope: null);

            var mayWrite = await (await CallerSignedInWith(key)).CanWriteTeam(TeamAlphaId);

            Assert.That(mayWrite, Is.True, "WHAT: a key was kept from writing a Team its owner administers. WHY: the stronger role wins over the group's Viewer rule. HOW: take the highest role of the person's rights and the group rules.");
        }

        [Test]
        public async Task An_owner_with_no_stored_groups_gives_a_key_no_group_rights()
        {
            var owner = StoreAPerson(Owner, groups: null);
            StoreARule(GroupAlpha, UserRole.Viewer, TeamAlphaId);
            var key = await CreateKeyFor(owner, scope: null);

            var readable = await ReadableTeamsOf(key);

            Assert.That(readable, Does.Not.Contain(TeamAlphaId), "WHAT: a key reached a Team through a group rule although no group was ever stored. WHY: without a sign-in snapshot only the person's own rights count. HOW: apply group rules only to stored groups.");
        }

        [Test]
        public async Task A_limited_key_keeps_what_the_owner_reaches_through_a_group()
        {
            var owner = StoreAPerson(Owner, AlphaOnlyGroups);
            StoreARule(GroupAlpha, UserRole.Viewer, TeamAlphaId);
            var key = await CreateKeyFor(owner, [new ApiKeyScopeDto { Role = UserRole.Viewer, ScopeType = PermissionScopeType.Team, ScopeId = TeamAlphaId }]);

            var readable = await ReadableTeamsOf(key);

            Assert.That(readable, Does.Contain(TeamAlphaId), "WHAT: a key limited to a Team its owner reaches through a group was kept from it. WHY: the key's rows are cut against the owner's rights, the group's included. HOW: feed the group rules into the owner's side of the cut.");
        }

        private async Task<IReadOnlyList<int>> ReadableTeamsOf(string plainTextKey)
            => await (await CallerSignedInWith(plainTextKey)).ReadableAmong([TeamAlphaId]);

        private void StoreTheSystemAdmin()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var admin = new UserProfile { Subject = SystemAdminSubject, SubjectClaimType = "sub", DisplayName = "System Admin" };
            context.UserProfiles.Add(admin);
            context.SaveChanges();
            context.UserPermissions.Add(new UserPermission { UserProfileId = admin.Id, Role = UserRole.SystemAdmin, ScopeType = PermissionScopeType.System });
            context.SaveChanges();
        }

        private UserProfile StoreAPerson(string subject, IReadOnlyList<string>? groups)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var person = new UserProfile
            {
                Subject = subject,
                SubjectClaimType = "sub",
                DisplayName = "Owner",
                Email = "owner@example.test",
                LastKnownGroupClaimValues = groups is null ? null : JsonSerializer.Serialize(groups),
            };
            context.UserProfiles.Add(person);
            context.SaveChanges();
            return person;
        }

        private string? StoredGroupsOf(string subject)
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().UserProfiles.Single(profile => profile.Subject == subject).LastKnownGroupClaimValues;
        }

        private int StoreARule(string group, UserRole role, int team)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var rule = new RbacGroupMapping { GroupValue = group, Role = role, ScopeType = PermissionScopeType.Team, ScopeId = team };
            context.RbacGroupMappings.Add(rule);
            context.SaveChanges();
            return rule.Id;
        }

        private void StoreARight(int person, UserRole role, int team)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            context.UserPermissions.Add(new UserPermission { UserProfileId = person, Role = role, ScopeType = PermissionScopeType.Team, ScopeId = team });
            context.SaveChanges();
        }

        private async Task<string> CreateKeyFor(UserProfile owner, IReadOnlyList<ApiKeyScopeDto>? scope)
        {
            using var scopeOfTheStep = harness.NewScope();
            var created = await scopeOfTheStep.ServiceProvider.GetRequiredService<IApiKeyManagement>()
                .CreateApiKeyAsync($"test-key-{Guid.NewGuid():N}", "for the group snapshot tests", owner.Subject, owner.Subject, scope);
            return created.PlainTextKey;
        }

        private async Task<KeyCaller> CallerSignedInWith(string plainTextKey)
        {
            using var scope = harness.NewScope();
            var validated = await scope.ServiceProvider.GetRequiredService<IApiKeyCheck>().ValidateApiKeyWithOwnerAsync(plainTextKey);
            Assert.That(validated.IsValid, Is.True, "WHAT: the key just created did not validate. WHY: the scenario signs in with it. HOW: check the key's hash and salt.");
            return new KeyCaller(harness, ApiKeyPrincipalFactory.Create(validated, "LighthouseApiKey"));
        }

        private sealed class KeyCaller(ServicePortHarness harness, ClaimsPrincipal principal)
        {
            public async Task<IReadOnlyList<int>> ReadableAmong(IEnumerable<int> teams)
            {
                using var scope = harness.NewScope();
                return await scope.ServiceProvider.GetRequiredService<IRbacAdministrationService>().GetReadableTeamIdsAsync(principal, teams);
            }

            public async Task<bool> CanWriteTeam(int team)
            {
                using var scope = harness.NewScope();
                return await scope.ServiceProvider.GetRequiredService<IRbacAdministrationService>().CanWriteTeamAsync(principal, team);
            }
        }
    }
}
