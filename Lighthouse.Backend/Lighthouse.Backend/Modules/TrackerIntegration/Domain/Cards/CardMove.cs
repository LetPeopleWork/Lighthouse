namespace Lighthouse.Backend.Modules.TrackerIntegration.Domain.Cards
{
    /// <summary>One entry in the history of a card: the state it came into, and when, in UTC.</summary>
    public sealed record CardMove(CardState State, DateTime At);
}
