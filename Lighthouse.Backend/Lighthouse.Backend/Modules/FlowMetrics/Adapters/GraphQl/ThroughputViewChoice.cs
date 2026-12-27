using HotChocolate;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>All finished items, or only those the unit's forecast filter keeps. A unit without a filter answers both alike.</summary>
    [GraphQLName("ThroughputView")]
    public enum ThroughputViewChoice
    {
        Unfiltered,
        Filtered,
    }

    internal static class ThroughputViewChoices
    {
#pragma warning disable CS8524 // Every named view has an arm, so a new one stops the build; an int cast outside the enum is no view.
        public static ThroughputView ToThroughputView(this ThroughputViewChoice view) => view switch
        {
            ThroughputViewChoice.Unfiltered => ThroughputView.Unfiltered,
            ThroughputViewChoice.Filtered => ThroughputView.Filtered,
        };
#pragma warning restore CS8524
    }
}
