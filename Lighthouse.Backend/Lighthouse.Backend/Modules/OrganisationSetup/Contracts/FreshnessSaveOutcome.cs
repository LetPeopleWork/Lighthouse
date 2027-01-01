using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Contracts
{
    public abstract record FreshnessSaveOutcome
    {
        private FreshnessSaveOutcome()
        {
        }

        public sealed record Saved : FreshnessSaveOutcome;

        public sealed record ValueRefused(string Sentence) : FreshnessSaveOutcome;

        public sealed record LevelNotFound(LevelId Level) : FreshnessSaveOutcome
        {
            /// <summary>Without its closing stop, so that a caller can add where the levels are listed.</summary>
            public string Sentence => $"There is no level {Level}. Save the value for one of the levels the organisation has";
        }
    }
}
