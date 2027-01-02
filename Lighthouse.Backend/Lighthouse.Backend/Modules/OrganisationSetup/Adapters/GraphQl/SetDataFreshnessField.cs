using System.Diagnostics;
using HotChocolate;
using HotChocolate.Types;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    [ExtendObjectType("Mutation")]
    public class SetDataFreshnessField
    {
        [NeedsRight(RbacGuardRequirement.SystemAdmin)]
        [UseResolverScope]
        public Task<SetUpPayload> SetDataFreshness(int level, int maxAgeMinutes, [Service] ILevelFreshnessSettings freshness, CancellationToken cancellationToken)
            => OvertakenSave.AnsweredWith(
                () => SetUpPayload.Refused(new SetUpRefusal(SetUpRefusalReason.ChangedMeanwhile, LevelSentences.ChangedMeanwhile)),
                () => Save(level, maxAgeMinutes, freshness, cancellationToken));

        private static async Task<SetUpPayload> Save(int level, int maxAgeMinutes, ILevelFreshnessSettings freshness, CancellationToken cancellationToken)
        {
            var outcome = await freshness.Save(LevelId.FromNumber(level), maxAgeMinutes, cancellationToken);
            return outcome switch
            {
                FreshnessSaveOutcome.Saved => SetUpPayload.Done,
                FreshnessSaveOutcome.ValueRefused refused => SetUpPayload.Refused(SetUpRefusal.NotAccepted(refused.Sentence)),
                FreshnessSaveOutcome.LevelNotFound notFound => SetUpPayload.Refused(SetUpRefusal.NotFound($"{notFound.Sentence}.")),
                _ => throw new UnreachableException($"No answer is written for {outcome.GetType().Name}."),
            };
        }
    }
}
