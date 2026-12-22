using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;
using Lighthouse.Backend.Modules.WorkItems.Domain;
using Lighthouse.Backend.Platform.DomainEvents;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections
{
    /// <summary>
    /// Watches what the Teams and Portfolios on a connection ask the tracker for across a change of the connection,
    /// and names the ones whose fetch the change moved, so only those download everything again.
    /// </summary>
    internal sealed class FetchShapeWatch(IUnitReader unitReader)
    {
        // What the units fetch is worked out before the caller edits the connection, and again once the edit is
        // stored, so the one connection of the change answers for both.
        public FetchShapes Before(WorkTrackingSystemConnection connection)
        {
            var teams = TeamsOn(connection);
            var portfolios = PortfoliosOn(connection);
            return new FetchShapes(
                WhatEachFetches(teams),
                WhatEachFetches(portfolios),
                WhatEachReadsItsParentFrom(teams),
                WhatEachReadsItsParentFrom(portfolios));
        }

        public OwnersMoved MovedSince(FetchShapes before, WorkTrackingSystemConnection connection)
        {
            var teams = TeamsOn(connection);
            var portfolios = PortfoliosOn(connection);
            return new(
                OwnersWhoseFetchMoved.Between(before.TeamFetches, WhatEachFetches(teams)),
                OwnersWhoseFetchMoved.Between(before.PortfolioFetches, WhatEachFetches(portfolios)),
                new ParentSourcesMoved(
                    OwnersWhoseFetchMoved.Between(before.TeamParentSources, WhatEachReadsItsParentFrom(teams)).Count,
                    OwnersWhoseFetchMoved.Between(before.PortfolioParentSources, WhatEachReadsItsParentFrom(portfolios)).Count));
        }

        // Kept synchronous so the architecture test sees this type build the event: in a Release build an
        // async method's body moves into a struct that the test cannot attribute to its owner.
        public static ConnectionFetchShapeChanged? ChangeFor(int connectionId, OwnersMoved moved)
            => moved.TeamFetches.Count == 0 && moved.PortfolioFetches.Count == 0
                ? null
                : new ConnectionFetchShapeChanged(connectionId, moved.TeamFetches, moved.PortfolioFetches);

        /// <summary>Tells the units whose fetch moved to update now; answers how many were told, none when nothing moved.</summary>
        public static async Task<int> TellToUpdate(IDomainEventDispatcher dispatcher, int connectionId, OwnersMoved moved, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(dispatcher);
            if (ChangeFor(connectionId, moved) is not { } change)
            {
                return 0;
            }

            await dispatcher.PublishAsync(change, cancellationToken);
            return change.TeamIds.Count + change.PortfolioIds.Count;
        }

        private List<TeamOnItsConnection> TeamsOn(WorkTrackingSystemConnection connection)
            => [.. unitReader.TeamsStoredOnConnection(connection.Id).Select(team => new TeamOnItsConnection(team, connection))];

        private List<PortfolioOnItsConnection> PortfoliosOn(WorkTrackingSystemConnection connection)
            => [.. unitReader.PortfoliosStoredOnConnection(connection.Id).Select(portfolio => new PortfolioOnItsConnection(portfolio, connection))];

        private static Dictionary<int, string> WhatEachFetches(IEnumerable<UnitOnItsConnection> owners)
            => owners.ToDictionary(owner => owner.Unit.Id, FetchFingerprint.For);

        private static Dictionary<int, string> WhatEachReadsItsParentFrom(IEnumerable<UnitOnItsConnection> owners)
            => owners.ToDictionary(owner => owner.Unit.Id, owner => FetchFingerprint.RenderParentSources(owner.TheEffectiveParentSources()));
    }
}
