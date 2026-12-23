namespace Lighthouse.Backend.Tests.API.Integration.DependencyAwareForecasting
{
    [TestFixture]
    [Category("epic-5792-dependency-aware-forecasting")]
    [Category("slice-02")]
    public class SharedClockBaselineCapture
    {
        [Test]
        [Explicit("Rewrites the recorded baseline. Only ever run when the benchmark workload or the address of the draws is changed on purpose, never to quiet a failing comparison.")]
        public async Task RecordTheBaselineTheRestOfTheSliceIsHeldTo()
        {
            var percentiles = await SharedClockBaselineFixture.ForecastTheBenchmarkPortfolio();

            var path = await SharedClockBaselineFixture.WriteBaseline(
                "story 6738, a Team's draws addressed by its name", percentiles);

            Assert.That(File.Exists(path), Is.True, $"Failed to write the baseline to {path}.");
        }
    }
}
