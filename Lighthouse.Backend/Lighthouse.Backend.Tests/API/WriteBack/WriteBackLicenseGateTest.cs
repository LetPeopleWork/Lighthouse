using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors;
using Lighthouse.Backend.Tests.TestHelpers;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Factories;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.OAuth;
using Lighthouse.Backend.Models.WriteBack;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;

namespace Lighthouse.Backend.Tests.API.WriteBack
{
    public class WriteBackLicenseGateTest
    {
        private Mock<IWorkTrackingSystemFactory> workTrackingSystemsFactoryMock;
        private Mock<IConnectionReader> readerMock;
        private Mock<IConnectionStore> storeMock;
        private Mock<IWorkTrackingConnectorFactory> workTrackingConnectorFactoryMock;
        private Mock<ICryptoService> cryptoServiceMock;
        private Mock<ILicenseService> licenseServiceMock;
        private Mock<IOAuthCredentialReader> oAuthCredentialRepositoryMock;

        [SetUp]
        public void Setup()
        {
            workTrackingSystemsFactoryMock = new Mock<IWorkTrackingSystemFactory>();
            readerMock = new Mock<IConnectionReader>();
            storeMock = new Mock<IConnectionStore>();
            workTrackingConnectorFactoryMock = new Mock<IWorkTrackingConnectorFactory>();
            var connectorWithoutPredefinedFields = new Mock<IWorkTrackingConnector>();
            connectorWithoutPredefinedFields.Setup(x => x.GetPredefinedAdditionalFields(It.IsAny<WorkTrackingSystemConnection>())).Returns([]);
            workTrackingConnectorFactoryMock.Setup(x => x.GetWorkTrackingConnector(It.IsAny<WorkTrackingSystems>())).Returns(connectorWithoutPredefinedFields.Object);
            cryptoServiceMock = new Mock<ICryptoService>();
            licenseServiceMock = new Mock<ILicenseService>();
            oAuthCredentialRepositoryMock = new Mock<IOAuthCredentialReader>();
            oAuthCredentialRepositoryMock.Setup(x => x.AllByConnection()).Returns(new Dictionary<int, OAuthCredential>());

            cryptoServiceMock.Setup(x => x.Encrypt(It.IsAny<string>())).Returns((string input) => input);
        }

        [Test]
        public async Task CreateConnection_WithWriteBackMappings_NoPremium_ReturnsForbidden()
        {
            licenseServiceMock.Setup(x => x.CanUsePremiumFeatures()).Returns(false);

            var subject = CreateSubject();
            var dto = new WorkTrackingSystemConnectionDto
            {
                WriteBackMappingDefinitions = [],
                Name = "Connection",
                WorkTrackingSystem = WorkTrackingSystems.AzureDevOps,
                AuthenticationMethodKey = AuthenticationMethodKeys.AzureDevOpsPat,
            };
            dto.WriteBackMappingDefinitions.Add(new WriteBackMappingDefinitionDto
            {
                ValueSource = WriteBackValueSource.WorkItemAgeCycleTime,
                AppliesTo = WriteBackAppliesTo.Team,
                AdditionalFieldDefinitionId = 1
            });

            var result = await subject.CreateNewWorkTrackingSystemConnectionAsync(dto);

            using (Assert.EnterMultipleScope())
            {
                var objectResult = result.Result as ObjectResult;
                Assert.That(objectResult, Is.Not.Null);
                Assert.That(objectResult!.StatusCode, Is.EqualTo(403));
            }
        }

        [Test]
        public async Task CreateConnection_WithWriteBackMappings_Premium_Succeeds()
        {
            licenseServiceMock.Setup(x => x.CanUsePremiumFeatures()).Returns(true);

            var subject = CreateSubject();
            var dto = new WorkTrackingSystemConnectionDto
            {
                Name = "Connection",
                WriteBackMappingDefinitions = [],
                WorkTrackingSystem = WorkTrackingSystems.AzureDevOps,
                AuthenticationMethodKey = AuthenticationMethodKeys.AzureDevOpsPat,
            };
            dto.WriteBackMappingDefinitions.Add(new WriteBackMappingDefinitionDto
            {
                ValueSource = WriteBackValueSource.WorkItemAgeCycleTime,
                AppliesTo = WriteBackAppliesTo.Team,
                AdditionalFieldDefinitionId = 1
            });

            var result = await subject.CreateNewWorkTrackingSystemConnectionAsync(dto);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
                var okResult = result.Result as OkObjectResult;
                var connection = okResult!.Value as WorkTrackingSystemConnectionDto;

                Assert.That(connection!.WriteBackMappingDefinitions, Has.Count.EqualTo(1));
            }
        }

        [Test]
        public async Task CreateConnection_NoWriteBackMappings_NoPremium_Succeeds()
        {
            licenseServiceMock.Setup(x => x.CanUsePremiumFeatures()).Returns(false);

            var subject = CreateSubject();
            var dto = new WorkTrackingSystemConnectionDto
            {
                Name = "Connection",
                WorkTrackingSystem = WorkTrackingSystems.AzureDevOps,
                AuthenticationMethodKey = AuthenticationMethodKeys.AzureDevOpsPat,
            };

            var result = await subject.CreateNewWorkTrackingSystemConnectionAsync(dto);

            Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
        }

        private WorkTrackingSystemConnectionsController CreateSubject()
        {
            return new WorkTrackingSystemConnectionsController(
                Mock.Of<IOfferedTrackers>(), workTrackingSystemsFactoryMock.Object, readerMock.Object, new ConnectionList(readerMock.Object, oAuthCredentialRepositoryMock.Object, cryptoServiceMock.Object), ConnectionChangesOver.ThisStore(storeMock.Object, workTrackingConnectorFactoryMock.Object, licenseServiceMock.Object), new ConnectionAddress(), licenseServiceMock.Object, NobodyUsesAnyConnection(), Mock.Of<IConnectionValidationService>());
        }

        private static IWorkTrackingSystemConnectionUsage NobodyUsesAnyConnection()
            => Mock.Of<IWorkTrackingSystemConnectionUsage>(usage =>
                usage.ByConnection() == new Dictionary<int, ConnectionUsage>()
                && usage.FollowersByConnection() == new Dictionary<int, ConnectionFollowers>()
                && usage.FollowerGroupsByConnection() == new Dictionary<int, IReadOnlyList<FollowerGroup>>());
    }
}
