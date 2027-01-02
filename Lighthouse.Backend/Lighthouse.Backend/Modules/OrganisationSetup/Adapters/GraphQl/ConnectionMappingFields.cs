using System.Diagnostics;
using HotChocolate;
using HotChocolate.CostAnalysis.Types;
using HotChocolate.Types;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.LevelDefaults;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    [ExtendObjectType("Query")]
    public class ConnectionMappingFields
    {
        [ChecksAccessItself("How a connection's item types are mapped onto the levels, the same for everybody and not specific to any unit.")]
        [Cost(10)]
        [SafeToCompress]
        [UseResolverScope]
        public async Task<ConnectionMappingAnswer> GetConnectionMapping(
            int connectionId,
            [Service] IConnectionMappingAdministration mappings,
            [Service] ILevelDefaultsAdministration defaults,
            CancellationToken cancellationToken)
        {
            var read = await mappings.Read(connectionId);
            return read switch
            {
                MappingRead.Found found => ConnectionMappingAnswer.Of(found.Mapping, await defaults.Read(connectionId, cancellationToken)),
                MappingRead.ConnectionNotFound => throw MappingRefusal.NoSuchConnection(connectionId).AsError(),
                _ => throw new UnreachableException($"No answer is written for {read.GetType().Name}."),
            };
        }

        [NeedsRight(RbacGuardRequirement.SystemAdmin)]
        [Cost(10)]
        [SafeToCompress]
        [UseResolverScope]
        public async Task<IReadOnlyList<MappingReaderAnswer>> GetMappingReaders(int connectionId, int level, string type, [Service] IConnectionMappingAdministration mappings)
        {
            var read = await mappings.ReadersOf(connectionId, LevelId.FromNumber(level), type);
            return read switch
            {
                ReadersRead.Found found => [.. found.Units.Select(MappingReaderAnswer.Of)],
                ReadersRead.ConnectionNotFound => throw MappingRefusal.NoSuchConnection(connectionId).AsError(),
                ReadersRead.LevelNotFound => throw MappingRefusal.NoSuchLevel(level).AsError(),
                _ => throw new UnreachableException($"No answer is written for {read.GetType().Name}."),
            };
        }

        [ChecksAccessItself("The item types a new connection of a tracker starts with, the same for everybody and naming no unit.")]
        [Cost(10)]
        [SafeToCompress]
        [UseResolverScope]
        public async Task<IReadOnlyList<ItemTypeProposalAnswer>> GetItemTypeProposals(Tracker tracker, [Service] IConnectionMappingAdministration mappings)
            => [.. (await mappings.Proposals(tracker.ToModel())).Select(ItemTypeProposalAnswer.Of)];
    }
}
