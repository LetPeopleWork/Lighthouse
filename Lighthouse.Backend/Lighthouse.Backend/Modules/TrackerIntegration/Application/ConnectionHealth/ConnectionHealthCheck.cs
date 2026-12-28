using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.ConnectionHealth;
using Lighthouse.Backend.Models.Validation;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Application.ConnectionHealth
{
    public sealed class ConnectionHealthCheck(
        IConnectionReader connections,
        ConnectionHealthVerdictRepository verdictRepository,
        IWorkTrackingConnectorFactory connectorFactory,
        ICryptoService cryptoService,
        ILighthouseClock clock,
        IConnectionHealthQuery healthQuery)
        : IConnectionHealthCheck
    {
        /// <summary>
        /// The one code that means "the credential was refused". Every other code a connector can answer
        /// with - including the ones about permissions or a bad URL - reads as unreachable, because
        /// naming the credential wrongly costs an administrator an afternoon reissuing one that worked.
        /// </summary>
        private const string RejectedCredentialCode = "authentication_failed";

        private const string UnreadableSecretCode = "secret_cannot_be_read";

        public async Task<ConnectionHealthDto?> TestConnectionAsync(int connectionId)
        {
            var connection = connections.Find(connectionId);
            if (connection == null)
            {
                return null;
            }

            await RecordAsync(connection, await ClassifyAsync(connection));

            return healthQuery.HealthOf(connection);
        }

        public async Task RecordRefreshSucceededAsync(WorkTrackingSystemConnection connection)
        {
            ArgumentNullException.ThrowIfNull(connection);

            await RecordAsync(connection, ConnectionValidationResult.Success());
        }

        public async Task RecordRefreshFailedAsync(WorkTrackingSystemConnection connection)
        {
            ArgumentNullException.ThrowIfNull(connection);

            await RecordAsync(connection, await ClassifyAsync(connection));
        }

        /// <summary>
        /// Everything one connection's check touches, on the context this instance was resolved with.
        /// Nothing is read before the claim is won: a connection somebody else is already asking about
        /// costs this pass a single conditional update and no reading at all.
        /// </summary>
        public async Task ClaimAndCheckAsync(int connectionId, DateTime cutoff, DateTime now, CancellationToken cancellationToken)
        {
            if (!await verdictRepository.TryClaimForProbeAsync(connectionId, cutoff, now, cancellationToken))
            {
                return;
            }

            var connection = connections.Find(connectionId);

            if (connection != null)
            {
                await RecordAsync(connection, await ClassifyAsync(connection));
            }
        }

        /// <summary>
        /// Why this connection is not working, asked of the connection itself. The refresh that failed
        /// arrives here carrying nothing but an exception, so the only thing that can tell a refused
        /// credential from a tracker that was down is the classifier the connectors already ship.
        /// </summary>
        private async Task<ConnectionValidationResult> ClassifyAsync(WorkTrackingSystemConnection connection)
        {
            // A secret this instance can no longer decrypt must never be handed to the tracker. The tracker
            // would refuse it exactly as it refuses an expired one, and an administrator reading that goes
            // off to reissue a credential that was intact. The answer is here, before anything leaves the
            // machine, and it is the same question the connection screen asks.
            var lostField = ConnectionSecrets.FieldsThatCannotBeRead(connection, cryptoService).FirstOrDefault();
            if (lostField != null)
            {
                return ConnectionValidationResult.Failure(
                    UnreadableSecretCode,
                    $"The stored {lostField} on '{connection.Name}' cannot be read with the current encryption key. "
                    + "Enter it again to store it under the key this instance uses now.",
                    fieldName: lostField);
            }

            return await connectorFactory
                .GetWorkTrackingConnector(connection.WorkTrackingSystem)
                .ValidateConnection(connection);
        }

        /// <summary>
        /// The verdict replaces whatever was recorded before rather than joining it. The question the
        /// popover asks is "how is this connection now", so a second row would only ever be the answer
        /// to a question nobody asked.
        /// </summary>
        private async Task RecordAsync(WorkTrackingSystemConnection connection, ConnectionValidationResult result)
        {
            var verdict = VerdictFor(connection.Id);

            if (verdict == null)
            {
                verdict = new ConnectionHealthVerdict { WorkTrackingSystemConnectionId = connection.Id };
                verdictRepository.Add(verdict);
            }

            // An existing verdict was just read through the same context, so writing to it is enough to
            // have it saved - calling Update as well reads as though it were doing something.
            verdict.State = StateFor(result);
            verdict.Code = result.Code;
            verdict.Message = result.Message;
            verdict.ObservedAt = clock.Now.UtcDateTime;

            await verdictRepository.Save();
        }

        private static ConnectionHealthState StateFor(ConnectionValidationResult result)
        {
            if (result.IsValid)
            {
                return ConnectionHealthState.Healthy;
            }

            return result.Code is RejectedCredentialCode or UnreadableSecretCode
                ? ConnectionHealthState.AuthenticationFailed
                : ConnectionHealthState.Unreachable;
        }

        private ConnectionHealthVerdict? VerdictFor(int connectionId)
            => verdictRepository.VerdictOf(connectionId);
    }
}
