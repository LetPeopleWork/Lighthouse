namespace Lighthouse.Backend.Modules.Forecasting.Domain
{
    /// <summary>What asking for a Feature WIP answered: the Feature WIP itself, or why it cannot be one.</summary>
    public abstract record FeatureWipRequest
    {
        private FeatureWipRequest()
        {
        }

        public sealed record Accepted(FeatureWip FeatureWip) : FeatureWipRequest;

        public sealed record Refused(string Reason) : FeatureWipRequest;
    }
}
