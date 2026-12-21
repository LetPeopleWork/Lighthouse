using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping
{
    /// <param name="Level">A held level the tracker fills.</param>
    /// <param name="Types">The types a new connection of the tracker starts with there, possibly none.</param>
    public sealed record ProposedLevel(LevelId Level, IReadOnlyList<string> Types);
}
