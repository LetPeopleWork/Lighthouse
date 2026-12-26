using System.Text.Json;
using System.Text.Json.Nodes;
using Lighthouse.Backend.Models.Reports;

namespace Lighthouse.Backend.Modules.Reports.Domain
{
    /// <summary>
    /// The sections a report stores, read next to the ones this version offers. A later version may have stored sections,
    /// numbers and settings this one cannot name, in any shape: they are left out when read and kept when edited.
    /// </summary>
    public sealed class ReportSections
    {
        private const string IdMember = "id";

        private const string KindMember = "kind";

        private const string MetricKind = "metric";

        private const string SettingsMember = "settings";

        private const string NumbersMember = "numbers";

        private readonly IReadOnlyList<OfferedSection> known;

        private readonly List<StoredEntry> entries;

        private ReportSections(JsonNode? stored, IReadOnlyList<OfferedSection> known)
        {
            Stored = stored;
            this.known = known;
            entries = stored is JsonArray list ? EntriesOf(list, known) : [];
            Sections =
            [
                .. entries.Where(entry => entry.Section is not null).Select(entry => new ReportSection(entry.Section!.Id, NumbersShownBy(entry.Node, entry.Section))),
                .. known.Where(offered => !entries.Exists(entry => entry.Section?.Id == offered.Id)).Select(offered => new ReportSection(offered.Id, offered.Numbers)),
            ];
        }

        /// <summary>Every section this version knows, once: the stored ones in their order, then the others in the order offered.</summary>
        public IReadOnlyList<ReportSection> Sections { get; }

        /// <summary>What the report stores, or null when it stores no sections.</summary>
        public JsonNode? Stored { get; }

        /// <summary>The stored section ids and numbers this version leaves out, a number named with its section.</summary>
        public IReadOnlyList<string> LeftOut() =>
        [
            .. entries.SelectMany(entry => entry.Section is { } offered
                ? UnknownNumbersOf(AsObject(entry.Node), offered).Select(TextOf).OfType<string>().Select(number => $"{offered.Id} {number}")
                : new[] { TextOf(AsObject(entry.Node)?[IdMember]) }.OfType<string>()),
        ];

        public static ReportSections Read(JsonNode? stored, IReadOnlyList<OfferedSection> known) => new(stored, known);

        /// <summary>The sections of a new report, all written out: a later change of the starting numbers must not change a saved report.</summary>
        public static ReportOutcome<ReportSections> Starting(IReadOnlyList<OfferedSection> known, ReportLayoutChoice asked, IReadOnlyList<string> shown)
        {
            var starting = new JsonArray([.. known.Select(offered => WithNumbers(NewEntry(offered), offered, offered.StartingNumbers))]);
            var edited = Read(starting, known).Edited(asked, shown);

            return edited.Status == ReportOutcomeStatus.Done
                ? ReportOutcome<ReportSections>.Done(Read(edited.Value, known))
                : new ReportOutcome<ReportSections>(edited.Status, null, edited.Code);
        }

        /// <summary>
        /// What to store after an edit: the sections asked for in their order, then every stored one the caller did not
        /// name, which includes those it was never shown.
        /// </summary>
        public ReportOutcome<JsonNode?> Edited(ReportLayoutChoice asked, IReadOnlyList<string> shown)
        {
            if (asked.Sections is not { } sections)
            {
                return ReportOutcome<JsonNode?>.Done(Stored);
            }

            if (RefusalOf(sections, shown) is string refusal)
            {
                return ReportOutcome<JsonNode?>.Refused(refusal);
            }

            var named = sections.Select(section => section.Id).ToHashSet(StringComparer.Ordinal);
            return ReportOutcome<JsonNode?>.Done(new JsonArray(
            [
                .. sections.Select(EntryFor),
                .. entries.Where(entry => entry.Section is null || !named.Contains(entry.Section.Id)).Select(entry => entry.Node?.DeepClone()),
            ]));
        }

        private string? RefusalOf(IReadOnlyList<AskedSection> asked, IReadOnlyList<string> shown)
        {
            if (asked.Any(section => Offered(section.Id) is null))
            {
                return ReportRefusalCodes.UnknownSection;
            }

            if (asked.DistinctBy(section => section.Id).Count() != asked.Count)
            {
                return ReportRefusalCodes.DuplicateSection;
            }

            if (asked.Any(section => section.Numbers?.Except(Offered(section.Id)!.Numbers).Any() ?? false))
            {
                return ReportRefusalCodes.UnknownNumber;
            }

            return asked.Any(section => section.Numbers is { Count: 0 } && shown.Contains(section.Id) && Offered(section.Id)!.HasAChoice)
                ? ReportRefusalCodes.NoNumberShown
                : null;
        }

        private JsonObject EntryFor(AskedSection asked)
        {
            var offered = Offered(asked.Id)!;
            var stored = entries.Find(entry => entry.Section?.Id == asked.Id).Node;
            var entry = stored?.DeepClone().AsObject() ?? NewEntry(offered);

            // An entry asked for as it already reads stays as it is, so words a later version wrote there keep their place.
            var isAsStored = stored is not null && asked.Numbers is { } numbers && NumbersShownBy(stored, offered).ToHashSet(StringComparer.Ordinal).SetEquals(numbers);
            return asked.Numbers is null || isAsStored ? entry : WithNumbers(entry, offered, asked.Numbers);
        }

        private OfferedSection? Offered(string id) => known.FirstOrDefault(offered => offered.Id == id);

        private static JsonObject NewEntry(OfferedSection offered) => new() { [IdMember] = offered.Id, [KindMember] = MetricKind };

        private static JsonObject WithNumbers(JsonObject entry, OfferedSection offered, IReadOnlyList<string> numbers)
        {
            if (!offered.HasAChoice)
            {
                return entry;
            }

            var unknown = UnknownNumbersOf(entry, offered).Select(number => number?.DeepClone()).ToList();
            if (AsObject(entry[SettingsMember]) is not JsonObject settings)
            {
                settings = [];
                entry[SettingsMember] = settings;
            }

            settings[NumbersMember] = new JsonArray([.. offered.Numbers.Where(numbers.Contains).Select(number => JsonValue.Create(number)), .. unknown]);
            return entry;
        }

        private static List<StoredEntry> EntriesOf(JsonArray stored, IReadOnlyList<OfferedSection> known)
        {
            var open = known.ToDictionary(offered => offered.Id, StringComparer.Ordinal);
            var entries = new List<StoredEntry>();
            foreach (var node in stored)
            {
                // A section stored twice is read from its first entry; the second is only kept.
                entries.Add(new StoredEntry(node, IdOfAMetric(node) is string id && open.Remove(id, out var offered) ? offered : null));
            }

            return entries;
        }

        private static string? IdOfAMetric(JsonNode? node)
            => AsObject(node) is { } entry && TextOf(entry[KindMember]) == MetricKind ? TextOf(entry[IdMember]) : null;

        private static IReadOnlyList<string> NumbersShownBy(JsonNode? node, OfferedSection offered)
        {
            var stored = NumbersIn(AsObject(node)).Select(TextOf).ToHashSet(StringComparer.Ordinal);
            var shown = offered.Numbers.Where(stored.Contains).ToList();
            return shown.Count > 0 ? shown : offered.Numbers;
        }

        private static IEnumerable<JsonNode?> UnknownNumbersOf(JsonObject? entry, OfferedSection offered)
            => NumbersIn(entry).Where(number => TextOf(number) is not string text || !offered.Numbers.Contains(text));

        private static IEnumerable<JsonNode?> NumbersIn(JsonObject? entry)
            => AsObject(entry?[SettingsMember])?[NumbersMember] as JsonArray ?? [];

        private static string? TextOf(JsonNode? node) => node is JsonValue value && value.TryGetValue(out string? text) ? text : null;

        // Looking a member up in an object that names one twice throws, and such an object must not stop a report from opening.
        private static JsonObject? AsObject(JsonNode? node)
            => node is JsonObject entry && NamesEachMemberOnce(entry) ? entry : null;

        private static bool NamesEachMemberOnce(JsonObject entry)
        {
            var names = JsonSerializer.SerializeToElement(entry).EnumerateObject().Select(member => member.Name).ToList();
            return names.Distinct(StringComparer.Ordinal).Count() == names.Count;
        }

        private readonly record struct StoredEntry(JsonNode? Node, OfferedSection? Section);
    }
}
