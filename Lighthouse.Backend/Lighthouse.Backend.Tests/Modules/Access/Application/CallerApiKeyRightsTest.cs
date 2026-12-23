using System.Security.Claims;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.Access.Application
{
    [TestFixture]
    public class CallerApiKeyRightsTest
    {
        [Test]
        public async Task A_limited_key_that_may_give_out_everything_gets_a_key_with_a_valid_limit_but_not_one_whose_stored_limit_is_invalid()
        {
            var caller = new ClaimsPrincipal();
            var rbac = new Mock<IRbacAdministrationService>();
            rbac.Setup(service => service.IsRestrictedApiKeyAsync(caller, It.IsAny<CancellationToken>())).ReturnsAsync(true);
            rbac.Setup(service => service.CanSatisfyRequirementAsync(caller, It.IsAny<RbacGuardRequirement>(), It.IsAny<int?>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
            var valid = KeyOnTeamFive("valid", UserRole.UnitAdmin);
            var invalid = KeyOnTeamFive("invalid", UserRole.PortfolioAdmin);

            var handled = await new CallerApiKeyRights(caller, rbac.Object).AmongAsync([valid, invalid], CancellationToken.None);

            Assert.That(handled, Is.EqualTo([valid]), "WHAT: a limited key does not get exactly the key with the valid limit. WHY: no one can give out Portfolio Admin on a Team, so a key stored with it is outside every limited key's rights. HOW: keep only keys judged within the caller's rights.");
        }

        private static ApiKeyInfo KeyOnTeamFive(string name, UserRole role) => new()
        {
            Name = name,
            Scopes = [new ApiKeyScopeInfo { Role = role, ScopeType = PermissionScopeType.Team, Level = 1, ScopeId = 5 }],
        };
    }
}
