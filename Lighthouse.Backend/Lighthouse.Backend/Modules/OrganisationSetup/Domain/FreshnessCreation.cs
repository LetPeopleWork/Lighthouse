namespace Lighthouse.Backend.Modules.OrganisationSetup.Domain
{
    public abstract record FreshnessCreation
    {
        private FreshnessCreation()
        {
        }

        public sealed record Created(DataFreshness Freshness) : FreshnessCreation;

        public sealed record Refused(string Reason) : FreshnessCreation;
    }
}
