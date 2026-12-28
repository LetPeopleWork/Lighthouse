using System.Reflection;
using System.Security.Claims;
using Lighthouse.Backend.API;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Access.Domain;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.ApiKeys
{
    /// <summary>
    /// Erin is System Admin only because the server configuration names her as an Emergency Admin; no role is stored for
    /// her or anyone else. She creates API keys, and a request signed in with one of them may do what the key's limits
    /// name and nothing more. Her own sign-in, a key without limits and a key limited to System Admin keep every right.
    /// </summary>
    [TestFixture]
    public class EmergencyAdminKeyLimitsTest
    {
        private const string Erin = "auth0|erin-emergency-admin";

        private const string ReadTeamZenith = "read Team Zenith";

        private const string ChangeTeamZenith = "change Team Zenith";

        private const string ReadTeamApollo = "read Team Apollo";

        private const string ChangeTeamApollo = "change Team Apollo";

        private const string ReadPortfolioOcean = "read Portfolio Ocean";

        private const string ChangePortfolioOcean = "change Portfolio Ocean";

        private const string ReadPortfolioDesert = "read Portfolio Desert";

        private const string ChangePortfolioDesert = "change Portfolio Desert";

        private const string ManageMembersOfTeamZenith = "manage the members of Team Zenith";

        private const string ManageMembersOfTeamApollo = "manage the members of Team Apollo";

        private const string ManageMembersOfPortfolioOcean = "manage the members of Portfolio Ocean";

        private const string ManageAccess = "manage access";

        private const string CreateATeam = "create a Team";

        private const string CreateAPortfolio = "create a Portfolio";

        private const string DeleteAUnit = "delete a Team or Portfolio";

        private const string ChangeSystemSettings = "change system settings";

        private const string ChangeWorkTrackingConnections = "change work tracking connections";

        private const string ReplaceTheLicense = "replace the license";

        private static readonly string[] EveryRight =
        [
            ReadTeamZenith, ChangeTeamZenith, ReadTeamApollo, ChangeTeamApollo,
            ReadPortfolioOcean, ChangePortfolioOcean, ReadPortfolioDesert, ChangePortfolioDesert,
            ManageMembersOfTeamZenith, ManageMembersOfTeamApollo, ManageMembersOfPortfolioOcean,
            ManageAccess, CreateATeam, CreateAPortfolio, DeleteAUnit,
            ChangeSystemSettings, ChangeWorkTrackingConnections, ReplaceTheLicense,
        ];

        private ServicePortHarness harness = null!;

        private Team zenith = null!;

        private Team apollo = null!;

        private Portfolio ocean = null!;

        private Portfolio desert = null!;

        [SetUp]
        public async Task ErinIsAnEmergencyAdminWithNoStoredRole()
        {
            harness = new ServicePortHarness(services =>
            {
                services.AddSingleton(Options.Create(new AuthorizationConfiguration { Enabled = true, EmergencySystemAdminSubjects = [Erin] }));
                services.AddSingleton(Mock.Of<ILicenseService>(licence => licence.CanUsePremiumFeatures()));
                services.AddSingleton<TimeProvider>(new FakeTimeProvider(TestToday.FrozenNow));
                services.AddScoped<IApiKeyRepository, ApiKeyRepository>();
                services.AddAccess();
            });

            StoreTwoTeamsAndTwoPortfolios();
            await ErinSignsInForTheFirstTime();
        }

        [TearDown]
        public void DisposeTheHarness() => harness.Dispose();

        [TestCase(UserRole.Viewer, PermissionScopeType.Team, new[] { ReadTeamZenith }, TestName = "A key of an Emergency Admin limited to viewing one Team reads that Team, and is refused changing it, reading another Team and reading a Portfolio")]
        [TestCase(UserRole.TeamAdmin, PermissionScopeType.Team, new[] { ReadTeamZenith, ChangeTeamZenith }, TestName = "A key of an Emergency Admin limited to Admin of one Team reads and changes that Team, and is refused reading or changing another Team or a Portfolio")]
        [TestCase(UserRole.Viewer, PermissionScopeType.Portfolio, new[] { ReadPortfolioOcean }, TestName = "A key of an Emergency Admin limited to viewing one Portfolio reads that Portfolio, and is refused changing it, reading another Portfolio and reading a Team")]
        [TestCase(UserRole.PortfolioAdmin, PermissionScopeType.Portfolio, new[] { ReadPortfolioOcean, ChangePortfolioOcean }, TestName = "A key of an Emergency Admin limited to Admin of one Portfolio reads and changes that Portfolio, and is refused reading or changing another Portfolio or a Team")]
        public async Task A_key_limited_to_one_unit_reads_and_changes_only_what_its_limit_names(UserRole role, PermissionScopeType kindOfUnit, string[] named)
        {
            var key = await SignedInWithAKeyOfErinLimitedTo(On(kindOfUnit, role));

            var allowed = await RightsOnUnitsOf(key);

            Assert.That(allowed, Is.EquivalentTo(named), $"WHAT: a key of an Emergency Admin limited to {role} on one {kindOfUnit} may [{string.Join(", ", allowed)}] instead of [{string.Join(", ", named)}]. WHY: a key has the rights its limits name and no others, whoever owns it. HOW: count the emergency role as the owner's System Admin role, then cut the owner's access down to the key's limits.");
        }

        [Test]
        public async Task A_key_of_an_Emergency_Admin_limited_to_one_Team_and_one_Portfolio_lists_only_that_Team_and_that_Portfolio()
        {
            var key = await SignedInWithAKeyOfErinLimitedTo(On(PermissionScopeType.Team, UserRole.Viewer), On(PermissionScopeType.Portfolio, UserRole.PortfolioAdmin));

            var teams = await Port(port => port.GetReadableTeamIdsAsync(key, [zenith.Id, apollo.Id]));
            var portfolios = await Port(port => port.GetReadableUpperUnitIdsAsync(key, [ocean.Id, desert.Id]));
            var portfoliosToChange = await Port(port => port.GetWritableUpperUnitIdsAsync(key, [ocean.Id, desert.Id]));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(teams, Is.EqualTo(new[] { zenith.Id }), "WHAT: the Teams listed for the key are not exactly the one its limits name. WHY: a list shows only what the key may read. HOW: filter the list by the key's limits, also when its owner is an Emergency Admin.");
                Assert.That(portfolios, Is.EqualTo(new[] { ocean.Id }), "WHAT: the Portfolios listed for the key are not exactly the one its limits name. WHY: a list shows only what the key may read. HOW: filter the list by the key's limits, also when its owner is an Emergency Admin.");
                Assert.That(portfoliosToChange, Is.EqualTo(new[] { ocean.Id }), "WHAT: the Portfolios the key may change are not exactly the one its limits name. WHY: a key changes only what its limits name. HOW: filter the list by the key's limits, also when its owner is an Emergency Admin.");
            }
        }

        [Test]
        public async Task A_key_of_an_Emergency_Admin_limited_to_Admin_of_one_Team_manages_the_members_of_that_Team_and_is_refused_managing_access_managing_other_members_creating_or_deleting_a_Team_or_Portfolio_changing_system_settings_or_work_tracking_connections_and_replacing_the_license()
        {
            var key = await SignedInWithAKeyOfErinLimitedTo(On(PermissionScopeType.Team, UserRole.TeamAdmin));

            var allowed = await RightsToAdministerOf(key);

            Assert.That(allowed, Is.EqualTo(new[] { ManageMembersOfTeamZenith }), $"WHAT: a key of an Emergency Admin limited to Admin of one Team may [{string.Join(", ", allowed)}] instead of only [{ManageMembersOfTeamZenith}]. WHY: Admin of one Team is no System Admin, whoever owns the key. HOW: answer System Admin for a key only when its limits name it.");
        }

        [Test]
        public async Task A_key_of_an_Emergency_Admin_limited_to_Admin_of_one_Team_is_refused_creating_a_System_Admin_key_and_no_key_is_stored()
        {
            var key = await SignedInWithAKeyOfErinLimitedTo(On(PermissionScopeType.Team, UserRole.TeamAdmin));
            var keysBefore = KeysOfErin();

            var answer = await AsksForAKeyLimitedTo(key, SystemAdmin());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer, Is.EqualTo(StatusCodes.Status403Forbidden), "WHAT: a key limited to one Team was given a System Admin key. WHY: a key may pass on no right it lacks, or its limits could be shed by asking for a new key. HOW: decide what a key may pass on from its own limits, also when its owner is an Emergency Admin.");
                Assert.That(KeysOfErin(), Is.EqualTo(keysBefore), "WHAT: the stored keys changed after a refusal. WHY: a refusal changes nothing. HOW: decide before storing.");
            }
        }

        [Test]
        public async Task An_Emergency_Admin_signed_in_themselves_with_no_stored_role_who_owns_a_limited_key_reads_and_changes_every_unit_manages_access_and_creates_and_deletes_Teams_and_Portfolios()
        {
            await SignedInWithAKeyOfErinLimitedTo(On(PermissionScopeType.Team, UserRole.Viewer));

            await AssertHasEveryRight(ErinSignedIn(), "the own sign-in of an Emergency Admin who owns a limited key");
        }

        [Test]
        public async Task A_key_without_limits_of_an_Emergency_Admin_with_no_stored_role_reads_and_changes_every_unit_manages_access_and_creates_and_deletes_Teams_and_Portfolios()
        {
            await AssertHasEveryRight(await SignedInWithAKeyOfErinLimitedTo(), "an Emergency Admin's key without limits");
        }

        [Test]
        public async Task A_key_limited_to_System_Admin_of_an_Emergency_Admin_with_no_stored_role_reads_and_changes_every_unit_manages_access_and_creates_and_deletes_Teams_and_Portfolios()
        {
            await AssertHasEveryRight(await SignedInWithAKeyOfErinLimitedTo(SystemAdmin()), "an Emergency Admin's key limited to System Admin");
        }

        private async Task AssertHasEveryRight(ClaimsPrincipal caller, string who)
        {
            string[] allowed = [.. await RightsOnUnitsOf(caller), .. await RightsToAdministerOf(caller)];

            Assert.That(allowed, Is.EqualTo(EveryRight), $"WHAT: {who} lacks a System Admin right. WHY: a configured Emergency Admin is System Admin with no role stored, and only a key's limits take rights away. HOW: count the emergency role as the owner's System Admin role before any limits are applied.");
        }

        private async Task<string[]> RightsOnUnitsOf(ClaimsPrincipal caller) => await AllowedAmong(
        [
            (ReadTeamZenith, port => port.CanSatisfyRequirementAsync(caller, RbacGuardRequirement.TeamRead, zenith.Id)),
            (ChangeTeamZenith, port => port.CanSatisfyRequirementAsync(caller, RbacGuardRequirement.TeamWrite, zenith.Id)),
            (ReadTeamApollo, port => port.CanSatisfyRequirementAsync(caller, RbacGuardRequirement.TeamRead, apollo.Id)),
            (ChangeTeamApollo, port => port.CanSatisfyRequirementAsync(caller, RbacGuardRequirement.TeamWrite, apollo.Id)),
            (ReadPortfolioOcean, port => port.CanSatisfyRequirementAsync(caller, RbacGuardRequirement.PortfolioRead, ocean.Id)),
            (ChangePortfolioOcean, port => port.CanSatisfyRequirementAsync(caller, RbacGuardRequirement.PortfolioWrite, ocean.Id)),
            (ReadPortfolioDesert, port => port.CanSatisfyRequirementAsync(caller, RbacGuardRequirement.PortfolioRead, desert.Id)),
            (ChangePortfolioDesert, port => port.CanSatisfyRequirementAsync(caller, RbacGuardRequirement.PortfolioWrite, desert.Id)),
        ]);

        private async Task<string[]> RightsToAdministerOf(ClaimsPrincipal caller) => await AllowedAmong(
        [
            (ManageMembersOfTeamZenith, port => port.CanManageTeamMembershipAsync(caller, zenith.Id)),
            (ManageMembersOfTeamApollo, port => port.CanManageTeamMembershipAsync(caller, apollo.Id)),
            (ManageMembersOfPortfolioOcean, port => port.CanManagePortfolioMembershipAsync(caller, ocean.Id)),
            (ManageAccess, port => port.CanSatisfyRequirementAsync(caller, RbacGuardRequirement.SystemAdmin)),
            (CreateATeam, port => port.CanSatisfyRequirementAsync(caller, RbacGuardRequirement.CanCreateTeam)),
            (CreateAPortfolio, port => port.CanSatisfyRequirementAsync(caller, RbacGuardRequirement.CanCreatePortfolio)),
            (DeleteAUnit, port => port.CanSatisfyRequirementAsync(caller, RbacGuardRequirement.CanDeleteUnit)),
            (ChangeSystemSettings, port => port.CanSatisfyRequirementAsync(caller, DeclaredOn<AppSettingsController>(nameof(AppSettingsController.UpdateDataFreshness)))),
            (ChangeWorkTrackingConnections, port => port.CanSatisfyRequirementAsync(caller, DeclaredOn<WorkTrackingSystemConnectionController>(nameof(WorkTrackingSystemConnectionController.UpdateWorkTrackingSystemConnectionAsync)))),
            (ReplaceTheLicense, port => port.CanSatisfyRequirementAsync(caller, DeclaredOn<LicenseController>(nameof(LicenseController.ImportLicense)))),
        ]);

        /// <summary>What the route itself asks of a caller, so a route that asks for less shows here as a right the key should not have.</summary>
        private static RbacGuardRequirement DeclaredOn<TController>(string action)
        {
            var guard = typeof(TController).GetMethod(action)?.GetCustomAttribute<RbacGuardAttribute>();
            return guard is { Check: true }
                ? guard.Requirement
                : throw new AssertionException($"WHAT: {typeof(TController).Name}.{action} declares no right a caller needs. WHY: without one anybody signed in may use it, limited keys included. HOW: guard the action.");
        }

        private async Task<string[]> AllowedAmong((string Right, Func<IRbacAdministrationService, Task<bool>> IsAllowed)[] asked)
        {
            var allowed = new List<string>();
            foreach (var (right, isAllowed) in asked)
            {
                if (await Port(isAllowed))
                {
                    allowed.Add(right);
                }
            }

            return [.. allowed];
        }

        private ApiKeyScopeDto On(PermissionScopeType kindOfUnit, UserRole role) => new()
        {
            Role = role,
            ScopeType = kindOfUnit,
            ScopeId = kindOfUnit == PermissionScopeType.Team ? zenith.Id : ocean.Id,
        };

        private static ApiKeyScopeDto SystemAdmin() => new() { Role = UserRole.SystemAdmin, ScopeType = PermissionScopeType.System };

        /// <summary>The caller the key handler builds for a request that carries the new key.</summary>
        private async Task<ClaimsPrincipal> SignedInWithAKeyOfErinLimitedTo(params ApiKeyScopeDto[] limits)
        {
            using var scope = harness.NewScope();
            var keys = scope.ServiceProvider.GetRequiredService<IApiKeyManagement>();
            var keyCheck = scope.ServiceProvider.GetRequiredService<IApiKeyCheck>();
            var created = await keys.CreateApiKeyAsync("report key", string.Empty, "Erin", Erin, limits);
            var validated = await keyCheck.ValidateApiKeyWithOwnerAsync(created.PlainTextKey);
            Assert.That(validated.IsValid, Is.True, "WHAT: the key just created did not validate. WHY: the scenario signs in with it. HOW: check the key's hash and salt.");
            return ApiKeyPrincipalFactory.Create(validated, "LighthouseApiKey");
        }

        private async Task<int?> AsksForAKeyLimitedTo(ClaimsPrincipal caller, ApiKeyScopeDto limit)
        {
            using var scope = harness.NewScope();
            var controller = new ApiKeyController(
                scope.ServiceProvider.GetRequiredService<IApiKeyManagement>(),
                scope.ServiceProvider.GetRequiredService<IRbacAdministrationService>())
            {
                ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = caller } },
            };

            return ((ObjectResult)await controller.CreateApiKey(new CreateApiKeyRequest { Name = "broader key", Scope = [limit] })).StatusCode;
        }

        private int[] KeysOfErin()
        {
            using var scope = harness.NewScope();
            return [.. scope.ServiceProvider.GetRequiredService<IApiKeyManagement>().GetApiKeysByOwnerSubject(Erin).Select(key => key.Id)];
        }

        private static ClaimsPrincipal ErinSignedIn() => new(new ClaimsIdentity([new Claim("sub", Erin), new Claim("name", "Erin")], "oidc"));

        private async Task ErinSignsInForTheFirstTime()
        {
            using var scope = harness.NewScope();
            await scope.ServiceProvider.GetRequiredService<ICurrentUserProfileService>().GetOrCreateFromPrincipalAsync(ErinSignedIn());
        }

        private void StoreTwoTeamsAndTwoPortfolios()
        {
            var connection = new WorkTrackingSystemConnection { Name = "Tracker", WorkTrackingSystem = WorkTrackingSystems.Jira };
            zenith = new Team { Name = "Team Zenith", StoredOn = connection, DataRetrievalValue = "project = ZENITH" };
            apollo = new Team { Name = "Team Apollo", StoredOn = connection, DataRetrievalValue = "project = APOLLO" };
            ocean = new Portfolio { Name = "Portfolio Ocean", StoredOn = connection, DataRetrievalValue = "project = OCEAN" };
            desert = new Portfolio { Name = "Portfolio Desert", StoredOn = connection, DataRetrievalValue = "project = DESERT" };

            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            context.Teams.AddRange(zenith, apollo);
            context.Portfolios.AddRange(ocean, desert);
            context.SaveChanges();
        }

        private async Task<T> Port<T>(Func<IRbacAdministrationService, Task<T>> step)
        {
            using var scope = harness.NewScope();
            return await step(scope.ServiceProvider.GetRequiredService<IRbacAdministrationService>());
        }
    }
}
