using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping
{
    /// <param name="Types">The types the unit stops reading once the copy is done.</param>
    public sealed record UnitStoppingReading(UnitId Unit, string Name, IReadOnlyList<string> Types);
}
