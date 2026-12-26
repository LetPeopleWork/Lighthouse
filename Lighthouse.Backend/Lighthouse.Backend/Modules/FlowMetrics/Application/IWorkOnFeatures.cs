using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>The Features a leaf unit works on and has left to do.</summary>
    public interface IWorkOnFeatures
    {
        /// <summary>The parent reference of each distinct piece of work the unit has in progress on the day.</summary>
        IReadOnlyList<string?> InProgressReferences(Team leafUnit, DateTime asOfDate);

        IEnumerable<Feature> InProgress(Team leafUnit, DateTime asOfDate);

        /// <summary>The number in progress on the last day next to the number on the first.</summary>
        FeaturesWorkedOnInfoDto Comparison(Team leafUnit, DateTime startDate, DateTime endDate);

        IReadOnlyList<Feature> WithOpenWork(Team leafUnit);

        /// <summary>The counts are the unit's own work whatever Features are handed in.</summary>
        ForecastInputCandidatesDto ForecastInputCandidates(Team leafUnit, IReadOnlyCollection<Feature> features);
    }
}
