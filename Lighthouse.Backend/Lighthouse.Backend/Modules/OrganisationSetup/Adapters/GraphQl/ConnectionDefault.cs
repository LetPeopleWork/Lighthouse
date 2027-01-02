using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    /// <summary>A default a connection can hold for the units that follow it.</summary>
    public enum ConnectionDefault
    {
        ParentSourcesForLeafUnits,
        EstimationForLeafUnits,
        ParentSourcesForNonLeafUnits,
        DependencyFieldForNonLeafUnits,
        SizeEstimateFieldForNonLeafUnits,
        FeatureOwnerFieldForNonLeafUnits,
        EstimationForNonLeafUnits,
    }

    internal static class ConnectionDefaultNames
    {
    #pragma warning disable CS8524 // Every named setting has an arm, so a new one stops the build; an int cast outside the enum is no setting.
        public static ConnectionDefault ToSchema(this ConnectionDefaultSetting setting) => setting switch
        {
            ConnectionDefaultSetting.ParentOverrideForTeams => ConnectionDefault.ParentSourcesForLeafUnits,
            ConnectionDefaultSetting.EstimationForTeams => ConnectionDefault.EstimationForLeafUnits,
            ConnectionDefaultSetting.ParentOverrideForPortfolios => ConnectionDefault.ParentSourcesForNonLeafUnits,
            ConnectionDefaultSetting.DependencyFieldForPortfolios => ConnectionDefault.DependencyFieldForNonLeafUnits,
            ConnectionDefaultSetting.SizeEstimateFieldForPortfolios => ConnectionDefault.SizeEstimateFieldForNonLeafUnits,
            ConnectionDefaultSetting.FeatureOwnerFieldForPortfolios => ConnectionDefault.FeatureOwnerFieldForNonLeafUnits,
            ConnectionDefaultSetting.EstimationForPortfolios => ConnectionDefault.EstimationForNonLeafUnits,
        };
    #pragma warning restore CS8524
    }
}
