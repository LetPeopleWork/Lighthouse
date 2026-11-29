using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Services.Interfaces.Update;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Units
{
    /// <summary>Reads and saves the settings of an existing unit and asks for its data to be fetched again.</summary>
    public sealed class UnitSettingsService(
        IRepository<Team> teamRepository,
        IPortfolioRepository portfolioRepository,
        ITeamUpdater teamUpdater,
        IPortfolioUpdater portfolioUpdater,
        IUnitItemTypes unitItemTypes,
        IForecastInputFingerprintStore fingerprintStore) : IUnitSettings
    {
        public Task<UnitSaveOutcome> SaveTeam(int teamId, Action<Team> applyRequestedSettings, CancellationToken cancellationToken)
            => Saved(teamRepository, UnitId.ForTeam(teamId), applyRequestedSettings, cancellationToken);

        public Task<UnitSaveOutcome> SavePortfolio(int portfolioId, Action<Portfolio> applyRequestedSettings, CancellationToken cancellationToken)
            => Saved(portfolioRepository, UnitId.ForPortfolio(portfolioId), applyRequestedSettings, cancellationToken);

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

        public Task<TeamSettingsView> ReadTeamSettings(int teamId, CancellationToken cancellationToken)
        {
            TeamSettingsView view = teamRepository.GetById(teamId) is { } team
                ? new TeamSettingsView.Found(team)
                : new TeamSettingsView.TeamNotFound(teamId);

            return Task.FromResult(view);
        }

        public Task<PortfolioSettingsView> ReadPortfolioSettings(int portfolioId, CancellationToken cancellationToken)
        {
            PortfolioSettingsView view = portfolioRepository.GetById(portfolioId) is { } portfolio
                ? new PortfolioSettingsView.Found(portfolio)
                : new PortfolioSettingsView.PortfolioNotFound(portfolioId);

            return Task.FromResult(view);
        }

        private async Task<UnitSaveOutcome> Saved<TUnit>(IRepository<TUnit> units, UnitId unit, Action<TUnit> applyRequestedSettings, CancellationToken cancellationToken)
            where TUnit : WorkTrackingSystemOptionsOwner
        {
            var stored = units.GetById(unit.Number);
            if (stored == null)
            {
                return new UnitSaveOutcome.UnitToSaveNotFound(unit);
            }

            applyRequestedSettings(stored);

            // Refused before anything is saved: the request's changes stay on this unit of work, which is dropped.
            if (await unitItemTypes.NarrowToItsLevel(stored, cancellationToken) is { } refused)
            {
                return refused;
            }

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

            if (team.NeedsItemTypes)
            {
                return new RefreshRequest.UnitNeedsItemTypes(unit);
            }

            await fingerprintStore.Invalidate([.. portfolioRepository.GetPortfolioIdsForTeam(team.Id).Select(UnitId.ForPortfolio)], cancellationToken);
            teamUpdater.TriggerUpdate(team.Id);

            return new RefreshRequest.RefreshQueued(unit);
        }

        private async Task<RefreshRequest> RefreshPortfolio(UnitId unit, CancellationToken cancellationToken)
        {
            if (portfolioRepository.GetById(unit.Number) is { NeedsItemTypes: true })
            {
                return new RefreshRequest.UnitNeedsItemTypes(unit);
            }

            await fingerprintStore.Invalidate([unit], cancellationToken);
            portfolioUpdater.TriggerUpdate(unit.Number);

            return new RefreshRequest.RefreshQueued(unit);
        }
    }
}
