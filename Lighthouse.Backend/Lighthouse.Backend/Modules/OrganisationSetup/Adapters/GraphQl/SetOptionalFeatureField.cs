using System.Diagnostics;
using HotChocolate;
using HotChocolate.Types;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.OptionalFeatures;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    [ExtendObjectType("Mutation")]
    public class SetOptionalFeatureField
    {
        [NeedsRight(RbacGuardRequirement.SystemAdmin)]
        [UseResolverScope]
        public async Task<SetUpPayload> SetOptionalFeature(string key, bool enabled, [Service] OptionalFeatureSwitching switching)
        {
            var outcome = await switching.Switch(key, enabled);
            return outcome switch
            {
                OptionalFeatureSwitchOutcome.Switched => SetUpPayload.Done,
                OptionalFeatureSwitchOutcome.NotPremium => SetUpPayload.Refused(SetUpRefusal.NotPremium),
                OptionalFeatureSwitchOutcome.NotFound => SetUpPayload.Refused(SetUpRefusal.NotFound($"There is no switch with the key {key}, so nothing was changed. Use one of the keys that optionalFeatures lists.")),
                _ => throw new UnreachableException($"No answer is written for {outcome.GetType().Name}."),
            };
        }
    }
}
