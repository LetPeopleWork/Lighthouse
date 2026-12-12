using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;

namespace Lighthouse.Backend.Tests.Acceptance.OneStructure
{
    /// <summary>
    /// What Organisation set-up announced and what a refresh published, in the order it did, with the updates the
    /// queue took in between when the queue is told to note them here.
    /// </summary>
    internal sealed class UnitEventsSeen :
        IDomainEventHandler<UnitCreated>,
        IDomainEventHandler<UnitDeleted>,
        IDomainEventHandler<TeamDataRefreshed>,
        IDomainEventHandler<PortfolioFeaturesRefreshed>,
        IDomainEventHandler<PortfolioForecastsUpdated>
    {
        private readonly List<string> announcements = [];

        private readonly Dictionary<int, Action> askAgainWhileTheTeamRefreshes = [];

        private readonly Lock guard = new();

        public IReadOnlyList<string> Announcements
        {
            get
            {
                lock (guard)
                {
                    return [.. announcements];
                }
            }
        }

        public void Forget()
        {
            lock (guard)
            {
                announcements.Clear();
            }
        }

        /// <summary>The first time the Team's refreshed data is published, while its refresh still runs, asks for it again.</summary>
        public void WhileTheTeamRefreshes(int teamId, Action askAgain)
        {
            lock (guard)
            {
                askAgainWhileTheTeamRefreshes[teamId] = askAgain;
            }
        }

        public void QueueTook(string update) => Note($"queued {update}");

        public Task HandleAsync(UnitCreated domainEvent, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(domainEvent);
            Note($"created {domainEvent.Unit}");
            return Task.CompletedTask;
        }

        public Task HandleAsync(UnitDeleted domainEvent, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(domainEvent);
            ArgumentNullException.ThrowIfNull(domainEvent.UnitsThatReferencedIt);
            var referredBy = domainEvent.UnitsThatReferencedIt.OrderBy(unit => unit.Level.Id).ThenBy(unit => unit.Number);
            Note($"deleted {domainEvent.Unit} referred to by [{string.Join(", ", referredBy)}]");
            return Task.CompletedTask;
        }

        public Task HandleAsync(TeamDataRefreshed domainEvent, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(domainEvent);
            Note($"Team {domainEvent.TeamId} data refreshed");

            Action? askAgain;
            lock (guard)
            {
                askAgainWhileTheTeamRefreshes.Remove(domainEvent.TeamId, out askAgain);
            }

            askAgain?.Invoke();
            return Task.CompletedTask;
        }

        public Task HandleAsync(PortfolioFeaturesRefreshed domainEvent, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(domainEvent);
            Note($"Portfolio {domainEvent.PortfolioId} Features refreshed");
            return Task.CompletedTask;
        }

        public Task HandleAsync(PortfolioForecastsUpdated domainEvent, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(domainEvent);
            Note($"Portfolio {domainEvent.PortfolioId} forecasts updated");
            return Task.CompletedTask;
        }

        private void Note(string announcement)
        {
            lock (guard)
            {
                announcements.Add(announcement);
            }
        }
    }
}
