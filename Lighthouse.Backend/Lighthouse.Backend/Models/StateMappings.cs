namespace Lighthouse.Backend.Models
{
    /// <summary>
    /// The state mappings of a Team or Portfolio. A save builds them with <see cref="Taking"/>, which refuses what the
    /// rules refuse with every text at once; mappings already in the database are read with <see cref="Stored"/>,
    /// which never refuses, so an old unit that breaks a rule still loads, lists and charts.
    /// </summary>
    public sealed class StateMappings
    {
        private const string OneCategoryAdvice = "Keep a mapping's states in one category.";

        private StateMappings(IReadOnlyList<StateMapping> items)
        {
            Items = items;
        }

        public IReadOnlyList<StateMapping> Items { get; }

        /// <summary>
        /// Judges the mappings a save sends against the lists and wait states sent with them. An owner stored before these
        /// rules existed may already break them, and refusing what it sends back unchanged would block every unrelated save,
        /// so only a mapping or a list entry this save adds or changes is judged against what <paramref name="held"/> holds.
        /// </summary>
        /// <param name="sent">The mappings as the user typed them, untrimmed, so a refusal can quote them.</param>
        /// <param name="held">The stored unit that is saved; null when the unit is created, which forgives nothing.</param>
        /// <exception cref="InvalidValuesException">A rule is broken; the texts are in the order own errors, shadowing, chain, category, wait states.</exception>
        public static StateMappings Taking(List<StateMapping> sent, StateCategoryLists lists, List<string> waitStates, WorkTrackingSystemOptionsOwner? held)
        {
            var heldMappings = held?.StateMappings ?? [];
            bool HasChanged(StateMapping mapping) => IsChanged(mapping, heldMappings);

            var errors = OwnErrors(sent);
            errors.AddRange(ShadowingErrors(lists, held?.CategoryLists(), HasChanged));
            errors.AddRange(ChainErrors(sent, HasChanged));
            errors.AddRange(sent
                .Where(mapping => !string.IsNullOrWhiteSpace(mapping.Name) && HasChanged(mapping))
                .SelectMany(mapping => CategoryErrors(lists, mapping)));
            errors.AddRange(WaitStateErrors(waitStates, sent, held?.WaitStates ?? [], HasChanged));

            if (errors.Count > 0)
            {
                throw new InvalidValuesException(errors);
            }

            return new StateMappings([.. sent.Select(mapping => new StateMapping
            {
                Name = mapping.Name.Trim(),
                States = [.. mapping.States.Select(state => state.Trim())],
            })]);
        }

        public static StateMappings Stored(IReadOnlyList<StateMapping> stored) => new([.. stored]);

        private static List<string> OwnErrors(List<StateMapping> mappings)
        {
            var errors = new List<string>();

            foreach (var mapping in mappings)
            {
                if (string.IsNullOrWhiteSpace(mapping.Name))
                {
                    errors.Add("A state mapping name is required.");
                }

                if (mapping.States is null || mapping.States.Count == 0)
                {
                    errors.Add($"State mapping '{mapping.Name}' must contain at least one state.");
                }
            }

            var duplicateNames = mappings
                .Where(m => !string.IsNullOrWhiteSpace(m.Name))
                .GroupBy(m => m.Name.Trim(), StringComparer.OrdinalIgnoreCase)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key)
                .ToList();

            foreach (var duplicateName in duplicateNames)
            {
                errors.Add($"Duplicate state mapping name '{duplicateName}'.");
            }

            var allSourceStates = mappings
                .SelectMany(m => (m.States ?? []).Select(s => new { MappingName = m.Name, State = s }))
                .ToList();

            var duplicateSourceStates = allSourceStates
                .GroupBy(x => x.State?.Trim(), StringComparer.OrdinalIgnoreCase)
                .Where(g => g.Count() > 1)
                .ToList();

            foreach (var duplicate in duplicateSourceStates)
            {
                var involvedMappings = string.Join(", ", duplicate.Select(d => $"'{d.MappingName}'").Distinct());
                errors.Add($"Source state '{duplicate.Key}' appears in multiple mappings: {involvedMappings}.");
            }

            return errors;
        }

        private static IEnumerable<string> ShadowingErrors(StateCategoryLists lists, StateCategoryLists? storedLists, Func<StateMapping, bool> isChanged)
            => lists.StoredLists().SelectMany(list => list.States
                .Where(entry => !string.IsNullOrWhiteSpace(entry))
                .Where(entry => lists.ClassifyListEntry(list.States, entry) == ListEntryKind.Shadowing)
                .Where(entry => isChanged(lists.GroupNamed(entry)!) || !WasListed(storedLists, list.Category, entry))
                .Select(entry => ShadowingSentence(lists, list.Category, entry)));

        private static bool WasListed(StateCategoryLists? storedLists, StateCategories category, string entry)
            => storedLists?.StoredStatesOf(category).Any(listed => StateCategoryLists.IsSameState(listed, entry)) ?? false;

        private static string ShadowingSentence(StateCategoryLists lists, StateCategories category, string entry)
        {
            var name = lists.GroupNamed(entry)!.Name.Trim();
            var state = entry.Trim();

            // In Doing the user may have meant to group the state too, so the settings page offers that fix there.
            return category == StateCategories.Doing
                ? $"Mapping \"{name}\" has the same name as the Doing state \"{state}\". Add \"{name}\" to this mapping to group it, or choose another name."
                : $"Mapping \"{name}\" has the same name as the {LabelOf(category)} state \"{state}\". Choose another name.";
        }

        private static IEnumerable<string> ChainErrors(List<StateMapping> mappings, Func<StateMapping, bool> isChanged)
            => from named in mappings
               where !string.IsNullOrWhiteSpace(named.Name)
               from grouping in mappings
               where !ReferenceEquals(named, grouping) && StateCategoryLists.MembersOf(grouping).Exists(state => StateCategoryLists.IsSameState(state, named.Name))
               where isChanged(named) || isChanged(grouping)
               select $"Mapping \"{named.Name.Trim()}\" has the same name as a state grouped by mapping \"{grouping.Name.Trim()}\". Choose another name.";

        // An item's history records a mapping's name, never the states inside it, so a wait state naming one of
        // those states would make all the mapping's time wait.
        private static IEnumerable<string> WaitStateErrors(List<string> waitStates, List<StateMapping> mappings, List<string> storedWaitStates, Func<StateMapping, bool> isChanged)
            => from waitState in waitStates
               where !string.IsNullOrWhiteSpace(waitState)
               let mapping = mappings.Find(mapping =>
                   !string.IsNullOrWhiteSpace(mapping.Name)
                   && !StateCategoryLists.IsSameState(mapping.Name, waitState)
                   && StateCategoryLists.MembersOf(mapping).Exists(state => StateCategoryLists.IsSameState(state, waitState)))
               where mapping != null
               where isChanged(mapping) || !storedWaitStates.Exists(stored => StateCategoryLists.IsSameState(stored, waitState))
               select $"Wait state \"{waitState.Trim()}\" is part of the mapping \"{mapping.Name.Trim()}\". Use \"{mapping.Name.Trim()}\" as the wait state instead.";

        private static bool IsChanged(StateMapping mapping, IReadOnlyCollection<StateMapping> storedMappings)
            => !storedMappings.Any(stored =>
                StateCategoryLists.IsSameState(stored.Name, mapping.Name)
                && HoldTheSameStates(StateCategoryLists.MembersOf(stored), StateCategoryLists.MembersOf(mapping)));

        private static bool HoldTheSameStates(List<string> left, List<string> right)
            => left.TrueForAll(state => right.Exists(other => StateCategoryLists.IsSameState(state, other)))
               && right.TrueForAll(state => left.Exists(other => StateCategoryLists.IsSameState(state, other)));

        private static IEnumerable<string> CategoryErrors(StateCategoryLists lists, StateMapping mapping)
        {
            var normalisedLists = lists.StoredLists()
                .Select(list => (list.Category, States: lists.NormalisedStatesFor(list.States)))
                .ToList();

            var placed = StateCategoryLists.MembersOf(mapping)
                .Select(state => new PlacedState(state.Trim(), normalisedLists
                    .Where(list => list.States.Exists(listed => StateCategoryLists.IsSameState(listed, state)))
                    .Select(list => list.Category)
                    .ToList()))
                .Where(entry => entry.Categories.Count > 0)
                .ToList();

            var name = mapping.Name.Trim();
            var inSeveral = placed.Find(entry => entry.Categories.Count > 1);

            if (inSeveral != null)
            {
                return [$"Mapping \"{name}\" groups \"{inSeveral.State}\", which is in {ListedCategories(inSeveral.Categories)}. {OneCategoryAdvice}"];
            }

            var first = placed.FirstOrDefault();
            var other = placed.Find(entry => entry.Categories[0] != first?.Categories[0]);

            if (first == null || other == null)
            {
                return [];
            }

            return [$"Mapping \"{name}\" groups states from different categories: \"{first.State}\" is in {LabelOf(first.Categories[0])} and \"{other.State}\" is in {LabelOf(other.Categories[0])}. {OneCategoryAdvice}"];
        }

        private static string ListedCategories(List<StateCategories> categories)
        {
            var labels = categories.Select(LabelOf).ToList();

            return labels.Count == 2
                ? $"both {labels[0]} and {labels[1]}"
                : $"{string.Join(", ", labels[..^1])} and {labels[^1]}";
        }

        private static string LabelOf(StateCategories category) => category switch
        {
            StateCategories.ToDo => "To Do",
            StateCategories.Doing => "Doing",
            _ => "Done",
        };

        private sealed record PlacedState(string State, List<StateCategories> Categories);
    }
}
