using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.Forecasting.Contracts
{
    /// <summary>Which days a Team's forecasts draw from, and the stored rules for the Work Items they leave out.</summary>
    public sealed record ForecastWindow(ThroughputSettings Days, string? FilterRuleSetJson);
}
