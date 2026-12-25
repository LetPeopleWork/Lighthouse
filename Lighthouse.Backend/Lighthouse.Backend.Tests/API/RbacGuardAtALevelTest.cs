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
    /// <summary>That the guard asks for the right of the level in the address; which right that is, RightOnLevelTest says.</summary>
    [TestFixture]
    public class RbacGuardAtALevelTest
    {
        [Test]
        public async Task A_right_with_a_form_on_the_level_is_asked_in_that_form()
        {
            var (context, rbac) = ContextAt(2);

            await new RbacGuardAttribute(RbacGuardRequirement.TeamRead) { LevelRouteKey = "levelId", ScopeIdRouteKey = "unitId" }.OnAuthorizationAsync(context);

            rbac.Verify(access => access.CanSatisfyRequirementAsync(It.IsAny<System.Security.Claims.ClaimsPrincipal>(), RbacGuardRequirement.PortfolioRead, 1, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Test]
        public async Task A_right_with_no_form_on_the_level_is_refused_as_not_found_and_never_asked()
        {
            var (context, rbac) = ContextAt(2);

            await new RbacGuardAttribute(RbacGuardRequirement.TeamContribute) { LevelRouteKey = "levelId", ScopeIdRouteKey = "unitId" }.OnAuthorizationAsync(context);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(context.Result, Is.InstanceOf<NotFoundResult>());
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
