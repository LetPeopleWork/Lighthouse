using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping
{
    /// <param name="Level">The stored level key, such as Team or Portfolio.</param>
    /// <param name="Types">The item types as the caller wrote them; an empty list is a valid choice.</param>
    public sealed record LevelTypes(LevelId Level, IReadOnlyList<string> Types);
}
