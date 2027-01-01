using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Tests.API.DTO
{
    /// <summary>
    /// The highest place, counted from the leaf units, that a connection's tracker can fill, as the create form reads it.
    /// Every tracker kind has a row, so a new kind fails here until its reach is stated.
    /// </summary>
    [TestFixture]
    public class HighestFillablePlaceDtoTest
    {
        private static readonly Dictionary<WorkTrackingSystems, int?> Expected = new()
        {
            [WorkTrackingSystems.ServiceNow] = 1,
            [WorkTrackingSystems.KanbanAsCode] = null,
            [WorkTrackingSystems.Linear] = 2,
            [WorkTrackingSystems.Jira] = null,
            [WorkTrackingSystems.AzureDevOps] = null,
            [WorkTrackingSystems.Csv] = null,
        };

        private static WorkTrackingSystems[] EveryTrackerKind() => Enum.GetValues<WorkTrackingSystems>();

        [TestCaseSource(nameof(EveryTrackerKind))]
        public void Each_tracker_kind_offers_the_highest_place_its_items_reach(WorkTrackingSystems tracker)
        {
            if (!Expected.TryGetValue(tracker, out var expected))
            {
                Assert.Fail($"WHAT: the tracker kind {tracker} has no expected highest place. WHY: a new kind would reach the create form unchecked. HOW: add its row to Expected.");
            }

            Assert.That(WorkTrackingSystemConnectionDto.HighestFillablePlaceOf(tracker), Is.EqualTo(expected));
        }
    }
}
