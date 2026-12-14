using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.WorkItems.Contracts
{
    /// <summary>
    /// Backdates blocked spells. The capture handlers record a spell from the moment of the event, so only this port can place
    /// the start of a spell in the past, as the demo data needs.
    /// </summary>
    public interface IBackdatedBlockedSpells
    {
        /// <summary>
        /// For each Work Item moves the start of its open spell to the given time, or opens a spell that starts then, and saves once.
        /// </summary>
        Task RecordForTeam(IReadOnlyList<(int WorkItemId, DateTime EnteredAt)> spells);

        /// <summary>
        /// For each Feature of the Portfolio moves the start of its open spell to the given time, or opens a spell that starts then,
        /// and saves once.
        /// </summary>
        Task RecordForPortfolio(UnitId portfolio, IReadOnlyList<(int FeatureId, DateTime EnteredAt)> spells);
    }
}
