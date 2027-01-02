using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors;
using Lighthouse.Backend.Platform.Encryption;
using System.Linq.Expressions;
using System.Text.Json;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Jira;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;

namespace Lighthouse.Backend.Tests.API
{
    public class WorkTrackingSystemConnectionControllerTest
    {
        private Mock<IConnectionReader> connectionReaderMock;
        private Mock<IConnectionStore> connectionStoreMock;
        private Mock<TeamRepository> teamRepositoryMock;
        private Mock<PortfolioRepository> portfolioRepositoryMock;
        private Mock<ILicenseService> licenseServiceMock;
        private Mock<IWorkTrackingConnectorFactory> workTrackingConnectorFactoryMock;
        private Mock<IDomainEventDispatcher> domainEventDispatcherMock;

        private const int StoredIdOfTheNewField = 50;

        private const int ACausedByField = 5;

        private static readonly string[] TheStoredSecret = ["the-stored-secret"];

        private static readonly int?[] TheNewFieldStoredBeforeTheDefaultNamesIt = [null, StoredIdOfTheNewField];

        [SetUp]
        public void Setup()
        {
            connectionReaderMock = new Mock<IConnectionReader>();
            connectionStoreMock = new Mock<IConnectionStore>();
            teamRepositoryMock = UnitRepositoryDoubles.Teams();
            portfolioRepositoryMock = UnitRepositoryDoubles.Portfolios();
            licenseServiceMock = new Mock<ILicenseService>();
            domainEventDispatcherMock = new Mock<IDomainEventDispatcher>();

            var connectorMock = new Mock<IWorkTrackingConnector>();
            connectorMock.Setup(c => c.GetPredefinedAdditionalFields(It.IsAny<WorkTrackingSystemConnection>()))
                .Returns([]);
            workTrackingConnectorFactoryMock = new Mock<IWorkTrackingConnectorFactory>();
            workTrackingConnectorFactoryMock.Setup(f => f.GetWorkTrackingConnector(It.IsAny<WorkTrackingSystems>()))
                .Returns(connectorMock.Object);
        }

        [Test]
        public async Task GetWorkTrackingSystemConnection_ConnectionExists_ReturnsConnection()
        {
            var existingConnection = new WorkTrackingSystemConnection
            {
                Id = 12,
                Name = "ADO",
                ParentOverrideForTeams = 5,
                WorkTrackingSystem = WorkTrackingSystems.AzureDevOps,
            };
            connectionReaderMock.Setup(x => x.Find(12)).Returns(existingConnection);

            var subject = CreateSubject();

            var result = await subject.GetWorkTrackingSystemConnection(12);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
                var okResult = result.Result as OkObjectResult;
                Assert.That(okResult?.StatusCode, Is.EqualTo(200));

                Assert.That(okResult?.Value, Is.InstanceOf<WorkTrackingSystemConnectionDto>());
                var dto = okResult?.Value as WorkTrackingSystemConnectionDto;
                Assert.That(dto?.Id, Is.EqualTo(12));
                Assert.That(dto?.Name, Is.EqualTo("ADO"));
                Assert.That(dto?.Defaults?.ParentOverrideForTeams, Is.EqualTo(5));
            }
        }

        [Test]
        public async Task GetWorkTrackingSystemConnection_ConnectionDoesNotExist_ReturnsNotFound()
        {
            connectionReaderMock.Setup(x => x.Find(12)).Returns((WorkTrackingSystemConnection?)null);

            var subject = CreateSubject();

            var result = await subject.GetWorkTrackingSystemConnection(12);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<NotFoundResult>());
                var notFoundResult = result.Result as NotFoundResult;
                Assert.That(notFoundResult?.StatusCode, Is.EqualTo(404));
            }
        }

        [Test]
        public async Task UpdateWorkTrackingSystemConnection_ConnectionExists_SavesChangesAsync()
        {
            var existingConnection = new WorkTrackingSystemConnection { Name = "Boring Old Name" };
            existingConnection.Options.Add(new WorkTrackingSystemConnectionOption { Key = "Option", Value = "Old Option Value" });
            connectionReaderMock.Setup(x => x.Find(12)).Returns(existingConnection);

            var subject = CreateSubject();

            var connectionDto = new WorkTrackingSystemConnectionDto { AdditionalFieldDefinitions = [], Id = 12, Name = "Fancy New Name" };
            connectionDto.Options.Add(new WorkTrackingSystemConnectionOptionDto { Key = "Option", Value = "Nobody expects the Spanish Inquisition" });
            var result = await subject.UpdateWorkTrackingSystemConnectionAsync(12, connectionDto);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
                var okResult = result.Result as OkObjectResult;

                Assert.That(okResult.StatusCode, Is.EqualTo(200));
                var connection = okResult.Value as WorkTrackingSystemConnectionDto;

                Assert.That(connection.Name, Is.EqualTo("Fancy New Name"));
                Assert.That(connection.Options, Has.Count.EqualTo(1));
                Assert.That(connection.Options.Single().Value, Is.EqualTo("Nobody expects the Spanish Inquisition"));
            }

            connectionStoreMock.Verify(x => x.Update(It.IsAny<WorkTrackingSystemConnection>()));
            connectionStoreMock.Verify(x => x.SaveChanges());
        }

        [Test]
        public async Task UpdateWorkTrackingSystemConnection_MoreThanOneAdditionalFieldAfterUpdate_ReturnsForbid()
        {
            var existingConnection = new WorkTrackingSystemConnection { Name = "Boring Old Name" };
            existingConnection.Options.Add(new WorkTrackingSystemConnectionOption { Key = "Option", Value = "Old Option Value" });
            existingConnection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition{Id = 1, Reference = "Ref", DisplayName = "Display" });
            connectionReaderMock.Setup(x => x.Find(12)).Returns(existingConnection);

            var subject = CreateSubject();

            var connectionDto = new WorkTrackingSystemConnectionDto { AdditionalFieldDefinitions = [], Id = 12, Name = "Fancy New Name" };
            connectionDto.Options.Add(new WorkTrackingSystemConnectionOptionDto { Key = "Option", Value = "Nobody expects the Spanish Inquisition" });
            connectionDto.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinitionDto{ Id = 1,  Reference = "Ref", DisplayName = "Display" });
            connectionDto.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinitionDto{ Id = 2, Reference = "Ref", DisplayName = "Ref" });
            
            var result = await subject.UpdateWorkTrackingSystemConnectionAsync(12, connectionDto);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Is.InstanceOf<ActionResult<WorkTrackingSystemConnectionDto>>());
                var objectResult = result.Result as ObjectResult;

                Assert.That(objectResult, Is.Not.Null);
                Assert.That(objectResult.StatusCode, Is.EqualTo(403));
                Assert.That(objectResult.Value, Is.Null);
            }

            connectionStoreMock.Verify(x => x.Update(It.IsAny<WorkTrackingSystemConnection>()), Times.Never);
            connectionStoreMock.Verify(x => x.SaveChanges(), Times.Never);
        }

        [Test]
        public async Task UpdateWorkTrackingSystemConnection_ARenameOnTheFreePlanThatSendsNoFields_StoresTheNameAndKeepsBothFields()
        {
            var existingConnection = new WorkTrackingSystemConnection { Name = "Boring Old Name" };
            existingConnection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { Id = 1, Reference = "Ref", DisplayName = "Display" });
            existingConnection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { Id = 2, Reference = "Other", DisplayName = "Other" });
            connectionReaderMock.Setup(x => x.Find(12)).Returns(existingConnection);

            var subject = CreateSubject();

            var result = await subject.UpdateWorkTrackingSystemConnectionAsync(12, new WorkTrackingSystemConnectionDto { Id = 12, Name = "Fancy New Name" });

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>(), "A save that sends no fields changes none, so the plan's field limit has nothing to judge.");
                Assert.That(existingConnection.Name, Is.EqualTo("Fancy New Name"));
                Assert.That(existingConnection.AdditionalFieldDefinitions.Select(field => field.Id), Is.EquivalentTo(Enumerable.Range(1, 2)));
            }

            connectionStoreMock.Verify(x => x.SaveChanges(), Times.Once);
        }

        [Test]
        public async Task UpdateWorkTrackingSystemConnection_ConnectionDoesNotExist_ReturnsNotFoundAsync()
        {
            var subject = CreateSubject();

            var result = await subject.UpdateWorkTrackingSystemConnectionAsync(12, new WorkTrackingSystemConnectionDto { AdditionalFieldDefinitions = [] });

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<NotFoundResult>());
                var notFoundResult = result.Result as NotFoundResult;

                Assert.That(notFoundResult.StatusCode, Is.EqualTo(404));
            }
        }

        [Test]
        public async Task DeleteWorkTrackingSystemConnection_ConnectionDoesNotExist_ReturnsNotFoundAsync()
        {
            var subject = CreateSubject();

            var result = await subject.DeleteWorkTrackingSystemConnectionAsync(12);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Is.InstanceOf<NotFoundResult>());
                var notFoundResult = result as NotFoundResult;

                Assert.That(notFoundResult.StatusCode, Is.EqualTo(404));
            }
        }

        [Test]
        [TestCase(WorkTrackingSystems.Jira, "https://x.atlassian.net/jira/", "https://x.atlassian.net")]
        [TestCase(WorkTrackingSystems.Jira, "https://host/jira/", "https://host/jira")]
        [TestCase(WorkTrackingSystems.AzureDevOps, "https://x.atlassian.net/jira/", "https://x.atlassian.net/jira/")]
        public async Task UpdateWorkTrackingSystemConnection_UrlOption_IsStoredAsTheSiteAddressOnlyForJira(WorkTrackingSystems workTrackingSystem, string enteredUrl, string expectedUrl)
        {
            var existingConnection = new WorkTrackingSystemConnection { Name = "Connection", WorkTrackingSystem = workTrackingSystem };
            existingConnection.Options.Add(new WorkTrackingSystemConnectionOption { Key = JiraWorkTrackingOptionNames.Url, Value = "https://old.example.com" });
            connectionReaderMock.Setup(x => x.Find(12)).Returns(existingConnection);

            var subject = CreateSubject();

            var connectionDto = new WorkTrackingSystemConnectionDto { AdditionalFieldDefinitions = [], Id = 12, Name = "Connection", WorkTrackingSystem = workTrackingSystem, AuthenticationMethodKey = AuthenticationMethodKeys.JiraCloud };
            connectionDto.Options.Add(new WorkTrackingSystemConnectionOptionDto { Key = JiraWorkTrackingOptionNames.Url, Value = enteredUrl });
            connectionDto.Options.Add(new WorkTrackingSystemConnectionOptionDto { Key = JiraWorkTrackingOptionNames.Username, Value = enteredUrl });
            connectionDto.Options.Add(new WorkTrackingSystemConnectionOptionDto { Key = JiraWorkTrackingOptionNames.ApiToken, Value = "typed-again", IsSecret = true });

            await subject.UpdateWorkTrackingSystemConnectionAsync(12, connectionDto);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(existingConnection.Options.Single(o => o.Key == JiraWorkTrackingOptionNames.Url).Value, Is.EqualTo(expectedUrl));
                Assert.That(existingConnection.Options.Single(o => o.Key == JiraWorkTrackingOptionNames.Username).Value, Is.EqualTo(enteredUrl));
            }

            connectionStoreMock.Verify(x => x.SaveChanges());
        }

        [Test]
        public async Task UpdateWorkTrackingSystemConnection_EmptySecretValue_PreservesExistingSecretAsync()
        {
            var existingConnection = new WorkTrackingSystemConnection { Name = "Connection" };
            existingConnection.Options.Add(new WorkTrackingSystemConnectionOption { Key = "apiToken", Value = "OriginalEncryptedSecret", IsSecret = true });
            existingConnection.Options.Add(new WorkTrackingSystemConnectionOption { Key = "normalOption", Value = "OldValue", IsSecret = false });
            connectionReaderMock.Setup(x => x.Find(12)).Returns(existingConnection);

            var subject = CreateSubject();

            var connectionDto = new WorkTrackingSystemConnectionDto { AdditionalFieldDefinitions = [], Id = 12, Name = "Updated Name" };
            connectionDto.Options.Add(new WorkTrackingSystemConnectionOptionDto { Key = "apiToken", Value = "", IsSecret = true });
            connectionDto.Options.Add(new WorkTrackingSystemConnectionOptionDto { Key = "normalOption", Value = "NewValue", IsSecret = false });

            var result = await subject.UpdateWorkTrackingSystemConnectionAsync(12, connectionDto);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
                
                // Verify the secret option kept its original value
                Assert.That(existingConnection.Options.Single(o => o.Key == "apiToken").Value, 
                    Is.EqualTo("OriginalEncryptedSecret"));
                
                // Verify the non-secret option was updated
                Assert.That(existingConnection.Options.Single(o => o.Key == "normalOption").Value, 
                    Is.EqualTo("NewValue"));
            }

            connectionStoreMock.Verify(x => x.Update(It.IsAny<WorkTrackingSystemConnection>()));
            connectionStoreMock.Verify(x => x.SaveChanges());
        }

        [Test]
        public async Task UpdateWorkTrackingSystemConnection_NonEmptySecretValue_UpdatesSecretAsync()
        {
            var existingConnection = new WorkTrackingSystemConnection { Name = "Connection" };
            existingConnection.Options.Add(new WorkTrackingSystemConnectionOption { Key = "apiToken", Value = "OriginalEncryptedSecret", IsSecret = true });
            connectionReaderMock.Setup(x => x.Find(12)).Returns(existingConnection);

            var subject = CreateSubject();

            var connectionDto = new WorkTrackingSystemConnectionDto { AdditionalFieldDefinitions = [], Id = 12, Name = "Connection" };
            connectionDto.Options.Add(new WorkTrackingSystemConnectionOptionDto { Key = "apiToken", Value = "NewSecretValue", IsSecret = true });

            var result = await subject.UpdateWorkTrackingSystemConnectionAsync(12, connectionDto);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
                
                // Verify the secret option was updated with new value
                Assert.That(existingConnection.Options.Single(o => o.Key == "apiToken").Value, 
                    Is.EqualTo("NewSecretValue"));
            }

            connectionStoreMock.Verify(x => x.Update(It.IsAny<WorkTrackingSystemConnection>()));
            connectionStoreMock.Verify(x => x.SaveChanges());
        }

        [Test]
        [Category("contract-shape:unbounded-preservation")]
        public async Task UpdateWorkTrackingSystemConnection_ADefaultThisVersionCannotHoldYet_IsRefusedAndNothingIsStored()
        {
            var existingConnection = new WorkTrackingSystemConnection { Name = "Jira DC", WorkTrackingSystem = WorkTrackingSystems.Jira };
            connectionReaderMock.Setup(x => x.Find(12)).Returns(existingConnection);
            var subject = CreateSubject();
            subject.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
            subject.ProblemDetailsFactory = new PlainProblemDetailsFactory();
            var connectionDto = new WorkTrackingSystemConnectionDto
            {
                AdditionalFieldDefinitions = [],
                Id = 12,
                Name = "Renamed",
                Defaults = new ConnectionDefaultsDto
                {
                    NotHeldByThisBuild = new()
                    {
                        ["aDefaultFromANewerVersion"] = JsonSerializer.SerializeToElement(5),
                        ["anotherDefaultFromANewerVersion"] = JsonSerializer.SerializeToElement(6),
                    },
                },
            };

            var result = await subject.UpdateWorkTrackingSystemConnectionAsync(12, connectionDto);

            var refusal = result.Result as ObjectResult;
            var problem = refusal?.Value as ProblemDetails;
            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusal?.StatusCode, Is.EqualTo(400));
                Assert.That(problem?.Extensions["code"], Is.EqualTo("connection-default-not-supported"));
                Assert.That(problem?.Title, Is.EqualTo("This connection cannot hold these defaults."));
                Assert.That(problem?.Detail, Is.EqualTo("Not supported for this connection by this version of Lighthouse: aDefaultFromANewerVersion, anotherDefaultFromANewerVersion."));
                Assert.That(existingConnection.Name, Is.EqualTo("Jira DC"));
            }

            connectionStoreMock.Verify(x => x.SaveChanges(), Times.Never);
        }

        [Test]
        public async Task UpdateWorkTrackingSystemConnection_ADefaultTheTrackerDoesNotHonour_IsRefusedByNameAndNothingIsStored()
        {
            const int CausedById = 5;
            var csvConnection = new WorkTrackingSystemConnection { Id = 12, Name = "Payments CSV", WorkTrackingSystem = WorkTrackingSystems.Csv };
            csvConnection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { Id = CausedById, DisplayName = "Caused by", Reference = "Caused by" });
            connectionReaderMock.Setup(x => x.Find(12)).Returns(csvConnection);
            var subject = CreateSubject();
            subject.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
            subject.ProblemDetailsFactory = new PlainProblemDetailsFactory();
            var connectionDto = new WorkTrackingSystemConnectionDto
            {
                AdditionalFieldDefinitions = [new AdditionalFieldDefinitionDto { Id = CausedById, DisplayName = "Caused by", Reference = "Caused by" }],
                Id = 12,
                Name = "Payments CSV",
                WorkTrackingSystem = WorkTrackingSystems.Csv,
                Defaults = new ConnectionDefaultsDto { ParentOverrideForTeams = CausedById },
            };

            var result = await subject.UpdateWorkTrackingSystemConnectionAsync(12, connectionDto);

            var problem = (result.Result as ObjectResult)?.Value as ProblemDetails;
            using (Assert.EnterMultipleScope())
            {
                Assert.That(problem?.Extensions["code"], Is.EqualTo("connection-default-not-supported"));
                Assert.That(problem?.Detail, Is.EqualTo("Not supported for this connection by this version of Lighthouse: parentOverrideForTeams."));
                Assert.That(csvConnection.ParentOverrideForTeams, Is.Null);
            }

            connectionStoreMock.Verify(x => x.SaveChanges(), Times.Never);
        }

        [TestCase(9999, TestName = "UpdateWorkTrackingSystemConnection_ADefaultNamingAMadeUpField_IsRefusedAndNothingIsStored")]
        [TestCase(77, TestName = "UpdateWorkTrackingSystemConnection_ADefaultNamingAnotherConnectionsField_IsRefusedAndNothingIsStored")]
        [TestCase(-1, TestName = "UpdateWorkTrackingSystemConnection_ADefaultNamingAPlaceholderNoFieldInTheSaveCarries_IsRefusedAndNothingIsStored")]
        [Category("contract-shape:unbounded-preservation")]
        public async Task UpdateWorkTrackingSystemConnection_ADefaultNamingNoFieldOfThisConnection_IsRefusedAndNothingIsStored(int namedFieldId)
        {
            const int CausedById = 5;
            var existingConnection = new WorkTrackingSystemConnection { Id = 12, Name = "Jira DC", WorkTrackingSystem = WorkTrackingSystems.Jira, ParentOverrideForTeams = CausedById };
            existingConnection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { Id = CausedById, DisplayName = "Caused by", Reference = "customfield_10500" });
            var otherConnection = new WorkTrackingSystemConnection { Id = 13, Name = "Jira DC Treasury", WorkTrackingSystem = WorkTrackingSystems.Jira };
            otherConnection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { Id = 77, DisplayName = "Treasury Caused by", Reference = "customfield_10500" });
            connectionReaderMock.Setup(x => x.Find(12)).Returns(existingConnection);
            connectionReaderMock.Setup(x => x.Find(13)).Returns(otherConnection);
            licenseServiceMock.Setup(x => x.CanUsePremiumFeatures()).Returns(true);
            var subject = CreateSubject();
            subject.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
            subject.ProblemDetailsFactory = new PlainProblemDetailsFactory();
            var connectionDto = new WorkTrackingSystemConnectionDto
            {
                AdditionalFieldDefinitions = [],
                Id = 12,
                Name = "Jira DC",
                WorkTrackingSystem = WorkTrackingSystems.Jira,
                Defaults = new ConnectionDefaultsDto { ParentOverrideForTeams = namedFieldId },
            };
            connectionDto.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinitionDto { Id = CausedById, DisplayName = "Caused by", Reference = "customfield_10500" });
            connectionDto.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinitionDto { Id = -2, DisplayName = "Epic Link", Reference = "customfield_10008" });

            var result = await subject.UpdateWorkTrackingSystemConnectionAsync(12, connectionDto);

            var refusal = result.Result as ObjectResult;
            var problem = refusal?.Value as ProblemDetails;
            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusal?.StatusCode, Is.EqualTo(400));
                Assert.That(problem?.Extensions["code"], Is.EqualTo("connection-default-field-unknown"));
                Assert.That(problem?.Title, Is.EqualTo("A default names a field this connection does not have."));
                Assert.That(problem?.Detail, Is.EqualTo("Not an Additional Field of this connection: parentOverrideForTeams."));
                Assert.That(existingConnection.ParentOverrideForTeams, Is.EqualTo(CausedById));
            }

            connectionStoreMock.Verify(x => x.SaveChanges(), Times.Never);
        }

        [Test]
        [Category("contract-shape:unbounded-preservation")]
        public async Task UpdateWorkTrackingSystemConnection_ThePortfoliosDefaultNamingNoFieldOfThisConnection_IsRefusedAndNothingIsStored()
        {
            const int CausedById = 5;
            var existingConnection = new WorkTrackingSystemConnection { Id = 12, Name = "Jira DC", WorkTrackingSystem = WorkTrackingSystems.Jira, ParentOverrideForPortfolios = CausedById };
            existingConnection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { Id = CausedById, DisplayName = "Caused by", Reference = "customfield_10500" });
            connectionReaderMock.Setup(x => x.Find(12)).Returns(existingConnection);
            licenseServiceMock.Setup(x => x.CanUsePremiumFeatures()).Returns(true);
            var subject = CreateSubject();
            subject.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
            subject.ProblemDetailsFactory = new PlainProblemDetailsFactory();
            var connectionDto = new WorkTrackingSystemConnectionDto
            {
                AdditionalFieldDefinitions = [],
                Id = 12,
                Name = "Jira DC",
                WorkTrackingSystem = WorkTrackingSystems.Jira,
                Defaults = new ConnectionDefaultsDto { ParentOverrideForPortfolios = 9999 },
            };
            connectionDto.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinitionDto { Id = CausedById, DisplayName = "Caused by", Reference = "customfield_10500" });

            var result = await subject.UpdateWorkTrackingSystemConnectionAsync(12, connectionDto);

            var refusal = result.Result as ObjectResult;
            var problem = refusal?.Value as ProblemDetails;
            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusal?.StatusCode, Is.EqualTo(400));
                Assert.That(problem?.Extensions["code"], Is.EqualTo("connection-default-field-unknown"));
                Assert.That(problem?.Detail, Is.EqualTo("Not an Additional Field of this connection: parentOverrideForPortfolios."));
                Assert.That(existingConnection.ParentOverrideForPortfolios, Is.EqualTo(CausedById));
            }

            connectionStoreMock.Verify(x => x.SaveChanges(), Times.Never);
        }

        [Test]
        public async Task UpdateWorkTrackingSystemConnection_ACopyReadBeforeSomeoneElsesSave_IsRefusedAsStaleAndNothingIsStored()
        {
            var existingConnection = new WorkTrackingSystemConnection { Id = 12, Name = "Jira DC", WorkTrackingSystem = WorkTrackingSystems.Jira, ConcurrencyToken = Guid.NewGuid() };
            connectionReaderMock.Setup(x => x.Find(12)).Returns(existingConnection);
            var subject = CreateSubject();
            var staleCopy = new WorkTrackingSystemConnectionDto { AdditionalFieldDefinitions = [], Id = 12, Name = "Renamed", ConcurrencyToken = Guid.NewGuid() };

            var stale = await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => subject.UpdateWorkTrackingSystemConnectionAsync(12, staleCopy));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(stale?.Message, Is.EqualTo("Connection 12 was saved by someone else after this copy was read."));
                Assert.That(existingConnection.Name, Is.EqualTo("Jira DC"));
            }

            connectionStoreMock.Verify(x => x.SaveChanges(), Times.Never);
        }

        [Test]
        public async Task UpdateWorkTrackingSystemConnection_RemovingTheFieldTheTeamsDefaultNames_IsRefusedAsInUseAndNothingIsStored()
        {
            const int CausedById = 5;
            var existingConnection = new WorkTrackingSystemConnection { Id = 12, Name = "Jira DC", WorkTrackingSystem = WorkTrackingSystems.Jira, ParentOverrideForTeams = CausedById };
            existingConnection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { Id = CausedById, DisplayName = "Caused by", Reference = "customfield_10500" });
            connectionReaderMock.Setup(x => x.Find(12)).Returns(existingConnection);
            var subject = CreateSubject();
            subject.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
            subject.ProblemDetailsFactory = new PlainProblemDetailsFactory();
            var withoutTheField = new WorkTrackingSystemConnectionDto { AdditionalFieldDefinitions = [], Id = 12, Name = "Jira DC", WorkTrackingSystem = WorkTrackingSystems.Jira };

            var result = await subject.UpdateWorkTrackingSystemConnectionAsync(12, withoutTheField);

            var refusal = result.Result as ObjectResult;
            var problem = refusal?.Value as ProblemDetails;
            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusal?.StatusCode, Is.EqualTo(409));
                Assert.That(problem?.Extensions["code"], Is.EqualTo("additional-field-in-use"));
                Assert.That(problem?.Title, Is.EqualTo("An Additional Field this save removes is still in use."));
                Assert.That(problem?.Detail, Is.EqualTo("\"Caused by\" cannot be removed. It is the Teams' Parent sources default. Nothing was saved."));
            }

            connectionStoreMock.Verify(x => x.SaveChanges(), Times.Never);
        }

        [Test]
        public async Task UpdateWorkTrackingSystemConnection_TheTeamsDefaultMovedToAnotherStoredField_StoresTheDefault()
        {
            var existingConnection = new WorkTrackingSystemConnection { Id = 12, Name = "Jira DC", WorkTrackingSystem = WorkTrackingSystems.Jira, ParentOverrideForTeams = 5 };
            existingConnection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { Id = 5, DisplayName = "Caused by", Reference = "customfield_10500" });
            existingConnection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { Id = 6, DisplayName = "Epic Link", Reference = "customfield_10008" });
            connectionReaderMock.Setup(x => x.Find(12)).Returns(existingConnection);
            licenseServiceMock.Setup(x => x.CanUsePremiumFeatures()).Returns(true);
            var subject = CreateSubject();
            var connectionDto = new WorkTrackingSystemConnectionDto
            {
                AdditionalFieldDefinitions = [],
                Id = 12,
                Name = "Jira DC",
                WorkTrackingSystem = WorkTrackingSystems.Jira,
                Defaults = new ConnectionDefaultsDto { ParentOverrideForTeams = 6 },
            };
            connectionDto.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinitionDto { Id = 5, DisplayName = "Caused by", Reference = "customfield_10500" });
            connectionDto.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinitionDto { Id = 6, DisplayName = "Epic Link", Reference = "customfield_10008" });

            var result = await subject.UpdateWorkTrackingSystemConnectionAsync(12, connectionDto);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
                Assert.That(existingConnection.ParentOverrideForTeams, Is.EqualTo(6));
            }
        }

        [Test]
        [Category("story-6313")]
        public async Task UpdateWorkTrackingSystemConnection_TheTeamsEstimationDefaultSent_StoresTheWholeBundle()
        {
            var existingConnection = new WorkTrackingSystemConnection { Id = 12, Name = "Jira DC", WorkTrackingSystem = WorkTrackingSystems.Jira };
            existingConnection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { Id = 6, DisplayName = "Story Points", Reference = "customfield_10016" });
            connectionReaderMock.Setup(x => x.Find(12)).Returns(existingConnection);
            licenseServiceMock.Setup(x => x.CanUsePremiumFeatures()).Returns(true);
            var subject = CreateSubject();
            var connectionDto = new WorkTrackingSystemConnectionDto
            {
                AdditionalFieldDefinitions = [],
                Id = 12,
                Name = "Jira DC",
                WorkTrackingSystem = WorkTrackingSystems.Jira,
                Defaults = new ConnectionDefaultsDto
                {
                    EstimationForTeams = new EstimationDefaultDto { AdditionalFieldDefinitionId = 6, Unit = "Sizes", UseNonNumericEstimation = true, EstimationCategoryValues = ["S", "M"] },
                },
            };
            connectionDto.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinitionDto { Id = 6, DisplayName = "Story Points", Reference = "customfield_10016" });

            var result = await subject.UpdateWorkTrackingSystemConnectionAsync(12, connectionDto);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
                Assert.That(existingConnection.EstimationForTeams, Is.EqualTo(new EstimationBundle(6, "Sizes", true, ["S", "M"])));
            }
        }

        [Test]
        public async Task UpdateWorkTrackingSystemConnection_TheTeamsDefaultNamesAFieldAddedInThisSave_StoresTheFieldFirstAndThenPointsTheDefaultAtIt()
        {
            var existingConnection = new WorkTrackingSystemConnection { Id = 12, Name = "Jira DC", WorkTrackingSystem = WorkTrackingSystems.Jira };
            connectionReaderMock.Setup(x => x.Find(12)).Returns(existingConnection);
            var defaultAtEachSave = new List<int?>();
            connectionStoreMock.Setup(x => x.SaveChanges()).Callback(() =>
            {
                existingConnection.AdditionalFieldDefinitions.ForEach(field => field.Id = field.Id == 0 ? StoredIdOfTheNewField : field.Id);
                defaultAtEachSave.Add(existingConnection.ParentOverrideForTeams);
            });
            var subject = CreateSubject();
            var connectionDto = new WorkTrackingSystemConnectionDto
            {
                AdditionalFieldDefinitions = [],
                Id = 12,
                Name = "Jira DC",
                WorkTrackingSystem = WorkTrackingSystems.Jira,
                Defaults = new ConnectionDefaultsDto { ParentOverrideForTeams = -2 },
            };
            connectionDto.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinitionDto { Id = -2, DisplayName = "Epic Link", Reference = "customfield_10008" });

            var result = await subject.UpdateWorkTrackingSystemConnectionAsync(12, connectionDto);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
                Assert.That(defaultAtEachSave, Is.EqualTo(TheNewFieldStoredBeforeTheDefaultNamesIt));
            }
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

        private static IEnumerable<TestCaseData> ParentSourcesDefaultsThatCannotBeKept()
        {
            var ownParent = new ParentSourceEntryDto { Kind = ParentSourceKind.TrackerParent };
            static ParentSourceEntryDto Field(int id) => new() { Kind = ParentSourceKind.AdditionalField, AdditionalFieldDefinitionId = id };

            yield return new TestCaseData(new List<ParentSourceEntryDto?>(), "A list needs at least one source.").SetName("A Parent sources default with no entries");
            yield return new TestCaseData(new List<ParentSourceEntryDto?> { new() { Kind = ParentSourceKind.AdditionalField } }, "A source is the own Parent or one Additional Field.").SetName("A Parent sources default naming no field");
            yield return new TestCaseData(new List<ParentSourceEntryDto?> { ownParent, Field(1), Field(2), Field(3), Field(4), Field(5) }, "A list holds at most 5 sources.").SetName("A Parent sources default of six entries");
            yield return new TestCaseData(new List<ParentSourceEntryDto?> { ownParent, ownParent }, "A source is listed twice.").SetName("A Parent sources default repeating an entry");
        }

        [TestCaseSource(nameof(ParentSourcesDefaultsThatCannotBeKept))]
        public async Task UpdateWorkTrackingSystemConnection_AParentSourcesDefaultThatCannotBeKept_IsRefusedAndNothingIsStored(List<ParentSourceEntryDto?> list, string why)
        {
            var (subject, existingConnection, save) = AJiraConnectionSaving(new ConnectionDefaultsDto { ParentSourcesForTeams = list });

            var result = await subject.UpdateWorkTrackingSystemConnectionAsync(12, save);

            var refusal = result.Result as ObjectResult;
            var problem = refusal?.Value as ProblemDetails;
            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusal?.StatusCode, Is.EqualTo(400));
                Assert.That(problem?.Extensions["code"], Is.EqualTo("connection-parent-sources-refused"));
                Assert.That(problem?.Title, Is.EqualTo("The Teams' default names parent sources that cannot be kept."));
                Assert.That(problem?.Detail, Is.EqualTo($"{why} Nothing was saved."));
                Assert.That(existingConnection.ParentSourcesForTeams, Is.Null);
            }

            connectionStoreMock.Verify(x => x.SaveChanges(), Times.Never);
        }

        [Test]
        public async Task UpdateWorkTrackingSystemConnection_ThePortfoliosParentSourcesDefaultThatCannotBeKept_IsRefusedInTheirName()
        {
            var (subject, _, save) = AJiraConnectionSaving(new ConnectionDefaultsDto { ParentSourcesForPortfolios = [] });

            var result = await subject.UpdateWorkTrackingSystemConnectionAsync(12, save);

            var problem = (result.Result as ObjectResult)?.Value as ProblemDetails;
            Assert.That(problem?.Title, Is.EqualTo("The Portfolios' default names parent sources that cannot be kept."));
        }

        [Test]
        public async Task UpdateWorkTrackingSystemConnection_AParentSourcesDefaultWithOneFieldOfNoConnection_IsRefused()
        {
            var (subject, _, save) = AJiraConnectionSaving(new ConnectionDefaultsDto
            {
                ParentSourcesForTeams = ParentSourceEntryDto.ListOf(ParentSources.Of([ParentSourceEntry.Field(ACausedByField), ParentSourceEntry.Field(9999)]).List!),
            });

            var result = await subject.UpdateWorkTrackingSystemConnectionAsync(12, save);

            var problem = (result.Result as ObjectResult)?.Value as ProblemDetails;
            Assert.That(problem?.Extensions["code"], Is.EqualTo("connection-default-field-unknown"));
        }

        [Test]
        public async Task UpdateWorkTrackingSystemConnection_AParentSourcesDefaultOfItsOwnFields_IsHeldWithTheOldFieldInStep()
        {
            var list = ParentSources.Of([ParentSourceEntry.Field(ACausedByField), ParentSourceEntry.TrackerParent]).List!;
            var (subject, existingConnection, save) = AJiraConnectionSaving(new ConnectionDefaultsDto { ParentSourcesForTeams = ParentSourceEntryDto.ListOf(list) });

            await subject.UpdateWorkTrackingSystemConnectionAsync(12, save);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(existingConnection.ParentSourcesForTeams?.ToStoredText(), Is.EqualTo(list.ToStoredText()));
                Assert.That(existingConnection.ParentOverrideForTeams, Is.EqualTo(ACausedByField));
            }
        }

        // A tab opened before a default existed, or an older client, sends only the defaults it knows. Leaving one
        // out must not read as clearing it.
        [TestCase(true, TestName = "UpdateWorkTrackingSystemConnection_ASaveThatLeavesTheTeamsDefaultOut_KeepsIt")]
        [TestCase(false, TestName = "UpdateWorkTrackingSystemConnection_ASaveThatLeavesThePortfoliosDefaultOut_KeepsIt")]
        public async Task UpdateWorkTrackingSystemConnection_ASaveThatLeavesADefaultOut_KeepsIt(bool teams)
        {
            var (subject, existingConnection, save) = AJiraConnectionSaving(new ConnectionDefaultsDto());
            existingConnection.ParentOverrideForTeams = teams ? ACausedByField : null;
            existingConnection.ParentOverrideForPortfolios = teams ? null : ACausedByField;

            var result = await subject.UpdateWorkTrackingSystemConnectionAsync(12, save);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
                Assert.That(teams ? existingConnection.ParentOverrideForTeams : existingConnection.ParentOverrideForPortfolios, Is.EqualTo(ACausedByField));
            }
        }

        [Test]
        public async Task UpdateWorkTrackingSystemConnection_ASaveWithoutDefaults_LeavesEveryLevelsDefaultsAsStored()
        {
            var (subject, existingConnection, save) = AJiraConnectionSaving(null);
            var teams = LevelDefaults.Empty with { ParentSources = ParentSources.FromTheLegacyField(ACausedByField) };
            var portfolios = LevelDefaults.Empty with { DependencyFieldId = ACausedByField };
            existingConnection.SetDefaultsOn(LevelId.Team, teams);
            existingConnection.SetDefaultsOn(LevelId.Portfolio, portfolios);
            save.Name = "Jira DC renamed";

            var result = await subject.UpdateWorkTrackingSystemConnectionAsync(12, save);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
                Assert.That(existingConnection.Name, Is.EqualTo("Jira DC renamed"));
                Assert.That(existingConnection.DefaultsFor(LevelId.Team), Is.EqualTo(teams));
                Assert.That(existingConnection.DefaultsFor(LevelId.Portfolio), Is.EqualTo(portfolios));
            }
        }

        [Test]
        public async Task UpdateWorkTrackingSystemConnection_AFieldAddedInTheSameSave_CanBeThePortfoliosDefault()
        {
            const int StoredAs = 41;
            var (subject, existingConnection, save) = AJiraConnectionSaving(new ConnectionDefaultsDto { ParentOverrideForPortfolios = -2 });
            save.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinitionDto { Id = -2, DisplayName = "Epic Link", Reference = "customfield_10008" });
            connectionStoreMock.Setup(x => x.SaveChanges()).Callback(() =>
            {
                foreach (var field in existingConnection.AdditionalFieldDefinitions.Where(field => field.Id <= 0))
                {
                    field.Id = StoredAs;
                }
            }).Returns(Task.CompletedTask);

            var result = await subject.UpdateWorkTrackingSystemConnectionAsync(12, save);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
                Assert.That(existingConnection.ParentOverrideForPortfolios, Is.EqualTo(StoredAs));
                Assert.That(existingConnection.ParentOverrideForTeams, Is.Null);
            }
        }

        [Test]
        public async Task A_save_that_does_not_mention_the_options_is_accepted_for_a_connection_without_an_address_and_keeps_its_secret()
        {
            var (subject, connection, _) = AJiraConnectionSaving(null);
            connection.WorkTrackingSystem = WorkTrackingSystems.Linear;
            connection.Options.Add(new WorkTrackingSystemConnectionOption { Key = "API Key", Value = "the-stored-secret", IsSecret = true });
            var save = JsonSerializer.Deserialize<WorkTrackingSystemConnectionDto>(
                """{"id":12,"name":"Payments live","workTrackingSystem":0,"authenticationMethodKey":"linear.apikey"}""", JsonSerializerOptions.Web)!;

            await subject.UpdateWorkTrackingSystemConnectionAsync(12, save);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(connection.Name, Is.EqualTo("Payments live"), "The new name must be saved: this connection has no address the missing options could remove. Refuse missing options only when an address is stored.");
                Assert.That(connection.Options.Select(option => option.Value), Is.EqualTo(TheStoredSecret),
                    "The stored secret must stay, because a caller never reads it and so cannot send it back. Only secrets stay: a plain option the save leaves out is not kept.");
                connectionStoreMock.Verify(x => x.SaveChanges(), Times.Once);
            }
        }

        private (WorkTrackingSystemConnectionController Subject, WorkTrackingSystemConnection Connection, WorkTrackingSystemConnectionDto Save) AJiraConnectionSaving(ConnectionDefaultsDto? defaults)
        {
            var existingConnection = new WorkTrackingSystemConnection { Id = 12, Name = "Jira DC", WorkTrackingSystem = WorkTrackingSystems.Jira };
            existingConnection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { Id = ACausedByField, DisplayName = "Caused by", Reference = "customfield_10500" });
            connectionReaderMock.Setup(x => x.Find(12)).Returns(existingConnection);
            licenseServiceMock.Setup(x => x.CanUsePremiumFeatures()).Returns(true);
            var subject = CreateSubject();
            subject.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
            subject.ProblemDetailsFactory = new PlainProblemDetailsFactory();
            var save = new WorkTrackingSystemConnectionDto { AdditionalFieldDefinitions = [], Id = 12, Name = "Jira DC", WorkTrackingSystem = WorkTrackingSystems.Jira, Defaults = defaults };
            save.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinitionDto { Id = ACausedByField, DisplayName = "Caused by", Reference = "customfield_10500" });

            return (subject, existingConnection, save);
        }

        private WorkTrackingSystemConnectionController CreateSubject()
        {
            var units = new UnitReader(teamRepositoryMock.Object, portfolioRepositoryMock.Object, Moq.Mock.Of<Lighthouse.Backend.Modules.OrganisationSetup.Contracts.IOrganisationStructureQuery>());
            return new WorkTrackingSystemConnectionController(connectionReaderMock.Object, new ConnectionRemoval(connectionReaderMock.Object, connectionStoreMock.Object, new ConnectionInUsePolicy(units)), workTrackingConnectorFactoryMock.Object, ConnectionChangesOver.TheseSaves(new ConnectionSaveService(connectionReaderMock.Object, connectionStoreMock.Object, new ConnectionCredentials(Mock.Of<ICryptoService>()), new AdditionalFieldsInASave(new PredefinedAdditionalFields(workTrackingConnectorFactoryMock.Object), new Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections.DefaultsNamingFields(Mock.Of<ITerminologyService>(), Mock.Of<Lighthouse.Backend.Modules.OrganisationSetup.Contracts.IOrganisationStructureQuery>()), units), units, domainEventDispatcherMock.Object, Mock.Of<ILogger<ConnectionSaveService>>()), workTrackingConnectorFactoryMock.Object, licenseServiceMock.Object));
        }
    }
}
