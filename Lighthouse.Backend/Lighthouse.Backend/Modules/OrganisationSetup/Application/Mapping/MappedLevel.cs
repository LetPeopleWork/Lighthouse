using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping
{
    /// <param name="UnitCount">How many units of this level are on the connection and could read a type mapped here.</param>
    /// <param name="Types">The types in the order and spelling the level lists them.</param>
    public sealed record MappedLevel(LevelId Level, int UnitCount, IReadOnlyList<MappedType> Types);
}
