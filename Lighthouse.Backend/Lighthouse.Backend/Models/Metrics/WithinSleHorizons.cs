namespace Lighthouse.Backend.Models.Metrics
{
    /// <summary>
    /// The trailing windows, in days, of the Within SLE record. The day recorded today, the day filled in later, and
    /// everything that lets a reader pick a window take them from here, so nobody can ask for a window without a record.
    /// </summary>
    public static class WithinSleHorizons
    {
        public static readonly IReadOnlyList<int> InDays = [30, 60, 90];
    }
}
