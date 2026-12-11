namespace Lighthouse.Backend.Modules.WorkItems.Contracts
{
    /// <summary>How a Portfolio guesses the size of a Feature whose children are not known yet.</summary>
    /// <remarks>A null <c>InfersDefaultFeatureSize</c> leaves what the Portfolio's record already holds.</remarks>
    public sealed record DefaultSizeGuessValues(
        int DefaultAmountOfWorkItemsPerFeature,
        bool UsePercentileToCalculateDefaultAmountOfWorkItems,
        int? PercentileHistoryInDays,
        int DefaultWorkItemPercentile,
        IReadOnlyList<string> OverrideRealChildCountStates,
        bool? InfersDefaultFeatureSize = null);
}
