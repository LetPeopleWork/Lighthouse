using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping
{
    public sealed class ConnectionMappingAdministrationService : IConnectionMappingAdministration
    {
        public Task<MappingRead> Read(int connectionId)
            => Task.FromResult<MappingRead>(new MappingRead.ConnectionNotFound());

        public Task<ReadersRead> ReadersOf(int connectionId, string level, string type)
            => Task.FromResult<ReadersRead>(new ReadersRead.ConnectionNotFound());

        public Task<MappingWriteOutcome> Add(int connectionId, string level, string type, string version)
            => Task.FromResult<MappingWriteOutcome>(new MappingWriteOutcome.ConnectionNotFound());

        public Task<MappingWriteOutcome> Remove(int connectionId, string level, string type, string version, IReadOnlyList<UnitId> confirmedUnits)
            => Task.FromResult<MappingWriteOutcome>(new MappingWriteOutcome.ConnectionNotFound());
    }
}
