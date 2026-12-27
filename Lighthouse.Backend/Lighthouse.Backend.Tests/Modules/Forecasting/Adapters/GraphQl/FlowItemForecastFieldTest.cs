using System.Security.Claims;
using GreenDonut;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Adapters.GraphQl;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using static Lighthouse.Backend.Tests.Modules.Forecasting.Contracts.ItemsOfTheOutlookTests;

namespace Lighthouse.Backend.Tests.Modules.Forecasting.Adapters.GraphQl
{
    public class FlowItemForecastFieldTest
    {
        private static readonly Dictionary<int, int> TenToTwenty = new() { [10] = 50, [20] = 50 };

        private static readonly bool[] OnlyTheSecondIsMissing = [false, true];

        [Test]
        public async Task A_Feature_that_is_no_longer_stored_has_no_forecasts()
        {
            var stored = AFeature(1, work: (3, 2, 4));
            var loader = LoaderOver(Asked(), stored, AForecast(1, (3, TenToTwenty)));

            var answers = await loader.LoadAsync([1, 2], CancellationToken.None);

            Assert.That(answers.Select(answer => answer is null), Is.EqualTo(OnlyTheSecondIsMissing));
        }

        [TestCase(true, 4)]
        [TestCase(false, 0)]
        public async Task A_Feature_has_dates_only_while_every_unit_working_on_it_has_a_forecast(bool bothForecast, int expectedDates)
        {
            var feature = AFeature(1, work: [(3, 2, 4), (4, 1, 1)]);
            var forecast = bothForecast ? AForecast(1, (3, TenToTwenty), (4, TenToTwenty)) : AForecast(1, (3, TenToTwenty));

            var answer = await LoaderOver(Asked(), feature, forecast).LoadAsync(1, CancellationToken.None);

            Assert.That(answer!.Dates, Has.Count.EqualTo(expectedDates));
        }

        [Test]
        public void While_nobody_has_said_who_asks_no_forecast_and_no_unit_name_is_answered()
        {
            var loader = LoaderOver(new RequestCaller(), AFeature(1, work: (3, 2, 4)), AForecast(1));

            Assert.That(async () => await loader.LoadAsync(1, CancellationToken.None), Throws.InvalidOperationException);
        }

        [TestCase(OutlookReasonKind.UnitHasNoForecast, ItemOutlookReasonKind.UnitHasNoForecast)]
        [TestCase(OutlookReasonKind.ItemHasNoWorkItems, ItemOutlookReasonKind.ItemHasNoWorkItems)]
        [TestCase(OutlookReasonKind.ItemHasNoChildren, ItemOutlookReasonKind.ItemHasNoChildren)]
        public void Each_kind_of_reason_keeps_its_word(OutlookReasonKind kind, ItemOutlookReasonKind expected)
            => Assert.That(ItemOutlookReason.Of(new OutlookReason(kind, 1, [])).Kind, Is.EqualTo(expected));

        private static RequestCaller Asked()
        {
            var caller = new RequestCaller();
            caller.Is(new ClaimsPrincipal());
            return caller;
        }

        private static FlowItemForecastLoader LoaderOver(RequestCaller caller, Feature stored, ItemForecast forecast)
        {
            var features = new Mock<IFeatureWorkReader>();
            features.Setup(reader => reader.FeaturesWithTheirWork(It.IsAny<IReadOnlyCollection<int>>())).ReturnsAsync([stored]);
            var forecasts = new Mock<IFeatureForecastContext>();
            forecasts.Setup(context => context.OfFeatures(It.IsAny<IReadOnlyCollection<Feature>>(), ForecastParts.Completion))
                .ReturnsAsync(new FeatureForecastContext(new Dictionary<int, ItemForecast> { [stored.Id] = forecast }, []));
            var openToReader = new Mock<IUnitsOpenToReaderQuery>();
            openToReader.Setup(query => query.AmongTheUnitsOf(It.IsAny<ClaimsPrincipal>(), It.IsAny<IReadOnlyList<Feature>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(OpenToTheReader.Nothing);
            var services = new ServiceCollection()
                .AddSingleton(features.Object)
                .AddSingleton(forecasts.Object)
                .AddSingleton(openToReader.Object)
                .AddSingleton<ILighthouseClock>(new FakeLighthouseClock(TestToday.FrozenNow))
                .BuildServiceProvider();

            return new FlowItemForecastLoader(caller, services.GetRequiredService<IServiceScopeFactory>(), new AutoBatchScheduler(), new DataLoaderOptions());
        }
    }
}
