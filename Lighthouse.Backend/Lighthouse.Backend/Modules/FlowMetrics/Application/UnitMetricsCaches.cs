using Lighthouse.Backend.Cache;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.AppSettings;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>
    /// Gives a unit the metrics cache that remembers for as long as the refresh interval of its level: one interval
    /// for the leaf units, one for the units of every level above. Each interval is a stored setting, so it is read
    /// only when a unit of that kind is first asked for, and then once.
    /// </summary>
    public class UnitMetricsCaches(Cache<string, object> cache, IAppSettingService settings)
    {
        private readonly Lazy<MetricsCache> leafUnits = new(() => RememberingFor(cache, settings.GetTeamDataRefreshSettings()));

        private readonly Lazy<MetricsCache> upperUnits = new(() => RememberingFor(cache, settings.GetFeatureRefreshSettings()));

        public MetricsCache Of(Unit unit) => LevelId.Of(unit).IsUpper ? upperUnits.Value : leafUnits.Value;

        private static MetricsCache RememberingFor(Cache<string, object> cache, RefreshSettings refresh)
            => new(cache, TimeSpan.FromMinutes(refresh.Interval));
    }
}
