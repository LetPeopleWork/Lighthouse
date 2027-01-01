using System.Diagnostics;
using HotChocolate;
using HotChocolate.Types;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    [ExtendObjectType("Mutation")]
    public class SaveTerminologyField
    {
        [NeedsRight(RbacGuardRequirement.SystemAdmin)]
        [UseResolverScope]
        public async Task<SetUpPayload> SaveTerminology(IReadOnlyList<TermInput> terms, [Service] ITerminologyService terminology)
        {
            var outcome = await terminology.UpdateTerminology(terms.Select(term => new TerminologyEntry { Key = term.Key, Value = term.Value }));
            return outcome switch
            {
                TerminologyUpdateOutcome.Updated => SetUpPayload.Done,
                TerminologyUpdateOutcome.NotPremium => SetUpPayload.Refused(SetUpRefusal.NotPremium),
                TerminologyUpdateOutcome.KeysNameALevel refused => SetUpPayload.Refused(SetUpRefusal.NotAccepted(refused.Sentence)),
                _ => throw new UnreachableException($"No answer is written for {outcome.GetType().Name}."),
            };
        }
    }
}
