using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Tests.TestDoubles;

namespace Lighthouse.Backend.Tests.TestHelpers
{
    /// <summary>
    /// Builds the settings answers of a Team or a Portfolio the way a freshly upgraded installation does, when the
    /// record of the owning module holds what the unit's own columns hold.
    /// </summary>
    public static class UnitSettingsForms
    {
        public static LeafCapacityView CapacityOf(Team team)
            => LeafCapacityFromTheTeam.CapacityOf(UnitId.ForTeam(team.Id), team);

        public static DefaultSizeGuessValues SizeGuessOf(Portfolio portfolio)
            => SizeGuessFromTheColumns.ColumnsOf(portfolio);

        public static TeamDto TeamOverview(Team team, DateOnly today)
            => new(team, CapacityOf(team), today, refinementConfigured: false);

        public static TeamSettingDto TeamSetting(TeamOnItsConnection team, DateOnly today)
            => new(team, CapacityOf(team.Team), today, refinement: null);

        public static PortfolioDto PortfolioOverview(Portfolio portfolio, IReadOnlyList<Feature> features, IFeatureOrdering featureOrdering, UnitNames unitNames, ISet<int>? readableTeamIds = null)
            => new(portfolio, features, Feature.LeafUnitIdsOf(features), featureOrdering, unitNames, SizeGuessOf(portfolio), readableTeamIds);

        public static PortfolioSettingDto PortfolioSetting(PortfolioOnItsConnection portfolio, IEnumerable<int> leafUnitIds, UnitNames unitNames, ISet<int>? readableTeamIds = null)
            => new(portfolio, SizeGuessOf(portfolio.Portfolio), leafUnitIds, unitNames, readableTeamIds);
    }
}
