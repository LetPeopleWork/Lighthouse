using HotChocolate;
using Lighthouse.Backend.Modules.Forecasting.Application;

namespace Lighthouse.Backend.Modules.Forecasting.Adapters.GraphQl
{
    /// <summary>When a Feature will be done. There are no dates while one of its units has no forecast.</summary>
    public sealed record ItemForecastAnswer(
        IReadOnlyList<ItemForecastDate> Dates,
        IReadOnlyList<string> UnitsWithoutForecast,
        IReadOnlyList<ItemOutlookReason> OutlookReasons);

    [GraphQLName("ForecastDate")]
    public sealed record ItemForecastDate(int Percentile, DateTimeOffset ExpectedDate, bool BeyondHorizon, int HorizonYears, bool FilterApplied, string? ExcludedSummary)
    {
        public static ItemForecastDate Of(ForecastDate date) => new(
            date.Percentile,
            new DateTimeOffset(DateTime.SpecifyKind(date.ExpectedDate, DateTimeKind.Utc)),
            date.BeyondHorizon,
            date.HorizonYears,
            date.FilterApplied,
            date.ExcludedSummary);
    }

    [GraphQLName("OutlookReason")]
    public sealed record ItemOutlookReason(ItemOutlookReasonKind Kind, int Count, IReadOnlyList<string> Names, int? Level)
    {
        public static ItemOutlookReason Of(OutlookReason reason) => new(KindOf(reason.Kind), reason.Count, reason.Names, reason.Level);

#pragma warning disable CS8524 // Every named kind has an arm, so a new one stops the build; an int cast outside the enum is no kind.
        private static ItemOutlookReasonKind KindOf(OutlookReasonKind kind) => kind switch
        {
            OutlookReasonKind.UnitHasNoForecast => ItemOutlookReasonKind.UnitHasNoForecast,
            OutlookReasonKind.ItemHasNoWorkItems => ItemOutlookReasonKind.ItemHasNoWorkItems,
            OutlookReasonKind.ItemHasNoChildren => ItemOutlookReasonKind.ItemHasNoChildren,
        };
#pragma warning restore CS8524
    }

    [GraphQLName("OutlookReasonKind")]
    public enum ItemOutlookReasonKind
    {
        UnitHasNoForecast,
        ItemHasNoWorkItems,
        ItemHasNoChildren,
    }
}
