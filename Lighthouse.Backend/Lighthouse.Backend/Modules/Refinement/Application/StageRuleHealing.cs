using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Refinement;
using Lighthouse.Backend.Modules.Forecasting.Contracts;

namespace Lighthouse.Backend.Modules.Refinement.Application
{
    public static class StageRuleHealing
    {
        /// <summary>
        /// The Team's stage rules without the conditions on fields its tracker no longer offers. A Team without a
        /// tracker connection has no fields to judge them against, so its rules come back as stored.
        /// </summary>
        public static StageRules? HealedStageRulesOf(Team team, WorkTrackingSystemConnection? connection, IForecastFilterRuleService forecastFilterRuleService)
        {
            var stored = team.RefinementSettings?.StageRules;
            return stored is null || connection is null
                ? stored
                : stored.WithoutFieldsMissingFrom(forecastFilterRuleService.GetSchema(connection));
        }
    }
}
