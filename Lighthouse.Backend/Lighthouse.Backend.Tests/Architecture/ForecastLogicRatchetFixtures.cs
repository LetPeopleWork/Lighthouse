using Lighthouse.Backend.Models.Forecast;

namespace Lighthouse.Backend.Tests.Architecture.ForecastLogicFixtures
{
    internal sealed class BuildsTheAggregatedForecastDirectly
    {
        public object Build() => new AggregatedWhenForecast();
    }

    internal sealed class BuildsTheAggregatedForecastInALambda
    {
        public Func<object> Factory { get; } = () => new AggregatedWhenForecast();
    }

    internal sealed class BuildsTheAggregatedForecastInAnAsyncMethod
    {
        public async Task<object> BuildAsync()
        {
            await Task.Yield();
            return new AggregatedWhenForecast();
        }
    }

    internal sealed class OnlyPassesTheAggregatedForecastOn
    {
        public AggregatedWhenForecast? Held { get; set; }

        public AggregatedWhenForecast? Hand(AggregatedWhenForecast? given) => given ?? Held;
    }

    internal sealed class UnrelatedToForecasts
    {
        public int Answer => 42;
    }
}
