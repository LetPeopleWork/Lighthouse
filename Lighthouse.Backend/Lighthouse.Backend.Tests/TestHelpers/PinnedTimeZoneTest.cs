namespace Lighthouse.Backend.Tests.TestHelpers
{
    /// <summary>
    /// lighthouse.runsettings puts the test host in Zurich time, because on a UTC host a day taken from the wrong zone is
    /// still the right day. A pin that comes too late does nothing and nothing else would say so.
    /// </summary>
    [TestFixture]
    public class PinnedTimeZoneTest
    {
        private const string InstanceTimeZoneId = "Europe/Zurich";

        // Compared by rules: Windows calls this zone "W. Europe Standard Time".
        [Test]
        public void The_test_host_keeps_Zurich_time()
        {
            Assert.That(
                TimeZoneInfo.Local.HasSameRules(TimeZoneInfo.FindSystemTimeZoneById(InstanceTimeZoneId)),
                Is.True,
                $"Test host is on '{TimeZoneInfo.Local.Id}', which does not keep the same time as {InstanceTimeZoneId}; run the tests with lighthouse.runsettings.");
        }
    }
}
