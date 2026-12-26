using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>
    /// Answers nothing yet: the calculations are still in the services per level, and nothing in the product asks here.
    /// </summary>
    public class WorkOnFeatures : IWorkOnFeatures
    {
        public WorkOnFeatures(
            ILogger<WorkOnFeatures> logger,
            LeafUnitItems items,
            IFeatureRepository features,
            UnitMetricsCaches caches,
            ILighthouseClock clock)
        {
        }

        public IReadOnlyList<string?> InProgressReferences(Team leafUnit, DateTime asOfDate) => [];

        public IEnumerable<Feature> InProgress(Team leafUnit, DateTime asOfDate) => [];

        public FeaturesWorkedOnInfoDto Comparison(Team leafUnit, DateTime startDate, DateTime endDate)
            => new(0, new InfoWidgetComparisonDto("none", string.Empty, null, null, null, null, null, null));

        public IReadOnlyList<Feature> WithOpenWork(Team leafUnit) => [];

        public ForecastInputCandidatesDto ForecastInputCandidates(Team leafUnit, IReadOnlyCollection<Feature> features) => new() { Features = [] };
    }
}
