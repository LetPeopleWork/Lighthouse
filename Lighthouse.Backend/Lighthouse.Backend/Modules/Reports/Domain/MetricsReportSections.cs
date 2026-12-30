using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Reports;

namespace Lighthouse.Backend.Modules.Reports.Domain
{
    /// <summary>
    /// The charts of a metrics report in their order, each with an id no other section of the report has. A later version may
    /// have stored kinds, charts and settings this one cannot name: they are left out when read and kept when edited.
    /// </summary>
    public sealed class MetricsReportSections
    {
        private const string IdMember = "id";

        private const string KindMember = "kind";

        private const string ChartKind = "chart";

        private const string SettingsMember = "settings";

        private const string ChartMember = "chart";

        private const string TitleMember = "title";

        private const string ShowChartMember = "showChart";

        private const string IdPrefix = "s";

        private readonly IReadOnlyList<StoredEntry> entries;

        private readonly LevelRole role;

        private MetricsReportSections(IReadOnlyList<StoredEntry> entries, LevelRole role)
        {
            this.entries = entries;
            this.role = role;
            Sections = [.. entries.Select(entry => entry.Section).OfType<MetricsReportSection>()];
        }

        /// <summary>The sections a unit of this level can show.</summary>
        public IReadOnlyList<MetricsReportSection> Sections { get; }

        /// <summary>The ids of all that is stored, those of sections this version does not show included.</summary>
        public IReadOnlyList<string> StoredIds() => [.. entries.Select(entry => TextOf(entry.Node, IdMember)).OfType<string>()];

        public static ReportOutcome<MetricsReportSections> New(IReadOnlyList<AskedMetricsSection> asked, LevelRole role)
            => new MetricsReportSections([], role).Edited(asked);

        /// <summary>The stored sections, with those a unit of this level can show. Of two with one id the first is shown.</summary>
        public static MetricsReportSections Read(JsonElement stored, LevelRole role)
            => new(stored.ValueKind == JsonValueKind.Array ? EntriesOf(stored, role) : [], role);

        /// <summary>
        /// The sections after an edit: those asked for in their order, then every stored one this version does not show, which the
        /// caller could not name. A shown one that is not named was removed.
        /// </summary>
        public ReportOutcome<MetricsReportSections> Edited(IReadOnlyList<AskedMetricsSection> asked)
        {
            if (RefusalOf(asked) is string refusal)
            {
                return ReportOutcome<MetricsReportSections>.Refused(refusal);
            }

            var highest = HighestNumber();
            var named = new List<StoredEntry>();
            foreach (var section in asked)
            {
                var entry = section.Id is string id ? Shown(id)!.Value : NewEntry($"{IdPrefix}{++highest}", section.Chart);
                named.Add(Changed(entry, section));
            }

            return ReportOutcome<MetricsReportSections>.Done(new MetricsReportSections([.. named, .. entries.Where(entry => entry.Section is null)], role));
        }

        public JsonElement Stored() => JsonSerializer.SerializeToElement(entries.Select(entry => entry.Node));

        private string? RefusalOf(IReadOnlyList<AskedMetricsSection> asked)
        {
            if (asked.Count == 0)
            {
                return ReportRefusalCodes.NoSection;
            }

            // What is stored with a section was chosen for its chart, so naming it with another one is naming a section that is not there.
            var stored = asked.Where(section => section.Id is not null).ToList();
            if (stored.Exists(section => Shown(section.Id!)?.Section?.Chart != section.Chart))
            {
                return ReportRefusalCodes.UnknownSection;
            }

            if (stored.DistinctBy(section => section.Id).Count() != stored.Count)
            {
                return ReportRefusalCodes.DuplicateSection;
            }

            return ChartRefusalOf([.. asked.Where(section => section.Id is null).Select(section => section.Chart)])
                ?? asked.Select(ContentRefusalOf).FirstOrDefault(refusal => refusal is not null);
        }

        private string? ContentRefusalOf(AskedMetricsSection section)
        {
            if (section.Title?.Trim().Length > Report.LongestName)
            {
                return ReportRefusalCodes.TitleTooLong;
            }

            return SettingsRefusalOf(section) ?? ListRefusalOf(section) ?? (ShowsNothing(section) ? ReportRefusalCodes.SectionShowsNothing : null);
        }

        private string? SettingsRefusalOf(AskedMetricsSection section)
        {
            if (section.Settings is not JsonElement asked)
            {
                return null;
            }

            var settings = MetricsReportChartSettings.For(section.Chart, asked);
            return settings.Code ?? settings.Value!.RefusalOn(role);
        }

        private string? ListRefusalOf(AskedMetricsSection section)
            => section.List is { ValueKind: not JsonValueKind.Null } asked ? MetricsReportList.For(section.Chart, role, asked).Code : null;

        // Judged as the section would be stored: what is not named stays as it is.
        private bool ShowsNothing(AskedMetricsSection asked)
        {
            var stored = asked.Id is string id ? Shown(id)!.Value.Node.GetProperty(SettingsMember) : (JsonElement?)null;
            var chart = asked.ShowChart ?? (stored is not { } before || ShowsChart(before));
            var list = asked.List is { } named
                ? named.ValueKind != JsonValueKind.Null
                : stored is { } kept && kept.TryGetProperty(MetricsReportList.Member, out var listed) && listed.ValueKind == JsonValueKind.Object;
            return !chart && !list;
        }

        private static bool ShowsChart(JsonElement settings)
            => !settings.TryGetProperty(ShowChartMember, out var shown) || shown.ValueKind != JsonValueKind.False;

        // A section of which only the chart and the id are named keeps its stored entry untouched.
        private StoredEntry Changed(StoredEntry entry, AskedMetricsSection asked)
        {
            if (asked is { Title: null, Settings: null, ShowChart: null, List: null })
            {
                return entry;
            }

            var node = JsonObject.Create(entry.Node)!;
            if (asked.Title?.Trim() is { Length: > 0 } title)
            {
                node[TitleMember] = title;
            }
            else if (asked.Title is not null)
            {
                node.Remove(TitleMember);
            }

            WriteWhatIsDrawn(asked, node[SettingsMember]!.AsObject());
            var written = JsonSerializer.SerializeToElement(node);
            return new StoredEntry(written, ChartSectionIn(written, role));
        }

        private void WriteWhatIsDrawn(AskedMetricsSection asked, JsonObject stored)
        {
            if (asked.Settings is JsonElement settings)
            {
                MetricsReportChartSettings.For(asked.Chart, settings).Value!.WriteInto(asked.Chart, stored);
            }

            if (asked.ShowChart is bool shown)
            {
                stored[ShowChartMember] = shown;
            }

            if (asked.List is { ValueKind: JsonValueKind.Null })
            {
                stored.Remove(MetricsReportList.Member);
            }
            else if (asked.List is JsonElement list)
            {
                MetricsReportList.For(asked.Chart, role, list).Value!.WriteInto(asked.Chart, role, stored);
            }
        }

        private string? ChartRefusalOf(IReadOnlyList<string> charts)
        {
            if (!charts.All(ReportChartCatalog.Knows))
            {
                return ReportRefusalCodes.UnknownChart;
            }

            var offered = ReportChartCatalog.ChartsOn(role);
            return charts.All(chart => offered.Contains(chart)) ? null : ReportRefusalCodes.ChartNotOnThisLevel;
        }

        private StoredEntry? Shown(string id)
            => entries.Where(entry => entry.Section?.Id == id).Select(entry => (StoredEntry?)entry).FirstOrDefault();

        // Counted over every stored section, or a new one could get the id of one this version does not show.
        private long HighestNumber() => StoredIds().Select(NumberIn).DefaultIfEmpty().Max();

        private static long NumberIn(string id)
            => id.StartsWith(IdPrefix, StringComparison.Ordinal) && long.TryParse(id.AsSpan(IdPrefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var number)
                ? number
                : 0;

        private static StoredEntry NewEntry(string id, string chart) => new(
            JsonSerializer.SerializeToElement(new JsonObject
            {
                [IdMember] = id,
                [KindMember] = ChartKind,
                [SettingsMember] = new JsonObject { [ChartMember] = chart },
            }),
            new MetricsReportSection(id, chart));

        private static List<StoredEntry> EntriesOf(JsonElement stored, LevelRole role)
        {
            var offered = ReportChartCatalog.ChartsOn(role);
            var shown = new HashSet<string>(StringComparer.Ordinal);
            var entries = new List<StoredEntry>();
            foreach (var node in stored.EnumerateArray())
            {
                entries.Add(new StoredEntry(node, ChartSectionIn(node, role) is { } section && offered.Contains(section.Chart) && shown.Add(section.Id) ? section : null));
            }

            return entries;
        }

        private static MetricsReportSection? ChartSectionIn(JsonElement entry, LevelRole role)
            => TextOf(entry, KindMember) == ChartKind
                && TextOf(entry, IdMember) is string id
                && entry.TryGetProperty(SettingsMember, out var settings)
                && TextOf(settings, ChartMember) is string chart
                    ? new MetricsReportSection(id, chart, TitleOf(entry), MetricsReportChartSettings.Read(chart, settings), ShowsChart(settings), MetricsReportList.Read(chart, role, settings))
                    : null;

        private static string? TitleOf(JsonElement entry)
            => TextOf(entry, TitleMember) is string title && !string.IsNullOrWhiteSpace(title) ? title : null;

        private static string? TextOf(JsonElement entry, string member)
            => entry.ValueKind == JsonValueKind.Object && entry.TryGetProperty(member, out var text) && text.ValueKind == JsonValueKind.String
                ? text.GetString()
                : null;

        /// <summary>A section exactly as it is stored, with what this version shows of it, if anything.</summary>
        private readonly record struct StoredEntry(JsonElement Node, MetricsReportSection? Section);
    }
}
