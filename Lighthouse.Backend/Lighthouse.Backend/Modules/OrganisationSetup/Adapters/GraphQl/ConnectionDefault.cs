using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    /// <summary>A default a connection can hold for the units that follow it.</summary>
    public enum ConnectionDefault
    {
        ParentSourcesForLeafUnits,
        EstimationForLeafUnits,
        ParentSourcesForUpperUnits,
        DependencyFieldForUpperUnits,
        SizeEstimateFieldForUpperUnits,
        FeatureOwnerFieldForUpperUnits,
        EstimationForUpperUnits,
    }

    internal static class ConnectionDefaultNames
    {
    #pragma warning disable CS8524 // Every named setting has an arm, so a new one stops the build; an int cast outside the enum is no setting.
        public static ConnectionDefault ToSchema(this ConnectionDefaultSetting setting) => setting switch
        {
            ConnectionDefaultSetting.ParentOverrideForTeams => ConnectionDefault.ParentSourcesForLeafUnits,
            ConnectionDefaultSetting.EstimationForTeams => ConnectionDefault.EstimationForLeafUnits,
            ConnectionDefaultSetting.ParentOverrideForPortfolios => ConnectionDefault.ParentSourcesForUpperUnits,
            ConnectionDefaultSetting.DependencyFieldForPortfolios => ConnectionDefault.DependencyFieldForUpperUnits,
            ConnectionDefaultSetting.SizeEstimateFieldForPortfolios => ConnectionDefault.SizeEstimateFieldForUpperUnits,
            ConnectionDefaultSetting.FeatureOwnerFieldForPortfolios => ConnectionDefault.FeatureOwnerFieldForUpperUnits,
            ConnectionDefaultSetting.EstimationForPortfolios => ConnectionDefault.EstimationForUpperUnits,
        };
    #pragma warning restore CS8524
    }
}
