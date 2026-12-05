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
    }
}
