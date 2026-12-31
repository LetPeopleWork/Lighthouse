using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Contracts
{
    /// <summary>
    /// The places a tracker's items can fill, counted from the leaf units: every place, or every place up to a highest
    /// one. A level above that place has no items of the tracker to read, so it is never offered for that tracker.
    /// </summary>
    public abstract record LevelReach
    {
        private LevelReach()
        {
        }

        /// <summary>The highest place the tracker fills; null when it fills every place.</summary>
        public abstract int? HighestPlace { get; }

        public abstract bool Fills(LevelPosition position);

        public static LevelReach For(WorkTrackingSystems tracker) => tracker switch
        {
            // Its tables carry no parent record that work could roll up over.
            WorkTrackingSystems.ServiceNow => new UpTo(LevelPosition.Leaf),

            // A card can name its parent, but the cards of a level above the leaf units are not read yet.
            WorkTrackingSystems.KanbanAsCode => new UpTo(LevelPosition.Leaf),

            // Issues and the projects above them; its initiatives are not read.
            WorkTrackingSystems.Linear => new UpTo(LevelPosition.RightAboveTheLeaf),

            // Parent links, or the parent column of a file, reach any depth.
            WorkTrackingSystems.Jira or WorkTrackingSystems.AzureDevOps or WorkTrackingSystems.Csv => new Every(),

            _ => throw new ArgumentOutOfRangeException(
                nameof(tracker),
                tracker,
                $"No level reach is declared for the tracker {tracker}, so nobody knows which levels it can fill. Add it to LevelReach.For with the highest place its items reach."),
        };

        /// <summary>Fills every place, however many levels the organisation holds.</summary>
        public sealed record Every : LevelReach
        {
            public override int? HighestPlace => null;

            public override bool Fills(LevelPosition position) => true;
        }

        /// <summary>Fills the places up to and including the highest one, and none above it.</summary>
        public sealed record UpTo(LevelPosition Highest) : LevelReach
        {
            public override int? HighestPlace => Highest.Place;

            public override bool Fills(LevelPosition position) => !position.IsAbove(Highest);
        }
    }
}
