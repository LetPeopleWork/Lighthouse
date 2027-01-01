namespace Lighthouse.Backend.Modules.OrganisationSetup.Contracts
{
    /// <summary>What became of a change to the organisation's calendar.</summary>
    public abstract record CalendarWriteOutcome<TEntry>
    {
        private CalendarWriteOutcome()
        {
        }

        public sealed record Written(TEntry Entry) : CalendarWriteOutcome<TEntry>;

        public sealed record NotPremium : CalendarWriteOutcome<TEntry>;

        public sealed record NotAccepted(string Sentence) : CalendarWriteOutcome<TEntry>;

        public sealed record NotFound(string Sentence) : CalendarWriteOutcome<TEntry>;
    }
}
