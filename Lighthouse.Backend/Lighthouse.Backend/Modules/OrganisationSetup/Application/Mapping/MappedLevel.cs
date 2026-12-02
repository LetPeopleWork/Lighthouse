namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping
{
    /// <param name="Level">The stored level key, such as Team or Portfolio.</param>
    /// <param name="UnitCount">How many units of this level are on the connection and could read a type mapped here.</param>
    /// <param name="Types">The types in the order and spelling the level lists them.</param>
    public sealed record MappedLevel(string Level, int UnitCount, IReadOnlyList<MappedType> Types);
}
