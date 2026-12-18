namespace Lighthouse.Backend.Models
{
    public class PercentilesOverTimeSnapshot : IEntity
    {
        /// <summary>
        /// Horizon sentinel for metric families that have no horizon dimension (Work Item Age is
        /// measured as-of-today). Stored instead of NULL: SQL treats NULLs as distinct, so a NULL
        /// horizon defeats the unique index and EF translates <c>Horizon == value</c> to
        /// <c>Horizon = @p</c>, which never matches NULL — the upsert would INSERT a duplicate
        /// row every refresh instead of updating today's row.
        /// </summary>
        public const int NoHorizon = 0;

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

        /// <summary>The number of the level of the owner. It follows the owner type until the row is stored under its unit.</summary>
        public int LevelId { get; private set; } = StoredUnitKind.LevelNumberOf(default(OwnerType));

        /// <summary>The unit the row belongs to: its own level and number, on any level.</summary>
        public UnitId Owner => new(Models.LevelId.FromNumber(LevelId), OwnerId);

        /// <summary>Stores the row under its unit: the owner kind the row has always carried, and the unit's own level.</summary>
        public void StoreUnder(UnitId unit)
        {
            OwnerId = unit.Number;
            OwnerType = StoredUnitKind.OwnerTypeOf(unit);
            LevelId = unit.Level.ToNumber();
        }

        public DateOnly RecordedAt { get; set; }

        public MetricType MetricType { get; set; }

        public int? Horizon { get; set; }

        public int P50 { get; set; }

        public int P70 { get; set; }

        public int P85 { get; set; }

        public int P95 { get; set; }
    }
}
