namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure
{
    public abstract record LevelWriteOutcome
    {
        private LevelWriteOutcome()
        {
        }

        public sealed record Done : LevelWriteOutcome;

        public sealed record NotFound : LevelWriteOutcome;

        /// <param name="Fields">Every name left empty or blank, such as UnitSingular or ItemPlural.</param>
        public sealed record NameMissing(IReadOnlyList<string> Fields) : LevelWriteOutcome;

        /// <summary>Another write changed the structure after it was read, so nothing was saved.</summary>
        public sealed record ChangedMeanwhile : LevelWriteOutcome;
    }
}
