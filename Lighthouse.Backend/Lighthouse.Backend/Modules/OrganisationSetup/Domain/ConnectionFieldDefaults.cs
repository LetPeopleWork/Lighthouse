using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Domain
{
    public static class ConnectionFieldDefaults
    {
        public static string FeatureOwnerFieldIn(OwnerTerms terms) => $"{terms.Feature} Owner Field";

        private static IReadOnlyList<int> AtMostOne(int? field) => field is { } id ? [id] : [];

        private static IReadOnlyList<int> FieldsListedIn(ParentSources? list) => list?.AdditionalFieldIds() ?? [];

        /// <summary>Every default a connection holds as one of its fields, in the order they are checked, logged and named.</summary>
        public static readonly IReadOnlyList<ConnectionFieldDefault> All =
        [
            new(ConnectionDefaultSetting.ParentOverrideForTeams, DefaultHeldFor.Teams, _ => "Parent sources",
                connection => FieldsListedIn(connection.ParentSourcesForTeams), (connection, field) => connection.ParentOverrideForTeams = field,
                HoldParentSources: (connection, list) => connection.SetParentSourcesDefaultForTeams(list),
                ParentSourcesOn: connection => connection.ParentSourcesForTeams),
            new(ConnectionDefaultSetting.ParentOverrideForPortfolios, DefaultHeldFor.Portfolios, _ => "Parent sources",
                connection => FieldsListedIn(connection.ParentSourcesForPortfolios), (connection, field) => connection.ParentOverrideForPortfolios = field,
                HoldParentSources: (connection, list) => connection.SetParentSourcesDefaultForPortfolios(list),
                ParentSourcesOn: connection => connection.ParentSourcesForPortfolios),
            new(ConnectionDefaultSetting.DependencyFieldForPortfolios, DefaultHeldFor.Portfolios, _ => "Dependency Field",
                connection => AtMostOne(connection.DependencyFieldForPortfolios), (connection, field) => connection.DependencyFieldForPortfolios = field),
            new(ConnectionDefaultSetting.SizeEstimateFieldForPortfolios, DefaultHeldFor.Portfolios, _ => "Size Estimate Field",
                connection => AtMostOne(connection.SizeEstimateFieldForPortfolios), (connection, field) => connection.SizeEstimateFieldForPortfolios = field),
            new(ConnectionDefaultSetting.FeatureOwnerFieldForPortfolios, DefaultHeldFor.Portfolios, FeatureOwnerFieldIn,
                connection => AtMostOne(connection.FeatureOwnerFieldForPortfolios), (connection, field) => connection.FeatureOwnerFieldForPortfolios = field),
            new(ConnectionDefaultSetting.EstimationForTeams, DefaultHeldFor.Teams, _ => "Estimation",
                connection => AtMostOne(connection.EstimationForTeams.AdditionalFieldDefinitionId),
                (connection, field) => connection.EstimationForTeams = connection.EstimationForTeams.PointingAt(field),
                (connection, bundle) => connection.EstimationForTeams = bundle,
                connection => connection.EstimationForTeams),
            new(ConnectionDefaultSetting.EstimationForPortfolios, DefaultHeldFor.Portfolios, _ => "Estimation",
                connection => AtMostOne(connection.EstimationForPortfolios.AdditionalFieldDefinitionId),
                (connection, field) => connection.EstimationForPortfolios = connection.EstimationForPortfolios.PointingAt(field),
                (connection, bundle) => connection.EstimationForPortfolios = bundle,
                connection => connection.EstimationForPortfolios),
        ];
    }
}
