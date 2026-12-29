using HotChocolate;
using Lighthouse.Backend.Modules.Forecasting.Application;

namespace Lighthouse.Backend.Modules.Forecasting.Adapters.GraphQl
{
    [GraphQLName("ItemCountForecast")]
    public sealed record ItemCountForecastAnswer(int Percentile, int Count)
    {
        public static IReadOnlyList<ItemCountForecastAnswer> ListOf(IEnumerable<ItemCountForecast> counts)
            => [.. counts.Select(entry => new ItemCountForecastAnswer(entry.Percentile, entry.Count))];
    }
}
