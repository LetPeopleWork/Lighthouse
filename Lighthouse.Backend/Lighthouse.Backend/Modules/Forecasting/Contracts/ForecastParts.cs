namespace Lighthouse.Backend.Modules.Forecasting.Contracts
{
    /// <summary>
    /// Which rows of the forecast of an item a reader needs. Each choice names one set of rows a reader of items has
    /// always loaded, so a reader gets what it used before and pays for nothing more.
    /// </summary>
    public enum ForecastParts
    {
        /// <summary>Every completion row and every start row, each with its histogram.</summary>
        CompletionAndStarts,

        /// <summary>Every completion row with its histogram, and only the start row of the item itself with its histogram.</summary>
        CompletionAndItemStart,

        /// <summary>Every completion row with its histogram. No start row is loaded, so the start stays unknown.</summary>
        Completion,

        /// <summary>Every completion row and every start row, without any histogram.</summary>
        CompletionAndStartsWithoutHistograms,

        /// <summary>Every completion row, without any histogram and without any start row.</summary>
        CompletionWithoutHistograms,
    }
}
