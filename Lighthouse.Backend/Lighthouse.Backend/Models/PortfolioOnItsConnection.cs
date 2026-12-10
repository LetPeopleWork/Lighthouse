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

        /// <summary>The Additional Field a Feature's owning Team is read from.</summary>
        public int? FeatureOwnerAdditionalFieldDefinitionId => Portfolio.FeatureOwnerFieldWith(FeatureOwnerFieldConnectionDefault);

        /// <summary>The field the connection's default names, shown whichever source the Portfolio chose.</summary>
        public string? FeatureOwnerFieldDefaultName => Connection.DisplayNameOfField(FeatureOwnerFieldConnectionDefault);

        /// <summary>The Additional Field the connectors read a Feature's estimated size from.</summary>
        public int? SizeEstimateAdditionalFieldDefinitionId => Portfolio.SizeEstimateFieldWith(SizeEstimateFieldConnectionDefault);

        /// <summary>The field the connection's default names, shown whichever source the Portfolio chose.</summary>
        public string? SizeEstimateFieldDefaultName => Connection.DisplayNameOfField(SizeEstimateFieldConnectionDefault);

        /// <summary>The Additional Field (or link type) the connectors read a Feature's dependencies from. Null means the tracker's own link.</summary>
        public int? DependencyOverrideAdditionalFieldDefinitionId => Portfolio.DependencyFieldWith(DependencyFieldConnectionDefault);

        /// <summary>The field the connection's default names, shown whichever source the Portfolio chose.</summary>
        public string? DependencyFieldDefaultName => Connection.DisplayNameOfField(DependencyFieldConnectionDefault);

        protected override EstimationBundle EstimationConnectionDefault => Connection.EstimationForPortfolios;

        protected override int? ParentOverrideConnectionDefault => Connection.ParentOverrideForPortfolios;

        protected override ParentSources? ParentSourcesConnectionDefault => Connection.ParentSourcesForPortfolios;

        private int? FeatureOwnerFieldConnectionDefault => Connection.FeatureOwnerFieldForPortfolios;

        private int? SizeEstimateFieldConnectionDefault => Connection.SizeEstimateFieldForPortfolios;

        private int? DependencyFieldConnectionDefault => Connection.DependencyFieldForPortfolios;

        /// <summary>The field the Portfolio would hold as its own once the sent setting is taken; null when it would follow, or choose None.</summary>
        public int? FeatureOwnerFieldOwnedOnceTaken(SettingSource? sentSource, int? sentField)
            => Portfolio.FeatureOwnerFieldOwnedOnceTaken(sentSource, sentField, FeatureOwnerFieldConnectionDefault);

        public void TakeFeatureOwnerFieldAsSent(SettingSource? sentSource, int? sentField)
            => Portfolio.TakeFeatureOwnerFieldAsSent(sentSource, sentField, FeatureOwnerFieldConnectionDefault);

        /// <summary>The field the Portfolio would hold as its own once the sent setting is taken; null when it would follow, or choose None.</summary>
        public int? SizeEstimateFieldOwnedOnceTaken(SettingSource? sentSource, int? sentField)
            => Portfolio.SizeEstimateFieldOwnedOnceTaken(sentSource, sentField, SizeEstimateFieldConnectionDefault);

        public void TakeSizeEstimateFieldAsSent(SettingSource? sentSource, int? sentField)
            => Portfolio.TakeSizeEstimateFieldAsSent(sentSource, sentField, SizeEstimateFieldConnectionDefault);

        /// <summary>The field the Portfolio would hold as its own once the sent setting is taken; null when it would follow, or choose None.</summary>
        public int? DependencyFieldOwnedOnceTaken(SettingSource? sentSource, int? sentField)
            => Portfolio.DependencyFieldOwnedOnceTaken(sentSource, sentField, DependencyFieldConnectionDefault);

        public void TakeDependencyFieldAsSent(SettingSource? sentSource, int? sentField)
            => Portfolio.TakeDependencyFieldAsSent(sentSource, sentField, DependencyFieldConnectionDefault);
    }
}
