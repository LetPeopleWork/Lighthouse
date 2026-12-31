namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    /// <summary>All mappings as they are stored now with their version, or why nothing was stored.</summary>
    public sealed record WriteBackMappingsPayload
    {
        private WriteBackMappingsPayload(IReadOnlyList<WriteBackMapping>? mappings, Guid? version, ConnectionRefusal? refusal)
        {
            Mappings = mappings;
            Version = version;
            Refusal = refusal;
        }

        public IReadOnlyList<WriteBackMapping>? Mappings { get; }

        public Guid? Version { get; }

        public ConnectionRefusal? Refusal { get; }

        public static WriteBackMappingsPayload Stored(IReadOnlyList<WriteBackMapping> mappings, Guid version) => new(mappings, version, null);

        public static WriteBackMappingsPayload Refused(ConnectionRefusal refusal) => new(null, null, refusal);
    }
}
