namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    public sealed record ReportSectionInput(string Id, ReportMetricSettingsInput? MetricSettings);
}
