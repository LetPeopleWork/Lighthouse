using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure
{
    public sealed class LevelFreshnessService(IAppSettingService appSettings) : ILevelFreshnessSettings, IDataFreshnessPolicy
    {
        public Task<IReadOnlyDictionary<string, int>> All(CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyDictionary<string, int>>(new Dictionary<string, int>
            {
                [UnitId.TeamLevel] = appSettings.GetTeamDataRefreshSettings().RefreshAfter,
                [UnitId.PortfolioLevel] = appSettings.GetFeatureRefreshSettings().RefreshAfter,
            });

        public Task<string?> Save(string level, int maxAgeMinutes, CancellationToken cancellationToken) => Task.FromResult<string?>(null);

        public Task<int> For(UnitId unit, CancellationToken cancellationToken)
            => Task.FromResult(unit.IsTeam ? appSettings.GetTeamDataRefreshSettings().RefreshAfter : appSettings.GetFeatureRefreshSettings().RefreshAfter);
    }
}
