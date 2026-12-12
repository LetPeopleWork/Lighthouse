using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure
{
    public sealed class Level
    {
        internal Level(LevelId id, int ordinal, TermPair unitName, TermPair itemName, DataFreshness? freshness = null)
        {
            Id = id;
            Ordinal = ordinal;
            UnitName = unitName;
            ItemName = itemName;
            Freshness = freshness;
        }

        public LevelId Id { get; }

        public int Ordinal { get; }

        public TermPair UnitName { get; }

        public TermPair ItemName { get; }

        /// <summary>Empty only between the upgrade that builds the levels and the start-up step that gives each its value.</summary>
        public DataFreshness? Freshness { get; }

        internal Level Named(TermPair unitName, TermPair itemName) => new(Id, Ordinal, unitName, itemName, Freshness);

        internal Level KeptFresh(DataFreshness freshness) => new(Id, Ordinal, UnitName, ItemName, freshness);
    }
}
