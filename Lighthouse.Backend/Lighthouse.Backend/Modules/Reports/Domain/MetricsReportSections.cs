using System.Text.Json;
using System.Text.Json.Nodes;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Reports;

namespace Lighthouse.Backend.Modules.Reports.Domain
{
    /// <summary>
    /// The charts of a metrics report in their order, each with an id no other section of the report has. A later version may
    /// have stored kinds and charts this one cannot name: they are left out when read, and the row stays as it is.
    /// </summary>
    public sealed class MetricsReportSections
    {
        private const string IdMember = "id";

        private const string KindMember = "kind";

        private const string ChartKind = "chart";

        private const string SettingsMember = "settings";

        private const string ChartMember = "chart";

        private MetricsReportSections(IReadOnlyList<MetricsReportSection> sections) => Sections = sections;

        public IReadOnlyList<MetricsReportSection> Sections { get; }

        public static ReportOutcome<MetricsReportSections> New(IReadOnlyList<AskedMetricsSection> asked, LevelRole role)
            => RefusalOf([.. asked.Select(section => section.Chart)], role) is string refusal
                ? ReportOutcome<MetricsReportSections>.Refused(refusal)
                : ReportOutcome<MetricsReportSections>.Done(new MetricsReportSections([.. asked.Select((section, place) => new MetricsReportSection($"s{place + 1}", section.Chart))]));

        /// <summary>The stored sections a unit of this level can show. Of two with one id the first is read.</summary>
        public static MetricsReportSections Read(JsonElement stored, LevelRole role)
        {
            var offered = ReportChartCatalog.ChartsOn(role);
            return new MetricsReportSections(stored.ValueKind == JsonValueKind.Array
                ? [.. stored.EnumerateArray().Select(ChartSectionIn).OfType<MetricsReportSection>().Where(section => offered.Contains(section.Chart)).DistinctBy(section => section.Id)]
                : []);
        }

        public JsonElement Stored() => JsonSerializer.SerializeToElement(new JsonArray([.. Sections.Select(EntryOf)]));

        private static string? RefusalOf(IReadOnlyList<string> charts, LevelRole role)
        {
            if (charts.Count == 0)
            {
                return ReportRefusalCodes.NoSection;
            }

            if (!charts.All(ReportChartCatalog.Knows))
            {
                return ReportRefusalCodes.UnknownChart;
            }

            var offered = ReportChartCatalog.ChartsOn(role);
            return charts.All(chart => offered.Contains(chart)) ? null : ReportRefusalCodes.ChartNotOnThisLevel;
        }

        private static JsonObject EntryOf(MetricsReportSection section) => new()
        {
            [IdMember] = section.Id,
            [KindMember] = ChartKind,
            [SettingsMember] = new JsonObject { [ChartMember] = section.Chart },
        };

        private static MetricsReportSection? ChartSectionIn(JsonElement entry)
            => TextOf(entry, KindMember) == ChartKind
                && TextOf(entry, IdMember) is string id
                && entry.TryGetProperty(SettingsMember, out var settings)
                && TextOf(settings, ChartMember) is string chart
                    ? new MetricsReportSection(id, chart)
                    : null;

        private static string? TextOf(JsonElement entry, string member)
            => entry.ValueKind == JsonValueKind.Object && entry.TryGetProperty(member, out var text) && text.ValueKind == JsonValueKind.String
                ? text.GetString()
                : null;
    }
}
