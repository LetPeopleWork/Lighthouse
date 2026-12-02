namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping
{
    /// <param name="Version">An opaque value a write sends back, so it is refused when the mapping moved since this read.</param>
    /// <param name="Levels">The levels the structure holds, the level where the work is done first.</param>
    public sealed record ConnectionMappingDetail(int ConnectionId, bool UsesItemTypes, string Version, IReadOnlyList<MappedLevel> Levels);
}
