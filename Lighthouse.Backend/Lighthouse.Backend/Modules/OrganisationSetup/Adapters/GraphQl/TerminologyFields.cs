using HotChocolate;
using HotChocolate.CostAnalysis.Types;
using HotChocolate.Types;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    [ExtendObjectType("Query")]
    public class TerminologyFields
    {
        [ChecksAccessItself("Every page reads it, the same for everybody and not about any unit.")]
        [Cost(10)]
        [SafeToCompress]
        public IReadOnlyList<Term> GetTerminology([Service] ITerminologyService terminology)
            => [.. terminology.GetAll().Select(Term.Of)];
    }
}
