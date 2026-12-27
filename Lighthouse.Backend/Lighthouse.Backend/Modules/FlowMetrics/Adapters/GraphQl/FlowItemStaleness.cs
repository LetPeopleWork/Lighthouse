using HotChocolate;
using Lighthouse.Backend.Models.Staleness;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    public sealed record FlowItemStaleness(bool IsStale, IReadOnlyList<FlowItemStaleReason> Reasons)
    {
        /// <summary>A row nobody judges is not stale.</summary>
        public static FlowItemStaleness Of(StalenessVerdict? verdict)
        {
            var judged = verdict ?? StalenessVerdict.NotStale;

            return new FlowItemStaleness(judged.IsStale, [.. judged.Reasons.Select(reason => new FlowItemStaleReason(KindOf(reason.Kind), reason.Days, reason.StateName))]);
        }

#pragma warning disable CS8524 // Every named kind has an arm, so a new one stops the build; an int cast outside the enum is no kind.
        private static FlowItemStaleReasonKind KindOf(StaleReasonKind kind) => kind switch
        {
            StaleReasonKind.TimeInState => FlowItemStaleReasonKind.TimeInState,
            StaleReasonKind.BlockedDuration => FlowItemStaleReasonKind.BlockedDuration,
            StaleReasonKind.TimeInStateWhileBlocked => FlowItemStaleReasonKind.TimeInStateWhileBlocked,
        };
#pragma warning restore CS8524
    }

    [GraphQLName("StaleReason")]
    public sealed record FlowItemStaleReason(FlowItemStaleReasonKind Kind, int Days, string? StateName);

    [GraphQLName("StaleReasonKind")]
    public enum FlowItemStaleReasonKind
    {
        TimeInState,
        BlockedDuration,
        TimeInStateWhileBlocked,
    }
}
