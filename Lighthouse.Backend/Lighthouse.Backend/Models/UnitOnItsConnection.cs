namespace Lighthouse.Backend.Models
{
    /// <summary>
    /// A Team or a Portfolio together with the tracker connection it is stored on. It is what answers a setting the unit
    /// may inherit, so nobody can ask for one and forget the connection that holds the default.
    /// </summary>
    public abstract record UnitOnItsConnection
    {
        protected UnitOnItsConnection(WorkTrackingSystemOptionsOwner unit, WorkTrackingSystemConnection connection)
        {
            ArgumentNullException.ThrowIfNull(unit);

            if (connection is null || unit.WorkTrackingSystemConnectionId != connection.Id)
            {
                throw new ArgumentException(
                    $"{unit.GetType().Name} {unit.Name} is stored on connection {unit.WorkTrackingSystemConnectionId} but was paired with {(connection is null ? "no connection" : $"connection {connection.Id}")}. "
                    + "Its settings would be read from another tracker, or from none. "
                    + $"Read the connection by the id the {unit.GetType().Name} stores.",
                    nameof(connection));
            }

            Unit = unit;
            Connection = connection;
        }

        public WorkTrackingSystemOptionsOwner Unit { get; }

        // Get-only, with no init: a copy made by a with-expression would skip the check above.
        public WorkTrackingSystemConnection Connection { get; }

        /// <summary>The estimation the pages read: the unit's own bundle, or the connection's default while it follows.</summary>
        public EstimationBundle EffectiveEstimation => Unit.EstimationWith(EstimationConnectionDefault);

        public int? EstimationAdditionalFieldDefinitionId => EffectiveEstimation.AdditionalFieldDefinitionId;

        public string? EstimationUnit => EffectiveEstimation.Unit;

        public bool UseNonNumericEstimation => EffectiveEstimation.UseNonNumericEstimation;

        public IReadOnlyList<string> EstimationCategoryValues => EffectiveEstimation.CategoryValues;

        /// <summary>The field and unit of the connection's Estimation default, shown whichever source the unit chose.</summary>
        public string? EstimationDefaultName
            => Connection.DisplayNameOfField(EstimationConnectionDefault.AdditionalFieldDefinitionId) is { } fieldName
                ? EstimationConnectionDefault.NamedWith(fieldName)
                : null;

        /// <summary>
        /// The Additional Field the connectors read an item's parent from: the unit's own choice, or the
        /// connection's default while it follows. Null means the tracker's own parent.
        /// </summary>
        public int? ParentOverrideAdditionalFieldDefinitionId => Unit.ParentOverrideWith(ParentOverrideConnectionDefault);

        /// <summary>The field the connection's default names, shown whichever source the unit chose.</summary>
        public string? ParentOverrideDefaultName => Connection.DisplayNameOfField(ParentOverrideConnectionDefault);

        protected abstract EstimationBundle EstimationConnectionDefault { get; }

        protected abstract int? ParentOverrideConnectionDefault { get; }

        protected abstract ParentSources? ParentSourcesConnectionDefault { get; }

        /// <summary>The list the connection's default names, shown whichever source the unit chose.</summary>
        public ParentSources? TheParentSourcesDefault() => ParentSourcesConnectionDefault;

        /// <summary>The unit's own list while it owns one, else the connection default's, else the tracker's own parent alone.</summary>
        public ParentSources TheEffectiveParentSources() => Unit.ParentSourcesWith(ParentSourcesConnectionDefault);

        /// <summary>The Estimation Field the unit would hold as its own once the sent bundle is taken; null when it would follow, or own none.</summary>
        public int? EstimationOwnedOnceTaken(SettingSource? sentSource, EstimationBundle sentBundle)
            => Unit.EstimationOwnedOnceTaken(sentSource, sentBundle, EstimationConnectionDefault);

        public void TakeEstimationAsSent(SettingSource? sentSource, EstimationBundle sentBundle)
            => Unit.TakeEstimationAsSent(sentSource, sentBundle, EstimationConnectionDefault);

        /// <summary>The field the unit would hold as its own once the sent setting is taken; null when it would follow, or choose None.</summary>
        public int? ParentOverrideOwnedOnceTaken(SettingSource? sentSource, int? sentField)
            => Unit.ParentOverrideOwnedOnceTaken(sentSource, sentField, ParentOverrideConnectionDefault);

        public void TakeParentOverrideAsSent(SettingSource? sentSource, int? sentField)
            => Unit.TakeParentOverrideAsSent(sentSource, sentField, ParentOverrideConnectionDefault);
    }
}
