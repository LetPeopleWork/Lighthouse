using Lighthouse.Backend.Models;
using System.Security.Claims;
using Lighthouse.Backend.API;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Moq;

namespace Lighthouse.Backend.Tests.API
{
    [TestFixture]
    public class ReportOwnerWriteAccessTest
    {
        private readonly ClaimsPrincipal caller = new(new ClaimsIdentity([new Claim(ClaimTypes.Name, "coach")], "test"));

        private Mock<IRbacAdministrationService> rbac = null!;

        [SetUp]
        public void SetUp()
        {
            rbac = new Mock<IRbacAdministrationService>(MockBehavior.Strict);
            rbac.Setup(service => service.CanWriteTeamAsync(caller, 7, It.IsAny<CancellationToken>())).ReturnsAsync(true);
            rbac.Setup(service => service.CanWritePortfolioAsync(caller, 7, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        }

        [Test]
        public async Task A_Team_is_answered_by_the_callers_right_to_write_that_Team()
        {
            var mayWrite = await new ReportOwnerWriteAccess(rbac.Object, caller).MayWriteAsync(new ReportOwner(UnitId.ForTeam(7)));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(mayWrite, Is.True);
                rbac.Verify(service => service.CanWriteTeamAsync(caller, 7, It.IsAny<CancellationToken>()), Times.Once);
                rbac.VerifyNoOtherCalls();
            }
        }

        [Test]
        public async Task A_Portfolio_is_answered_by_the_callers_right_to_write_that_Portfolio()
        {
            var mayWrite = await new ReportOwnerWriteAccess(rbac.Object, caller).MayWriteAsync(new ReportOwner(UnitId.ForPortfolio(7)));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(mayWrite, Is.False);
                rbac.Verify(service => service.CanWritePortfolioAsync(caller, 7, It.IsAny<CancellationToken>()), Times.Once);
                rbac.VerifyNoOtherCalls();
            }
        }

        [Test]
        public void An_owner_on_no_level_is_never_answered_as_an_upper_unit()
        {
            var access = new ReportOwnerWriteAccess(rbac.Object, caller);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => access.MayWriteAsync(new ReportOwner(new UnitId(new LevelId(0), 7))), Throws.InstanceOf<InvalidOperationException>());
                rbac.VerifyNoOtherCalls();
            }
        }
    }
}
