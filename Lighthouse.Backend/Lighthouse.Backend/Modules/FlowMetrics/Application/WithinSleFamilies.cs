using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics.Domain;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>
    /// What the Within SLE record of a unit reads. The day recorded live and a day filled in later
    /// both take their reader from here, so the two cannot count a window differently. A Cycle Time of 0 belongs to
    /// an item with no start, which the Within SLE widget does not count either.
    /// </summary>
    public static class WithinSleFamilies
    {
        // A leaf unit reads the list it remembers; an upper unit reads the items closed as they are now.
        public static WithinSleFamilyReader For(Unit unit, ILeafUnitItems leafUnitItems, IUpperUnitItems upperUnitItems, ILighthouseClock clock)
        {
            Func<DateTime, DateTime, IEnumerable<int>> cycleTimes = unit is Team leafUnit
                ? (windowStart, windowEnd) => leafUnitItems.CycleTimeData(leafUnit, windowStart, windowEnd).Select(item => item.WorkItem.CycleTime(clock.Zone))
                : (windowStart, windowEnd) => upperUnitItems.ClosedBetween((Portfolio)unit, windowStart, windowEnd).Select(item => item.CycleTime(clock.Zone));

            return new WithinSleFamilyReader(
                (windowStart, windowEnd) => Closed(cycleTimes(windowStart, windowEnd)),
                () => ServiceLevelExpectation.For(unit));
        }

        private static List<int> Closed(IEnumerable<int> cycleTimesInDays) => cycleTimesInDays.Where(cycleTime => cycleTime > 0).ToList();
    }
}
