namespace Lighthouse.Backend.Modules.TrackerIntegration.Application
{
    public abstract record ConnectionRemovalOutcome
    {
        private ConnectionRemovalOutcome()
        {
        }

        public sealed record Removed : ConnectionRemovalOutcome;

        /// <summary>Nothing was removed; the reason is a sentence that is shown as it stands.</summary>
        public sealed record InUse(string Reason) : ConnectionRemovalOutcome;

        public sealed record NotFound : ConnectionRemovalOutcome;
    }
}
