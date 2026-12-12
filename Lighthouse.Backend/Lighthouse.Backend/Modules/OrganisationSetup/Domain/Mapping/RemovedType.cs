using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping
{
    /// <param name="Type">The type in the spelling the target level held it.</param>
    public sealed record RemovedType(LevelId Level, string Type);
}
