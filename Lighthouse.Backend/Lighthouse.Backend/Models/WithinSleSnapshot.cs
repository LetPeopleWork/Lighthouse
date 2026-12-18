namespace Lighthouse.Backend.Models
{
    /// <summary>
    /// One day of one trailing window for one owner: how many Work Items closed in the window, how many of them
    /// finished within the SLE, and the SLE in force that day. Counts are stored rather than a percentage so the
    /// share is always worked out by the same rule that judges the Within SLE widget.
    /// </summary>
    public class WithinSleSnapshot : IEntity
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

        public int Horizon { get; set; }

        public int ClosedCount { get; set; }

        public int WithinCount { get; set; }

        public int SlePercentile { get; set; }

        public int SleDays { get; set; }

        public WithinSleSnapshotOrigin Origin { get; set; }
    }
}
