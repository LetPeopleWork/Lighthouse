namespace Lighthouse.Backend.Modules.OrganisationSetup.Domain
{
    /// <summary>
    /// A field a save removes while a default or a Team or Portfolio still reads it, or a write-back mapping still
    /// writes to it. Removing it would leave them pointing at a field that is not there, so the whole save is refused
    /// and says who uses it.
    /// </summary>
    public sealed record AdditionalFieldInUse(string FieldName, IReadOnlyList<string> Defaults, IReadOnlyList<string> Owners, bool WrittenBack)
    {
        public static List<AdditionalFieldInUse> AmongTheRemoved(
            IEnumerable<RemovedAdditionalField> removed,
            IEnumerable<DefaultNamingAField> defaults,
            IEnumerable<OwnerNamingFields> owners,
            IEnumerable<int?> writtenBackFieldIds)
        {
            var allDefaults = defaults.ToList();
            var allOwners = owners.ToList();
            var writtenBack = writtenBackFieldIds.ToHashSet();

            return [.. removed
                .Select(field => new AdditionalFieldInUse(
                    field.DisplayName,
                    [.. allDefaults.Where(theDefault => theDefault.FieldId == field.Id).Select(theDefault => theDefault.Name)],
                    [.. allOwners.Where(owner => owner.OwnFieldIds.Contains(field.Id)).Select(owner => owner.Name)],
                    writtenBack.Contains(field.Id)))
                .Where(field => field.Defaults.Count > 0 || field.Owners.Count > 0 || field.WrittenBack)];
        }

        public static string Refusal(IEnumerable<AdditionalFieldInUse> fieldsInUse)
            => string.Join(" ", fieldsInUse.Select(field => field.Sentence())) + " Nothing was saved.";

        private string Sentence()
        {
            var uses = Uses().ToList();
            var usedBy = uses.Count == 1 ? uses[0] : $"{string.Join(", ", uses[..^1])}, and {uses[^1]}";

            // Only our own words open with a capital: a Team's or Portfolio's name stays as its admin wrote it.
            var opensWithAName = Defaults.Count == 0 && Owners.Count > 0;

            return $"\"{FieldName}\" cannot be removed. {(opensWithAName ? usedBy : char.ToUpperInvariant(usedBy[0]) + usedBy[1..])}.";
        }

        private IEnumerable<string> Uses()
        {
            if (Defaults.Count > 0)
            {
                yield return $"it is {Listed(Defaults.Select(theDefault => $"the {theDefault} default"))}";
            }

            if (Owners.Count > 0)
            {
                yield return Owners.Count == 1 ? $"{Owners[0]} uses it as its own" : $"{Listed(Owners)} use it as their own";
            }

            if (WrittenBack)
            {
                yield return "a write-back mapping writes to it";
            }
        }

        private static string Listed(IEnumerable<string> names)
        {
            var all = names.ToList();
            return all.Count <= 1
                ? string.Concat(all)
                : $"{string.Join(", ", all[..^1])} and {all[^1]}";
        }
    }
}
