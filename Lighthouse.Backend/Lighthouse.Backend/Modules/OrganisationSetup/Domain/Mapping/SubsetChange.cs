namespace Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping
{
    /// <summary>What a unit's types become when they are held to the list of its level.</summary>
    public abstract record SubsetChange
    {
        private SubsetChange()
        {
        }

        /// <summary>Every type the unit ticks is still listed, in the list's spelling.</summary>
        public sealed record Unchanged : SubsetChange;

        /// <param name="Types">The types still listed, in the list's order and spelling.</param>
        /// <param name="Dropped">The types the unit ticked that the level no longer lists.</param>
        public sealed record Narrowed(IReadOnlyList<string> Types, IReadOnlyList<string> Dropped) : SubsetChange;

        /// <summary>Nothing left the list, but the unit wrote a type in another spelling than the list.</summary>
        public sealed record Respelled(IReadOnlyList<string> Types) : SubsetChange;
    }
}
