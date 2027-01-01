namespace Lighthouse.Backend.Modules.OrganisationSetup.Contracts
{
    /// <summary>How many units of one level are stored on one connection.</summary>
    public sealed record ConnectionUnitCount(int ConnectionId, int Level, int UnitCount);
}
