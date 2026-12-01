namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure
{
    /// <summary>A unit that reads no item types. Level is the stored level key, Team or Portfolio.</summary>
    public sealed record UnitReadingNoTypes(string Level, int Id, string Name, int ConnectionId);
}
