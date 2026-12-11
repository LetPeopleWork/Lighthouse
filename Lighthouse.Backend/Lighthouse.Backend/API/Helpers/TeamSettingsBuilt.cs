using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.API.Helpers
{
    /// <summary>The values a Team's settings checks built, handed on so the Team takes them without building them twice.</summary>
    public sealed record TeamSettingsBuilt(StalenessThresholds Staleness, StateMappings StateMappings);
}
