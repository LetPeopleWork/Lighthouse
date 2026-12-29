namespace Lighthouse.Backend.Modules.Reports.Domain
{
    /// <summary>A section as a new report asks for it. It names no id, because it gets one.</summary>
    public sealed record AskedMetricsSection(string Chart);
}
