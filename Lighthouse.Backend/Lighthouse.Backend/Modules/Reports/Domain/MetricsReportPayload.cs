using System.Text.Json;
using System.Text.Json.Nodes;
using Lighthouse.Backend.Models.Reports;

namespace Lighthouse.Backend.Modules.Reports.Domain
{
    /// <summary>
    /// What a metrics report keeps on its row. Both members are raw, because a later version may store any shape in them; the
    /// range and the sections each know how to read their own.
    /// </summary>
    public sealed record MetricsReportPayload(JsonElement Range, JsonElement Sections)
    {
        private const string RangeMember = "range";

        private const string SectionsMember = "sections";

        private static readonly JsonDocumentOptions EachNameOnce = new() { AllowDuplicateProperties = false };

        public string ToJson() => JsonSerializer.Serialize(this, ThenAndNowPayload.JsonOptions);

        public static MetricsReportPayload? FromJson(string json) => JsonSerializer.Deserialize<MetricsReportPayload>(json, ThenAndNowPayload.JsonOptions);

        /// <summary>
        /// The payload of a report that is about to be changed, or null when changing it could lose something: sections in a form
        /// that is no list, or a member named twice, of which only one would be written back.
        /// </summary>
        public static MetricsReportPayload? ReadToChange(string json)
        {
            try
            {
                using var stored = JsonDocument.Parse(json, EachNameOnce);
                return stored.Deserialize<MetricsReportPayload>(ThenAndNowPayload.JsonOptions) is { Sections.ValueKind: JsonValueKind.Array } payload ? payload : null;
            }
            catch (JsonException)
            {
                return null;
            }
        }

        /// <summary>The stored row with this range and these sections in it. Whatever else a later version keeps there stays.</summary>
        public string WrittenInto(string json)
        {
            var stored = JsonNode.Parse(json)!.AsObject();
            stored[RangeMember] = JsonSerializer.SerializeToNode(Range);
            stored[SectionsMember] = JsonSerializer.SerializeToNode(Sections);
            return stored.ToJsonString();
        }
    }
}
