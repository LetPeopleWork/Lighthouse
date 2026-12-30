using System.Text.Json;
using System.Text.Json.Nodes;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Reports;

namespace Lighthouse.Backend.Modules.Reports.Domain
{
    /// <summary>
    /// The list of the items behind a section's chart: its columns, the one it is ordered by, and how many rows it has at most.
    /// Without a number it shows every item.
    /// </summary>
    public sealed class MetricsReportList
    {
        internal const string Member = "list";

        private const string ColumnsMember = "columns";

        private const string OrderByMember = "orderBy";

        private const string DescendingMember = "descending";

        private const string FirstMember = "first";

        private const int MostRows = 500;

        private MetricsReportList(IReadOnlyList<string> columns, string orderBy, bool descending, int? first)
        {
            Columns = columns;
            OrderBy = orderBy;
            Descending = descending;
            First = first;
        }

        public IReadOnlyList<string> Columns { get; }

        public string OrderBy { get; }

        public bool Descending { get; }

        public int? First { get; }

        /// <summary>The list asked for a chart, or why it cannot be drawn.</summary>
        public static ReportOutcome<MetricsReportList> For(string chart, LevelRole role, JsonElement asked)
        {
            if (ReportChartCatalog.ColumnsOf(chart, role).Count == 0)
            {
                return Refused(ReportRefusalCodes.ChartHasNoList);
            }

            var columns = new List<string>();
            var named = new HashSet<string>(StringComparer.Ordinal);
            foreach (var column in asked.GetProperty(ColumnsMember).EnumerateArray().Select(one => one.GetString()!))
            {
                if (!ReportChartCatalog.Offers(chart, role, column) || !named.Add(column))
                {
                    return Refused(ReportRefusalCodes.UnknownColumn);
                }

                columns.Add(column);
            }

            var orderBy = asked.GetProperty(OrderByMember).GetString()!;
            if (!named.Contains(orderBy))
            {
                return Refused(ReportRefusalCodes.OrderByColumnNotShown);
            }

            var first = asked.TryGetProperty(FirstMember, out var count) ? count.GetInt32() : (int?)null;
            if (first is < 1 or > MostRows)
            {
                return Refused(ReportRefusalCodes.CountOutOfBounds);
            }

            return ReportOutcome<MetricsReportList>.Done(new MetricsReportList(columns, orderBy, asked.GetProperty(DescendingMember).GetBoolean(), first));
        }

        /// <summary>What this version can read of a section's stored list, or null when it can name no column of it.</summary>
        public static MetricsReportList? Read(string chart, LevelRole role, JsonElement settings)
        {
            if (!settings.TryGetProperty(Member, out var list) || list.ValueKind != JsonValueKind.Object
                || !list.TryGetProperty(ColumnsMember, out var stored) || stored.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            var columns = stored.EnumerateArray()
                .Where(one => one.ValueKind == JsonValueKind.String)
                .Select(one => one.GetString()!)
                .Where(column => ReportChartCatalog.Offers(chart, role, column))
                .Distinct(StringComparer.Ordinal)
                .ToList();
            if (columns.Count == 0)
            {
                return null;
            }

            var orderBy = list.TryGetProperty(OrderByMember, out var by) && by.ValueKind == JsonValueKind.String && columns.Contains(by.GetString()!)
                ? by.GetString()!
                : columns[0];
            var descending = list.TryGetProperty(DescendingMember, out var direction) && direction.ValueKind == JsonValueKind.True;
            int? first = list.TryGetProperty(FirstMember, out var count) && count.ValueKind == JsonValueKind.Number
                && count.TryGetInt32(out var rows) && rows is >= 1 and <= MostRows
                    ? rows
                    : null;
            return new MetricsReportList(columns, orderBy, descending, first);
        }

        /// <summary>
        /// Puts this list in the place of the stored one. A column this version cannot name stays behind those sent, and so does
        /// any member it does not know, because the caller could not have named them.
        /// </summary>
        public void WriteInto(string chart, LevelRole role, JsonObject settings)
        {
            if (settings[Member] is not JsonObject list)
            {
                list = [];
                settings[Member] = list;
            }

            var unnamed = list[ColumnsMember] is JsonArray stored
                ? stored.Where(one => !(one is JsonValue value && value.TryGetValue<string>(out var column) && ReportChartCatalog.Offers(chart, role, column)))
                    .Select(one => one?.DeepClone())
                    .ToList()
                : [];
            list[ColumnsMember] = new JsonArray([.. Columns.Select(column => (JsonNode?)JsonValue.Create(column)), .. unnamed]);
            list[OrderByMember] = OrderBy;
            list[DescendingMember] = Descending;
            if (First is int first)
            {
                list[FirstMember] = first;
            }
            else
            {
                list.Remove(FirstMember);
            }
        }

        private static ReportOutcome<MetricsReportList> Refused(string code) => ReportOutcome<MetricsReportList>.Refused(code);
    }
}
