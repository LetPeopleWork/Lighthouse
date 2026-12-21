using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Contracts
{
    /// <summary>A held level and the names of the connections that map it; none means no connection reads items for it yet.</summary>
    public sealed record LevelMappedOn(LevelId Level, IReadOnlyList<string> ConnectionNames);
}
