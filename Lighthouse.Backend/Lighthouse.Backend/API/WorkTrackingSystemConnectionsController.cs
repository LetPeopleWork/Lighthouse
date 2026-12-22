using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.Factories;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models.OAuth;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Jira;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Models.Validation;
using Microsoft.AspNetCore.Mvc;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;

namespace Lighthouse.Backend.API
{
    [Route("api/v1/[controller]")]
    [Route("api/latest/[controller]")]
    [ApiController]
    public class WorkTrackingSystemConnectionsController : ControllerBase
    {
        private readonly IWorkTrackingSystemFactory workTrackingSystemFactory;
        private readonly IConnectionReader connections;
        private readonly IConnectionStore store;
        private readonly IWorkTrackingConnectorFactory workTrackingConnectorFactory;
        private readonly ICryptoService cryptoService;
        private readonly ILicenseService licenseService;
        private readonly IOAuthCredentialReader oAuthCredentialReader;
        private readonly IWorkTrackingSystemConnectionUsage connectionUsage;

        public WorkTrackingSystemConnectionsController(
            IWorkTrackingSystemFactory workTrackingSystemFactory, IConnectionReader connections, IConnectionStore store, IWorkTrackingConnectorFactory workTrackingConnectorFactory, ICryptoService cryptoService, ILicenseService licenseService, IOAuthCredentialReader oAuthCredentialReader, IWorkTrackingSystemConnectionUsage connectionUsage)
        {
            this.workTrackingSystemFactory = workTrackingSystemFactory;
            this.connections = connections;
            this.store = store;
            this.workTrackingConnectorFactory = workTrackingConnectorFactory;
            this.cryptoService = cryptoService;
            this.licenseService = licenseService;
            this.oAuthCredentialReader = oAuthCredentialReader;
            this.connectionUsage = connectionUsage;
        }

        [SignedInOnly("Lists the default connection template of each supported tracker and reads no stored connection.")]
        [HttpGet("supported")]
        public ActionResult<IEnumerable<WorkTrackingSystemConnectionDto>> GetSupportedWorkTrackingSystemConnections()
        {
            var supportedSystems = new List<WorkTrackingSystemConnectionDto>();

            foreach (var system in Enum.GetValues<WorkTrackingSystems>())
            {
                AddConnectionForWorkTrackingSystem(supportedSystems, system);
            }

            return Ok(supportedSystems);
        }

        [HttpGet]
        [RbacGuard(RbacGuardRequirement.SystemAdmin)]
        public ActionResult<IEnumerable<WorkTrackingSystemConnectionDto>> GetWorkTrackingSystemConnections()
        {
            var existingConnections = connections.All();
            var credentialsByConnectionId = oAuthCredentialReader.AllByConnection();
            var usageByConnectionId = connectionUsage.ByConnection();
            var followerGroupsByConnectionId = connectionUsage.FollowerGroupsByConnection();

            var connectionDtos = existingConnections.Select(c =>
            {
                credentialsByConnectionId.TryGetValue(c.Id, out var credential);
                return new WorkTrackingSystemConnectionDto(c, credential, cryptoService)
                    .WithUsage(
                        usageByConnectionId.GetValueOrDefault(c.Id, ConnectionUsage.Unused),
                        followerGroupsByConnectionId.GetValueOrDefault(c.Id) ?? []);
            });
            return Ok(connectionDtos);
        }

        [HttpGet("summary")]
        [RbacGuard(RbacGuardRequirement.AnyScopedAdmin)]
        public ActionResult<IEnumerable<WorkTrackingSystemConnectionSummaryDto>> GetWorkTrackingSystemConnectionSummaries()
        {
            var existingConnections = connections.All();

            var summaries = existingConnections.Select(c => new WorkTrackingSystemConnectionSummaryDto(c));
            return Ok(summaries);
        }

        [HttpPost]
        [RbacGuard(RbacGuardRequirement.SystemAdmin)]
        public async Task<ActionResult<WorkTrackingSystemConnectionDto>> CreateNewWorkTrackingSystemConnectionAsync([FromBody] WorkTrackingSystemConnectionDto newConnection)
        {
            newConnection.Id = 0;
            if (newConnection.Defaults is { } defaults && DefaultsNamedIn(defaults) is { Count: > 0 } named)
            {
                return RefusedAsNamedOnCreate(named);
            }

            var connection = CreateConnectionFromDto(newConnection);

            var mappingRefusals = connection.WriteBackMappingRefusals();
            if (mappingRefusals.Count > 0)
            {
                return BadRequest(mappingRefusals);
            }
            
            if (!connection.AdditionalFieldDefinitions.SupportsAdditionalFields(licenseService))
            {
                return StatusCode(StatusCodes.Status403Forbidden, null);
            }

            if (!connection.WriteBackMappingDefinitions.SupportsWriteBackMappings(licenseService))
            {
                return StatusCode(StatusCodes.Status403Forbidden, null);
            }

            connection.RegisterPredefinedFields(
                workTrackingConnectorFactory.GetWorkTrackingConnector(connection.WorkTrackingSystem).GetPredefinedAdditionalFields(connection));

            store.Add(connection);
            await store.SaveChanges();

            var createdConnectionDto = new WorkTrackingSystemConnectionDto(connection);
            return Ok(createdConnectionDto);
        }

        [HttpPost("validate")]
        [RbacGuard(RbacGuardRequirement.SystemAdmin)]
        public async Task<ActionResult<object>> ValidateConnection(WorkTrackingSystemConnectionDto connectionDto)
        {
            PatchWorkTrackingSystemConnectionSecretsIfNeeded(connectionDto);
            EncryptSecretValuesIfNeeded(connectionDto);

            var workItemService = workTrackingConnectorFactory.GetWorkTrackingConnector(connectionDto.WorkTrackingSystem);
            var connection = CreateConnectionFromDto(connectionDto);

            // Validating stores nothing and every save judges the field limit itself. Judged here for a stored connection,
            // it would stop one already over the limit from being renamed, so only a connection being created is judged.
            if (connectionDto.Id == 0 && !connection.AdditionalFieldDefinitions.SupportsAdditionalFields(licenseService))
            {
                return StatusCode(StatusCodes.Status403Forbidden, ConnectionValidationResult.Failure(
                    "license_limit_exceeded",
                    "You've exceeded the number of additional fields allowed on your plan."));
            }

            if (!connection.WriteBackMappingDefinitions.SupportsWriteBackMappings(licenseService))
            {
                return StatusCode(StatusCodes.Status403Forbidden, ConnectionValidationResult.Failure(
                    "license_limit_exceeded",
                    "Write-back mappings are not available on your current plan."));
            }

            var lostCredentialField = FirstSecretThatCannotBeRead(connection);
            if (lostCredentialField != null)
            {
                return BadRequest(ConnectionValidationResult.Failure(
                    "secret_cannot_be_read",
                    $"The stored {lostCredentialField} cannot be read with the current encryption key. Enter it again to store it under the key this instance uses now.",
                    fieldName: lostCredentialField));
            }

            var validationResult = await workItemService.ValidateConnection(connection);
            if (!validationResult.IsValid)
            {
                return BadRequest(validationResult);
            }

            return Ok(validationResult);
        }

        // Sending a credential the instance can no longer read would have the work tracking system answer by
        // refusing it, and an operator reads that as an expired token and re-issues one that was never the
        // problem. Asking the same question the connection screen asks costs one read per stored secret and
        // stops the request before it leaves the machine.
        private string? FirstSecretThatCannotBeRead(WorkTrackingSystemConnection connection)
        {
            return ConnectionSecrets.FieldsThatCannotBeRead(connection, cryptoService).FirstOrDefault();
        }

        private void EncryptSecretValuesIfNeeded(WorkTrackingSystemConnectionDto connectionDto)
        {
            // Only encrypt if not already encrypted (new values from user input)
            if (connectionDto.Id != 0)
            {
                return;
            }
            
            foreach (var option in connectionDto.Options.Where(o => o.IsSecret && !string.IsNullOrEmpty(o.Value)))
            {
                option.Value = cryptoService.Encrypt(option.Value);
            }
        }

        private void PatchWorkTrackingSystemConnectionSecretsIfNeeded(WorkTrackingSystemConnectionDto connectionDto)
        {
            if (connectionDto.Id == 0)
            {
                return;
            }

            var existingConnection = connections.Find(connectionDto.Id);
            if (existingConnection == null)
            {
                return;
            }

            foreach (var option in connectionDto.Options.Where(o => o.IsSecret && string.IsNullOrEmpty(o.Value)))
            {
                var existingOption = existingConnection.Options.SingleOrDefault(o => o.Key == option.Key);
                if (existingOption != null)
                {
                    option.Value = existingOption.Value;
                }
            }
        }


        private static List<string> DefaultsNamedIn(ConnectionDefaultsDto defaults)
            => [.. defaults.Named().Select(WorkTrackingSystemConnectionDto.NameOf), .. defaults.NamedButNotHeld()];

        // The connection page offers its defaults only once the connection exists, and a default set while
        // creating one would otherwise be dropped without a word.
        private ObjectResult RefusedAsNamedOnCreate(List<string> named)
            => this.RefusedWithCode(
                StatusCodes.Status400BadRequest,
                "connection-default-on-create",
                title: "A connection being created cannot hold defaults yet.",
                detail: $"Create the connection first, then set these on it: {string.Join(", ", named)}.");

        private void AddConnectionForWorkTrackingSystem(List<WorkTrackingSystemConnectionDto> supportedSystems, WorkTrackingSystems system)
        {
            var defaultConnection = workTrackingSystemFactory.CreateDefaultConnectionForWorkTrackingSystem(system);

            supportedSystems.Add(new WorkTrackingSystemConnectionDto(defaultConnection));
        }

        private static WorkTrackingSystemConnection CreateConnectionFromDto(WorkTrackingSystemConnectionDto connectionDto)
        {
            var connection = new WorkTrackingSystemConnection
            {
                Id = connectionDto.Id,
                Name = connectionDto.Name,
                WorkTrackingSystem = connectionDto.WorkTrackingSystem,
                AuthenticationMethodKey = connectionDto.AuthenticationMethodKey,
            };

            foreach (var option in connectionDto.Options)
            {
                connection.Options.Add(
                    new WorkTrackingSystemConnectionOption
                    {
                        Key = option.Key,
                        Value = JiraSiteAddress.ForOption(connectionDto.WorkTrackingSystem, option.Key, option.Value),
                        IsSecret = option.IsSecret,
                        IsOptional = option.IsOptional,
                    }
                    );
            }

            var newFields = new NewAdditionalFieldTargets();
            foreach (var fieldDto in connectionDto.AdditionalFieldDefinitions ?? [])
            {
                connection.AdditionalFieldDefinitions.Add(newFields.CreateField(fieldDto));
            }

            foreach (var mappingDto in connectionDto.WriteBackMappingDefinitions ?? [])
            {
                connection.WriteBackMappingDefinitions.Add(newFields.CreateMapping(mappingDto));
            }

            return connection;
        }
    }
}
