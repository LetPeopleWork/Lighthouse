using Lighthouse.Backend.Models.Forecast;

namespace Lighthouse.Backend.Modules.Forecasting.Contracts
{
    /// <summary>Reads the forecast of items by their ids, in one batch however many items are asked for.</summary>
    public interface IItemForecastReader
    {
        /// <summary>
        /// Answers every id it is asked for: an item with no stored rows, or one that does not exist, gets a forecast
        /// with nothing in it. The rows of an answer are exactly those the parts name.
        /// </summary>
        Task<IReadOnlyDictionary<int, ItemForecast>> ForecastsOf(IReadOnlyCollection<int> itemIds, ForecastParts parts);
    }
}
