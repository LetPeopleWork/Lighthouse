using System.Text.Json.Nodes;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Reports.Domain;

namespace Lighthouse.Backend.Tests.Modules.Reports.Domain
{
    /// <summary>
    /// What holds for any sections a report may store, a later version's included: reading names every known section once,
    /// and an edit keeps the sections, numbers and settings this version does not know. Settings or numbers in a shape it
    /// cannot read at all are kept only until somebody changes the numbers of that section, which then take their place.
    /// Checked over a fixed list of made-up rows and edits, each named by its number when it fails.
    /// </summary>
    [TestFixture]
    public class ReportSectionsTest
    {
        private const int GeneratedCases = 500;

        private static readonly OfferedSection CycleTime = new("cycle-time", ["p95", "p85", "p70", "p50"], ["p85", "p50"]);

        private static readonly OfferedSection Wip = new("wip", ["average", "median", "min", "max"], ["median", "max"]);

        private static readonly OfferedSection Throughput = new("throughput", ["total", "perDay"], ["total", "perDay"]);

        private static readonly OfferedSection Arrivals = OfferedSection.WithoutAChoice("arrivals");

        private static readonly OfferedSection[] Known = [CycleTime, Wip, Throughput, Arrivals];

        private static readonly string[] UnknownNumbers = ["\"p99\"", "\"trend\"", "7", "null", """{"percentile":80}"""];

        private static readonly string[] ShapesOfSettings = ["\"p85\"", "[]", "null", "true", """{"numbers":"p85"}""", """{"numbers":{"p85":true},"showTrend":true}"""];

        private static readonly string[] EntriesOfNoKnownSection =
        [
            """{"id":"chart-1","kind":"chart","settings":{"chart":"scatterplot","numbers":["p85"]}}""",
            """{"id":"wip","kind":"item-list","settings":{"numbers":["max"]}}""",
            """{"id":"signals","kind":"metric","settings":{"numbers":["total"]}}""",
            """{"id":"wip"}""",
            """{"kind":"metric"}""",
            """{"id":7,"kind":"metric"}""",
            "\"wip\"",
            "null",
            "3",
        ];

        [Test]
        public void Every_known_section_is_read_once_the_stored_ones_first_and_shows_numbers_its_metric_has()
        {
            using (Assert.EnterMultipleScope())
            {
                foreach (var made in EveryCase())
                {
                    var read = ReportSections.Read(made.Stored(), Known).Sections;

                    var stored = made.Entries.Select(entry => entry.ReadAs).OfType<OfferedSection>().ToList();
                    Assert.That(read.Select(section => section.Id), Is.EqualTo(stored.Concat(Known.Except(stored)).Select(offered => offered.Id)), $"the sections read from {made}");
                    foreach (var section in read)
                    {
                        var offered = Known.Single(candidate => candidate.Id == section.Id);
                        Assert.That(section.Numbers, Is.EqualTo(offered.Numbers.Where(section.Numbers.Contains)), $"the numbers of {section.Id} in the metric's order, in {made}");
                        Assert.That(section.Numbers.Count > 0, Is.EqualTo(offered.HasAChoice), $"{section.Id} shows a number wherever it has some, in {made}");
                    }
                }
            }
        }

        [Test]
        public void An_edit_keeps_every_section_number_and_setting_this_version_does_not_know()
        {
            using (Assert.EnterMultipleScope())
            {
                foreach (var made in EveryCase())
                {
                    var after = Edited(made, made.Asked);

                    Assert.That(TextsOf(EntriesOfNobody(after)), Is.EqualTo(TextsOf(made.Entries.Where(entry => entry.ReadAs is null).Select(entry => entry.Node()))), $"the entries nobody was shown, in {made}");
                    foreach (var before in made.Entries.Where(entry => entry.ReadAs is not null && entry.HasReadableSettings))
                    {
                        var settings = TheEntryOf(after, before.ReadAs!)?["settings"];
                        Assert.That(settings?["showTrend"]?.GetValue<bool>(), Is.EqualTo(before.ShowsTrend ? true : null), $"the unknown setting of {before.ReadAs!.Id}, in {made}");
                        Assert.That(TextsOf((settings?["numbers"] as JsonArray ?? []).Where(number => !IsANumberOf(before.ReadAs, number))), Is.EqualTo(before.NumbersNotKnown), $"the unknown numbers of {before.ReadAs.Id}, in {made}");
                    }
                }
            }
        }

        [Test]
        public void Settings_in_a_shape_this_version_cannot_read_stay_until_the_numbers_of_their_section_are_changed()
        {
            using (Assert.EnterMultipleScope())
            {
                foreach (var made in EveryCase())
                {
                    var after = Edited(made, made.Asked);

                    foreach (var before in made.Entries.Where(entry => entry.ReadAs is not null && !entry.HasReadableSettings))
                    {
                        var section = before.ReadAs!;
                        var entry = TheEntryOf(after, section);
                        if (made.Asked.Sections?.FirstOrDefault(asked => asked.Id == section.Id)?.Numbers is not { } numbers || numbers.Count == section.Numbers.Count)
                        {
                            Assert.That(TextOf(entry), Is.EqualTo(before.Json), $"{section.Id}, whose numbers nobody changed, in {made}");
                            continue;
                        }

                        Assert.That(TextsOf(entry?["settings"]?["numbers"] as JsonArray ?? [null]), Is.EqualTo(section.Numbers.Where(numbers.Contains).Select(number => $"\"{number}\"")), $"the numbers chosen for {section.Id}, in {made}");
                        Assert.That(entry?["settings"]?["showTrend"]?.GetValue<bool>(), Is.EqualTo(before.ShowsTrend ? true : null), $"the setting beside the numbers of {section.Id}, in {made}");
                    }
                }
            }
        }

        [Test]
        public void An_edit_that_changes_no_number_leaves_every_stored_entry_as_it_was()
        {
            using (Assert.EnterMultipleScope())
            {
                foreach (var made in EveryCase())
                {
                    var asRead = ReportSections.Read(made.Stored(), Known).Sections.Select(section => new AskedSection(section.Id, section.Numbers)).ToList();

                    var untouched = Edited(made, ReportLayoutChoice.NotNamed);
                    var askedAsRead = Edited(made, new ReportLayoutChoice(asRead));

                    Assert.That(TextOf(untouched), Is.EqualTo(TextOf(made.Stored())), $"an edit that names no sections, in {made}");
                    foreach (var before in made.Entries.Where(entry => entry.ReadAs is not null))
                    {
                        Assert.That(TextOf(TheEntryOf(askedAsRead, before.ReadAs!)), Is.EqualTo(before.Json), $"{before.ReadAs!.Id} asked for with the numbers it reads as, in {made}");
                    }
                }
            }
        }

        [Test]
        public void An_edit_reads_back_as_asked_with_the_sections_it_did_not_name_as_before()
        {
            using (Assert.EnterMultipleScope())
            {
                foreach (var made in EveryCase())
                {
                    var before = ReportSections.Read(made.Stored(), Known).Sections;
                    var asked = made.Asked.Sections ?? [];

                    var after = ReportSections.Read(Edited(made, made.Asked), Known).Sections;

                    var expected = asked
                        .Select(section => Reading(section, before.Single(candidate => candidate.Id == section.Id)))
                        .Concat(before.Where(section => !asked.Any(named => named.Id == section.Id)).Select(section => Written(section.Id, section.Numbers)));
                    Assert.That(after.Select(section => Written(section.Id, section.Numbers)), Is.EqualTo(expected), $"the sections after {made}");
                }
            }
        }

        [Test]
        public void A_hidden_section_may_show_no_number_and_then_reads_as_every_one()
        {
            var edited = ReportSections.Read(null, Known).Edited(new ReportLayoutChoice([new AskedSection("wip", [])]), ["cycle-time"]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(TextOf(edited.Value), Is.EqualTo("""[{"id":"wip","kind":"metric","settings":{"numbers":[]}}]"""));
                Assert.That(ReportSections.Read(edited.Value, Known).Sections[0].Numbers, Is.EqualTo(Wip.Numbers));
            }
        }

        [Test]
        public void A_shown_section_that_offers_no_numbers_may_name_none()
        {
            var edited = ReportSections.Read(null, Known).Edited(new ReportLayoutChoice([new AskedSection("arrivals", [])]), ["arrivals"]);

            Assert.That((edited.Code, TextOf(edited.Value)), Is.EqualTo(((string?)null, """[{"id":"arrivals","kind":"metric"}]""")));
        }

        [Test]
        public void A_hidden_section_is_refused_a_number_its_metric_does_not_have()
        {
            var edited = ReportSections.Read(null, Known).Edited(new ReportLayoutChoice([new AskedSection("wip", ["median", "p85"])]), ["cycle-time"]);

            Assert.That((edited.Status, edited.Code), Is.EqualTo((ReportOutcomeStatus.Refused, ReportRefusalCodes.UnknownNumber)));
        }

        [TestCase("""[{"id":"wip","id":"wip","kind":"metric","settings":{"numbers":["max"]}}]""", TestName = "An entry that names a member twice says nothing about any section")]
        [TestCase("""[{"id":"wip","kind":"metric","settings":{"numbers":["max"],"numbers":["min"]}}]""", TestName = "Settings that name their numbers twice mean every number")]
        public void An_object_that_names_a_member_twice_does_not_stop_the_report_from_opening(string stored)
        {
            var sections = ReportSections.Read(JsonNode.Parse(stored), Known);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(sections.Sections.Single(section => section.Id == "wip").Numbers, Is.EqualTo(Wip.Numbers));
                Assert.That(sections.Edited(new ReportLayoutChoice([new AskedSection("cycle-time", ["p50"])]), ["cycle-time"]).Value?.ToJsonString(), Does.Contain(stored[1..^1]));
            }
        }

        [Test]
        public void What_is_left_out_is_named_a_number_with_its_section()
        {
            var stored = JsonNode.Parse("""[{"id":"chart-1","kind":"chart"},{"id":"wip","kind":"metric","settings":{"numbers":["median","p99",7]}},null]""");

            Assert.That(ReportSections.Read(stored, Known).LeftOut(), Is.EqualTo(LeftOutOfTheReading));
        }

        private static readonly string[] LeftOutOfTheReading = ["chart-1", "wip p99"];

        // --- Made-up rows and edits ---

        /// <summary>One stored entry with what the test knows about it because it made it.</summary>
        private sealed record MadeEntry(string Json, OfferedSection? ReadAs, bool HasReadableSettings, bool ShowsTrend, IReadOnlyList<string> NumbersNotKnown)
        {
            public JsonNode? Node() => JsonNode.Parse(Json);
        }

        private sealed record MadeCase(string Name, IReadOnlyList<MadeEntry>? Row, ReportLayoutChoice Asked)
        {
            public IReadOnlyList<MadeEntry> Entries => Row ?? [];

            public JsonArray? Stored() => Row is null ? null : new JsonArray([.. Row.Select(entry => entry.Node())]);

            public override string ToString()
                => $"{Name}: {TextOf(Stored())} asked for {string.Join(", ", Asked.Sections?.Select(section => Written(section.Id, section.Numbers)) ?? ["no sections"])}";
        }

        private static IEnumerable<MadeCase> EveryCase()
        {
            var betweenTwoKnownOnes = new[] { AnEntryOf(Wip, "\"median\""), AnUnknownEntry(EntriesOfNoKnownSection[0]), AnEntryOf(CycleTime, "\"p85\"", "\"p99\"") };
            yield return new MadeCase("an edit without sections", betweenTwoKnownOnes, ReportLayoutChoice.NotNamed);
            yield return new MadeCase("an unknown section between two known ones", betweenTwoKnownOnes, new ReportLayoutChoice([new AskedSection("cycle-time", null), new AskedSection("wip", null)]));
            yield return new MadeCase("an unknown number beside a changed one", betweenTwoKnownOnes, new ReportLayoutChoice([new AskedSection("cycle-time", ["p50"])]));

            foreach (var entry in ShapesOfSettings.Select(settings => AnEntryWithSettings(CycleTime, settings)))
            {
                yield return new MadeCase("settings in a later shape beside a changed section", [entry, AnEntryOf(Wip, "\"median\"")], new ReportLayoutChoice([new AskedSection("cycle-time", null), new AskedSection("wip", ["max"])]));
                yield return new MadeCase("settings in a later shape whose numbers are changed", [entry], new ReportLayoutChoice([new AskedSection("cycle-time", ["p50"])]));
            }

            for (var seed = 1; seed <= GeneratedCases; seed++)
            {
                var random = new Random(seed);
                yield return new MadeCase($"case {seed}", random.Next(8) == 0 ? null : ARow(random), AnEdit(random));
            }
        }

        private static List<MadeEntry> ARow(Random random)
        {
            var row = new List<MadeEntry>();
            var length = random.Next(8);
            for (var place = 0; place < length; place++)
            {
                if (random.Next(3) == 0)
                {
                    row.Add(AnUnknownEntry(EntriesOfNoKnownSection[random.Next(EntriesOfNoKnownSection.Length)]));
                    continue;
                }

                var entry = AnEntry(random, Known[random.Next(Known.Length)]);
                row.Add(row.Exists(earlier => earlier.ReadAs == entry.ReadAs) ? AnUnknownEntry(entry.Json) : entry);
            }

            return row;
        }

        private static MadeEntry AnEntry(Random random, OfferedSection section)
        {
            if (random.Next(4) == 0)
            {
                return AnEntryWithSettings(section, ShapesOfSettings[random.Next(ShapesOfSettings.Length)]);
            }

            var numbers = Some(random, [.. section.Numbers.Select(number => $"\"{number}\""), .. UnknownNumbers], most: 4);
            return AnEntryOf(section, random.Next(2) == 0, numbers);
        }

        private static MadeEntry AnEntryWithSettings(OfferedSection section, string settings)
            => new($$"""{"id":"{{section.Id}}","kind":"metric","settings":{{settings}}}""", section, HasReadableSettings: false, ShowsTrend: settings.Contains("showTrend"), []);

        private static MadeEntry AnEntryOf(OfferedSection section, params string[] numbers) => AnEntryOf(section, showsTrend: false, numbers);

        private static MadeEntry AnEntryOf(OfferedSection section, bool showsTrend, IReadOnlyList<string> numbers)
            => new(
                $$"""{"id":"{{section.Id}}","kind":"metric","settings":{"numbers":[{{string.Join(',', numbers)}}]""" + (showsTrend ? ",\"showTrend\":true}}" : "}}"),
                section,
                HasReadableSettings: true,
                showsTrend,
                [.. numbers.Where(number => !IsANumberOf(section, JsonNode.Parse(number)))]);

        private static MadeEntry AnUnknownEntry(string json) => new(json, null, HasReadableSettings: false, ShowsTrend: false, []);

        private static ReportLayoutChoice AnEdit(Random random)
            => random.Next(5) == 0
                ? ReportLayoutChoice.NotNamed
                : new ReportLayoutChoice([.. Some(random, Known, most: Known.Length).Select(section => new AskedSection(section.Id, random.Next(3) == 0 ? null : Some(random, section.Numbers, most: 4)))]);

        private static List<T> Some<T>(Random random, IReadOnlyList<T> from, int most)
            => [.. from.OrderBy(_ => random.Next()).Take(random.Next(Math.Min(most, from.Count) + 1))];

        // --- Reading what an edit left ---

        private static JsonNode? Edited(MadeCase made, ReportLayoutChoice asked)
        {
            var edited = ReportSections.Read(made.Stored(), Known).Edited(asked, shown: []);
            Assert.That(edited.Status, Is.EqualTo(ReportOutcomeStatus.Done), $"the edit is allowed, in {made}");
            return edited.Value;
        }

        private static JsonNode? TheEntryOf(JsonNode? sections, OfferedSection section)
            => (sections as JsonArray)?.FirstOrDefault(node => IsAnEntryOf(section, node));

        private static List<JsonNode?> EntriesOfNobody(JsonNode? sections)
        {
            var nodes = (sections as JsonArray ?? []).ToList();
            foreach (var section in Known)
            {
                var place = nodes.FindIndex(node => IsAnEntryOf(section, node));
                if (place >= 0)
                {
                    nodes.RemoveAt(place);
                }
            }

            return nodes;
        }

        private static bool IsAnEntryOf(OfferedSection section, JsonNode? node)
            => node is JsonObject && TextOf(node["id"]) == $"\"{section.Id}\"" && TextOf(node["kind"]) == "\"metric\"";

        private static bool IsANumberOf(OfferedSection section, JsonNode? number) => section.Numbers.Any(offered => TextOf(number) == $"\"{offered}\"");

        private static string Reading(AskedSection asked, ReportSection before)
            => Written(asked.Id, asked.Numbers is null ? before.Numbers : InTheMetricsOrder(asked.Id, asked.Numbers));

        private static IReadOnlyList<string> InTheMetricsOrder(string id, IReadOnlyList<string> numbers)
        {
            var offered = Known.Single(section => section.Id == id).Numbers;
            return numbers.Count == 0 ? offered : [.. offered.Where(numbers.Contains)];
        }

        private static string Written(string id, IReadOnlyList<string>? numbers) => numbers is null ? id : $"{id}[{string.Join(' ', numbers)}]";

        private static string TextOf(JsonNode? node) => node?.ToJsonString() ?? "null";

        private static List<string> TextsOf(IEnumerable<JsonNode?> nodes) => [.. nodes.Select(TextOf)];
    }
}
