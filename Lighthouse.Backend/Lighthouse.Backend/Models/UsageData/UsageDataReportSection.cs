namespace Lighthouse.Backend.Models.UsageData
{
    /// <summary>
    /// Which sections a report showed when it was created. Never which numbers a section shows, never the order
    /// somebody put them in, and nothing about the report itself.
    ///
    /// Usage data's own list rather than the product's metric keys, so a new section says nothing until somebody
    /// appends it here and the usage data page says so too.
    /// </summary>
    public enum UsageDataReportSection
    {
        // Zero is a real answer here, not a stand-in for "none given". Anything reading this has to
        // establish that a value was actually sent before trusting it.
        Wip = 0,
        CycleTime = 1,
        WorkItemAge = 2,
        Throughput = 3,
        Arrivals = 4,
    }
}
