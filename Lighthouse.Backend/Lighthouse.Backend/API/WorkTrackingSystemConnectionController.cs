using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Jira;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;

namespace Lighthouse.Backend.API
{
    [Route("api/v1/worktrackingsystemconnections/{workTrackingSystemConnectionId:int}")]
    [Route("api/latest/worktrackingsystemconnections/{workTrackingSystemConnectionId:int}")]
    [ApiController]
    // S6960 sees the save use none of the services that reading and deleting use, because the save's own
    // service now reads the connection for it. It is still one job: reading, saving and deleting one
    // connection, behind one route. Splitting it would put that route in two controllers.
#pragma warning disable S6960
    public class WorkTrackingSystemConnectionController(
        IConnectionReader connectionReader,
        IConnectionStore connectionStore,
        ConnectionInUsePolicy connectionInUsePolicy,
        ILicenseService licenseService,
        IWorkTrackingConnectorFactory workTrackingConnectorFactory,
        IConnectionSaveService connectionSaveService)
        : ControllerBase
#pragma warning restore S6960
    {
        [HttpGet]
        [RbacGuard(RbacGuardRequirement.SystemAdmin)]
        public async Task<ActionResult<WorkTrackingSystemConnectionDto>> GetWorkTrackingSystemConnection(int workTrackingSystemConnectionId)
        {
            return await this.GetEntityByIdAnExecuteAction(connectionReader, workTrackingSystemConnectionId, connection =>
            {
                var connector = workTrackingConnectorFactory.GetWorkTrackingConnector(connection.WorkTrackingSystem);
                var served = connection.AdditionalFieldsAsServed(connector.GetPredefinedAdditionalFields(connection));
                return Task.FromResult(new WorkTrackingSystemConnectionDto(connection, served));
            });
        }

        [HttpPut]
        [RbacGuard(RbacGuardRequirement.SystemAdmin)]
        public async Task<ActionResult<WorkTrackingSystemConnectionDto>> UpdateWorkTrackingSystemConnectionAsync(
            int workTrackingSystemConnectionId,
            [FromBody] WorkTrackingSystemConnectionDto updatedConnection,
            [FromQuery] bool startUpdates = true)
        {
            var save = await connectionSaveService.Open(workTrackingSystemConnectionId, CancellationToken.None);
            if (save is null)
            {
                return NotFound();
            }

            var existingConnection = save.Connection;

            // Judged before anything the copy asks for. A copy read before someone else's save would otherwise be
            // told that a field it removes is in use, about a connection the admin is not looking at. The stale
            // answer is the one every other stale save gets, so it is raised the way they raise it.
            if (updatedConnection.ConcurrencyToken is { } token && token != existingConnection.ConcurrencyToken)
            {
                throw new DbUpdateConcurrencyException($"Connection {workTrackingSystemConnectionId} was saved by someone else after this copy was read.");
            }

            if (RefusalOfWhatWasSent(updatedConnection, existingConnection) is { } refusal)
            {
                return refusal;
            }

            existingConnection.Name = updatedConnection.Name;
            existingConnection.AuthenticationMethodKey = updatedConnection.AuthenticationMethodKey;

            MergeOptions(existingConnection, updatedConnection.Options);
            var newFields = new NewAdditionalFieldTargets();
            if (updatedConnection.AdditionalFieldDefinitions is { } sentFields)
            {
                existingConnection.ChangeAdditionalFields(sentFields.Select(newFields.CreateField).ToList());
            }
            if (updatedConnection.WriteBackMappingDefinitions is { } sentMappings)
            {
                existingConnection.ReplaceWriteBackMappings(sentMappings.Select(newFields.CreateMapping).ToList());
            }


            if (updatedConnection.Defaults is { } defaults)
            {
                if (DefaultListThatCannotBeKept(save, defaults) is { } cannotBeKept)
                {
                    return RefusedAsParentSourcesThatCannotBeKept(cannotBeKept.Row, cannotBeKept.Violations);
                }

                if (DefaultNamingNoFieldOfTheConnection(save, defaults, newFields) is { } namingNoField)
                {
                    return RefusedAsNamingNoFieldOfTheConnection(namingNoField);
                }

                ApplyDefaults(save, defaults, newFields);
            }

            var mappingRefusals = existingConnection.WriteBackMappingRefusals();
            if (mappingRefusals.Count > 0)
            {
                return BadRequest(mappingRefusals);
            }

            if (!HasLicenseFor(
                    existingConnection,
                    fieldsSent: updatedConnection.AdditionalFieldDefinitions is not null,
                    mappingsSent: updatedConnection.WriteBackMappingDefinitions is not null))
            {
                return StatusCode(StatusCodes.Status403Forbidden, null);
            }

            var outcome = await connectionSaveService.Commit(save, updatedConnection.ConcurrencyToken, startUpdates, CancellationToken.None);
            return AnswerFor(outcome, existingConnection);
        }

        // Judged on what was sent and what is stored, before the edit touches the stored connection.
        private ActionResult? RefusalOfWhatWasSent(WorkTrackingSystemConnectionDto sent, WorkTrackingSystemConnection stored)
        {
            if (sent.Defaults is { } named && UnsupportedDefaultsIn(named, stored.WorkTrackingSystem) is { Count: > 0 } unsupported)
            {
                return RefusedAsUnsupported(unsupported);
            }

            return sent.LeavesTheOptionsOut && HoldsAnAddress(stored) ? RefusedAsLeavingTheOptionsOut() : null;
        }

        private ActionResult<WorkTrackingSystemConnectionDto> AnswerFor(ConnectionSaveOutcome outcome, WorkTrackingSystemConnection saved)
        {
            if (outcome.SecretMissing is not null)
            {
                return RefusedAsNeedingTheSecretAgain();
            }

            if (outcome.Refused)
            {
                return RefusedAsRemovingAFieldInUse(outcome.FieldsInUse);
            }

            return Ok(new WorkTrackingSystemConnectionDto(saved));
        }

        [HttpDelete]
        [RbacGuard(RbacGuardRequirement.SystemAdmin)]
        public async Task<ActionResult> DeleteWorkTrackingSystemConnectionAsync(int workTrackingSystemConnectionId)
        {
            if (!connectionReader.Exists(workTrackingSystemConnectionId))
            {
                return NotFound();
            }

            var refusal = connectionInUsePolicy.RefusalToDelete(workTrackingSystemConnectionId);
            if (refusal != null)
            {
                return Conflict(refusal);
            }

            connectionStore.Remove(workTrackingSystemConnectionId);
            await connectionStore.SaveChanges();

            return Ok();
        }

        private void MergeOptions(
            WorkTrackingSystemConnection existingConnection,
            IEnumerable<WorkTrackingSystemConnectionOptionDto> incomingOptions)
        {
            var incomingKeys = incomingOptions.Select(o => o.Key).ToHashSet();

            // Only remove non-secret options that are no longer needed (e.g. switching auth method).
            // Secret options are never removed here; they are preserved when the incoming value is empty.
            var toRemove = existingConnection.Options.Where(o => !incomingKeys.Contains(o.Key) && !o.IsSecret).ToList();
            foreach (var removed in toRemove)
            {
                existingConnection.Options.Remove(removed);
            }

            foreach (var option in incomingOptions)
            {
                var value = JiraSiteAddress.ForOption(existingConnection.WorkTrackingSystem, option.Key, option.Value);
                var existingOption = existingConnection.Options.SingleOrDefault(o => o.Key == option.Key);

                if (existingOption == null)
                {
                    existingConnection.Options.Add(new WorkTrackingSystemConnectionOption
                    {
                        Key = option.Key,
                        Value = value,
                        IsSecret = option.IsSecret,
                        IsOptional = option.IsOptional,
                    });
                    continue;
                }

                if (existingOption.IsSecret && string.IsNullOrEmpty(value))
                {
                    continue;
                }

                existingOption.Value = value;
            }
        }

        // A default must name a field this connection still has once the save is merged, or one this save adds.
        // Anything else, such as another connection's field, would leave every owner that follows the default
        // reading a field that is not there. A default left naming a field this same edit removes is kept, so
        // that the save refuses the removal and says the default still uses that field.
        private static ConnectionDefaultSetting? DefaultNamingNoFieldOfTheConnection(ConnectionSaveHandle save, ConnectionDefaultsDto defaults, NewAdditionalFieldTargets newFields)
            => ConnectionFieldDefaults.All
                .Where(fieldDefault => !NamesOnlyFieldsOfTheConnection(save, defaults, fieldDefault, newFields))
                .Select(fieldDefault => (ConnectionDefaultSetting?)fieldDefault.Setting)
                .FirstOrDefault();

        // A list names only fields that are stored: one added in this same save has no id yet, and is picked
        // for the list on the next save.
        private static bool NamesOnlyFieldsOfTheConnection(ConnectionSaveHandle save, ConnectionDefaultsDto defaults, ConnectionFieldDefault fieldDefault, NewAdditionalFieldTargets newFields)
            => HeldListOf(save, fieldDefault) is var held && defaults.ParentSourcesChoiceFor(fieldDefault.Setting, held) is not null
                ? defaults.FieldsOf(fieldDefault.Setting, held).All(field => save.Connection.HoldsStoredField(field) || save.Removes(field))
                : NamesAFieldOfTheConnection(save, defaults.FieldOf(fieldDefault.Setting), newFields);

        private static ParentSources? HeldListOf(ConnectionSaveHandle save, ConnectionFieldDefault fieldDefault)
            => fieldDefault.ParentSourcesOn?.Invoke(save.Connection);

        private static (ConnectionFieldDefault Row, IReadOnlyList<ParentSourcesViolation> Violations)? DefaultListThatCannotBeKept(ConnectionSaveHandle save, ConnectionDefaultsDto defaults)
            => ConnectionFieldDefaults.All
                .Select(fieldDefault => (Row: fieldDefault, Choice: defaults.ParentSourcesChoiceFor(fieldDefault.Setting, HeldListOf(save, fieldDefault))))
                .Where(each => each.Choice?.Outcome is { List: null })
                .Select(each => ((ConnectionFieldDefault, IReadOnlyList<ParentSourcesViolation>)?)(each.Row, each.Choice!.Outcome!.Violations))
                .FirstOrDefault();

        private static void ApplyDefaults(ConnectionSaveHandle save, ConnectionDefaultsDto defaults, NewAdditionalFieldTargets newFields)
        {
            foreach (var fieldDefault in ConnectionFieldDefaults.All.Where(fieldDefault => defaults.Sends(fieldDefault.Setting)))
            {
                if (fieldDefault.HoldParentSources is { } holdParentSources
                    && defaults.ParentSourcesChoiceFor(fieldDefault.Setting, HeldListOf(save, fieldDefault)) is { } choice)
                {
                    holdParentSources(save.Connection, choice.Outcome?.List);
                    continue;
                }

                var named = defaults.FieldOf(fieldDefault.Setting);
                var addedInThisSave = newFields.FieldNamedBy(named);
                if (defaults.BundleOf(fieldDefault.Setting) is { } bundle)
                {
                    fieldDefault.HoldBundle?.Invoke(save.Connection, bundle);
                }

                if (addedInThisSave is not null)
                {
                    save.DefaultsAddedInThisSave[fieldDefault.Setting] = addedInThisSave;
                }

                fieldDefault.PointAt(save.Connection, addedInThisSave is null ? named : null);
            }
        }

        private static bool NamesAFieldOfTheConnection(ConnectionSaveHandle save, int? named, NewAdditionalFieldTargets newFields)
            => named is not { } fieldId
                || newFields.FieldNamedBy(fieldId) is not null
                || save.Connection.HoldsStoredField(fieldId)
                || save.Removes(fieldId);

        private static List<string> UnsupportedDefaultsIn(ConnectionDefaultsDto defaults, WorkTrackingSystems tracker)
            => [
                .. defaults.Named().Where(setting => !SupportedConnectionDefaults.Honours(tracker, setting)).Select(WorkTrackingSystemConnectionDto.NameOf),
                .. defaults.NamedButNotHeld(),
            ];

        private ObjectResult RefusedAsUnsupported(List<string> unsupported)
            => this.RefusedWithCode(
                StatusCodes.Status400BadRequest,
                "connection-default-not-supported",
                title: "This connection cannot hold these defaults.",
                detail: $"Not supported for this connection by this version of Lighthouse: {string.Join(", ", unsupported)}.");

        private ObjectResult RefusedAsParentSourcesThatCannotBeKept(ConnectionFieldDefault row, IReadOnlyList<ParentSourcesViolation> violations)
        {
            var owners = row.HeldFor == DefaultHeldFor.Teams ? "Teams" : "Portfolios";
            var why = ParentSourcesOutcome.ReasonOf(violations);

            return this.RefusedWithCode(
                StatusCodes.Status400BadRequest,
                "connection-parent-sources-refused",
                title: $"The {owners}' default names parent sources that cannot be kept.",
                detail: $"{why}. Nothing was saved.");
        }

        private ObjectResult RefusedAsNamingNoFieldOfTheConnection(ConnectionDefaultSetting namingNoField)
            => this.RefusedWithCode(
                StatusCodes.Status400BadRequest,
                "connection-default-field-unknown",
                title: "A default names a field this connection does not have.",
                detail: $"Not an Additional Field of this connection: {WorkTrackingSystemConnectionDto.NameOf(namingNoField)}.");

        private static bool HoldsAnAddress(WorkTrackingSystemConnection connection)
            => AuthenticationMethodSchema.GetAddressKeys(connection.WorkTrackingSystem) is var addressKeys
                && connection.Options.Exists(option => addressKeys.Contains(option.Key));

        // Read as an empty list it would remove the stored address, which nobody asked for by not mentioning it.
        private ActionResult RefusedAsLeavingTheOptionsOut()
        {
            ModelState.AddModelError("options", "This save leaves out the options, which hold the connection's address. Send them as they were read.");
            return ValidationProblem(ModelState);
        }

        private ObjectResult RefusedAsNeedingTheSecretAgain()
            => this.RefusedWithCode(
                StatusCodes.Status400BadRequest,
                "secret-required-for-address-change",
                title: "The address of this connection changed.",
                detail: "Enter the secret again to save this connection.");

        private ObjectResult RefusedAsRemovingAFieldInUse(IReadOnlyList<AdditionalFieldInUse> fieldsInUse)
            => this.RefusedWithCode(
                StatusCodes.Status409Conflict,
                "additional-field-in-use",
                title: "An Additional Field this save removes is still in use.",
                detail: AdditionalFieldInUse.Refusal(fieldsInUse));

        // A save that sends no fields or mappings changes none, so a connection holding more than the plan allows can
        // still be renamed.
        private bool HasLicenseFor(WorkTrackingSystemConnection connection, bool fieldsSent, bool mappingsSent)
            => (!fieldsSent || connection.AdditionalFieldDefinitions.SupportsAdditionalFields(licenseService))
                && (!mappingsSent || connection.WriteBackMappingDefinitions.SupportsWriteBackMappings(licenseService));
    }
}
