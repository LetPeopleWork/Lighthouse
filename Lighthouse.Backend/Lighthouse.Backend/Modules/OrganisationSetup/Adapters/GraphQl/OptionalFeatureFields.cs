using HotChocolate;
using HotChocolate.CostAnalysis.Types;
using HotChocolate.Types;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    [ExtendObjectType("Query")]
    public class OptionalFeatureFields
    {
        [ChecksAccessItself("Every page reads it, the same for everybody and not about any unit.")]
        [Cost(10)]
        [SafeToCompress]
        public IReadOnlyList<OptionalFeatureAnswer> GetOptionalFeatures([Service] IOptionalFeatureReader features)
            => [.. features.GetAll().Select(OptionalFeatureAnswer.Of)];
    }
}
