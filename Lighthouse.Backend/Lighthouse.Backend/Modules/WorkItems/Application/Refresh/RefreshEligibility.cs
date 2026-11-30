namespace Lighthouse.Backend.Modules.WorkItems.Application.Refresh
{
    /// <summary>Whether a unit may refresh now, and if not, why it is skipped.</summary>
    public abstract record RefreshEligibility
    {
        private RefreshEligibility()
        {
        }

        public sealed record Refresh : RefreshEligibility;

        public sealed record Skip(SkipReason Reason) : RefreshEligibility;
    }

    public enum SkipReason
    {
        NeedsItemTypes,
        FreeTierExceeded,
    }
}
