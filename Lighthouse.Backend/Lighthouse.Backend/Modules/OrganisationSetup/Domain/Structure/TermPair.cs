namespace Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure
{
    public sealed record TermPair(string Singular, string Plural)
    {
        /// <summary>The same two words without the spaces around them.</summary>
        public TermPair Trimmed() => new(Singular.Trim(), Plural.Trim());
    }
}
