using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Units
{
    /// <summary>
    /// Reads and changes the settings of a unit that already exists and asks for its data to be fetched again. The caller
    /// hands in how its request changes the stored unit; creating a unit goes through <see cref="IUnitLifecycle"/>.
    /// </summary>
    public interface IUnitSettings
    {
        Task<UnitSaveOutcome> SaveTeam(int teamId, Action<Team> applyRequestedSettings, CancellationToken cancellationToken);

        Task<UnitSaveOutcome> SavePortfolio(int portfolioId, Action<Portfolio> applyRequestedSettings, CancellationToken cancellationToken);

        Task<RefreshRequest> RequestRefresh(UnitId unit, CancellationToken cancellationToken);

        /// <summary>Asks for every unit of every level, the leaf units first and then one level up at a time, because a level reads what the level below it fetched.</summary>
        Task RequestRefreshOfEveryUnit(CancellationToken cancellationToken);

        Task<TeamSettingsView> ReadTeamSettings(int teamId, CancellationToken cancellationToken);

        Task<PortfolioSettingsView> ReadPortfolioSettings(int portfolioId, CancellationToken cancellationToken);
    }
}
