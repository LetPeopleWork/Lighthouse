using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.API.Helpers
{
    /// <summary>The values a Portfolio's settings checks built, handed on so the Portfolio takes them without building them twice.</summary>
    public sealed record PortfolioSettingsBuilt(StalenessThresholds Staleness, StateMappings StateMappings);
}
