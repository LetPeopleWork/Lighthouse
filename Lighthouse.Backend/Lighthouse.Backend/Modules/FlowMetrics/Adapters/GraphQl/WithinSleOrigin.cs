using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>Whether a day was recorded as it happened or filled in later.</summary>
    public enum WithinSleOrigin
    {
        Recorded,
        FilledIn,
    }

    internal static class WithinSleOrigins
    {
#pragma warning disable CS8524 // Every named origin has an arm, so a new one stops the build; an int cast outside the enum is no origin.
        public static WithinSleOrigin ToSchema(this WithinSleSnapshotOrigin origin) => origin switch
        {
            WithinSleSnapshotOrigin.Recorded => WithinSleOrigin.Recorded,
            WithinSleSnapshotOrigin.FilledIn => WithinSleOrigin.FilledIn,
        };
#pragma warning restore CS8524
    }
}
