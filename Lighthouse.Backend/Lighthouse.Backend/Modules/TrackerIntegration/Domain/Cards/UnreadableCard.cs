namespace Lighthouse.Backend.Modules.TrackerIntegration.Domain.Cards
{
    /// <summary>
    /// A card file the rules refuse. Its ID is the one in its header, and only if it belongs to the workflow; a file name alone
    /// never gives an ID.
    /// </summary>
    public sealed record UnreadableCard(CardFile File, string? Id, string Reason)
    {
        /// <summary>What a person knows the card by: its ID, or else the name of its file.</summary>
        public string Name => Id ?? File.Name;
    }
}
