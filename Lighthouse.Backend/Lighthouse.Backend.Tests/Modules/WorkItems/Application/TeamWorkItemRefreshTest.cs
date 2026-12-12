using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Tests.TestHelpers;

namespace Lighthouse.Backend.Tests.Modules.WorkItems.Application
{
    /// <summary>
    /// A Team that reads no item types is not refreshed: a query narrowed by no type finds nothing, and storing that
    /// answer would remove every Work Item the Team holds. The operator is told why.
    /// </summary>
    [TestFixture]
    public class TeamWorkItemRefreshTest
    {
        [Test]
        public async Task A_Team_that_reads_no_item_types_is_kept_as_it_is_and_the_operator_is_told()
        {
            var logger = new RecordingLogger<TeamWorkItemRefresh>();
            var team = new Team { Id = 3, Name = "Atlantic", NeedsItemTypes = true };

            // Every collaborator is left out on purpose: a refresh that went past the check would fail on the first one.
            var outcome = await new TeamWorkItemRefresh(logger, null!, null!, null!, null!)
                .UpdateWorkItemsForTeam(new TeamOnItsConnection(team, new WorkTrackingSystemConnection()));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.SameAs(SyncOutcome.KeptBecauseItNeedsItemTypes));
                Assert.That(outcome.Reason, Is.EqualTo("needs item types"));
                Assert.That(logger.Written(Microsoft.Extensions.Logging.LogLevel.Information), Is.EqualTo(new List<string>
                {
                    "Not refreshing Atlantic: it reads no item types, so its data is kept until one is ticked",
                }));
            }
        }
    }
}
