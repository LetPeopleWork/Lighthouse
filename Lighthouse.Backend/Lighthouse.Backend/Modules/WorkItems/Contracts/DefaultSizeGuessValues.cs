namespace Lighthouse.Backend.Modules.WorkItems.Contracts
{
    /// <summary>How a Portfolio guesses the size of a Feature whose children are not known yet.</summary>
    public sealed record DefaultSizeGuessValues(
        int DefaultAmountOfWorkItemsPerFeature,
        bool UsePercentileToCalculateDefaultAmountOfWorkItems,
        int? PercentileHistoryInDays,
        int DefaultWorkItemPercentile,
        IReadOnlyList<string> OverrideRealChildCountStates,
        bool InfersDefaultFeatureSize = false);
}
