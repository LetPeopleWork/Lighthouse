namespace Lighthouse.Backend.Models
{
    /// <summary>
    /// One day's natural process limits for a single metric family of a single owner.
    /// The natural key is (OwnerId, OwnerType, MetricType, RecordedAt) — four parts, because
    /// natural process limits have no horizon dimension, so there is no horizon sentinel here.
    /// The limit triple is <c>int</c> to match the compute path
    /// (<see cref="Metrics.ProcessBehaviourChart"/> exposes int limits) — no invented precision.
    /// </summary>
    public class ProcessBehaviorSnapshot : IEntity
    {
        public int Id { get; set; }

        public int OwnerId { get; set; }

        private OwnerType ownerType;

        public OwnerType OwnerType
        {
            get => ownerType;
            set
            {
                ownerType = value;
                LevelId = StoredUnitKind.LevelNumberOf(value);
            }
        }

        /// <summary>The number of the level of the owner, 1 for a Team and 2 for the level above. It follows the owner type and is set nowhere else.</summary>
        public int LevelId { get; private set; } = StoredUnitKind.LevelNumberOf(default(OwnerType));

        public DateOnly RecordedAt { get; set; }

        public ProcessBehaviorMetricType MetricType { get; set; }

        public int Unpl { get; set; }

        public int Average { get; set; }

        public int Lnpl { get; set; }
    }
}
