namespace Lighthouse.Backend.Modules.OrganisationSetup.Contracts
{
    /// <summary>
    /// Where a level sits, counted from the leaf units: the leaf level is place 1 and the level right above it place 2.
    /// Every rule that depends on where a level sits asks this type rather than comparing the numbers itself, so a
    /// level added in between cannot be misplaced by a stray comparison.
    /// </summary>
    public sealed record LevelPosition : IComparable<LevelPosition>
    {
        private const int LeafPlace = 1;

        private const int RightAboveTheLeafPlace = 2;

        private LevelPosition(int place)
        {
            Place = place;
        }

        /// <summary>The place as stored and as the levels read answers it; compare positions with this type, never with the number.</summary>
        public int Place { get; }

        public bool IsLeaf => Place == LeafPlace;

        /// <summary>The place whose items hold the work of each leaf unit and its forecast.</summary>
        public bool IsRightAboveTheLeaf => Place == RightAboveTheLeafPlace;

        /// <summary>The place of the leaf units.</summary>
        public static LevelPosition Leaf { get; } = new(LeafPlace);

        /// <summary>The place right above the leaf units.</summary>
        public static LevelPosition RightAboveTheLeaf { get; } = new(RightAboveTheLeafPlace);

        public static LevelPosition At(int place)
            => place >= LeafPlace
                ? new LevelPosition(place)
                : throw new ArgumentOutOfRangeException(
                    nameof(place),
                    place,
                    $"A level sits on place {LeafPlace} or higher, counted from the leaf units, but place {place} was given. Read the place from the stored levels.");

        public bool IsAbove(LevelPosition other)
        {
            ArgumentNullException.ThrowIfNull(other);
            return Place > other.Place;
        }

        public int CompareTo(LevelPosition? other) => other is null ? 1 : Place.CompareTo(other.Place);

        public static bool operator <(LevelPosition left, LevelPosition right) => Compare(left, right) < 0;

        public static bool operator >(LevelPosition left, LevelPosition right) => Compare(left, right) > 0;

        public static bool operator <=(LevelPosition left, LevelPosition right) => Compare(left, right) <= 0;

        public static bool operator >=(LevelPosition left, LevelPosition right) => Compare(left, right) >= 0;

        public override string ToString() => $"place {Place}";

        private static int Compare(LevelPosition? left, LevelPosition? right)
        {
            if (left is not null)
            {
                return left.CompareTo(right);
            }

            return right is null ? 0 : -1;
        }
    }
}
