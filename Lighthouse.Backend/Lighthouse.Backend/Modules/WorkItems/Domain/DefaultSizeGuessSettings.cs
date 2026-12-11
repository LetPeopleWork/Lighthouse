namespace Lighthouse.Backend.Modules.WorkItems.Domain
{
    /// <summary>The settings a default-size guess is made from, taken and handed on as one.</summary>
    public sealed record DefaultSizeGuessSettings(
        int DefaultAmountOfWorkItemsPerFeature,
        bool UsePercentileToCalculateDefaultAmountOfWorkItems,
        int? PercentileHistoryInDays,
        int DefaultWorkItemPercentile,
        IReadOnlyList<string> OverrideRealChildCountStates,
        bool InfersDefaultFeatureSize = false);
}
