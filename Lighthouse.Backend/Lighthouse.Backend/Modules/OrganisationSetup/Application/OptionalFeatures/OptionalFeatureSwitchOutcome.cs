using Lighthouse.Backend.Models.OptionalFeatures;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.OptionalFeatures
{
    public abstract record OptionalFeatureSwitchOutcome
    {
        private OptionalFeatureSwitchOutcome()
        {
        }

        public sealed record Switched(OptionalFeature Feature) : OptionalFeatureSwitchOutcome;

        public sealed record NotFound : OptionalFeatureSwitchOutcome;

        public sealed record NotPremium : OptionalFeatureSwitchOutcome;
    }
}
