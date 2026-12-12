using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping
{
    public abstract record ResolveOutcome
    {
        private ResolveOutcome()
        {
        }

        public sealed record MappedSubset(IReadOnlyList<string> Types, ConnectionMapping Mapping) : ResolveOutcome;

        public sealed record TypeNotMapped(string Type, LevelId Level, int ConnectionId) : ResolveOutcome;
    }
}
