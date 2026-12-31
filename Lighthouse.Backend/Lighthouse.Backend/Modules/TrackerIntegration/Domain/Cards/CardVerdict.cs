namespace Lighthouse.Backend.Modules.TrackerIntegration.Domain.Cards
{
    /// <summary>What a card file turned out to be.</summary>
    public abstract record CardVerdict
    {
        private CardVerdict()
        {
        }

        public sealed record Accepted(Card Card) : CardVerdict;

        public sealed record Refused(UnreadableCard Card) : CardVerdict;
    }
}
