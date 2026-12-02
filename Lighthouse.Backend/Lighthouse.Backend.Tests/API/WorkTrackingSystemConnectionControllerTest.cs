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
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;

namespace Lighthouse.Backend.Tests.API
{
    public class WorkTrackingSystemConnectionControllerTest
    {
        private Mock<IConnectionReader> connectionReaderMock;
        private Mock<IConnectionStore> connectionStoreMock;
        private Mock<IRepository<Team>> teamRepositoryMock;
        private Mock<IRepository<Portfolio>> portfolioRepositoryMock;
        private Mock<ILicenseService> licenseServiceMock;
        private Mock<IWorkTrackingConnectorFactory> workTrackingConnectorFactoryMock;
        private Mock<IDomainEventDispatcher> domainEventDispatcherMock;

        private const int StoredIdOfTheNewField = 50;

        private const int ACausedByField = 5;

        private static readonly int?[] TheNewFieldStoredBeforeTheDefaultNamesIt = [null, StoredIdOfTheNewField];

        [SetUp]
        public void Setup()
        {
            connectionReaderMock = new Mock<IConnectionReader>();
            connectionStoreMock = new Mock<IConnectionStore>();
            teamRepositoryMock = new Mock<IRepository<Team>>();
            portfolioRepositoryMock = new Mock<IRepository<Portfolio>>();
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

            var connectionDto = new WorkTrackingSystemConnectionDto { Id = 12, Name = "Fancy New Name" };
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

            var connectionDto = new WorkTrackingSystemConnectionDto { Id = 12, Name = "Fancy New Name" };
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
        public async Task UpdateWorkTrackingSystemConnection_ConnectionDoesNotExist_ReturnsNotFoundAsync()
        {
            var subject = CreateSubject();

            var result = await subject.UpdateWorkTrackingSystemConnectionAsync(12, new WorkTrackingSystemConnectionDto());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<NotFoundResult>());
                var notFoundResult = result.Result as NotFoundResult;

                Assert.That(notFoundResult.StatusCode, Is.EqualTo(404));
            }
        }

        [Test]
        public async Task DeleteWorkTrackingSystemConnection_ConnectionExists_DeletesAsync()
        {
            connectionReaderMock.Setup(x => x.Exists(12)).Returns(true);

            var subject = CreateSubject();

            var result = await subject.DeleteWorkTrackingSystemConnectionAsync(12);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Is.InstanceOf<OkResult>());
                var okResult = result as OkResult;

                Assert.That(okResult.StatusCode, Is.EqualTo(200));
            }

            connectionStoreMock.Verify(x => x.Remove(12));
            connectionStoreMock.Verify(x => x.SaveChanges());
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
        public async Task DeleteWorkTrackingSystemConnection_ReferencedByTeam_ReturnsConflictAsync()
        {
            connectionReaderMock.Setup(x => x.Exists(12)).Returns(true);
            teamRepositoryMock.Setup(x => x.GetAllByPredicate(It.IsAny<Expression<Func<Team, bool>>>())).Returns(new[] { new Team() }.AsQueryable());
            portfolioRepositoryMock.Setup(x => x.GetAllByPredicate(It.IsAny<Expression<Func<Portfolio, bool>>>())).Returns(Array.Empty<Portfolio>().AsQueryable());

            var subject = CreateSubject();

            var result = await subject.DeleteWorkTrackingSystemConnectionAsync(12);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Is.InstanceOf<ConflictObjectResult>());
                var conflictResult = result as ConflictObjectResult;

                Assert.That(conflictResult.StatusCode, Is.EqualTo(409));
            }

            connectionStoreMock.Verify(x => x.Remove(It.IsAny<int>()), Times.Never);
        }

        [Test]
        public async Task DeleteWorkTrackingSystemConnection_ReferencedByPortfolio_ReturnsConflictAsync()
        {
            connectionReaderMock.Setup(x => x.Exists(12)).Returns(true);
            teamRepositoryMock.Setup(x => x.GetAllByPredicate(It.IsAny<Expression<Func<Team, bool>>>())).Returns(Array.Empty<Team>().AsQueryable());
            portfolioRepositoryMock.Setup(x => x.GetAllByPredicate(It.IsAny<Expression<Func<Portfolio, bool>>>())).Returns(new[] { new Portfolio() }.AsQueryable());

            var subject = CreateSubject();

            var result = await subject.DeleteWorkTrackingSystemConnectionAsync(12);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Is.InstanceOf<ConflictObjectResult>());
                var conflictResult = result as ConflictObjectResult;

                Assert.That(conflictResult.StatusCode, Is.EqualTo(409));
            }

            connectionStoreMock.Verify(x => x.Remove(It.IsAny<int>()), Times.Never);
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

            var connectionDto = new WorkTrackingSystemConnectionDto { Id = 12, Name = "Connection", WorkTrackingSystem = workTrackingSystem };
            connectionDto.Options.Add(new WorkTrackingSystemConnectionOptionDto { Key = JiraWorkTrackingOptionNames.Url, Value = enteredUrl });
            connectionDto.Options.Add(new WorkTrackingSystemConnectionOptionDto { Key = JiraWorkTrackingOptionNames.Username, Value = enteredUrl });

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

            var connectionDto = new WorkTrackingSystemConnectionDto { Id = 12, Name = "Updated Name" };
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

            var connectionDto = new WorkTrackingSystemConnectionDto { Id = 12, Name = "Connection" };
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
            var staleCopy = new WorkTrackingSystemConnectionDto { Id = 12, Name = "Renamed", ConcurrencyToken = Guid.NewGuid() };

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
            var withoutTheField = new WorkTrackingSystemConnectionDto { Id = 12, Name = "Jira DC", WorkTrackingSystem = WorkTrackingSystems.Jira };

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

        [Test]
        public async Task GetWorkTrackingSystemConnection_PredefinedFieldMissing_AddsItAsPredefinedAndSavesOnce()
        {
            var connection = JiraConnectionWithPredefinedFields(new AdditionalFieldDefinition { DisplayName = "Parent", Reference = "parent" });
            var subject = CreateSubject();

            var result = await subject.GetWorkTrackingSystemConnection(12);

            var added = connection.AdditionalFieldDefinitions.Single();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(added.IsPredefined, Is.True);
                Assert.That(added.DisplayName, Is.EqualTo("Parent"));
                Assert.That(added.Reference, Is.EqualTo("parent"));
                Assert.That(((OkObjectResult)result.Result!).Value, Is.InstanceOf<WorkTrackingSystemConnectionDto>());
            }

            connectionStoreMock.Verify(x => x.Update(connection), Times.Once);
            connectionStoreMock.Verify(x => x.SaveChanges(), Times.Once);
        }

        [Test]
        public async Task GetWorkTrackingSystemConnection_PredefinedFieldWithDriftedReference_UpdatesReferenceInPlaceAndSaves()
        {
            var connection = JiraConnectionWithPredefinedFields(new AdditionalFieldDefinition { DisplayName = "Parent", Reference = "customfield_10014" });
            var stored = new AdditionalFieldDefinition { Id = 7, DisplayName = "Parent", Reference = "parent", IsPredefined = true };
            connection.AdditionalFieldDefinitions.Add(stored);
            var subject = CreateSubject();

            await subject.GetWorkTrackingSystemConnection(12);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(connection.AdditionalFieldDefinitions, Has.Count.EqualTo(1));
                Assert.That(connection.AdditionalFieldDefinitions.Single(), Is.SameAs(stored));
                Assert.That(stored.Reference, Is.EqualTo("customfield_10014"));
                Assert.That(stored.IsPredefined, Is.True);
            }

            connectionStoreMock.Verify(x => x.Update(connection), Times.Once);
            connectionStoreMock.Verify(x => x.SaveChanges(), Times.Once);
        }

        [Test]
        public async Task GetWorkTrackingSystemConnection_PredefinedFieldAlreadyIdentical_DoesNotUpdateOrSave()
        {
            var connection = JiraConnectionWithPredefinedFields(new AdditionalFieldDefinition { DisplayName = "Parent", Reference = "parent" });
            connection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { Id = 7, DisplayName = "Parent", Reference = "parent", IsPredefined = true });
            var subject = CreateSubject();

            await subject.GetWorkTrackingSystemConnection(12);

            Assert.That(connection.AdditionalFieldDefinitions, Has.Count.EqualTo(1));
            connectionStoreMock.Verify(x => x.Update(It.IsAny<WorkTrackingSystemConnection>()), Times.Never);
            connectionStoreMock.Verify(x => x.SaveChanges(), Times.Never);
        }

        [Test]
        public async Task GetWorkTrackingSystemConnection_UserFieldSharesDisplayNameWithPredefinedField_AddsPredefinedRowAndLeavesUserFieldAlone()
        {
            var connection = JiraConnectionWithPredefinedFields(new AdditionalFieldDefinition { DisplayName = "Parent", Reference = "parent" });
            var userField = new AdditionalFieldDefinition { Id = 7, DisplayName = "Parent", Reference = "customfield_1", IsPredefined = false };
            connection.AdditionalFieldDefinitions.Add(userField);
            var subject = CreateSubject();

            await subject.GetWorkTrackingSystemConnection(12);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(connection.AdditionalFieldDefinitions, Has.Count.EqualTo(2));
                Assert.That(userField.Reference, Is.EqualTo("customfield_1"));
                Assert.That(userField.IsPredefined, Is.False);
                var predefined = connection.AdditionalFieldDefinitions.Single(f => f.IsPredefined);
                Assert.That(predefined.DisplayName, Is.EqualTo("Parent"));
                Assert.That(predefined.Reference, Is.EqualTo("parent"));
            }

            connectionStoreMock.Verify(x => x.Update(connection), Times.Once);
            connectionStoreMock.Verify(x => x.SaveChanges(), Times.Once);
        }

        private WorkTrackingSystemConnection JiraConnectionWithPredefinedFields(params AdditionalFieldDefinition[] predefined)
        {
            var connection = new WorkTrackingSystemConnection { Id = 12, Name = "Jira", WorkTrackingSystem = WorkTrackingSystems.Jira };
            connectionReaderMock.Setup(x => x.Find(12)).Returns(connection);

            var connector = new Mock<IWorkTrackingConnector>();
            connector.Setup(c => c.GetPredefinedAdditionalFields(connection)).Returns(predefined);
            workTrackingConnectorFactoryMock.Setup(f => f.GetWorkTrackingConnector(WorkTrackingSystems.Jira)).Returns(connector.Object);

            return connection;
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

        private (WorkTrackingSystemConnectionController Subject, WorkTrackingSystemConnection Connection, WorkTrackingSystemConnectionDto Save) AJiraConnectionSaving(ConnectionDefaultsDto defaults)
        {
            var existingConnection = new WorkTrackingSystemConnection { Id = 12, Name = "Jira DC", WorkTrackingSystem = WorkTrackingSystems.Jira };
            existingConnection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { Id = ACausedByField, DisplayName = "Caused by", Reference = "customfield_10500" });
            connectionReaderMock.Setup(x => x.Find(12)).Returns(existingConnection);
            licenseServiceMock.Setup(x => x.CanUsePremiumFeatures()).Returns(true);
            var subject = CreateSubject();
            subject.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
            subject.ProblemDetailsFactory = new PlainProblemDetailsFactory();
            var save = new WorkTrackingSystemConnectionDto { Id = 12, Name = "Jira DC", WorkTrackingSystem = WorkTrackingSystems.Jira, Defaults = defaults };
            save.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinitionDto { Id = ACausedByField, DisplayName = "Caused by", Reference = "customfield_10500" });

            return (subject, existingConnection, save);
        }

        private WorkTrackingSystemConnectionController CreateSubject()
        {
            var units = new UnitReader(teamRepositoryMock.Object, portfolioRepositoryMock.Object);
            return new WorkTrackingSystemConnectionController(connectionReaderMock.Object, connectionStoreMock.Object, units, licenseServiceMock.Object, workTrackingConnectorFactoryMock.Object, new ConnectionSaveService(connectionReaderMock.Object, connectionStoreMock.Object, units, domainEventDispatcherMock.Object, Mock.Of<ITerminologyService>(), Mock.Of<ILogger<ConnectionSaveService>>()));
        }
    }
}
