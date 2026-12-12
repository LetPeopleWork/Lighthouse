using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Tests.TestDoubles;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.WorkItems.Application
{
    /// <summary>
    /// The default size a Portfolio gives a Feature that has no child Work Items yet, worked out from the sizes of the
    /// Features it closed recently. Each scenario asks the sizing directly, with the closed Features the metrics answer.
    /// </summary>
    [TestFixture]
    public class DefaultFeatureSizeTest
    {
        private const int TheFallbackAmount = 2;

        [Test]
        public async Task A_Feature_that_closed_with_no_work_does_not_count_towards_the_percentile()
        {
            var ocean = new Ocean().ClosedFeaturesOfSizes(0, 0, 0, 5);
            await ocean.Sizing.Load(ocean.Portfolio);

            var defaultSize = ocean.Sizing.GetDefaultRemainingWork(ocean.Portfolio);

            Assert.That(defaultSize, Is.EqualTo(5),
                "The default size should be 5, the only closed Feature that had work, at the 50th percentile. Leave Features of size 0 out of the sample, because they say nothing about how big a Feature is.");
        }

        [Test]
        public async Task The_percentile_is_worked_out_once_however_often_the_default_size_is_asked()
        {
            var ocean = new Ocean().ClosedFeaturesOfSizes(3, 4);
            await ocean.Sizing.Load(ocean.Portfolio);

            var first = ocean.Sizing.GetDefaultRemainingWork(ocean.Portfolio);
            var second = ocean.Sizing.GetDefaultRemainingWork(ocean.Portfolio);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(second, Is.EqualTo(first), "The default size should not change within a pass.");
                ocean.Metrics.Verify(
                    metrics => metrics.GetCycleTimeDataForPortfolio(It.IsAny<Portfolio>(), It.IsAny<DateTime>(), It.IsAny<DateTime>()),
                    Times.Once,
                    "The closed Features should be read once for the pass. Keep the default size once it is worked out.");
            }
        }

        [Test]
        public async Task Loading_the_Portfolio_again_forgets_the_default_size_worked_out_before()
        {
            var ocean = new Ocean().ClosedFeaturesOfSizes(3).ThenClosedFeaturesOfSizes(8);
            await ocean.Sizing.Load(ocean.Portfolio);
            var before = ocean.Sizing.GetDefaultRemainingWork(ocean.Portfolio);

            await ocean.Sizing.Load(ocean.Portfolio);
            var after = ocean.Sizing.GetDefaultRemainingWork(ocean.Portfolio);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(before, Is.EqualTo(3), "The first pass should size by the Feature that closed with 3.");
                Assert.That(after, Is.EqualTo(8),
                    "The next pass should size by the Feature that closed with 8, because the closed Features changed. Drop the remembered default size when the Portfolio is loaded again.");
            }
        }

        private sealed class Ocean
        {
            private readonly Queue<IReadOnlyList<Feature>> answers = new();

            public Ocean()
            {
                Portfolio = new Portfolio
                {
                    Id = 100,
                    Name = "Ocean",
                    UsePercentileToCalculateDefaultAmountOfWorkItems = true,
                    DefaultWorkItemPercentile = 50,
                    DefaultAmountOfWorkItemsPerFeature = TheFallbackAmount,
                };
                Metrics = new Mock<IPortfolioMetricsService>();
                Metrics
                    .Setup(metrics => metrics.GetCycleTimeDataForPortfolio(It.IsAny<Portfolio>(), It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                    .Returns(() => answers.Count > 1 ? answers.Dequeue() : answers.Peek());
                Sizing = new DefaultFeatureSize(
                    Mock.Of<ILogger<DefaultFeatureSize>>(),
                    new FakeLighthouseClock(new DateTimeOffset(2026, 3, 2, 9, 0, 0, TimeSpan.Zero)),
                    new UpdateCancellationContext(),
                    new SizeGuessFromTheColumns(_ => Portfolio),
                    Metrics.Object);
            }

            public Portfolio Portfolio { get; }

            public Mock<IPortfolioMetricsService> Metrics { get; }

            public DefaultFeatureSize Sizing { get; }

            public Ocean ClosedFeaturesOfSizes(params int[] sizes) => ThenClosedFeaturesOfSizes(sizes);

            public Ocean ThenClosedFeaturesOfSizes(params int[] sizes)
            {
                answers.Enqueue([.. sizes.Select(AClosedFeatureOfSize)]);
                return this;
            }

            private static Feature AClosedFeatureOfSize(int size, int index)
            {
                var feature = new Feature { Id = index + 1, ReferenceId = $"closed-{index}" };
                if (size > 0)
                {
                    feature.AddOrUpdateWorkForTeam(new Team { Id = 1, Name = "Atlantic" }, size, size);
                }

                return feature;
            }
        }
    }
}
