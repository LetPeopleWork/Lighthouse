using HotChocolate;
using HotChocolate.CostAnalysis.Types;
using HotChocolate.Types;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    [ExtendObjectType("Query")]
    public class LevelFields
    {
        internal const string NotBuilt = "The levels are not built yet.";

        [ChecksAccessItself("The organisation's own words for its levels, which every page reads, the same for everybody.")]
        [Cost(10)]
        [SafeToCompress]
        [UseResolverScope]
        public async Task<IReadOnlyList<LevelAnswer>> GetLevels([Service] LevelChanges levels, CancellationToken cancellationToken)
            => await levels.Held(cancellationToken) is { } held
                ? [.. held.Select(LevelAnswer.Of)]
                : throw new GraphQLException(NotBuilt);
    }

    [ExtendObjectType<LevelAnswer>]
    public class LevelMappedOnFields
    {
        [ChecksAccessItself("Connection names, which every signed-in user may read, so anyone sees which level still needs setting up.")]
        [SafeToCompress]
        public async Task<IReadOnlyList<string>> GetMappedOn([Parent] LevelAnswer level, MappedOnLoader mappedOn, CancellationToken cancellationToken)
            => await mappedOn.LoadAsync(level.Level, cancellationToken) ?? [];
    }
}
