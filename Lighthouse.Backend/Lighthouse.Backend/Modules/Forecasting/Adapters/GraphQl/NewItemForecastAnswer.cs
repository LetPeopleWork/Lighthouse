using HotChocolate;

namespace Lighthouse.Backend.Modules.Forecasting.Adapters.GraphQl
{
    /// <summary>How many new items the unit will get by the target date, from the highest chance to the lowest.</summary>
    [GraphQLName("NewItemForecast")]
    public sealed record NewItemForecastAnswer(IReadOnlyList<ItemCountForecastAnswer> ItemCounts);
}
