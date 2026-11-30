namespace Lighthouse.Backend.Modules.OrganisationSetup.Contracts
{
    /// <summary>How old the data of a unit may get, in minutes.</summary>
    public interface IDataFreshnessPolicy
    {
        Task<int> For(UnitId unit, CancellationToken cancellationToken);
    }
}
