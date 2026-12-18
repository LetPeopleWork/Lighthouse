using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Moq;
using System.Security.Claims;

namespace Lighthouse.Backend.Tests.Modules.Access.Application
{
    [TestFixture]
    public class UnitMembersAndGroupRulesTest
    {
        private const int LeafUnit = 5;

        private DbContextOptions<LighthouseAppContext> options = null!;
        private Mock<ICurrentUserProfileService> currentUserProfileService = null!;
        private Mock<ILicenseService> licenseService = null!;

        [SetUp]
        public void SetUp()
        {
            options = new DbContextOptionsBuilder<LighthouseAppContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;
            currentUserProfileService = new Mock<ICurrentUserProfileService>();
            licenseService = new Mock<ILicenseService>();
            licenseService.Setup(l => l.CanUsePremiumFeatures()).Returns(true);
        }

        [Test]
        public async Task A_member_is_Admin_when_any_of_their_rows_on_the_unit_is_an_admin_row_and_Viewer_otherwise()
        {
            using var context = NewContext();
            context.UserProfiles.Add(Profile(1, "Ann", "ann@example.com"));
            context.UserProfiles.Add(Profile(2, "Ben", "ben@example.com"));
            context.UserProfiles.Add(Profile(3, "Cid", "cid@example.com"));
            context.UserPermissions.Add(new UserPermission { UserProfileId = 1, Role = UserRole.Viewer, ScopeType = PermissionScopeType.Team, ScopeId = LeafUnit });
            context.UserPermissions.Add(new UserPermission { UserProfileId = 2, Role = UserRole.Viewer, ScopeType = PermissionScopeType.Team, ScopeId = LeafUnit });
            context.UserPermissions.Add(new UserPermission { UserProfileId = 2, Role = UserRole.TeamAdmin, ScopeType = PermissionScopeType.Team, ScopeId = LeafUnit });
            context.UserPermissions.Add(new UserPermission { UserProfileId = 3, Role = UserRole.PortfolioAdmin, ScopeType = PermissionScopeType.Team, ScopeId = LeafUnit });
            await context.SaveChangesAsync();

            var members = await CreateSubject(context).GetTeamMembersAsync(LeafUnit);

            Assert.That(
                members.Select(member => $"{member.DisplayName}: {member.Role?.ToString() ?? "none"}"),
                Is.EqualTo(["Ann: Viewer", "Ben: UnitAdmin", "Cid: none"]),
                "WHAT: a member's role on the unit is wrong. WHY: Ann holds only a Viewer row, Ben a Viewer and an admin row, and Cid only the other kind's old admin role, which gives nothing on a leaf unit. HOW: read Admin when any member row on the unit is an admin row, Viewer otherwise, and no role from a row that gives nothing there.");
        }

        [Test]
        public async Task The_members_of_a_unit_are_listed_by_display_name_and_then_by_email()
        {
            using var context = NewContext();
            context.UserProfiles.Add(Profile(1, "Bea", "bea@example.com"));
            context.UserProfiles.Add(Profile(2, "Ann", "zed@example.com"));
            context.UserProfiles.Add(Profile(3, "Ann", "abe@example.com"));
            await context.SaveChangesAsync();

            var members = await CreateSubject(context).GetTeamMembersAsync(LeafUnit);

            Assert.That(members.Select(member => member.Email), Is.EqualTo(["abe@example.com", "zed@example.com", "bea@example.com"]));
        }

        [Test]
        public async Task The_access_summary_lists_administered_units_by_level_and_then_by_number()
        {
            using var context = NewContext();
            context.UserProfiles.Add(new UserProfile { Id = 1, Subject = "auth0|system-admin", SubjectClaimType = "sub" });
            context.UserPermissions.Add(new UserPermission { UserProfileId = 1, Role = UserRole.SystemAdmin, ScopeType = PermissionScopeType.System });
            context.UserProfiles.Add(new UserProfile { Id = 2, Subject = "auth0|unit-admin", SubjectClaimType = "sub" });
            context.UserPermissions.Add(new UserPermission { UserProfileId = 2, Role = UserRole.PortfolioAdmin, ScopeType = PermissionScopeType.Portfolio, ScopeId = 7 });
            context.UserPermissions.Add(new UserPermission { UserProfileId = 2, Role = UserRole.TeamAdmin, ScopeType = PermissionScopeType.Team, ScopeId = 11 });
            context.UserPermissions.Add(new UserPermission { UserProfileId = 2, Role = UserRole.TeamAdmin, ScopeType = PermissionScopeType.Team, ScopeId = 10 });
            context.Portfolios.Add(new Portfolio { Id = 7, Name = "Seven" });
            context.Teams.Add(new Team { Id = 11, Name = "Eleven" });
            context.Teams.Add(new Team { Id = 10, Name = "Ten" });
            await context.SaveChangesAsync();

            var principal = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", "auth0|unit-admin")], "TestAuthentication"));
            currentUserProfileService
                .Setup(s => s.GetOrCreateFromPrincipalAsync(principal, It.IsAny<CancellationToken>()))
                .ReturnsAsync(context.UserProfiles.Single(profile => profile.Id == 2));

            var summary = await CreateSubject(context).GetAuthorizationSummaryAsync(principal);

            Assert.That(summary.AdminUnits, Is.EqualTo(new[] { new AdminUnit(1, 10), new AdminUnit(1, 11), new AdminUnit(2, 7) }));
        }

        [Test]
        public async Task Removing_a_group_rule_removes_its_twin_and_leaves_every_rule_that_differs_in_one_part()
        {
            using var context = NewContext();
            var removed = GroupRule("readers", UserRole.Viewer, new UnitId(LevelId.FromNumber(2), 1));
            var twin = GroupRule("readers", UserRole.Viewer, new UnitId(LevelId.FromNumber(2), 1));
            context.RbacGroupMappings.AddRange(
                removed,
                twin,
                GroupRule("writers", UserRole.Viewer, new UnitId(LevelId.FromNumber(2), 1)),
                GroupRule("readers", UserRole.UnitAdmin, new UnitId(LevelId.FromNumber(2), 1)),
                GroupRule("readers", UserRole.Viewer, new UnitId(LevelId.FromNumber(3), 1)),
                GroupRule("readers", UserRole.Viewer, new UnitId(LevelId.FromNumber(2), 2)));
            await context.SaveChangesAsync();

            var result = await CreateSubject(context).RemoveGroupMappingAsync(removed.Id);

            var left = context.RbacGroupMappings.AsNoTracking().ToList()
                .Select(row => $"{row.GroupValue} {row.Role} on level {row.LevelId} unit {row.ScopeId}")
                .Order();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Succeeded, Is.True);
                Assert.That(left, Is.EqualTo(
                [
                    "readers PortfolioAdmin on level 2 unit 1",
                    "readers Viewer on level 2 unit 2",
                    "readers Viewer on level 3 unit 1",
                    "writers Viewer on level 2 unit 1",
                ]), "WHAT: removing a group rule removed a rule that differs from it, or left its twin. WHY: only an equal row grants the same role; a rule of another group, role or unit still grants its own. HOW: remove only the rows equal in group, role, scope kind, level and number.");
            }
        }

        [Test]
        public async Task The_rules_of_one_group_are_listed_by_scope_kind()
        {
            using var context = NewContext();
            context.RbacGroupMappings.Add(new RbacGroupMapping { GroupValue = "readers", Role = UserRole.Viewer, ScopeType = PermissionScopeType.AllUnits });
            context.RbacGroupMappings.Add(new RbacGroupMapping { GroupValue = "readers", Role = UserRole.Viewer, ScopeType = PermissionScopeType.Team, ScopeId = 1 });
            context.RbacGroupMappings.Add(new RbacGroupMapping { GroupValue = "readers", Role = UserRole.SystemAdmin, ScopeType = PermissionScopeType.System });
            await context.SaveChangesAsync();

            var rules = await CreateSubject(context).GetGroupMappingsAsync();

            Assert.That(rules.Select(rule => rule.ScopeType), Is.EqualTo([PermissionScopeType.System, PermissionScopeType.Team, PermissionScopeType.AllUnits]));
        }

        [Test]
        public async Task The_rules_of_one_group_on_upper_units_are_listed_by_the_level_of_their_unit()
        {
            using var context = NewContext();
            var onLevelThree = new RbacGroupMapping { GroupValue = "readers", Role = UserRole.Viewer };
            onLevelThree.PlaceOn(PermissionScope.On(new UnitId(LevelId.FromNumber(3), 1)));
            var onLevelTwo = new RbacGroupMapping { GroupValue = "readers", Role = UserRole.Viewer };
            onLevelTwo.PlaceOn(PermissionScope.On(new UnitId(LevelId.FromNumber(2), 9)));
            context.RbacGroupMappings.AddRange(onLevelThree, onLevelTwo);
            await context.SaveChangesAsync();

            var rules = await CreateSubject(context).GetGroupMappingsAsync();

            Assert.That(rules.Select(rule => rule.Level), Is.EqualTo(new int?[] { 2, 3 }));
        }

        [Test]
        public async Task The_rules_of_one_group_on_a_unit_list_the_admin_rule_before_the_viewer_rule()
        {
            using var context = NewContext();
            context.RbacGroupMappings.Add(new RbacGroupMapping { GroupValue = "readers", Role = UserRole.Viewer, ScopeType = PermissionScopeType.Team, ScopeId = LeafUnit });
            context.RbacGroupMappings.Add(new RbacGroupMapping { GroupValue = "readers", Role = UserRole.TeamAdmin, ScopeType = PermissionScopeType.Team, ScopeId = LeafUnit });
            await context.SaveChangesAsync();

            var rules = await CreateSubject(context).GetTeamGroupMappingsAsync(LeafUnit);

            Assert.That(rules.Select(rule => rule.Role), Is.EqualTo([UserRole.UnitAdmin, UserRole.Viewer]));
        }

        private static UserProfile Profile(int id, string displayName, string email)
            => new() { Id = id, Subject = $"auth0|{id}", SubjectClaimType = "sub", DisplayName = displayName, Email = email };

        private static RbacGroupMapping GroupRule(string groupValue, UserRole role, UnitId unit)
        {
            var scope = PermissionScope.On(unit);
            var rule = new RbacGroupMapping { GroupValue = groupValue, Role = StoredRole.Write(role, scope) };
            rule.PlaceOn(scope);
            return rule;
        }

        private LighthouseAppContext NewContext()
            => new(options, Mock.Of<ICryptoService>(), Mock.Of<ILogger<LighthouseAppContext>>());

        private RbacAdministrationService CreateSubject(LighthouseAppContext context)
            => new(
                context,
                Options.Create(new AuthorizationConfiguration { Enabled = true, EmergencySystemAdminSubjects = [] }),
                licenseService.Object,
                currentUserProfileService.Object,
                Mock.Of<ILogger<RbacAdministrationService>>(),
                new FakeTimeProvider(new DateTimeOffset(2026, 3, 14, 9, 30, 0, TimeSpan.Zero)));
    }
}
