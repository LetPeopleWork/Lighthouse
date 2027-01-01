using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Contracts
{
    /// <summary>
    /// A tracker whose items are written by hand, so that a single one can be impossible to read while the others are fine.
    /// Declared apart from the connector, because a tracker that checks its own records never answers half of them.
    /// </summary>
    public interface IUnreadableItemSource
    {
        /// <summary>
        /// Reads everything a unit on the lowest level shows, once. <paramref name="storedIds"/> are the items the unit already holds: only with them
        /// can the answer say which of them must stay although they could not be read. It throws when the read is not complete.
        /// </summary>
        Task<ItemRead<WorkItem>> ReadLeafItems(TeamOnItsConnection unit, IReadOnlyCollection<string> storedIds, CancellationToken cancellationToken);

        /// <summary>The same for a unit on any level above the lowest.</summary>
        Task<ItemRead<Feature>> ReadUpperItems(PortfolioOnItsConnection unit, IReadOnlyCollection<string> storedIds, CancellationToken cancellationToken);
    }
}
