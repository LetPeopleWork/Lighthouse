namespace Lighthouse.Backend.Modules.TrackerIntegration.Domain.Cards
{
    /// <summary>
    /// What a unit holds after a refresh. <paramref name="Ids"/> are the stored items that stay and those of the cards to store.
    /// <paramref name="FilesInDoubt"/> are the files whose card could be any stored item; while there is one, every stored item
    /// stays. <paramref name="CardsToStore"/> are the cards in a state the unit lists, without those that are in doubt.
    /// </summary>
    public sealed record KeptItems(IReadOnlySet<string> Ids, IReadOnlyList<string> FilesInDoubt, IReadOnlyList<Card> CardsToStore);
}
