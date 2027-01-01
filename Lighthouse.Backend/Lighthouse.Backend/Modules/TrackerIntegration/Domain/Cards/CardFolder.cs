namespace Lighthouse.Backend.Modules.TrackerIntegration.Domain.Cards
{
    /// <summary>
    /// All cards of one workflow file at one commit. Every file in its folders is here exactly once, as a card or as an
    /// unreadable one, and it is the only place that says which stored items stay.
    /// </summary>
    public sealed class CardFolder
    {
        private CardFolder(IReadOnlyList<Card> cards, IReadOnlyList<UnreadableCard> unreadable)
        {
            Cards = cards;
            Unreadable = unreadable;
        }

        public IReadOnlyList<Card> Cards { get; }

        public IReadOnlyList<UnreadableCard> Unreadable { get; }

        /// <summary>Takes the files of the repository and reads those the workflow file calls its cards.</summary>
        public static CardFolderVerdict From(IEnumerable<CardFile> files, WorkflowFile workflow)
        {
            var ownFiles = files.Where(file => workflow.HasCardAt(file.Path)).OrderBy(file => file.Path, StringComparer.Ordinal).ToList();
            var withoutCards = workflow.Folders.Except(ownFiles.Select(file => file.Folder), StringComparer.Ordinal).ToList();
            if (withoutCards.Count > 0)
            {
                var named = withoutCards.Count == 1 ? "the folder" : "the folders";
                return new CardFolderVerdict.Refused($"No cards were found in {string.Join(", ", withoutCards.Select(Quoted.Text))}, {named} named in {workflow.Path}.");
            }

            var verdicts = ownFiles.Select(file => Card.From(file, workflow)).ToList();
            var accepted = verdicts.OfType<CardVerdict.Accepted>().Select(verdict => verdict.Card).ToList();
            var refused = verdicts.OfType<CardVerdict.Refused>().Select(verdict => verdict.Card).ToList();
            var filesById = accepted.Select(card => (card.Id, card.File))
                .Concat(refused.Where(card => card.Id is not null).Select(card => (Id: card.Id!, card.File)))
                .ToLookup(holder => holder.Id, holder => holder.File, StringComparer.Ordinal);

            var alone = accepted.Where(card => !filesById[card.Id].Skip(1).Any()).ToList();
            var doubled = accepted.Except(alone).Select(card => new UnreadableCard(card.File, card.Id, SameIdAs(filesById[card.Id].Where(file => file != card.File))));
            return new CardFolderVerdict.Read(new CardFolder(alone, [.. refused.Concat(doubled).OrderBy(card => card.File.Path, StringComparer.Ordinal)]));
        }

        /// <summary>
        /// The stored items that stay: those whose card is here, unless it is readable and in a state the unit does not list. An
        /// unreadable card keeps only an item the unit has already, because nobody knows whether the unit would list a new one. A
        /// wrong ID looks exactly like a deleted card, so while one file is in doubt nothing is removed. A card in doubt is not
        /// stored either: it could overwrite the item its wrong ID belongs to, and under a new ID the next refresh would take the
        /// wrong ID for a known one.
        /// </summary>
        public KeptItems KeptAmong(IReadOnlyCollection<string> storedIds, IReadOnlyCollection<string> listedStates)
        {
            var filesInDoubt = FilesInDoubt(storedIds);
            var cardsToStore = Cards
                .Where(card => listedStates.Contains(card.State.Name, StringComparer.OrdinalIgnoreCase))
                .Where(card => !filesInDoubt.Contains(card.File.Path))
                .ToList();
            var kept = cardsToStore.Select(card => card.Id)
                .Concat(Unreadable.Select(card => card.Id).OfType<string>().Intersect(storedIds, StringComparer.Ordinal))
                .Concat(filesInDoubt.Count > 0 ? storedIds : [])
                .ToHashSet(StringComparer.Ordinal);
            return new KeptItems(kept, filesInDoubt, cardsToStore);
        }

        private static string SameIdAs(IEnumerable<CardFile> others) => $"its ID is also in {string.Join(", ", others.Select(file => file.Name))}";

        private List<string> FilesInDoubt(IReadOnlyCollection<string> storedIds)
        {
            var holders = Cards.Select(card => (Id: (string?)card.Id, card.File))
                .Concat(Unreadable.Select(card => (card.Id, card.File)))
                .ToList();
            var filesPerId = holders.Where(holder => holder.Id is not null).CountBy(holder => holder.Id!, StringComparer.Ordinal).ToDictionary(StringComparer.Ordinal);

            return
            [
                .. holders.Where(holder => holder.Id is not { } id || !IsKnown(id, holder.File, storedIds, filesPerId))
                    .Select(holder => holder.File.Path)
                    .Order(StringComparer.Ordinal),
            ];
        }

        private static bool IsKnown(string id, CardFile file, IReadOnlyCollection<string> storedIds, Dictionary<string, int> filesPerId)
        {
            var storedInTheName = storedIds.Where(file.Names).ToList();
            var longestInTheName = storedInTheName.Append(id).Where(file.Names).MaxBy(named => named.Length);
            if (longestInTheName is not null && longestInTheName != id)
            {
                return false;
            }

            if (filesPerId[id] > 1 && !file.Names(id))
            {
                return false;
            }

            // The rest of a file name can end up in the header, as in 'id: LH1-12-login' for LH1-12. That is a new card only if
            // LH1-12 still has a file of its own.
            return storedIds.Contains(id, StringComparer.Ordinal) || storedInTheName.TrueForAll(filesPerId.ContainsKey);
        }
    }
}
