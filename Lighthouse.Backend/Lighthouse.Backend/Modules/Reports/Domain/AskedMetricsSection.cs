using System.Text.Json;

namespace Lighthouse.Backend.Modules.Reports.Domain
{
    /// <summary>
    /// A section as a caller names it: a stored one by its id and the chart it has, a new one without an id, because it gets one.
    /// A title or settings that are null were not named.
    /// </summary>
    public sealed record AskedMetricsSection(string Chart, string? Id = null, string? Title = null, JsonElement? Settings = null);
}
