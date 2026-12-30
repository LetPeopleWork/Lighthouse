using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    /// <summary>The connection as it is stored now, or why it is not: never both, and never neither.</summary>
    public sealed record ConnectionPayload
    {
        private ConnectionPayload(ConnectionKey? connection, ConnectionRefusal? refusal)
        {
            Connection = connection;
            Refusal = refusal;
        }

        public ConnectionKey? Connection { get; }

        public ConnectionRefusal? Refusal { get; }

        public static ConnectionPayload Stored(int connectionId) => new(new ConnectionKey(connectionId), null);

        public static ConnectionPayload Refused(ConnectionRefusal refusal) => new(null, refusal);
    }
}
