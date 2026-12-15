using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    public interface IBlockedHistoryQuery
    {
        /// <summary>The unit's blocked items on a day: those blocked now for today and later, those with a blocked spell open that day for a past day.</summary>
        IReadOnlyList<BlockedItemReading> BlockedItemsAt(Unit unit, DateOnly day);

        /// <summary>The unit's items in progress as of a day, each with whether it was blocked then.</summary>
        IReadOnlyList<BlockedItemReading> InProgressAsOf(Unit unit, DateTime asOfDate);

        /// <summary>One point per day from the first captured count to the end of the window, each carrying the latest count captured on or before it.</summary>
        IReadOnlyList<BlockedCountPoint> CountHistory(UnitId unit, DateOnly start, DateOnly end);
    }
}
