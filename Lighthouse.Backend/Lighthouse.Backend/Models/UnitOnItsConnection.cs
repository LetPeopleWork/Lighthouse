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

        public int? EstimationAdditionalFieldDefinitionId => Unit.EstimationAdditionalFieldDefinitionId;

        public ParentSources TheEffectiveParentSources() => Unit.TheEffectiveParentSources();
    }
}
