using Lighthouse.Backend.Models;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.Logging;

namespace Lighthouse.Backend.Tests.Platform.UpdateQueue
{
    /// <summary>
    /// The operator reads why a refresh downloaded everything off its one summary line: the reason is on the
    /// line when the refresh names one and nowhere on it when it does not.
    /// </summary>
    [TestFixture]
    public class RefreshRoundSummaryLineReasonTest
    {
        [Test]
        public void A_full_download_caused_by_a_configuration_change_ends_the_line_with_that_reason()
        {
            var logger = new RecordingLogger<RefreshRoundSummaryLineReasonTest>();

            RefreshRoundSummaryLine.Write(logger, new RefreshRoundSummary("Team", "FSS", 16448, true)
            {
                Outcome = new SyncOutcome(SyncMode.Full, 71, 71) { Reason = SyncOutcome.ConfigurationChanged },
            });

            Assert.That(logger.Written(LogLevel.Information).Single(), Is.EqualTo(
                "Update completed | Team 'FSS' | mode=Full | scanned=71 | fetched=71 | duration=16448ms | success=True | reason=configuration-changed"));
        }

        [Test]
        public void A_full_download_with_no_reason_to_name_leaves_the_reason_off_the_line()
        {
            var logger = new RecordingLogger<RefreshRoundSummaryLineReasonTest>();

            RefreshRoundSummaryLine.Write(logger, new RefreshRoundSummary("Team", "FSS", 16448, true)
            {
                Outcome = new SyncOutcome(SyncMode.Full, 71, 71),
            });

            Assert.That(logger.Written(LogLevel.Information).Single(), Is.EqualTo(
                "Update completed | Team 'FSS' | mode=Full | scanned=71 | fetched=71 | duration=16448ms | success=True"));
        }
    }
}
