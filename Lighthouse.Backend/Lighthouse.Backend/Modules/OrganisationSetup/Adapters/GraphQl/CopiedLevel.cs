using Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    /// <summary>The item types one level lists once a mapping is copied.</summary>
    public sealed record CopiedLevel(int Level, int UnitCount, IReadOnlyList<MappedType> Types);
}
