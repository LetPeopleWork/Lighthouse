namespace Lighthouse.Backend.Tests.Architecture.DataOwnership
{
    /// <summary>
    /// Today's navigations from an entity into an entity another context owns, each line "Type.Navigation". The rule compares this list
    /// with the database model both ways, so a line is deleted when its navigation goes and is never added without a decision to keep
    /// the navigation across the context boundary.
    /// </summary>
    public static class NavigationsIntoAnotherContext
    {
        public static IEnumerable<string> Offenders => [
            "DefaultSizeGuess.Portfolio",
            "Delivery.Features",
            "Delivery.Portfolio",
            "Feature.Portfolios",
            "Feature.Teams",
            "FeatureWork.Team",
            "LeafCapacity.Team",
            "Portfolio.Features",
            "Portfolio.WorkTrackingSystemConnection",
            "Team.WorkItems",
            "Team.WorkTrackingSystemConnection",
            "WorkItem.Team",
        ];
    }
}
