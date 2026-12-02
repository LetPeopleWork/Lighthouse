using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Units
{
    /// <summary>Reads and saves the settings of an existing unit and asks for its data to be fetched again.</summary>
    public sealed class UnitSettingsService(
        IUnitReader unitReader,
        IUnitStore unitStore,
        IUnitRefresh unitRefresh,
        IUnitItemTypes unitItemTypes,
        IDomainEventDispatcher domainEventDispatcher,
        IConnectionMappingStore mappingStore) : IUnitSettings
    {
        public Task<UnitSaveOutcome> SaveTeam(int teamId, Action<Team> applyRequestedSettings, CancellationToken cancellationToken)
            => Saved(unitReader.FindTeam(teamId), unitStore.Update, UnitId.ForTeam(teamId), applyRequestedSettings, cancellationToken);

        public Task<UnitSaveOutcome> SavePortfolio(int portfolioId, Action<Portfolio> applyRequestedSettings, CancellationToken cancellationToken)
            => Saved(unitReader.FindPortfolio(portfolioId), unitStore.Update, UnitId.ForPortfolio(portfolioId), applyRequestedSettings, cancellationToken);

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
            TeamSettingsView view = unitReader.FindTeam(teamId) is { } team
                ? new TeamSettingsView.Found(team)
                : new TeamSettingsView.TeamNotFound(teamId);

            return Task.FromResult(view);
        }

        public Task<PortfolioSettingsView> ReadPortfolioSettings(int portfolioId, CancellationToken cancellationToken)
        {
            PortfolioSettingsView view = unitReader.FindPortfolio(portfolioId) is { } portfolio
                ? new PortfolioSettingsView.Found(portfolio)
                : new PortfolioSettingsView.PortfolioNotFound(portfolioId);

            return Task.FromResult(view);
        }

        private async Task<UnitSaveOutcome> Saved<TUnit>(TUnit? stored, Action<TUnit> update, UnitId unit, Action<TUnit> applyRequestedSettings, CancellationToken cancellationToken)
            where TUnit : WorkTrackingSystemOptionsOwner
        {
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

            update(stored);

            // A mapping edit that changed the level row this save read its types from refuses the save: the unit
            // would otherwise keep a type its level no longer lists.
            var saved = await mappingStore.InOneTransaction(async _ =>
            {
                await unitStore.SaveChanges();
                return true;
            }, cancellationToken);

            return saved ? new UnitSaveOutcome.UnitSaved(unit) : new UnitSaveOutcome.ChangedMeanwhile();
        }

        // The request is published before the fetch is queued: the reactions run, awaited, one after the other, so a
        // forecast confirmed against the old data is forgotten before the new fetch can start.
        private async Task<RefreshRequest> RefreshTeam(UnitId unit, CancellationToken cancellationToken)
        {
            var team = unitReader.FindTeam(unit.Number);
            if (team == null)
            {
                return new RefreshRequest.UnitToRefreshNotFound(unit);
            }

            if (team.NeedsItemTypes)
            {
                return new RefreshRequest.UnitNeedsItemTypes(unit);
            }

            await domainEventDispatcher.PublishAsync(new UnitRefreshRequested(unit), cancellationToken);
            unitRefresh.TriggerUpdate(unit);

            return new RefreshRequest.RefreshQueued(unit);
        }

        private async Task<RefreshRequest> RefreshPortfolio(UnitId unit, CancellationToken cancellationToken)
        {
            if (unitReader.FindPortfolio(unit.Number) is { NeedsItemTypes: true })
            {
                return new RefreshRequest.UnitNeedsItemTypes(unit);
            }

            await domainEventDispatcher.PublishAsync(new UnitRefreshRequested(unit), cancellationToken);
            unitRefresh.TriggerUpdate(unit);

            return new RefreshRequest.RefreshQueued(unit);
        }
    }
}
