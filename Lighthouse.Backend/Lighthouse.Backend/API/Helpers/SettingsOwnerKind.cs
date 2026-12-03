using Lighthouse.Backend.Modules.OrganisationSetup.Domain;

namespace Lighthouse.Backend.API.Helpers
{
    /// <summary>How a refusal names the kind of owner whose setting it refuses.</summary>
    public sealed record SettingsOwnerKind(string Code)
    {
        public static readonly SettingsOwnerKind Team = new("team");

        public static readonly SettingsOwnerKind Portfolio = new("portfolio");

        public string NounIn(OwnerTerms terms) => this == Team ? terms.Team : terms.Portfolio;
    }
}
