using System.Text.Json;
using Lighthouse.Backend.Models.Reports;

namespace Lighthouse.Backend.Modules.Reports.Domain
{
    /// <summary>
    /// What a metrics report keeps on its row. Both members are raw, because a later version may store any shape in them; the
    /// range and the sections each know how to read their own.
    /// </summary>
    public sealed record MetricsReportPayload(JsonElement Range, JsonElement Sections)
    {
        public string ToJson() => JsonSerializer.Serialize(this, ThenAndNowPayload.JsonOptions);

        public static MetricsReportPayload? FromJson(string json) => JsonSerializer.Deserialize<MetricsReportPayload>(json, ThenAndNowPayload.JsonOptions);
    }
}
