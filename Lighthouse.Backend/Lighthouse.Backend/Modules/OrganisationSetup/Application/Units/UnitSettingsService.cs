using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Services.Interfaces.Update;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Units
{
    /// <summary>Saves the settings of an existing unit and asks for its data to be fetched again.</summary>
    public sealed class UnitSettingsService(
        IRepository<Team> teamRepository,
        IPortfolioRepository portfolioRepository,
        ITeamUpdater teamUpdater,
        IPortfolioUpdater portfolioUpdater) : IUnitSettings
    {
        public Task<UnitSaveOutcome> SaveTeam(int teamId, Action<Team> applyRequestedSettings, CancellationToken cancellationToken)
            => Saved(teamRepository, UnitId.ForTeam(teamId), applyRequestedSettings);

        public Task<UnitSaveOutcome> SavePortfolio(int portfolioId, Action<Portfolio> applyRequestedSettings, CancellationToken cancellationToken)
            => Saved(portfolioRepository, UnitId.ForPortfolio(portfolioId), applyRequestedSettings);

        public Task<RefreshRequest> RequestRefresh(UnitId unit, CancellationToken cancellationToken)
        {
            if (unit.IsTeam)
            {
                return RefreshTeam(unit, cancellationToken);
            }

            if (unit.IsPortfolio)
            {
                return RefreshPortfolio(unit, cancellationToken);
            }

            return Task.FromResult<RefreshRequest>(new RefreshRequest.UnitToRefreshNotFound(unit));
        }

        private static async Task<UnitSaveOutcome> Saved<TUnit>(IRepository<TUnit> units, UnitId unit, Action<TUnit> applyRequestedSettings)
            where TUnit : WorkTrackingSystemOptionsOwner
        {
            var stored = units.GetById(unit.Number);
            if (stored == null)
            {
                return new UnitSaveOutcome.UnitToSaveNotFound(unit);
            }

            applyRequestedSettings(stored);

            units.Update(stored);
            await units.Save();

            return new UnitSaveOutcome.UnitSaved(unit);
        }

        // The forecasts of every Portfolio the Team works for were confirmed against its old data, so they are
        // forgotten before the new fetch is queued.
        private async Task<RefreshRequest> RefreshTeam(UnitId unit, CancellationToken cancellationToken)
        {
            var team = teamRepository.GetById(unit.Number);
            if (team == null)
            {
                return new RefreshRequest.UnitToRefreshNotFound(unit);
            }

            await portfolioRepository.ForgetForecastInputs(portfolioRepository.GetPortfolioIdsForTeam(team.Id), cancellationToken);
            teamUpdater.TriggerUpdate(team.Id);

            return new RefreshRequest.RefreshQueued(unit);
        }

        private async Task<RefreshRequest> RefreshPortfolio(UnitId unit, CancellationToken cancellationToken)
        {
            await portfolioRepository.ForgetForecastInputs([unit.Number], cancellationToken);
            portfolioUpdater.TriggerUpdate(unit.Number);

            return new RefreshRequest.RefreshQueued(unit);
        }
    }
}
