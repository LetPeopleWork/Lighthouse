using Lighthouse.Backend.Models.Metrics;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>Whether a comparison with estimates has something to show.</summary>
    public enum EstimationStatus
    {
        NotConfigured,
        NoData,
        Ready,
    }

    internal static class EstimationStatusNames
    {
#pragma warning disable CS8524 // Every named status has an arm, so a new one stops the build; an int cast outside the enum is no status.
        public static EstimationStatus ToSchema(this EstimationVsCycleTimeStatus status) => status switch
        {
            EstimationVsCycleTimeStatus.NotConfigured => EstimationStatus.NotConfigured,
            EstimationVsCycleTimeStatus.NoData => EstimationStatus.NoData,
            EstimationVsCycleTimeStatus.Ready => EstimationStatus.Ready,
        };
#pragma warning restore CS8524
    }
}
