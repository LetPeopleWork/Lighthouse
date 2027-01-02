using HotChocolate;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    /// <summary>The defaults a connection holds; null where it holds none.</summary>
    [GraphQLName("ConnectionDefaults")]
    public sealed record ConnectionDefaultsAnswer(
        IReadOnlyList<ConnectionParentSource>? ParentSourcesForLeafUnits,
        IReadOnlyList<ConnectionParentSource>? ParentSourcesForNonLeafUnits,
        int? DependencyFieldForNonLeafUnits,
        int? SizeEstimateFieldForNonLeafUnits,
        int? FeatureOwnerFieldForNonLeafUnits,
        ConnectionEstimation? EstimationForLeafUnits,
        ConnectionEstimation? EstimationForNonLeafUnits)
    {
        internal static ConnectionDefaultsAnswer Of(WorkTrackingSystemConnection connection) => new(
            ConnectionParentSource.ListOf(connection.ParentSourcesForTeams),
            ConnectionParentSource.ListOf(connection.ParentSourcesForPortfolios),
            connection.DependencyFieldForPortfolios,
            connection.SizeEstimateFieldForPortfolios,
            connection.FeatureOwnerFieldForPortfolios,
            ConnectionEstimation.Of(connection.EstimationForTeams),
            ConnectionEstimation.Of(connection.EstimationForPortfolios));
    }
}
