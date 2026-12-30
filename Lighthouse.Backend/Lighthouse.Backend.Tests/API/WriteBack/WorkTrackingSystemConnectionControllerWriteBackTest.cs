using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.WriteBack;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;

namespace Lighthouse.Backend.Tests.API.WriteBack
{
    public class WorkTrackingSystemConnectionControllerWriteBackTest
    {
        private Mock<IConnectionReader> connectionReaderMock;
        private Mock<IConnectionStore> connectionStoreMock;
        private Mock<TeamRepository> teamRepositoryMock;
        private Mock<PortfolioRepository> portfolioRepositoryMock;
        private Mock<ILicenseService> licenseServiceMock;
        private Mock<IWorkTrackingConnectorFactory> workTrackingConnectorFactoryMock;

        [SetUp]
        public void Setup()
        {
            connectionReaderMock = new Mock<IConnectionReader>();
            connectionStoreMock = new Mock<IConnectionStore>();
            teamRepositoryMock = UnitRepositoryDoubles.Teams();
            portfolioRepositoryMock = UnitRepositoryDoubles.Portfolios();
            licenseServiceMock = new Mock<ILicenseService>();
            licenseServiceMock.Setup(x => x.CanUsePremiumFeatures()).Returns(true);

            var connectorMock = new Mock<IWorkTrackingConnector>();
            connectorMock.Setup(c => c.GetPredefinedAdditionalFields(It.IsAny<WorkTrackingSystemConnection>()))
                .Returns([]);
            workTrackingConnectorFactoryMock = new Mock<IWorkTrackingConnectorFactory>();
            workTrackingConnectorFactoryMock.Setup(f => f.GetWorkTrackingConnector(It.IsAny<WorkTrackingSystems>()))
                .Returns(connectorMock.Object);
        }

        [Test]
        public async Task UpdateConnection_WithWriteBackMappings_PersistsMappings()
        {
            var existingConnection = CreateExistingConnection();
            connectionReaderMock.Setup(x => x.Find(12)).Returns(existingConnection);

            var subject = CreateSubject();
            var connectionDto = CreateConnectionDtoWithWriteBackMapping(12);

            var result = await subject.UpdateWorkTrackingSystemConnectionAsync(12, connectionDto);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
                var okResult = result.Result as OkObjectResult;
                var connection = okResult!.Value as WorkTrackingSystemConnectionDto;

                Assert.That(connection!.WriteBackMappingDefinitions, Has.Count.EqualTo(1));
                Assert.That(connection.WriteBackMappingDefinitions[0].ValueSource, Is.EqualTo(WriteBackValueSource.WorkItemAgeCycleTime));
                Assert.That(connection.WriteBackMappingDefinitions[0].AdditionalFieldDefinitionId, Is.EqualTo(1));
            }

            connectionStoreMock.Verify(x => x.Update(It.IsAny<WorkTrackingSystemConnection>()));
            connectionStoreMock.Verify(x => x.SaveChanges());
        }

        [Test]
        public async Task UpdateConnection_ExistingMapping_UpdatesInPlace()
        {
            var existingConnection = CreateExistingConnection();
            existingConnection.WriteBackMappingDefinitions.Add(new WriteBackMappingDefinition
            {
                Id = 99,
                ValueSource = WriteBackValueSource.WorkItemAgeCycleTime,
                AppliesTo = WriteBackAppliesTo.Team,
                AdditionalFieldDefinitionId = 1
            });
            connectionReaderMock.Setup(x => x.Find(12)).Returns(existingConnection);

            var subject = CreateSubject();
            var connectionDto = new WorkTrackingSystemConnectionDto { AdditionalFieldDefinitions = [], WriteBackMappingDefinitions = [], Id = 12, Name = "Connection" };
            connectionDto.Options.Add(new WorkTrackingSystemConnectionOptionDto { Key = "Option", Value = "Value" });
            connectionDto.WriteBackMappingDefinitions.Add(new WriteBackMappingDefinitionDto
            {
                Id = 99,
                ValueSource = WriteBackValueSource.WorkItemAgeCycleTime,
                AppliesTo = WriteBackAppliesTo.Portfolio,
                AdditionalFieldDefinitionId = 2,
                TargetValueType = WriteBackTargetValueType.FormattedText,
                DateFormat = "yyyy-MM-dd"
            });

            var result = await subject.UpdateWorkTrackingSystemConnectionAsync(12, connectionDto);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
                var okResult = result.Result as OkObjectResult;
                var connection = okResult!.Value as WorkTrackingSystemConnectionDto;

                Assert.That(connection!.WriteBackMappingDefinitions, Has.Count.EqualTo(1));
                Assert.That(connection.WriteBackMappingDefinitions[0].ValueSource, Is.EqualTo(WriteBackValueSource.WorkItemAgeCycleTime));
                Assert.That(connection.WriteBackMappingDefinitions[0].AppliesTo, Is.EqualTo(WriteBackAppliesTo.Portfolio));
                Assert.That(connection.WriteBackMappingDefinitions[0].AdditionalFieldDefinitionId, Is.EqualTo(2));
                Assert.That(connection.WriteBackMappingDefinitions[0].DateFormat, Is.EqualTo("yyyy-MM-dd"));
            }
        }

        [Test]
        public async Task UpdateConnection_RemovedMapping_RemovesMappingFromModel()
        {
            var existingConnection = CreateExistingConnection();
            existingConnection.WriteBackMappingDefinitions.Add(new WriteBackMappingDefinition
            {
                Id = 99,
                ValueSource = WriteBackValueSource.WorkItemAgeCycleTime,
                AppliesTo = WriteBackAppliesTo.Team,
                AdditionalFieldDefinitionId = 1
            });
            connectionReaderMock.Setup(x => x.Find(12)).Returns(existingConnection);

            var subject = CreateSubject();
            var connectionDto = new WorkTrackingSystemConnectionDto { AdditionalFieldDefinitions = [], WriteBackMappingDefinitions = [], Id = 12, Name = "Connection" };
            connectionDto.Options.Add(new WorkTrackingSystemConnectionOptionDto { Key = "Option", Value = "Value" });
            // Sending empty write-back mappings = remove all existing

            var result = await subject.UpdateWorkTrackingSystemConnectionAsync(12, connectionDto);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
                var okResult = result.Result as OkObjectResult;
                var connection = okResult!.Value as WorkTrackingSystemConnectionDto;

                Assert.That(connection!.WriteBackMappingDefinitions, Is.Empty);
            }
        }

        [Test]
        public async Task UpdateConnection_NewMappingToFieldAddedInSameSave_ReferencesTheAddedField()
        {
            var existingConnection = CreateExistingConnection();
            connectionReaderMock.Setup(x => x.Find(12)).Returns(existingConnection);
            WorkTrackingSystemConnection? updated = null;
            connectionStoreMock.Setup(x => x.Update(It.IsAny<WorkTrackingSystemConnection>()))
                .Callback<WorkTrackingSystemConnection>(c => updated = c);

            var connectionDto = new WorkTrackingSystemConnectionDto { AdditionalFieldDefinitions = [], WriteBackMappingDefinitions = [], Id = 12, Name = "Connection" };
            connectionDto.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinitionDto { Id = -1, DisplayName = "New", Reference = "customfield_1" });
            connectionDto.WriteBackMappingDefinitions.Add(MappingDto(id: -1, fieldId: -1));

            var result = await CreateSubject().UpdateWorkTrackingSystemConnectionAsync(12, connectionDto);

            Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
            var addedField = updated!.AdditionalFieldDefinitions.Single(f => f.Reference == "customfield_1");
            var mapping = updated.WriteBackMappingDefinitions.Single();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(mapping.AdditionalFieldDefinition, Is.SameAs(addedField));
                Assert.That(mapping.AdditionalFieldDefinitionId, Is.Null);
            }
        }

        [Test]
        public async Task UpdateConnection_ExistingMappingMovedToFieldAddedInSameSave_ReferencesTheAddedField()
        {
            var existingConnection = CreateExistingConnection();
            existingConnection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { Id = 1, DisplayName = "Old", Reference = "customfield_old" });
            existingConnection.WriteBackMappingDefinitions.Add(new WriteBackMappingDefinition
            {
                Id = 99,
                ValueSource = WriteBackValueSource.WorkItemAgeCycleTime,
                AppliesTo = WriteBackAppliesTo.Team,
                AdditionalFieldDefinitionId = 1
            });
            connectionReaderMock.Setup(x => x.Find(12)).Returns(existingConnection);

            var connectionDto = new WorkTrackingSystemConnectionDto { AdditionalFieldDefinitions = [], WriteBackMappingDefinitions = [], Id = 12, Name = "Connection" };
            connectionDto.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinitionDto { Id = 1, DisplayName = "Old", Reference = "customfield_old" });
            connectionDto.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinitionDto { Id = -2, DisplayName = "New", Reference = "customfield_1" });
            connectionDto.WriteBackMappingDefinitions.Add(MappingDto(id: 99, fieldId: -2));

            var result = await CreateSubject().UpdateWorkTrackingSystemConnectionAsync(12, connectionDto);

            Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
            var addedField = existingConnection.AdditionalFieldDefinitions.Single(f => f.Reference == "customfield_1");
            Assert.That(existingConnection.WriteBackMappingDefinitions.Single().AdditionalFieldDefinition, Is.SameAs(addedField));
        }

        [Test]
        public async Task UpdateConnection_MappingToUnknownUnsavedField_ReturnsBadRequest()
        {
            var existingConnection = CreateExistingConnection();
            connectionReaderMock.Setup(x => x.Find(12)).Returns(existingConnection);

            var connectionDto = new WorkTrackingSystemConnectionDto { AdditionalFieldDefinitions = [], WriteBackMappingDefinitions = [], Id = 12, Name = "Connection" };
            connectionDto.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinitionDto { Id = -1, DisplayName = "New", Reference = "customfield_1" });
            connectionDto.WriteBackMappingDefinitions.Add(MappingDto(id: -1, fieldId: -7));

            var result = await CreateSubject().UpdateWorkTrackingSystemConnectionAsync(12, connectionDto);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<BadRequestObjectResult>());
                connectionStoreMock.Verify(x => x.SaveChanges(), Times.Never());
            }
        }

        [Test]
        public async Task UpdateConnection_ExistingMappingMovedToUnknownUnsavedField_ReturnsBadRequest()
        {
            var existingConnection = CreateExistingConnection();
            existingConnection.WriteBackMappingDefinitions.Add(new WriteBackMappingDefinition
            {
                Id = 99,
                ValueSource = WriteBackValueSource.WorkItemAgeCycleTime,
                AppliesTo = WriteBackAppliesTo.Team,
                AdditionalFieldDefinitionId = 1
            });
            connectionReaderMock.Setup(x => x.Find(12)).Returns(existingConnection);

            var connectionDto = new WorkTrackingSystemConnectionDto { AdditionalFieldDefinitions = [], WriteBackMappingDefinitions = [], Id = 12, Name = "Connection" };
            connectionDto.WriteBackMappingDefinitions.Add(MappingDto(id: 99, fieldId: -7));

            var result = await CreateSubject().UpdateWorkTrackingSystemConnectionAsync(12, connectionDto);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<BadRequestObjectResult>());
                connectionStoreMock.Verify(x => x.SaveChanges(), Times.Never());
            }
        }

        private static WriteBackMappingDefinitionDto MappingDto(int id, int fieldId)
            => new()
            {
                Id = id,
                ValueSource = WriteBackValueSource.WorkItemAgeCycleTime,
                AppliesTo = WriteBackAppliesTo.Team,
                AdditionalFieldDefinitionId = fieldId,
            };

        private WorkTrackingSystemConnection CreateExistingConnection()
        {
            var connection = new WorkTrackingSystemConnection { Name = "Connection" };
            connection.Options.Add(new WorkTrackingSystemConnectionOption { Key = "Option", Value = "Value" });
            return connection;
        }

        [Test]
        public async Task UpdateConnection_InvalidWriteBackMappings_MissingTargetFieldReference_ReturnsBadRequest()
        {
            var existingConnection = CreateExistingConnection();
            connectionReaderMock.Setup(x => x.Find(12)).Returns(existingConnection);

            var subject = CreateSubject();
            var connectionDto = new WorkTrackingSystemConnectionDto { AdditionalFieldDefinitions = [], WriteBackMappingDefinitions = [], Id = 12, Name = "Connection" };
            connectionDto.Options.Add(new WorkTrackingSystemConnectionOptionDto { Key = "Option", Value = "Value" });
            connectionDto.WriteBackMappingDefinitions.Add(new WriteBackMappingDefinitionDto
            {
                ValueSource = WriteBackValueSource.WorkItemAgeCycleTime,
                AppliesTo = WriteBackAppliesTo.Team,
                AdditionalFieldDefinitionId = null,
            });

            var result = await subject.UpdateWorkTrackingSystemConnectionAsync(12, connectionDto);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<BadRequestObjectResult>());
                connectionStoreMock.Verify(x => x.SaveChanges(), Times.Never());
            }
        }

        [Test]
        public async Task UpdateConnection_InvalidWriteBackMappings_FormattedTextWithoutDateFormat_ReturnsBadRequest()
        {
            var existingConnection = CreateExistingConnection();
            connectionReaderMock.Setup(x => x.Find(12)).Returns(existingConnection);

            var subject = CreateSubject();
            var connectionDto = new WorkTrackingSystemConnectionDto { AdditionalFieldDefinitions = [], WriteBackMappingDefinitions = [], Id = 12, Name = "Connection" };
            connectionDto.Options.Add(new WorkTrackingSystemConnectionOptionDto { Key = "Option", Value = "Value" });
            connectionDto.WriteBackMappingDefinitions.Add(new WriteBackMappingDefinitionDto
            {
                ValueSource = WriteBackValueSource.ForecastPercentile85,
                AppliesTo = WriteBackAppliesTo.Portfolio,
                AdditionalFieldDefinitionId = 1,
                TargetValueType = WriteBackTargetValueType.FormattedText,
                DateFormat = null
            });

            var result = await subject.UpdateWorkTrackingSystemConnectionAsync(12, connectionDto);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<BadRequestObjectResult>());
                connectionStoreMock.Verify(x => x.SaveChanges(), Times.Never());
            }
        }

        private WorkTrackingSystemConnectionDto CreateConnectionDtoWithWriteBackMapping(int id)
        {
            var dto = new WorkTrackingSystemConnectionDto { AdditionalFieldDefinitions = [], WriteBackMappingDefinitions = [], Id = id, Name = "Connection" };
            dto.Options.Add(new WorkTrackingSystemConnectionOptionDto { Key = "Option", Value = "Value" });
            dto.WriteBackMappingDefinitions.Add(new WriteBackMappingDefinitionDto
            {
                ValueSource = WriteBackValueSource.WorkItemAgeCycleTime,
                AppliesTo = WriteBackAppliesTo.Team,
                AdditionalFieldDefinitionId = 1,
            });
            return dto;
        }

        private WorkTrackingSystemConnectionController CreateSubject()
        {
            var units = new UnitReader(teamRepositoryMock.Object, portfolioRepositoryMock.Object, Moq.Mock.Of<Lighthouse.Backend.Modules.OrganisationSetup.Contracts.IOrganisationStructureQuery>());
            return new WorkTrackingSystemConnectionController(connectionReaderMock.Object, new ConnectionRemoval(connectionReaderMock.Object, connectionStoreMock.Object, new ConnectionInUsePolicy(units)), workTrackingConnectorFactoryMock.Object, ConnectionChangesOver.TheseSaves(new ConnectionSaveService(connectionReaderMock.Object, connectionStoreMock.Object, new ConnectionCredentials(Mock.Of<ICryptoService>()), new AdditionalFieldsInASave(new PredefinedAdditionalFields(workTrackingConnectorFactoryMock.Object), new Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections.DefaultsNamingFields(Mock.Of<ITerminologyService>(), Mock.Of<Lighthouse.Backend.Modules.OrganisationSetup.Contracts.IOrganisationStructureQuery>()), units), units, Mock.Of<IDomainEventDispatcher>(), Mock.Of<ILogger<ConnectionSaveService>>()), workTrackingConnectorFactoryMock.Object, licenseServiceMock.Object));
        }
    }
}
