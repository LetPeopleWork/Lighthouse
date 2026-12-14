using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Microsoft.Extensions.Logging;
using Moq;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Tests.Modules.Access.Application
{
    [TestFixture]
    public class UnitDeletedMembershipCleanupHandlerTest
    {
        private Mock<IRbacAdministrationService> rbacAdministrationService = null!;

        private Mock<ILogger<UnitDeletedMembershipCleanupHandler>> logger = null!;

        [SetUp]
        public void SetUp()
        {
            rbacAdministrationService = new Mock<IRbacAdministrationService>();
            rbacAdministrationService
                .Setup(service => service.RemoveUnitAssignmentsAsync(It.IsAny<PermissionScopeType>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(RbacOperationResult.Success());
            logger = new Mock<ILogger<UnitDeletedMembershipCleanupHandler>>();
        }

        [TestCase(1, PermissionScopeType.Team)]
        [TestCase(2, PermissionScopeType.Portfolio)]
        [TestCase(3, PermissionScopeType.Portfolio)]
        public async Task ADeletedUnit_RemovesTheAssignmentsOnTheScopeOfItsLevel_AndNoOther(int level, PermissionScopeType scope)
        {
            await CreateSubject().HandleAsync(new UnitDeleted(new UnitId(new LevelId(level), 3), []), CancellationToken.None);

            rbacAdministrationService.Verify(service => service.RemoveUnitAssignmentsAsync(scope, 3, It.IsAny<CancellationToken>()), Times.Once);
            rbacAdministrationService.VerifyNoOtherCalls();
        }

        [Test]
        public async Task AUnitOnAnotherLevel_RemovesNothing()
        {
            await CreateSubject().HandleAsync(new UnitDeleted(new UnitId(new LevelId(0), 3), []), CancellationToken.None);

            rbacAdministrationService.VerifyNoOtherCalls();
        }

        [Test]
        public async Task ARefusedRemoval_IsLoggedAsAnError()
        {
            rbacAdministrationService
                .Setup(service => service.RemoveUnitAssignmentsAsync(PermissionScopeType.Team, 3, It.IsAny<CancellationToken>()))
                .ReturnsAsync(RbacOperationResult.Failure(RbacOperationErrorCodes.UnitAssignmentsKeptChanging, "kept changing"));

            await CreateSubject().HandleAsync(new UnitDeleted(UnitId.ForTeam(3), []), CancellationToken.None);

            logger.Verify(
                log => log.Log(
                    LogLevel.Error,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((state, _) => state.ToString()!.Contains(RbacOperationErrorCodes.UnitAssignmentsKeptChanging)),
                    It.IsAny<Exception?>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }

        [Test]
        public async Task ASuccessfulRemoval_LogsNothing()
        {
            await CreateSubject().HandleAsync(new UnitDeleted(UnitId.ForPortfolio(3), []), CancellationToken.None);

            Assert.That(logger.Invocations, Is.Empty);
        }

        private UnitDeletedMembershipCleanupHandler CreateSubject() => new(rbacAdministrationService.Object, logger.Object);
    }
}
