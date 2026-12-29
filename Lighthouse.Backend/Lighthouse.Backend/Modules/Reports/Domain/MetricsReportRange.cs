using System.Text.Json;
using System.Text.Json.Nodes;
using Lighthouse.Backend.Models.Reports;

namespace Lighthouse.Backend.Modules.Reports.Domain
{
    /// <summary>
    /// The days a metrics report covers: a number of days that always ends today. The number is stored and never a day, so
    /// the report moves along with the calendar.
    /// </summary>
    public sealed record MetricsReportRange
    {
        public const int FewestDays = 1;

        public const int MostDays = 3650;

        private const string DaysBackMember = "daysBack";

        private MetricsReportRange(int daysBack) => DaysBack = daysBack;

        public int DaysBack { get; }

        public static ReportOutcome<MetricsReportRange> Of(int daysBack)
            => daysBack is >= FewestDays and <= MostDays
                ? ReportOutcome<MetricsReportRange>.Done(new MetricsReportRange(daysBack))
                : ReportOutcome<MetricsReportRange>.Refused(ReportRefusalCodes.RangeOutOfBounds);

        /// <summary>The range a row holds, or null when it is none this version can work out days from.</summary>
        public static MetricsReportRange? Read(JsonElement stored)
            => stored.ValueKind == JsonValueKind.Object
                && stored.TryGetProperty(DaysBackMember, out var days)
                && days.ValueKind == JsonValueKind.Number
                && days.TryGetInt32(out var daysBack)
                    ? Of(daysBack).Value
                    : null;

        public JsonElement Stored() => WrittenInto([]);

        /// <summary>A range that was read before, with these days in it. What a later version keeps beside them stays.</summary>
        public JsonElement WrittenInto(JsonElement stored) => WrittenInto(JsonObject.Create(stored)!);

        /// <summary>The first day covered when the last one is <paramref name="today"/>. Both count.</summary>
        public DateOnly FirstDayUpTo(DateOnly today) => today.AddDays(1 - DaysBack);

        private JsonElement WrittenInto(JsonObject range)
        {
            range[DaysBackMember] = DaysBack;
            return JsonSerializer.SerializeToElement(range);
        }
    }
}
