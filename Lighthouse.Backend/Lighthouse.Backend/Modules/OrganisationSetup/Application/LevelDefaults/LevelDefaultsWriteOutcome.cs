namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.LevelDefaults
{
    public abstract record LevelDefaultsWriteOutcome
    {
        private LevelDefaultsWriteOutcome()
        {
        }

        /// <param name="UnitsWhoseFetchMoved">The units on the level whose fetch the save moved, by id.</param>
        public sealed record Done(IReadOnlyList<int> UnitsWhoseFetchMoved, int UpdatesQueued) : LevelDefaultsWriteOutcome;

        public sealed record ConnectionNotFound : LevelDefaultsWriteOutcome;

        public sealed record LevelNotFound : LevelDefaultsWriteOutcome;

        /// <param name="Refusals">Every independent reason the edit cannot be stored; nothing was written.</param>
        public sealed record Refused(IReadOnlyList<LevelDefaultRefusal> Refusals) : LevelDefaultsWriteOutcome
        {
            /// <summary>Every reason in one text, so the admin can correct all of them at once.</summary>
            public string Message => string.Join(" ", Refusals.Select(refusal => refusal.Message));
        }

        public sealed record ChangedMeanwhile : LevelDefaultsWriteOutcome;
    }
}
