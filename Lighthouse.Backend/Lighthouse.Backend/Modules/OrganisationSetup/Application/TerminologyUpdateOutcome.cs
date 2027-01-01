namespace Lighthouse.Backend.Modules.OrganisationSetup.Application
{
    public abstract record TerminologyUpdateOutcome
    {
        private TerminologyUpdateOutcome()
        {
        }

        public sealed record Updated : TerminologyUpdateOutcome;

        /// <param name="Keys">Every key in the request that names a level; nothing of the request was saved.</param>
        public sealed record KeysNameALevel(IReadOnlyList<string> Keys) : TerminologyUpdateOutcome
        {
            public string Sentence => $"The words {string.Join(", ", Keys)} name a level, so Terminology does not change them; nothing of the request was saved.";
        }

        public sealed record NotPremium : TerminologyUpdateOutcome;
    }
}
