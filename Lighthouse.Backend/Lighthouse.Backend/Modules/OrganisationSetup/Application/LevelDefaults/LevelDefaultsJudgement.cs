namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.LevelDefaults
{
    using LevelDefaults = Lighthouse.Backend.Models.LevelDefaults;

    /// <summary>What an edit comes to on its level, decided before anything is written: the defaults to hold, or every reason it cannot be held.</summary>
    public abstract record LevelDefaultsJudgement
    {
        private LevelDefaultsJudgement()
        {
        }

        public sealed record Kept(LevelDefaults Values) : LevelDefaultsJudgement;

        public sealed record Refused(IReadOnlyList<LevelDefaultRefusal> Refusals) : LevelDefaultsJudgement;
    }
}
