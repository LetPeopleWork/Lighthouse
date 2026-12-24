using Lighthouse.Backend.Cache;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>Remembers the metrics of units in the process-wide cache, each for the same lifetime.</summary>
    public class MetricsCache(Cache<string, object> cache, TimeSpan lifetime)
    {
        public TMetric GetOrCalculate<TMetric>(Unit unit, string metric, Func<TMetric> calculate, ILogger logger) where TMetric : class
        {
            var key = MetricsCacheKey.For(UnitId.Of(unit), metric);

            if (cache.Get(key) is TMetric remembered)
            {
                logger.LogDebug("Found {CacheKey} in Cache - Don't calculate", key);
                return remembered;
            }

            logger.LogDebug("Did not find {CacheKey} in Cache - Recalculating", key);
            var calculated = calculate();

            cache.Store(key, calculated, lifetime);

            return calculated;
        }

        public void Drop(Unit unit, ILogger logger)
        {
            var id = UnitId.Of(unit);
            logger.LogDebug("Dropping the remembered metrics of unit {UnitNumber} on level {Level}", id.Number, id.Level);

            var prefix = MetricsCacheKey.PrefixFor(id);

            foreach (var key in cache.Keys.Where(key => key.StartsWith(prefix, StringComparison.Ordinal)).ToList())
            {
                cache.Remove(key);
            }
        }
    }
}
