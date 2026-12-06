using System.Runtime.CompilerServices;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Forecasting.Contracts;

namespace Lighthouse.Backend.Tests.TestDoubles
{
    /// <summary>
    /// Answers the forecast port from the rows a test arranged for each of the given Features. A Feature it was not
    /// given, or one nothing was arranged for, has nothing forecast.
    /// </summary>
    /// <remarks>
    /// The rows are held per Feature instance rather than per id, because tests reuse ids and must never see the rows
    /// another test arranged. They live as long as the Feature does.
    /// </remarks>
    public sealed class ForecastsArrangedForTheFeatures : IItemForecastReader
    {
        private static readonly ConditionalWeakTable<Feature, ArrangedRows> RowsByFeature = new();

        private readonly Func<IEnumerable<Feature>> knownFeatures;

        public ForecastsArrangedForTheFeatures(params Feature[] features) : this(() => features)
        {
        }

        private ForecastsArrangedForTheFeatures(Func<IEnumerable<Feature>> source)
        {
            knownFeatures = source;
        }

        /// <summary>Answers for whichever Features the source holds when the port is asked, for a test that adds them later.</summary>
        public static ForecastsArrangedForTheFeatures AnsweringFrom(Func<IEnumerable<Feature>> source) => new(source);

        public Task<IReadOnlyDictionary<int, ItemForecast>> ForecastsOf(IReadOnlyCollection<int> itemIds, ForecastParts parts)
        {
            var known = knownFeatures().ToList();

            IReadOnlyDictionary<int, ItemForecast> answer = itemIds
                .Distinct()
                .ToDictionary(id => id, id => known.FirstOrDefault(feature => feature.Id == id) is { } carrier ? Of(carrier) : ItemForecast.None(id));

            return Task.FromResult(answer);
        }

        /// <summary>The forecast arranged for this Feature, over rows a test can still add to or replace.</summary>
        public static ItemForecast Of(Feature feature)
        {
            var rows = RowsOf(feature);

            return new(feature.Id, rows.Completion, rows.Starts);
        }

        public static IReadOnlyDictionary<int, ItemForecast> OfEach(IEnumerable<Feature> carriers)
            => carriers.GroupBy(feature => feature.Id).ToDictionary(group => group.Key, group => Of(group.First()));

        public static List<WhenForecast> CompletionRowsOf(Feature feature) => RowsOf(feature).Completion;

        public static List<StartForecast> StartRowsOf(Feature feature) => RowsOf(feature).Starts;

        private static ArrangedRows RowsOf(Feature feature) => RowsByFeature.GetValue(feature, _ => new ArrangedRows());

        private sealed class ArrangedRows
        {
            public List<WhenForecast> Completion { get; } = [];

            public List<StartForecast> Starts { get; } = [];
        }
    }
}
