namespace Lighthouse.Backend.Models
{
    /// <summary>
    /// The cycle time definitions of a Team. A save builds them with <see cref="Taking"/>, which refuses what the rules
    /// refuse with every text at once; definitions already in the database are read with <see cref="Stored"/>, which
    /// never refuses, so an old Team that breaks a rule still loads, lists and charts.
    /// </summary>
    public sealed class CycleTimeDefinitions
    {
        public const string EndStateMustComeAfterStartStateError = "End state must come after the start state in the workflow";

        private CycleTimeDefinitions(IReadOnlyList<CycleTimeDefinition> items)
        {
            Items = items;
        }

        public IReadOnlyList<CycleTimeDefinition> Items { get; }

        /// <summary>
        /// Judges the definitions a save sends against the lists sent with them. A definition stored before a state group
        /// covered both its boundaries can now order them as one position, and the settings page sends stored definitions
        /// back on every save, so only a definition this save adds or changes is judged against what <paramref name="held"/> holds.
        /// </summary>
        /// <param name="held">The definitions of the stored Team that is saved; null when the Team is created, which forgives nothing.</param>
        /// <exception cref="InvalidValuesException">A rule is broken; the texts are the errors of each changed definition, then one per repeated name.</exception>
        public static CycleTimeDefinitions Taking(IReadOnlyList<CycleTimeDefinition> sent, StateCategoryLists lists, IReadOnlyCollection<CycleTimeDefinition>? held)
        {
            var orderedStates = lists.DisplayStatesInWorkflowOrder();
            var errors = sent
                .Where(definition => IsChanged(definition, held ?? []))
                .SelectMany(definition => OwnErrors(definition, lists, orderedStates))
                .ToList();

            errors.AddRange(DuplicateNames(sent).Select(duplicate => $"Duplicate cycle time name '{duplicate}'."));

            if (errors.Count > 0)
            {
                throw new InvalidValuesException(errors);
            }

            return new CycleTimeDefinitions(TrimmedAndNumbered(sent, held ?? []));
        }

        public static CycleTimeDefinitions Stored(IReadOnlyList<CycleTimeDefinition> stored) => new([.. stored]);

        /// <summary>The definitions as a Team keeps them: trimmed, a known id kept and a new one numbered after the highest held.</summary>
        public static List<CycleTimeDefinition> TrimmedAndNumbered(IReadOnlyList<CycleTimeDefinition> sent, IReadOnlyCollection<CycleTimeDefinition> held)
        {
            var heldIds = held.Select(definition => definition.Id).ToHashSet();
            var nextId = heldIds.Count == 0 ? 1 : heldIds.Max() + 1;

            return [.. sent.Select(definition => new CycleTimeDefinition
            {
                Id = definition.Id > 0 && heldIds.Contains(definition.Id) ? definition.Id : nextId++,
                Name = definition.Name.Trim(),
                StartState = definition.StartState.Trim(),
                EndState = definition.EndState.Trim(),
            })];
        }

        private static bool IsChanged(CycleTimeDefinition sent, IReadOnlyCollection<CycleTimeDefinition> held)
            => !held.Any(stored =>
                stored.Id == sent.Id
                && StateCategoryLists.IsSameState(stored.StartState, sent.StartState)
                && StateCategoryLists.IsSameState(stored.EndState, sent.EndState));

        private static IEnumerable<string> OwnErrors(CycleTimeDefinition definition, StateCategoryLists lists, List<string> orderedStates)
        {
            if (string.IsNullOrWhiteSpace(definition.Name))
            {
                yield return "A cycle time name is required.";
            }

            var startIndex = BoundaryIndex(lists, orderedStates, definition.StartState);
            var endIndex = BoundaryIndex(lists, orderedStates, definition.EndState);

            // A definition whose boundary state was removed is kept and shown as invalid rather than refused, so
            // only the end-after-start ordering is enforced here, and only when both boundaries are found.
            if (startIndex >= 0 && endIndex >= 0 && endIndex <= startIndex)
            {
                yield return EndStateMustComeAfterStartStateError;
            }
        }

        private static int BoundaryIndex(StateCategoryLists lists, List<string> orderedStates, string boundary)
        {
            var entry = lists.WorkflowEntryFor(orderedStates, boundary);
            return entry == null ? -1 : orderedStates.IndexOf(entry);
        }

        private static IEnumerable<string> DuplicateNames(IEnumerable<CycleTimeDefinition> definitions)
            => definitions
                .Where(definition => !string.IsNullOrWhiteSpace(definition.Name))
                .GroupBy(definition => definition.Name.Trim(), StringComparer.OrdinalIgnoreCase)
                .Where(group => group.Count() > 1)
                .Select(group => group.Key);
    }
}
