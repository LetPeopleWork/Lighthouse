using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.WorkItems.Contracts
{
    /// <summary>
    /// Writes the manual order of Features. The caller owns the rule that decides the places; Work Items owns the transaction,
    /// the retry and the writes.
    /// </summary>
    public interface IManualFeatureOrder
    {
        /// <summary>
        /// Reads the order keys inside one transaction and asks <paramref name="arrange"/> for the whole new sequence of Feature ids.
        /// An empty sequence writes nothing. Otherwise every Feature whose place differs from its index in the sequence (from 1)
        /// is written, and the transaction commits. The function may run again when the database retries, so it must change
        /// nothing outside itself. Returns the outcome of the attempt that finished.
        /// </summary>
        Task<TOutcome> Rearrange<TOutcome>(Func<IReadOnlyList<FeatureOrderKey>, (TOutcome Outcome, IReadOnlyList<int> Sequence)> arrange, CancellationToken cancellationToken);

        /// <summary>
        /// Reads the order keys and asks <paramref name="placing"/> which Features to place, in the order to place them. Of those it
        /// places only the ones still without a place when it writes, after the highest place held.
        /// </summary>
        Task FillEmptyPlaces(Func<IReadOnlyList<FeatureOrderKey>, IReadOnlyList<int>> placing);
    }
}
