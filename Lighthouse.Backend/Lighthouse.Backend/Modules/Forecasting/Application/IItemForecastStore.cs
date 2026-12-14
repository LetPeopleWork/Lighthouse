using Lighthouse.Backend.Models.Forecast;

namespace Lighthouse.Backend.Modules.Forecasting.Application
{
    /// <summary>Writes the forecast rows of items.</summary>
    public interface IItemForecastStore
    {
        /// <summary>
        /// A plain update rather than a compare-and-set: a forecast rewritten by another run in the meantime is newer
        /// still, so reading it as current at this moment is true of it as well.
        /// </summary>
        Task ConfirmForecastsAsOf(IReadOnlyCollection<int> itemIds, DateTime confirmedAt, CancellationToken cancellationToken);

        /// <summary>
        /// The stored forecast of each item, held so that what a round replaces in it is written by
        /// <see cref="SaveReplaced"/>. Every asked id gets one, empty when nothing was forecast for it yet.
        /// </summary>
        Task<IReadOnlyDictionary<int, ItemForecast>> ForecastsToReplace(IReadOnlyCollection<int> itemIds, CancellationToken cancellationToken);

        /// <summary>Deletes the completion rows of the items, with their histograms; an item without any is left as it is.</summary>
        Task DropCompletionRowsOf(IReadOnlyCollection<int> itemIds, CancellationToken cancellationToken);

        /// <summary>Writes every forecast handed out for replacing, rows dropped and rows added, in one save.</summary>
        Task SaveReplaced(CancellationToken cancellationToken);
    }
}
