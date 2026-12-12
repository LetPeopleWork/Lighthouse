namespace Lighthouse.Backend.Models
{
    public class BlockedCountSnapshot : IEntity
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

        public int BlockedCount { get; set; }
    }
}
