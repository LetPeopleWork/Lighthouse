using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.OAuth;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.Encryption;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Application
{
    /// <summary>Every stored connection, with how its sign-in stands and which of its secrets can still be read.</summary>
    public sealed class ConnectionList(IConnectionReader connections, IOAuthCredentialReader signIns, ICryptoService cryptoService)
    {
        public IReadOnlyList<ListedConnection> All() => Of(connections.All());

        /// <summary>The same for connections that were read already, one for each and in their order.</summary>
        public IReadOnlyList<ListedConnection> Of(IReadOnlyList<WorkTrackingSystemConnection> stored)
        {
            var signInByConnection = signIns.AllByConnection();

            return [.. stored.Select(connection => Listed(connection, signInByConnection.GetValueOrDefault(connection.Id)))];
        }

        private ListedConnection Listed(WorkTrackingSystemConnection connection, OAuthCredential? signIn)
            => new(
                connection.Id,
                connection.Name,
                connection.WorkTrackingSystem,
                connection.AuthenticationMethodKey,
                connection.ConcurrencyToken,
                ConnectionSignInState.Of(connection, signIn),
                [.. connection.Options.Select(Listed)]);

        // Whether a secret can still be read depends on the keys held right now, so it is asked each time and stored nowhere.
        private ListedConnectionOption Listed(WorkTrackingSystemConnectionOption option)
            => ListedConnectionOption.Of(option, option.IsSecret ? cryptoService.Read(option.Value).State : null);
    }
}
