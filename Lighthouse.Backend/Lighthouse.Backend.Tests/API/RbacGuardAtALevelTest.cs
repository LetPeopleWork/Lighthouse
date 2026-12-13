using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.Modules.Access.Contracts;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.API
{
    [TestFixture]
    public class RbacGuardAtALevelTest
    {
        [TestCase(1, RbacGuardRequirement.TeamContribute, RbacGuardRequirement.TeamContribute)]
        [TestCase(1, RbacGuardRequirement.TeamRead, RbacGuardRequirement.TeamRead)]
        [TestCase(2, RbacGuardRequirement.TeamRead, RbacGuardRequirement.PortfolioRead)]
        [TestCase(2, RbacGuardRequirement.TeamWrite, RbacGuardRequirement.PortfolioWrite)]
        [TestCase(2, RbacGuardRequirement.CanCreateTeam, RbacGuardRequirement.CanCreatePortfolio)]
        [TestCase(2, RbacGuardRequirement.CanDeleteUnit, RbacGuardRequirement.CanDeleteUnit)]
        public async Task A_right_with_a_form_on_the_level_is_asked_in_that_form(int level, RbacGuardRequirement written, RbacGuardRequirement asked)
        {
            var (context, rbac) = ContextAt(level);

            await new RbacGuardAttribute(written) { LevelRouteKey = "levelId", ScopeIdRouteKey = "unitId" }.OnAuthorizationAsync(context);

            rbac.Verify(access => access.CanSatisfyRequirementAsync(It.IsAny<System.Security.Claims.ClaimsPrincipal>(), asked, It.IsAny<int?>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [TestCase(2, RbacGuardRequirement.TeamContribute)]
        [TestCase(2, RbacGuardRequirement.PortfolioRead)]
        [TestCase(1, RbacGuardRequirement.PortfolioWrite)]
        [TestCase(3, RbacGuardRequirement.TeamRead)]
        public async Task A_right_with_no_form_on_the_level_is_refused_as_not_found_and_never_asked(int level, RbacGuardRequirement written)
        {
            var (context, rbac) = ContextAt(level);

            await new RbacGuardAttribute(written) { LevelRouteKey = "levelId", ScopeIdRouteKey = "unitId" }.OnAuthorizationAsync(context);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(context.Result, Is.InstanceOf<NotFoundResult>(),
                    $"WHAT: {written} at level {level} was not refused. WHY: it has no form on that level, so the unit there is not found. HOW: map the right for that level, or leave it unmapped so it is refused.");
                rbac.Verify(access => access.CanSatisfyRequirementAsync(It.IsAny<System.Security.Claims.ClaimsPrincipal>(), It.IsAny<RbacGuardRequirement>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()), Times.Never);
            }
        }

        private static (AuthorizationFilterContext Context, Mock<IRbacAdministrationService> Rbac) ContextAt(int level)
        {
            var rbac = new Mock<IRbacAdministrationService>();
            rbac.Setup(access => access.CanSatisfyRequirementAsync(It.IsAny<System.Security.Claims.ClaimsPrincipal>(), It.IsAny<RbacGuardRequirement>(), It.IsAny<int?>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
            var http = new DefaultHttpContext { RequestServices = new ServiceCollection().AddSingleton(rbac.Object).BuildServiceProvider() };
            var route = new RouteData();
            route.Values["levelId"] = level;
            route.Values["unitId"] = 1;
            return (new AuthorizationFilterContext(new ActionContext(http, route, new ActionDescriptor()), []), rbac);
        }
    }
}
