using Lighthouse.Backend.Tests.TestHelpers;
using Lighthouse.Backend.API;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Factories;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models.Encryption;
using Lighthouse.Backend.Models.OAuth;
using Lighthouse.Backend.Models.Validation;
using Lighthouse.Backend.Models.WriteBack;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Jira;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Moq;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;

namespace Lighthouse.Backend.Tests.API
{
    public class WorkTrackingSystemConnectionsControllerTest
    {
        private Mock<IOfferedTrackers> offeredTrackersMock;

        private Mock<IWorkTrackingSystemFactory> workTrackingSystemsFactoryMock;

        private Mock<IConnectionReader> readerMock;
        private Mock<IConnectionStore> storeMock;

        private Mock<IWorkTrackingConnectorFactory> workTrackingConnectorFactoryMock;

        private Mock<ICryptoService> cryptoServiceMock;

        private Mock<ILicenseService> licenseServiceMock;

        private Mock<IOAuthCredentialReader> oAuthCredentialRepositoryMock;

        private static readonly string[] DependencyAndPortfolioEstimation = ["dependencyFieldForPortfolios", "estimationForPortfolios"];

        [SetUp]
        public void Setup()
        {
            offeredTrackersMock = new Mock<IOfferedTrackers>();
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
            cryptoServiceMock.Setup(x => x.Decrypt(It.IsAny<string>())).Returns((string input) => input);

            workTrackingSystemsFactoryMock.Setup(x => x.CreateDefaultConnectionForWorkTrackingSystem(It.IsAny<WorkTrackingSystems>())).Returns((WorkTrackingSystems s) => new WorkTrackingSystemConnection { WorkTrackingSystem = s });
        }

        [Test]
        public void GetSupportedWorkTrackingSystems_AnswersATemplateForEachOfferedTrackerAndForNoOther()
        {
            WorkTrackingSystems[] offered = [WorkTrackingSystems.Linear, WorkTrackingSystems.Jira];
            offeredTrackersMock.Setup(x => x.All).Returns(offered);

            var result = CreateSubject().GetSupportedWorkTrackingSystemConnections();

            var templates = (IEnumerable<WorkTrackingSystemConnectionDto>)((OkObjectResult)result.Result!).Value!;
            Assert.That(templates.Select(template => template.WorkTrackingSystem), Is.EqualTo(offered));
        }

        [Test]
        public void GetWorkTrackingSystemConnections_ReturnsAllConfiguredConnection()
        {
            var expectedConnections = new List<WorkTrackingSystemConnection>
            {
                new(),
                new()
            };

            readerMock.Setup(x => x.All()).Returns(expectedConnections);

            var subject = CreateSubject();

            var result = subject.GetWorkTrackingSystemConnections();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());

                var okResult = result.Result as OkObjectResult;
                Assert.That(okResult.StatusCode, Is.EqualTo(200));

                var connections = okResult.Value as IEnumerable<WorkTrackingSystemConnectionDto>;

                Assert.That(connections?.Count(), Is.EqualTo(expectedConnections.Count));
            }
        }

        [Test]
        public void GetWorkTrackingSystemConnectionSummaries_ReturnsASummaryOfEveryConfiguredConnection()
        {
            readerMock.Setup(x => x.All()).Returns(
            [
                new WorkTrackingSystemConnection { Id = 4, Name = "First", WorkTrackingSystem = WorkTrackingSystems.Jira },
                new WorkTrackingSystemConnection { Id = 9, Name = "Second", WorkTrackingSystem = WorkTrackingSystems.Linear }
            ]);

            var subject = CreateSubject();

            var result = subject.GetWorkTrackingSystemConnectionSummaries();

            var summaries = ((OkObjectResult)result.Result!).Value as IEnumerable<WorkTrackingSystemConnectionSummaryDto>;
            Assert.That(summaries!.Select(s => (s.Id, s.Name, s.WorkTrackingSystem)), Is.EqualTo(new[]
            {
                (4, "First", WorkTrackingSystems.Jira),
                (9, "Second", WorkTrackingSystems.Linear)
            }));
        }

        [Test]
        public async Task CreateNewWorkTrackingSystemConnection_GivenConnectionDto_CreatesAndSavesNewConnectionAsync()
        {
            var newConnectionDto = new WorkTrackingSystemConnectionDto
            {
                AdditionalFieldDefinitions = [],
                Name = "Test",
                WorkTrackingSystem = WorkTrackingSystems.Csv,
            };
            newConnectionDto.Options.Add(new WorkTrackingSystemConnectionOptionDto { Key = "MyKey", Value = "MyValue", IsSecret = false });

            var subject = CreateSubject();

            var result = await subject.CreateNewWorkTrackingSystemConnectionAsync(newConnectionDto);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());

                var okResult = result.Result as OkObjectResult;
                Assert.That(okResult.StatusCode, Is.EqualTo(200));

                var connection = okResult.Value as WorkTrackingSystemConnectionDto;
                Assert.That(connection.Name, Is.EqualTo("Test"));
                Assert.That(connection.WorkTrackingSystem, Is.EqualTo(WorkTrackingSystems.Csv));
                Assert.That(connection.Options, Has.Count.EqualTo(1));
                Assert.That(connection.Options.Single().Key, Is.EqualTo("MyKey"));
                Assert.That(connection.Options.Single().Value, Is.EqualTo("MyValue"));
                Assert.That(connection.Options.Single().IsSecret, Is.False);
            }

            storeMock.Verify(x => x.Add(It.IsAny<WorkTrackingSystemConnection>()));
            storeMock.Verify(x => x.SaveChanges());
        }

        [Test]
        [TestCase(WorkTrackingSystems.Jira, "https://x.atlassian.net/jira/", "https://x.atlassian.net")]
        [TestCase(WorkTrackingSystems.Jira, "https://host/jira/", "https://host/jira")]
        [TestCase(WorkTrackingSystems.AzureDevOps, "https://x.atlassian.net/jira/", "https://x.atlassian.net/jira/")]
        public async Task CreateNewWorkTrackingSystemConnection_UrlOption_IsStoredAsTheSiteAddressOnlyForJira(WorkTrackingSystems workTrackingSystem, string enteredUrl, string expectedUrl)
        {
            var newConnectionDto = new WorkTrackingSystemConnectionDto { AdditionalFieldDefinitions = [], Name = "Test", WorkTrackingSystem = workTrackingSystem };
            newConnectionDto.Options.Add(new WorkTrackingSystemConnectionOptionDto { Key = JiraWorkTrackingOptionNames.Url, Value = enteredUrl });
            newConnectionDto.Options.Add(new WorkTrackingSystemConnectionOptionDto { Key = JiraWorkTrackingOptionNames.Username, Value = enteredUrl });

            WorkTrackingSystemConnection? stored = null;
            storeMock.Setup(x => x.Add(It.IsAny<WorkTrackingSystemConnection>())).Callback<WorkTrackingSystemConnection>(c => stored = c);

            var subject = CreateSubject();

            await subject.CreateNewWorkTrackingSystemConnectionAsync(newConnectionDto);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(stored?.Options.Single(o => o.Key == JiraWorkTrackingOptionNames.Url).Value, Is.EqualTo(expectedUrl));
                Assert.That(stored?.Options.Single(o => o.Key == JiraWorkTrackingOptionNames.Username).Value, Is.EqualTo(enteredUrl));
            }
        }

        [Test]
        public async Task CreateNewWorkTrackingSystemConnection_TrackerIsNotOffered_IsRefusedWithTheReasonAndStoresNothing()
        {
            offeredTrackersMock.Setup(x => x.RefusalOf(WorkTrackingSystems.KanbanAsCode)).Returns("Not here.");
            var newConnection = new WorkTrackingSystemConnectionDto { AdditionalFieldDefinitions = [], Name = "Cards", WorkTrackingSystem = WorkTrackingSystems.KanbanAsCode };

            var result = await CreateSubjectAnsweringWithProblemDetails().CreateNewWorkTrackingSystemConnectionAsync(newConnection);

            var refusal = result.Result as ObjectResult;
            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusal?.StatusCode, Is.EqualTo(400));
                Assert.That((refusal?.Value as ProblemDetails)?.Detail, Is.EqualTo("Not here."));
                storeMock.Verify(x => x.Add(It.IsAny<WorkTrackingSystemConnection>()), Times.Never);
            }
        }

        [Test]
        public async Task ValidateConnection_NamesTheStoredConnectionOfAnotherTracker_IsRefusedLikeANewOne()
        {
            offeredTrackersMock.Setup(x => x.RefusalOf(WorkTrackingSystems.KanbanAsCode)).Returns("Not here.");
            readerMock.Setup(x => x.Find(17)).Returns(new WorkTrackingSystemConnection { Id = 17, WorkTrackingSystem = WorkTrackingSystems.Jira });

            var result = await CreateSubject().ValidateConnection(new WorkTrackingSystemConnectionDto { Id = 17, AdditionalFieldDefinitions = [], Name = "Cards", WorkTrackingSystem = WorkTrackingSystems.KanbanAsCode });

            var verdict = (result.Result as BadRequestObjectResult)?.Value as ConnectionValidationResult;
            Assert.That((verdict?.Code, verdict?.Message), Is.EqualTo(("tracker_not_offered", "Not here.")));
        }

        [Test]
        public async Task ValidateConnection_JiraUrlCopiedFromTheBrowser_PassesTheSiteAddressToTheConnector()
        {
            var connectorMock = new Mock<IWorkTrackingConnector>();
            connectorMock
                .Setup(x => x.ValidateConnection(It.IsAny<WorkTrackingSystemConnection>()))
                .ReturnsAsync(ConnectionValidationResult.Success());
            workTrackingConnectorFactoryMock.Setup(x => x.GetWorkTrackingConnector(WorkTrackingSystems.Jira)).Returns(connectorMock.Object);

            var connectionDto = new WorkTrackingSystemConnectionDto { AdditionalFieldDefinitions = [], Name = "Connection", WorkTrackingSystem = WorkTrackingSystems.Jira };
            connectionDto.Options.Add(new WorkTrackingSystemConnectionOptionDto { Key = JiraWorkTrackingOptionNames.Url, Value = "https://x.atlassian.net/jira/" });

            var subject = CreateSubject();

            await subject.ValidateConnection(connectionDto);

            connectorMock.Verify(x => x.ValidateConnection(It.Is<WorkTrackingSystemConnection>(
                c => c.Options.Single(o => o.Key == JiraWorkTrackingOptionNames.Url).Value == "https://x.atlassian.net")));
        }

        [Test]
        public async Task ValidateConnection_JiraUrlSentAsNull_ReturnsTheConnectorsInvalidUrlVerdict()
        {
            var connectorMock = new Mock<IWorkTrackingConnector>();
            connectorMock
                .Setup(x => x.ValidateConnection(It.Is<WorkTrackingSystemConnection>(
                    c => c.Options.Single(o => o.Key == JiraWorkTrackingOptionNames.Url).Value == null)))
                .ReturnsAsync(ConnectionValidationResult.Failure("invalid_url", "The Jira URL appears to be invalid."));
            workTrackingConnectorFactoryMock.Setup(x => x.GetWorkTrackingConnector(WorkTrackingSystems.Jira)).Returns(connectorMock.Object);

            var connectionDto = new WorkTrackingSystemConnectionDto { AdditionalFieldDefinitions = [], Name = "Connection", WorkTrackingSystem = WorkTrackingSystems.Jira };
            connectionDto.Options.Add(new WorkTrackingSystemConnectionOptionDto { Key = JiraWorkTrackingOptionNames.Url, Value = null! });

            var subject = CreateSubject();

            var result = await subject.ValidateConnection(connectionDto);

            var badRequest = result.Result as BadRequestObjectResult;
            Assert.That((badRequest?.Value as ConnectionValidationResult)?.Code, Is.EqualTo("invalid_url"));
        }

        [Test]
        [TestCase(WorkTrackingSystems.AzureDevOps)]
        [TestCase(WorkTrackingSystems.Jira)]
        public async Task ValidateConnection_InvokesWorkItemService_ReturnsResult(WorkTrackingSystems workTrackingSystem)
        {
            licenseServiceMock.Setup(x => x.CanUsePremiumFeatures()).Returns(true);
            var subject = CreateSubject();

            var workTrackingConnectorServiceMock = new Mock<IWorkTrackingConnector>();
            workTrackingConnectorServiceMock
                .Setup(x => x.ValidateConnection(It.IsAny<WorkTrackingSystemConnection>()))
                .ReturnsAsync(ConnectionValidationResult.Success());

            workTrackingConnectorFactoryMock.Setup(x => x.GetWorkTrackingConnector(workTrackingSystem)).Returns(workTrackingConnectorServiceMock.Object);

            var connectionDto = new WorkTrackingSystemConnectionDto { AdditionalFieldDefinitions = [], Id = 12, Name = "Connection", WorkTrackingSystem = workTrackingSystem };
            AddAdditionalFieldDefinitionToDto(connectionDto, 2);
            
            var result = await subject.ValidateConnection(connectionDto);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Is.InstanceOf<ActionResult<object>>());
                var okResult = result.Result as OkObjectResult;

                Assert.That(okResult.StatusCode, Is.EqualTo(200));
                Assert.That(okResult.Value, Is.InstanceOf<ConnectionValidationResult>());

                var response = (ConnectionValidationResult)okResult.Value!;
                Assert.That(response.IsValid, Is.True);
                Assert.That(response.Code, Is.EqualTo("valid"));
                Assert.That(response.Message, Is.EqualTo("Connection validated successfully."));
            }
        }

        [Test]
        public async Task ValidateConnection_DetailedValidationFailure_ReturnsBadRequestWithMessage()
        {
            licenseServiceMock.Setup(x => x.CanUsePremiumFeatures()).Returns(true);
            var subject = CreateSubject();

            var workTrackingConnectorServiceMock = new Mock<IWorkTrackingConnector>();
            workTrackingConnectorServiceMock
                .Setup(x => x.ValidateConnection(It.IsAny<WorkTrackingSystemConnection>()))
                .ReturnsAsync(ConnectionValidationResult.Failure(
                    "authentication_failed",
                    "Authentication failed for Azure DevOps."));

            workTrackingConnectorFactoryMock
                .Setup(x => x.GetWorkTrackingConnector(WorkTrackingSystems.AzureDevOps))
                .Returns(workTrackingConnectorServiceMock.Object);

            var connectionDto = new WorkTrackingSystemConnectionDto
            {
                AdditionalFieldDefinitions = [],
                Id = 12,
                Name = "Connection",
                WorkTrackingSystem = WorkTrackingSystems.AzureDevOps,
            };

            var result = await subject.ValidateConnection(connectionDto);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Is.InstanceOf<ActionResult<object>>());
                var badRequestResult = result.Result as BadRequestObjectResult;

                Assert.That(badRequestResult, Is.Not.Null);
                Assert.That(badRequestResult!.StatusCode, Is.EqualTo(400));
                Assert.That(badRequestResult.Value, Is.InstanceOf<ConnectionValidationResult>());

                var response = (ConnectionValidationResult)badRequestResult.Value!;
                Assert.That(response.Code, Is.EqualTo("authentication_failed"));
                Assert.That(response.Message, Is.EqualTo("Authentication failed for Azure DevOps."));
            }
        }

        [Test]
        public async Task ValidateConnection_AStoredConnectionWithMoreThanOneFieldOnTheFreePlan_AnswersTheTrackersVerdict()
        {
            var verdict = ConnectionValidationResult.Success();
            var connector = new Mock<IWorkTrackingConnector>();
            connector.Setup(x => x.ValidateConnection(It.IsAny<WorkTrackingSystemConnection>())).ReturnsAsync(verdict);
            workTrackingConnectorFactoryMock.Setup(x => x.GetWorkTrackingConnector(WorkTrackingSystems.Jira)).Returns(connector.Object);
            var connectionDto = new WorkTrackingSystemConnectionDto { AdditionalFieldDefinitions = [], Id = 12, Name = "Connection", WorkTrackingSystem = WorkTrackingSystems.Jira };
            AddAdditionalFieldDefinitionToDto(connectionDto, 2);

            var result = await CreateSubject().ValidateConnection(connectionDto);

            var answer = result.Result as OkObjectResult;
            Assert.That(answer?.Value, Is.SameAs(verdict), "Validating stores nothing and every save judges the field limit itself, so a stored connection over the limit can still be renamed.");
        }

        [Test]
        public async Task ValidateConnection_MoreThanOneAdditionalField_FailsIfNoPremium()
        {
            var subject = CreateSubject();

            var workTrackingConnectorServiceMock = new Mock<IWorkTrackingConnector>();
            workTrackingConnectorServiceMock
                .Setup(x => x.ValidateConnection(It.IsAny<WorkTrackingSystemConnection>()))
                .ReturnsAsync(ConnectionValidationResult.Success());
            workTrackingConnectorFactoryMock.Setup(x => x.GetWorkTrackingConnector(WorkTrackingSystems.Jira)).Returns(workTrackingConnectorServiceMock.Object);
            
            var connectionDto = new WorkTrackingSystemConnectionDto { AdditionalFieldDefinitions = [], Name = "Connection", WorkTrackingSystem = WorkTrackingSystems.Jira };
            AddAdditionalFieldDefinitionToDto(connectionDto, 2);
                
            var result = await subject.ValidateConnection(connectionDto);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Is.InstanceOf<ActionResult<object>>());
                var objectResult = result.Result as ObjectResult;

                Assert.That(objectResult, Is.Not.Null);
                Assert.That(objectResult.StatusCode, Is.EqualTo(403));
                Assert.That(objectResult.Value, Is.InstanceOf<ConnectionValidationResult>());

                var response = (ConnectionValidationResult)objectResult.Value!;
                Assert.That(response.IsValid, Is.False);
                Assert.That(response.Code, Is.EqualTo("license_limit_exceeded"));
                Assert.That(response.Message, Is.EqualTo("You've exceeded the number of additional fields allowed on your plan."));
            }
        }

        [Test]
        public async Task ValidateConnection_HasSecretConnectionOption_Encrypts()
        {
            var subject = CreateSubject();

            var workTrackingConnectorServiceMock = new Mock<IWorkTrackingConnector>();
            workTrackingConnectorServiceMock
                .Setup(x => x.ValidateConnection(It.IsAny<WorkTrackingSystemConnection>()))
                .ReturnsAsync(ConnectionValidationResult.Success());
            workTrackingConnectorFactoryMock.Setup(x => x.GetWorkTrackingConnector(It.IsAny<WorkTrackingSystems>())).Returns(workTrackingConnectorServiceMock.Object);

            cryptoServiceMock.Setup(x => x.Encrypt("SecretValue")).Returns("EncryptedSecret");
            cryptoServiceMock.Setup(x => x.Decrypt("SecretValue")).Throws<Exception>(); // Not already encrypted

            var connectionDto = new WorkTrackingSystemConnectionDto { AdditionalFieldDefinitions = [], Id = 0, Name = "Connection", WorkTrackingSystem = WorkTrackingSystems.AzureDevOps };
            connectionDto.Options.Add(new WorkTrackingSystemConnectionOptionDto { Key = "Key", Value = "SecretValue", IsSecret = true });            

            await subject.ValidateConnection(connectionDto);

            workTrackingConnectorServiceMock.Verify(x => x.ValidateConnection(It.Is<WorkTrackingSystemConnection>(c => c.Options.Single().Value == "EncryptedSecret")));
        }

        [Test]
        public async Task ValidateConnection_ExistingConnectionWithEmptySecret_FetchesFromDatabase()
        {
            var existingConnection = new WorkTrackingSystemConnection { Id = 12, Name = "Connection", WorkTrackingSystem = WorkTrackingSystems.Jira };
            existingConnection.Options.Add(new WorkTrackingSystemConnectionOption { Key = "apiToken", Value = "ExistingEncryptedSecret", IsSecret = true });
            readerMock.Setup(x => x.Find(12)).Returns(existingConnection);

            var subject = CreateSubject();

            var workTrackingConnectorServiceMock = new Mock<IWorkTrackingConnector>();
            workTrackingConnectorServiceMock
                .Setup(x => x.ValidateConnection(It.IsAny<WorkTrackingSystemConnection>()))
                .ReturnsAsync(ConnectionValidationResult.Success());
            workTrackingConnectorFactoryMock.Setup(x => x.GetWorkTrackingConnector(It.IsAny<WorkTrackingSystems>())).Returns(workTrackingConnectorServiceMock.Object);

            cryptoServiceMock.Setup(x => x.Decrypt("ExistingEncryptedSecret")).Returns("ExistingEncryptedSecret"); // Already encrypted

            var connectionDto = new WorkTrackingSystemConnectionDto { AdditionalFieldDefinitions = [], Id = 12, Name = "Connection", WorkTrackingSystem = WorkTrackingSystems.Jira };
            connectionDto.Options.Add(new WorkTrackingSystemConnectionOptionDto { Key = "apiToken", Value = "", IsSecret = true });

            await subject.ValidateConnection(connectionDto);

            // Verify that the validation used the existing encrypted secret from DB
            workTrackingConnectorServiceMock.Verify(x => x.ValidateConnection(
                It.Is<WorkTrackingSystemConnection>(c => c.Options.Single(o => o.Key == "apiToken").Value == "ExistingEncryptedSecret")));
        }

        [Test]
        public async Task ValidateConnection_NewConnectionWithSecret_EncryptsNewValue()
        {
            var subject = CreateSubject();

            var workTrackingConnectorServiceMock = new Mock<IWorkTrackingConnector>();
            workTrackingConnectorServiceMock
                .Setup(x => x.ValidateConnection(It.IsAny<WorkTrackingSystemConnection>()))
                .ReturnsAsync(ConnectionValidationResult.Success());
            workTrackingConnectorFactoryMock.Setup(x => x.GetWorkTrackingConnector(It.IsAny<WorkTrackingSystems>())).Returns(workTrackingConnectorServiceMock.Object);

            cryptoServiceMock.Setup(x => x.Encrypt("NewSecretValue")).Returns("EncryptedNewSecret");
            cryptoServiceMock.Setup(x => x.Decrypt("NewSecretValue")).Throws<Exception>(); // Not encrypted yet

            var connectionDto = new WorkTrackingSystemConnectionDto { AdditionalFieldDefinitions = [], Id = 0, Name = "New Connection", WorkTrackingSystem = WorkTrackingSystems.Jira };
            connectionDto.Options.Add(new WorkTrackingSystemConnectionOptionDto { Key = "apiToken", Value = "NewSecretValue", IsSecret = true });

            await subject.ValidateConnection(connectionDto);

            // Verify that the new secret was encrypted
            workTrackingConnectorServiceMock.Verify(x => x.ValidateConnection(
                It.Is<WorkTrackingSystemConnection>(c => c.Options.Single(o => o.Key == "apiToken").Value == "EncryptedNewSecret")));
        }

        [Test]
        public async Task CreateNewWorkTrackingSystemConnection_WithAuthMethodKey_PreservesKey()
        {
            var newConnectionDto = new WorkTrackingSystemConnectionDto
            {
                AdditionalFieldDefinitions = [],
                Name = "Jira Cloud Connection",
                WorkTrackingSystem = WorkTrackingSystems.Jira,
                AuthenticationMethodKey = AuthenticationMethodKeys.JiraCloud,
            };

            var subject = CreateSubject();

            var result = await subject.CreateNewWorkTrackingSystemConnectionAsync(newConnectionDto);

            var okResult = result.Result as OkObjectResult;
            var connection = okResult?.Value as WorkTrackingSystemConnectionDto;

            Assert.That(connection?.AuthenticationMethodKey, Is.EqualTo(AuthenticationMethodKeys.JiraCloud));
        }

        [Test]
        [TestCase(WorkTrackingSystems.AzureDevOps, AuthenticationMethodKeys.AzureDevOpsPat)]
        [TestCase(WorkTrackingSystems.Linear, AuthenticationMethodKeys.LinearApiKey)]
        [TestCase(WorkTrackingSystems.Csv, AuthenticationMethodKeys.None)]
        [TestCase(WorkTrackingSystems.Jira, AuthenticationMethodKeys.JiraCloud)]
        public async Task CreateNewWorkTrackingSystemConnection_WithAuthMethodKey_PreservesKeyForAllProviders(
            WorkTrackingSystems system, string authMethodKey)
        {
            var newConnectionDto = new WorkTrackingSystemConnectionDto
            {
                AdditionalFieldDefinitions = [],
                Name = "Connection",
                WorkTrackingSystem = system,
                AuthenticationMethodKey = authMethodKey,
            };
            
            licenseServiceMock.Setup(x => x.CanUsePremiumFeatures()).Returns(true);
            AddAdditionalFieldDefinitionToDto(newConnectionDto, 2);

            var subject = CreateSubject();

            var result = await subject.CreateNewWorkTrackingSystemConnectionAsync(newConnectionDto);

            var okResult = result.Result as OkObjectResult;
            var connection = okResult?.Value as WorkTrackingSystemConnectionDto;

            Assert.That(connection?.AuthenticationMethodKey, Is.EqualTo(authMethodKey));
        }

        [Test] public async Task CreateNewWorkTrackingSystemConnection_MoreThanOneAdditionalField_NoPremium_Fails()
        {
            var newConnectionDto = new WorkTrackingSystemConnectionDto
            {
                AdditionalFieldDefinitions = [],
                Name = "Connection",
                WorkTrackingSystem = WorkTrackingSystems.Jira,
                AuthenticationMethodKey = AuthenticationMethodKeys.JiraCloud,
            };

            var subject = CreateSubject();
            
            AddAdditionalFieldDefinitionToDto(newConnectionDto, 2);

            var result = await subject.CreateNewWorkTrackingSystemConnectionAsync(newConnectionDto);
            
            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Is.InstanceOf<ActionResult<WorkTrackingSystemConnectionDto>>());
                var objectResult = result.Result as ObjectResult;

                Assert.That(objectResult, Is.Not.Null);
                Assert.That(objectResult.StatusCode, Is.EqualTo(403));
                Assert.That(objectResult.Value, Is.Null);
            }
        }

        [Test]
        public async Task CreateNewWorkTrackingSystemConnection_InvalidWriteBackMappings_ReturnsBadRequest()
        {
            licenseServiceMock.Setup(x => x.CanUsePremiumFeatures()).Returns(true);
            var newConnectionDto = new WorkTrackingSystemConnectionDto
            {
                AdditionalFieldDefinitions = [],
                WriteBackMappingDefinitions = [],
                Name = "Connection",
                WorkTrackingSystem = WorkTrackingSystems.Jira,
            };
            newConnectionDto.Options.Add(new WorkTrackingSystemConnectionOptionDto { Key = "MyKey", Value = "MyValue" });
            newConnectionDto.WriteBackMappingDefinitions.Add(new WriteBackMappingDefinitionDto
            {
                ValueSource = WriteBackValueSource.ForecastPercentile85,
                AppliesTo = WriteBackAppliesTo.Portfolio,
                AdditionalFieldDefinitionId = 1,
                TargetValueType = WriteBackTargetValueType.FormattedText,
                DateFormat = null
            });

            var subject = CreateSubject();

            var result = await subject.CreateNewWorkTrackingSystemConnectionAsync(newConnectionDto);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<BadRequestObjectResult>());
                storeMock.Verify(x => x.SaveChanges(), Times.Never());
            }
        }

        [Test]
        public async Task CreateNewWorkTrackingSystemConnection_MappingToFieldAddedInSameSave_ReferencesTheAddedField()
        {
            licenseServiceMock.Setup(x => x.CanUsePremiumFeatures()).Returns(true);
            WorkTrackingSystemConnection? added = null;
            storeMock.Setup(x => x.Add(It.IsAny<WorkTrackingSystemConnection>()))
                .Callback<WorkTrackingSystemConnection>(c => added = c);
            var newConnectionDto = NewConnectionWithMappingToUnsavedField(fieldId: -1, mappingFieldId: -1);

            var result = await CreateSubject().CreateNewWorkTrackingSystemConnectionAsync(newConnectionDto);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
                Assert.That(added?.WriteBackMappingDefinitions.Single().AdditionalFieldDefinition,
                    Is.SameAs(added?.AdditionalFieldDefinitions.Single()));
            }
        }

        [Test]
        public async Task CreateNewWorkTrackingSystemConnection_MappingToUnknownUnsavedField_ReturnsBadRequest()
        {
            licenseServiceMock.Setup(x => x.CanUsePremiumFeatures()).Returns(true);
            var newConnectionDto = NewConnectionWithMappingToUnsavedField(fieldId: -1, mappingFieldId: -7);

            var result = await CreateSubject().CreateNewWorkTrackingSystemConnectionAsync(newConnectionDto);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<BadRequestObjectResult>());
                storeMock.Verify(x => x.SaveChanges(), Times.Never());
            }
        }

        private static WorkTrackingSystemConnectionDto NewConnectionWithMappingToUnsavedField(int fieldId, int mappingFieldId)
        {
            var dto = new WorkTrackingSystemConnectionDto { AdditionalFieldDefinitions = [], WriteBackMappingDefinitions = [], Name = "Connection", WorkTrackingSystem = WorkTrackingSystems.Jira };
            dto.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinitionDto { Id = fieldId, DisplayName = "New", Reference = "customfield_1" });
            dto.WriteBackMappingDefinitions.Add(new WriteBackMappingDefinitionDto
            {
                Id = -1,
                ValueSource = WriteBackValueSource.WorkItemAgeCycleTime,
                AppliesTo = WriteBackAppliesTo.Team,
                AdditionalFieldDefinitionId = mappingFieldId,
            });
            return dto;
        }

        public enum DefaultNamedOnCreate
        {
            TheNewFieldsPlaceholder,
            AStoredFieldId,
            ADefaultThisVersionCannotHoldYet,
        }

        [TestCase(DefaultNamedOnCreate.TheNewFieldsPlaceholder)]
        [TestCase(DefaultNamedOnCreate.AStoredFieldId)]
        [TestCase(DefaultNamedOnCreate.ADefaultThisVersionCannotHoldYet)]
        [Category("contract-shape:unbounded-preservation")]
        public async Task CreateNewWorkTrackingSystemConnection_NamingADefault_IsRefusedAndNothingIsStored(DefaultNamedOnCreate named)
        {
            var newConnectionDto = new WorkTrackingSystemConnectionDto
            {
                AdditionalFieldDefinitions = [],
                Name = "Jira DC",
                WorkTrackingSystem = WorkTrackingSystems.Jira,
                Defaults = named switch
                {
                    DefaultNamedOnCreate.TheNewFieldsPlaceholder => new ConnectionDefaultsDto { ParentOverrideForTeams = -1 },
                    DefaultNamedOnCreate.AStoredFieldId => new ConnectionDefaultsDto { ParentOverrideForTeams = 5 },
                    _ => new ConnectionDefaultsDto { NotHeldByThisBuild = new() { ["aDefaultFromANewerVersion"] = JsonSerializer.SerializeToElement(-1) } },
                },
            };
            newConnectionDto.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinitionDto { Id = -1, DisplayName = "Caused by", Reference = "customfield_10500" });
            var subject = CreateSubjectAnsweringWithProblemDetails();

            var result = await subject.CreateNewWorkTrackingSystemConnectionAsync(newConnectionDto);

            var refusal = result.Result as ObjectResult;
            var problem = refusal?.Value as ProblemDetails;
            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusal?.StatusCode, Is.EqualTo(400));
                Assert.That(problem?.Extensions["code"], Is.EqualTo("connection-default-on-create"));
            }

            storeMock.Verify(x => x.Add(It.IsAny<WorkTrackingSystemConnection>()), Times.Never);
            storeMock.Verify(x => x.SaveChanges(), Times.Never);
        }

        [Test]
        public async Task CreateNewWorkTrackingSystemConnection_NamingSeveralDefaults_IsRefusedListingEveryOne()
        {
            var newConnectionDto = new WorkTrackingSystemConnectionDto
            {
                AdditionalFieldDefinitions = [],
                Name = "Jira DC",
                WorkTrackingSystem = WorkTrackingSystems.Jira,
                Defaults = new ConnectionDefaultsDto
                {
                    ParentOverrideForTeams = -1,
                    NotHeldByThisBuild = new() { ["aDefaultFromANewerVersion"] = JsonSerializer.SerializeToElement(-1) },
                },
            };
            newConnectionDto.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinitionDto { Id = -1, DisplayName = "Caused by", Reference = "customfield_10500" });
            var subject = CreateSubjectAnsweringWithProblemDetails();

            var result = await subject.CreateNewWorkTrackingSystemConnectionAsync(newConnectionDto);

            var problem = (result.Result as ObjectResult)?.Value as ProblemDetails;
            using (Assert.EnterMultipleScope())
            {
                Assert.That(problem?.Title, Is.EqualTo("A connection being created cannot hold defaults yet."));
                Assert.That(problem?.Detail, Is.EqualTo("Create the connection first, then set these on it: parentOverrideForTeams, aDefaultFromANewerVersion."));
            }
        }

        [Test]
        [Category("contract-shape:bounded-change")]
        public async Task CreateNewWorkTrackingSystemConnection_WithDefaultsNamingNothing_CreatesTheConnection()
        {
            var newConnectionDto = new WorkTrackingSystemConnectionDto
            {
                AdditionalFieldDefinitions = [],
                Name = "Jira DC",
                WorkTrackingSystem = WorkTrackingSystems.Jira,
                Defaults = new ConnectionDefaultsDto { ParentOverrideForTeams = null },
            };
            var subject = CreateSubjectAnsweringWithProblemDetails();

            var result = await subject.CreateNewWorkTrackingSystemConnectionAsync(newConnectionDto);

            Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
            storeMock.Verify(x => x.SaveChanges(), Times.Once);
        }

        private WorkTrackingSystemConnectionsController CreateSubjectAnsweringWithProblemDetails()
        {
            var subject = CreateSubject();
            subject.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
            subject.ProblemDetailsFactory = new PlainProblemDetailsFactory();
            return subject;
        }

        private sealed class PlainProblemDetailsFactory : ProblemDetailsFactory
        {
            public override ProblemDetails CreateProblemDetails(
                HttpContext httpContext, int? statusCode = null, string? title = null, string? type = null, string? detail = null, string? instance = null)
                => new() { Status = statusCode, Title = title, Type = type, Detail = detail, Instance = instance };

            public override ValidationProblemDetails CreateValidationProblemDetails(
                HttpContext httpContext, ModelStateDictionary modelStateDictionary, int? statusCode = null, string? title = null, string? type = null, string? detail = null, string? instance = null)
                => new(modelStateDictionary) { Status = statusCode, Title = title };
        }

        private WorkTrackingSystemConnectionsController CreateSubject()
        {
            return new WorkTrackingSystemConnectionsController(
                offeredTrackersMock.Object, workTrackingSystemsFactoryMock.Object, readerMock.Object, new ConnectionList(readerMock.Object, oAuthCredentialRepositoryMock.Object, cryptoServiceMock.Object), ConnectionChangesOver.ThisStore(storeMock.Object, workTrackingConnectorFactoryMock.Object, licenseServiceMock.Object, offeredTrackersMock.Object), new ConnectionAddress(), licenseServiceMock.Object, NobodyUsesAnyConnection(), new ConnectionValidationService(readerMock.Object, new ConnectionCredentials(cryptoServiceMock.Object), new ConnectionCheck(workTrackingConnectorFactoryMock.Object), new ConnectionAddress(), offeredTrackersMock.Object));
        }

        private static IWorkTrackingSystemConnectionUsage NobodyUsesAnyConnection()
            => Mock.Of<IWorkTrackingSystemConnectionUsage>(usage =>
                usage.ByConnection() == new Dictionary<int, ConnectionUsage>()
                && usage.FollowersByConnection() == new Dictionary<int, ConnectionFollowers>()
                && usage.FollowerGroupsByConnection() == new Dictionary<int, IReadOnlyList<FollowerGroup>>());

        [Test]
        [TestCase(OAuthCredentialStatus.RefreshFailed)]
        [TestCase(OAuthCredentialStatus.Disconnected)]
        public void GetWorkTrackingSystemConnections_OAuthCredentialRequiresReconnectState_SetsRequiresReconnectTrue(OAuthCredentialStatus status)
        {
            var connection = new WorkTrackingSystemConnection { Id = 17 };
            readerMock.Setup(x => x.All()).Returns(new[] { connection });
            oAuthCredentialRepositoryMock
                .Setup(x => x.AllByConnection())
                .Returns(new Dictionary<int, OAuthCredential>
                {
                    [17] = new OAuthCredential
                    {
                        WorkTrackingSystemConnectionId = 17,
                        Status = status,
                    },
                });

            var subject = CreateSubject();

            var result = subject.GetWorkTrackingSystemConnections();

            var okResult = result.Result as OkObjectResult;
            var connections = okResult!.Value as IEnumerable<WorkTrackingSystemConnectionDto>;
            Assert.That(connections!.Single().RequiresReconnect, Is.True);
        }

        [Test]
        [Category("story-6313")]
        public void GetWorkTrackingSystemConnections_OwnersFollowingDefaults_ListsWhichDefaultsEachGroupFollows()
        {
            readerMock.Setup(x => x.All()).Returns([new WorkTrackingSystemConnection { Id = 17 }]);
            var usage = new Mock<IWorkTrackingSystemConnectionUsage>();
            usage.Setup(x => x.ByConnection()).Returns(new Dictionary<int, ConnectionUsage> { [17] = new([new ConnectionUnitCount(17, 1, 2), new ConnectionUnitCount(17, 2, 1)]) });
            usage.Setup(x => x.FollowerGroupsByConnection()).Returns(new Dictionary<int, IReadOnlyList<FollowerGroup>>
            {
                [17] = [new FollowerGroup([ConnectionDefaultSetting.DependencyFieldForPortfolios, ConnectionDefaultSetting.EstimationForPortfolios], 1)],
            });
            var subject = new WorkTrackingSystemConnectionsController(
                offeredTrackersMock.Object, workTrackingSystemsFactoryMock.Object, readerMock.Object, new ConnectionList(readerMock.Object, oAuthCredentialRepositoryMock.Object, cryptoServiceMock.Object), ConnectionChangesOver.ThisStore(storeMock.Object, workTrackingConnectorFactoryMock.Object, licenseServiceMock.Object, offeredTrackersMock.Object), new ConnectionAddress(), licenseServiceMock.Object, usage.Object, new ConnectionValidationService(readerMock.Object, new ConnectionCredentials(cryptoServiceMock.Object), new ConnectionCheck(workTrackingConnectorFactoryMock.Object), new ConnectionAddress(), offeredTrackersMock.Object));

            var result = subject.GetWorkTrackingSystemConnections();

            var usedBy = ((result.Result as OkObjectResult)!.Value as IEnumerable<WorkTrackingSystemConnectionDto>)!.Single().UsedBy;
            var group = usedBy!.FollowerGroups.Single();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(group.Follows, Is.EqualTo(DependencyAndPortfolioEstimation));
                Assert.That(group.Count, Is.EqualTo(1));
                Assert.That(usedBy.Followers.EstimationForPortfolios, Is.EqualTo(1));
            }
        }

        [Test]
        public void GetWorkTrackingSystemConnections_OAuthCredentialValid_SetsRequiresReconnectFalse()
        {
            var connection = new WorkTrackingSystemConnection { Id = 23 };
            readerMock.Setup(x => x.All()).Returns(new[] { connection });
            oAuthCredentialRepositoryMock
                .Setup(x => x.AllByConnection())
                .Returns(new Dictionary<int, OAuthCredential>
                {
                    [23] = new OAuthCredential
                    {
                        WorkTrackingSystemConnectionId = 23,
                        Status = OAuthCredentialStatus.Valid,
                    },
                });

            var subject = CreateSubject();

            var result = subject.GetWorkTrackingSystemConnections();

            var okResult = result.Result as OkObjectResult;
            var connections = okResult!.Value as IEnumerable<WorkTrackingSystemConnectionDto>;
            Assert.That(connections!.Single().RequiresReconnect, Is.False);
        }

        [Test]
        public void GetWorkTrackingSystemConnections_NoOAuthCredentialForConnection_SetsRequiresReconnectFalse()
        {
            var connection = new WorkTrackingSystemConnection { Id = 41 };
            readerMock.Setup(x => x.All()).Returns(new[] { connection });
            oAuthCredentialRepositoryMock
                .Setup(x => x.AllByConnection())
                .Returns(new Dictionary<int, OAuthCredential>());

            var subject = CreateSubject();

            var result = subject.GetWorkTrackingSystemConnections();

            var okResult = result.Result as OkObjectResult;
            var connections = okResult!.Value as IEnumerable<WorkTrackingSystemConnectionDto>;
            Assert.That(connections!.Single().RequiresReconnect, Is.False);
        }

        [Test]
        public void GetWorkTrackingSystemConnections_StoredSecretCannotBeRead_MarksItUnreadable()
        {
            var connection = new WorkTrackingSystemConnection { Id = 53 };
            connection.Options.Add(new WorkTrackingSystemConnectionOption { Key = JiraWorkTrackingOptionNames.ApiToken, Value = "lost-secret", IsSecret = true });
            readerMock.Setup(x => x.All()).Returns([connection]);
            cryptoServiceMock.Setup(x => x.Read("lost-secret")).Returns(new SecretReadResult(SecretState.Unreadable, PlainText: null, KeyId: null));

            var result = CreateSubject().GetWorkTrackingSystemConnections();

            var listed = ((result.Result as OkObjectResult)!.Value as IEnumerable<WorkTrackingSystemConnectionDto>)!.Single();
            Assert.That(listed.Options.Single().SecretState, Is.EqualTo(SecretState.Unreadable),
                "The connection list must mark a stored secret this instance can no longer read, or nobody learns that it has to be entered again. Read each secret's state when the list is answered.");
        }

        [Test]
        public void GetWorkTrackingSystemConnections_HasSystemAdminRbacGuardAttribute()
        {
            var method = typeof(WorkTrackingSystemConnectionsController).GetMethod(nameof(WorkTrackingSystemConnectionsController.GetWorkTrackingSystemConnections));
            var attribute = method?.GetCustomAttributes(typeof(RbacGuardAttribute), inherit: true)
                .Cast<RbacGuardAttribute>()
                .SingleOrDefault();

            Assert.That(attribute, Is.Not.Null);
            Assert.That(attribute!.Requirement, Is.EqualTo(RbacGuardRequirement.SystemAdmin));
        }

        [Test]
        public void GetWorkTrackingSystemConnectionSummaries_HasAnyScopedAdminRbacGuardAttribute()
        {
            var method = typeof(WorkTrackingSystemConnectionsController).GetMethod(nameof(WorkTrackingSystemConnectionsController.GetWorkTrackingSystemConnectionSummaries));
            var attribute = method?.GetCustomAttributes(typeof(RbacGuardAttribute), inherit: true)
                .Cast<RbacGuardAttribute>()
                .SingleOrDefault();

            Assert.That(attribute, Is.Not.Null);
            Assert.That(attribute!.Requirement, Is.EqualTo(RbacGuardRequirement.AnyScopedAdmin));
        }

        [Test]
        public void CreateNewWorkTrackingSystemConnection_HasSystemAdminRbacGuardAttribute()
        {
            var method = typeof(WorkTrackingSystemConnectionsController).GetMethod(nameof(WorkTrackingSystemConnectionsController.CreateNewWorkTrackingSystemConnectionAsync));
            var attribute = method?.GetCustomAttributes(typeof(RbacGuardAttribute), inherit: true)
                .Cast<RbacGuardAttribute>()
                .SingleOrDefault();

            Assert.That(attribute, Is.Not.Null);
            Assert.That(attribute!.Requirement, Is.EqualTo(RbacGuardRequirement.SystemAdmin));
        }

        private static void AddAdditionalFieldDefinitionToDto(WorkTrackingSystemConnectionDto connectionDto,
            int additionalFieldCount)
        {
            for (var count = 0; count < additionalFieldCount; count++)
            {
                connectionDto.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinitionDto());
            }
        }
    }
}
