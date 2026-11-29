namespace Lighthouse.Backend.Modules.Forecasting.Contracts
{
    /// <summary>What staging a Team's capacity answered: staged with the request's unit of work, or refused before anything was staged.</summary>
    public abstract record CapacityStaging
    {
        private CapacityStaging()
        {
        }

        public sealed record Staged : CapacityStaging;

        public sealed record FeatureWipRefused(string Reason, int Least) : CapacityStaging;
    }
}
