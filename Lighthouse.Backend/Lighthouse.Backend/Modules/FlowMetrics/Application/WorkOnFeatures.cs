using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Domain;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Services.Implementation;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>
    /// The Features a leaf unit works on and has left to do.
    /// </summary>
    public class WorkOnFeatures(
        ILogger<WorkOnFeatures> logger,
        LeafUnitItems items,
        IFeatureRepository featureRepository,
        UnitMetricsCaches caches,
        ILighthouseClock clock)
        : IWorkOnFeatures
    {
        private const string FeatureWipMetricIdentifier = "FeatureWIP";

        public IReadOnlyList<string?> InProgressReferences(Team leafUnit, DateTime asOfDate)
        {
            return caches.Of(leafUnit).GetOrCalculate<IReadOnlyList<string?>>(leafUnit, $"{FeatureWipMetricIdentifier}_{asOfDate:yyyy-MM-dd}", () =>
            {
                var references = InProgressFeatureResolution.ReferencesOf(items.InProgressOn(leafUnit, asOfDate));

                logger.LogDebug("Finished updating Feature Wip for Unit {UnitName} as of {AsOfDate} - Found {FeatureWIP} Features in Progress", leafUnit.Name, asOfDate.Date, references.Count);

                return references;
            }, logger);
        }

        public IEnumerable<Feature> InProgress(Team leafUnit, DateTime asOfDate)
        {
            logger.LogDebug("Getting Feature Wip for Unit {UnitName} as of {AsOfDate}", leafUnit.Name, asOfDate.Date);

            var references = InProgressReferences(leafUnit, asOfDate);

            var warnedAbout = caches.Of(leafUnit).GetOrCalculate<StoredTwiceWarnings>(leafUnit, $"{FeatureWipMetricIdentifier}Warned_{asOfDate:yyyy-MM-dd}", () => new StoredTwiceWarnings(), logger);

            return new InProgressFeatureResolution(featureRepository)
                .Resolve(references, referenceId => warnedAbout.WarnOnce(referenceId, () =>
                    logger.LogWarning("Unit {UnitName} works on more than one Feature stored under the reference id {ReferenceId}; showing the first in forecast order", leafUnit.Name, referenceId)));
        }

        public FeaturesWorkedOnInfoDto Comparison(Team leafUnit, DateTime startDate, DateTime endDate)
        {
            logger.LogDebug("Getting Features Worked On Info for Unit {UnitName} from {StartDate} to {EndDate}", leafUnit.Name, startDate.Date, endDate.Date);

            return caches.Of(leafUnit).GetOrCalculate(leafUnit, $"FeaturesWorkedOnInfo_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}", () =>
            {
                var currentCount = InProgressReferences(leafUnit, endDate).Count;
                var previousCount = InProgressReferences(leafUnit, startDate).Count;
                return PeriodComparison.BuildFeaturesWorkedOnInfoDto(currentCount, previousCount, endDate, startDate);
            }, logger);
        }

        public IReadOnlyList<Feature> WithOpenWork(Team leafUnit)
            => [.. featureRepository.GetAll().Where(f => f.FeatureWork.Any(fw => fw.TeamId == leafUnit.Id && fw.RemainingWorkItems > 0))];

        public ForecastInputCandidatesDto ForecastInputCandidates(Team leafUnit, IReadOnlyCollection<Feature> features)
        {
            logger.LogDebug("Getting Forecast Input Candidates for Unit {UnitName}", leafUnit.Name);

            var currentWipCount = items.InProgressOn(leafUnit, clock.TodayAsUtcMidnight).Count();

            var backlogCount = items.CountOfToDoOrInProgress(leafUnit);

            var candidates = features
                .Select(f => new FeatureCandidateDto
                {
                    Id = f.Id,
                    Name = f.Name,
                    RemainingWork = f.FeatureWork
                        .Where(fw => fw.TeamId == leafUnit.Id)
                        .Sum(fw => fw.RemainingWorkItems)
                })
                .ToList();

            return new ForecastInputCandidatesDto
            {
                CurrentWipCount = currentWipCount,
                BacklogCount = backlogCount,
                Features = candidates
            };
        }

        private sealed class StoredTwiceWarnings
        {
            private readonly HashSet<string> warned = [];

            public void WarnOnce(string referenceId, Action warn)
            {
                lock (warned)
                {
                    if (warned.Add(referenceId))
                    {
                        warn();
                    }
                }
            }
        }
    }
}
