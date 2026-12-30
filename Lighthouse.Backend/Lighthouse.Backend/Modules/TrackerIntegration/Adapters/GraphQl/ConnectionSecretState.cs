using Lighthouse.Backend.Models.Encryption;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.GraphQl
{
    /// <summary>What a caller can do about a secret: nothing while it is stored, enter it again once it cannot be read any more.</summary>
    public enum ConnectionSecretState
    {
        Stored,
        Unreadable,
    }

    internal static class ConnectionSecretStateNames
    {
#pragma warning disable CS8524 // Every named state has an arm, so a new one stops the build; an int cast outside the enum is no state.
        public static ConnectionSecretState ToSchema(this SecretState state) => state switch
        {
            SecretState.Envelope or SecretState.LegacyCbc or SecretState.LegacyPlaintext => ConnectionSecretState.Stored,
            SecretState.Unreadable => ConnectionSecretState.Unreadable,
        };
#pragma warning restore CS8524
    }
}
