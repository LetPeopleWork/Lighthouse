using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    /// <param name="Types">An empty list is a valid choice.</param>
    public sealed record StartingTypesInput(int Level, IReadOnlyList<string> Types)
    {
        internal LevelTypes Entered() => new(LevelId.FromNumber(Level), Types);
    }
}
