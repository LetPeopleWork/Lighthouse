namespace Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping
{
    /// <summary>The name of an item type as a person wrote it, without the blanks around it; never empty.</summary>
    public sealed record ItemTypeName
    {
        private ItemTypeName(string value)
        {
            Value = value;
        }

        public string Value { get; }

        public static ItemTypeNameOutcome From(string? raw)
            => string.IsNullOrWhiteSpace(raw)
                ? new ItemTypeNameOutcome.Missing()
                : new ItemTypeNameOutcome.Named(new ItemTypeName(raw.Trim()));

        public override string ToString() => Value;
    }
}
