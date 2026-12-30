using System.Text.Json;
using System.Text.Json.Serialization;

namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    public sealed record MetricsReportListInput(IReadOnlyList<string> Columns, string OrderBy, bool Descending, int? First = null)
    {
        private static readonly JsonSerializerOptions AsStored = new(JsonSerializerDefaults.Web) { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

        /// <summary>The list by the names a row stores.</summary>
        internal JsonElement Named() => JsonSerializer.SerializeToElement(this, AsStored);
    }
}
