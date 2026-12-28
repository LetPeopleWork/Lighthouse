using Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Adapters.GraphQl
{
    public class FeatureSizesOfRangeTest
    {
        [Test]
        public async Task Listed_AskedAgain_AnswersFromTheFirstRead()
        {
            var sizes = new FeatureSizesOfRange(null!);
            var reads = 0;

            Task<ListedFeatureSizes> Read() => Task.FromResult(new ListedFeatureSizes([], ++reads));

            var first = await sizes.Listed(Read);
            var second = await sizes.Listed(Read);

            Assert.That((first.HiddenCount, second.HiddenCount, reads), Is.EqualTo((1, 1, 1)));
        }
    }
}
