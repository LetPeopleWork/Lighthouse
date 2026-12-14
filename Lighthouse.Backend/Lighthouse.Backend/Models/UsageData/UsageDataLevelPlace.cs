namespace Lighthouse.Backend.Models.UsageData
{
    /// <summary>
    /// Where a level sits, counted from the Teams: the level right above them is the second. That place is the
    /// whole of what an event says about a level - never its name, its id or how many levels there are.
    /// </summary>
    public enum UsageDataLevelPlace
    {
        // Zero is a real answer here, not a stand-in for "none given". Anything reading this has to
        // establish that a value was actually sent before trusting it.
        Second = 0,

        Third = 1,

        Fourth = 2,

        FifthOrHigher = 3,
    }
}
