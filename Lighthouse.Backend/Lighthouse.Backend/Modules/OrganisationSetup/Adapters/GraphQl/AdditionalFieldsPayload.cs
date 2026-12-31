namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    /// <summary>The fields as they are stored now with their version, or why nothing was stored.</summary>
    public sealed record AdditionalFieldsPayload
    {
        private AdditionalFieldsPayload(IReadOnlyList<AdditionalField>? fields, Guid? version, ConnectionRefusal? refusal)
        {
            Fields = fields;
            Version = version;
            Refusal = refusal;
        }

        public IReadOnlyList<AdditionalField>? Fields { get; }

        public Guid? Version { get; }

        public ConnectionRefusal? Refusal { get; }

        public static AdditionalFieldsPayload Stored(IReadOnlyList<AdditionalField> fields, Guid version) => new(fields, version, null);

        public static AdditionalFieldsPayload Refused(ConnectionRefusal refusal) => new(null, null, refusal);
    }
}
