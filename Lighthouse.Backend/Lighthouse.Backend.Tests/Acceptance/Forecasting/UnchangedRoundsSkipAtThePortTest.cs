namespace Lighthouse.Backend.Tests.Acceptance.Forecasting
{
    /// <summary>
    /// A background round that changed nothing the forecast reads leaves the stored forecast alone, because drawing it
    /// again only costs time. When in doubt the round forecasts in full.
    /// </summary>
    [TestFixture]
    public class UnchangedRoundsSkipAtThePortTest
    {
        private RoundsThatMaySkipTheForecast rounds = null!;

        [SetUp]
        public void SetUp() => rounds = new RoundsThatMaySkipTheForecast();

        [TearDown]
        public void TearDown() => rounds.Dispose();

        /// <summary>
        /// Upgraded, rolled back or only restarted: in between, another build may have computed forecasts without
        /// recording what from.
        /// </summary>
        [Test]
        public void The_first_quiet_round_after_the_instance_starts_again_forecasts_in_full()
        {
            GivenTheForecastWasComputedAndAQuietRoundSkippedIt();

            rounds.TheInstanceStarts();
            var firstRoundAfterTheStart = rounds.TheLeafUnitRefreshes();

            Assert.That(firstRoundAfterTheStart.WasComputed, Is.True,
                $"The instance started again since the last forecast, so nothing vouches for the stored one: {firstRoundAfterTheStart}");
        }

        /// <summary>The skip has to be seen first: a quiet round that computes anyway cannot tell a doubt from no doubt at all.</summary>
        private void GivenTheForecastWasComputedAndAQuietRoundSkippedIt()
        {
            var first = rounds.EveryUnitRefreshes();
            var quiet = rounds.TheLeafUnitRefreshes();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(first.WasComputed, Is.True, $"The forecast this scenario starts from never ran: {first}");
                Assert.That(quiet.WasSkipped, Is.True, $"A round that changed nothing the forecast reads did not skip it: {quiet}");
            }
        }
    }
}
