using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;

namespace Lighthouse.Backend.Modules.Forecasting.Adapters.GraphQl
{
    /// <summary>Whether the unit's forecast filter counts for this question. As configured is what the unit's settings say.</summary>
    public enum ForecastFilterChoice
    {
        AsConfigured,
        On,
        Off,
    }

    internal static class ForecastFilterChoices
    {
#pragma warning disable CS8524 // Every named choice has an arm, so a new one stops the build; an int cast outside the enum is no choice.
        public static ThroughputFilterMode ToFilterMode(this ForecastFilterChoice choice) => choice switch
        {
            ForecastFilterChoice.AsConfigured => ThroughputFilterMode.RespectTeamSetting,
            ForecastFilterChoice.On => ThroughputFilterMode.ApplyFilter,
            ForecastFilterChoice.Off => ThroughputFilterMode.SkipFilter,
        };
#pragma warning restore CS8524
    }
}
