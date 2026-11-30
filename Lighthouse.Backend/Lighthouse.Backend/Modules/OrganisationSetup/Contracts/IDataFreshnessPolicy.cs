using Lighthouse.Backend.Models;
namespace Lighthouse.Backend.Modules.OrganisationSetup.Contracts
{
    /// <summary>How old the data of a unit may get, and when the scheduler has to look at it again.</summary>
    public interface IDataFreshnessPolicy
    {
        /// <returns>The oldest the unit's data may get, in minutes.</returns>
        Task<int> For(UnitId unit, CancellationToken cancellationToken);

        /// <returns>Whether data this many minutes old must be refreshed now to stay younger than the unit's value.</returns>
        Task<bool> IsDue(UnitId unit, int ageMinutes, CancellationToken cancellationToken);

        /// <returns>The shortest check period over the levels, which no unit's data may outgrow between two checks.</returns>
        Task<TimeSpan> UntilTheNextCheck(CancellationToken cancellationToken);
    }
}
