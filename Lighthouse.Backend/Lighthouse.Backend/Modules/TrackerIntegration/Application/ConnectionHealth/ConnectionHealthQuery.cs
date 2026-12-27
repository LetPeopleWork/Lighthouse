using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.ConnectionHealth;
using Lighthouse.Backend.Models.OAuth;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Services.Implementation.Repositories;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Application.ConnectionHealth
{
    public sealed class ConnectionHealthQuery(
        IConnectionReader connections,
        ConnectionHealthVerdictRepository verdictRepository,
        IOAuthCredentialReader credentialReader)
        : IConnectionHealthQuery
    {
        public Task<IReadOnlyList<ConnectionHealthDto>> GetHealthAsync()
        {
            var verdicts = verdictRepository.GetAll().ToDictionary(verdict => verdict.WorkTrackingSystemConnectionId);

            // One row per connection, because the schema says so: OAuthCredentials carries a unique index
            // on the connection id. Grouping defensively here would turn a corrupt table into a plausible
            // answer instead of a failure somebody looks at.
            var credentials = credentialReader.AllByConnection();

            IReadOnlyList<ConnectionHealthDto> health =
            [
                .. connections.All().Select(connection => Describe(
                    connection,
                    verdicts.GetValueOrDefault(connection.Id),
                    credentials.GetValueOrDefault(connection.Id))),
            ];

            return Task.FromResult(health);
        }

        public ConnectionHealthDto HealthOf(WorkTrackingSystemConnection connection)
            => Describe(connection, VerdictFor(connection.Id), CredentialFor(connection.Id));

        private ConnectionHealthVerdict? VerdictFor(int connectionId)
            => verdictRepository.VerdictOf(connectionId);

        private OAuthCredential? CredentialFor(int connectionId)
            => credentialReader.FindForConnection(connectionId);

        /// <summary>
        /// A broken or missing OAuth grant is folded in rather than replacing the verdict, so the wording an
        /// administrator already knows survives the icon that carried it. A recorded rejection still wins:
        /// a live 401 is the tracker speaking later than a credential row that still believes it is valid.
        /// </summary>
        private static ConnectionHealthDto Describe(
            WorkTrackingSystemConnection connection,
            ConnectionHealthVerdict? verdict,
            OAuthCredential? credential)
        {
            if (verdict?.State != ConnectionHealthState.AuthenticationFailed
                && LacksAWorkingSignIn(connection, credential))
            {
                return new ConnectionHealthDto(
                    connection.Id,
                    connection.Name,
                    connection.WorkTrackingSystem.ToString(),
                    nameof(ConnectionHealthState.AuthenticationFailed),
                    $"The authorisation for '{connection.Name}' is no longer valid. Reconnect it to restore access.",
                    credential?.UpdatedAt.UtcDateTime);
            }

            return new ConnectionHealthDto(
                connection.Id,
                connection.Name,
                connection.WorkTrackingSystem.ToString(),
                (verdict?.State ?? ConnectionHealthState.Unknown).ToString(),
                verdict?.Message,
                verdict?.ObservedAt);
        }

        private static bool LacksAWorkingSignIn(WorkTrackingSystemConnection connection, OAuthCredential? credential)
            => credential is null
                ? AuthenticationMethodSchema.SignsInAtTheTracker(connection)
                : credential.Status != OAuthCredentialStatus.Valid;
    }
}
