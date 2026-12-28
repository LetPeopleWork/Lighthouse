using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Tests.Acceptance.Forecasting
{
    /// <summary>
    /// What one background round did to the forecast of the upper unit. The refresh log only repeats what the forecast
    /// says about itself, so the simulated runs are counted beside it.
    /// </summary>
    internal sealed record ForecastOfARound(int RunsSimulated, IReadOnlyList<RefreshLog> Recorded)
    {
        public bool WasSkipped => RunsSimulated == 0 && Recorded is [{ Success: true, Skipped: true }];

        public bool WasComputed => RunsSimulated > 0 && Recorded is [{ Success: true, Skipped: false }];

        public override string ToString()
            => $"{RunsSimulated} runs simulated, recorded as [{string.Join(", ", Recorded.Select(entry => $"success={entry.Success} skipped={entry.Skipped}"))}]";
    }
}
