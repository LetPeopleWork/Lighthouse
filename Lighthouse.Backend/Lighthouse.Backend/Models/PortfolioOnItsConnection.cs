namespace Lighthouse.Backend.Models
{
    /// <summary>A Portfolio together with the tracker connection it is stored on.</summary>
    public sealed record PortfolioOnItsConnection : UnitOnItsConnection
    {
        public PortfolioOnItsConnection(Portfolio portfolio, WorkTrackingSystemConnection connection)
            : base(portfolio, connection)
        {
            Portfolio = portfolio;
        }

        public Portfolio Portfolio { get; }

        public int? FeatureOwnerAdditionalFieldDefinitionId => Portfolio.FeatureOwnerAdditionalFieldDefinitionId;

        public int? SizeEstimateAdditionalFieldDefinitionId => Portfolio.SizeEstimateAdditionalFieldDefinitionId;

        public int? DependencyOverrideAdditionalFieldDefinitionId => Portfolio.DependencyOverrideAdditionalFieldDefinitionId;
    }
}
