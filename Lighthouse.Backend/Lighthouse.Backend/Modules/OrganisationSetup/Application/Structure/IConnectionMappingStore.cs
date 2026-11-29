using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure
{
    public interface IConnectionMappingStore
    {
        /// <returns>
        /// The stored mapping, or a new one with the create defaults, saved with the caller's unit of work.
        /// </returns>
        Task<ConnectionMapping> ForConnection(int connectionId, CancellationToken cancellationToken);

        /// <returns>The stored mapping, or the create defaults of the connection, staging nothing.</returns>
        Task<ConnectionMapping> Peek(int connectionId, CancellationToken cancellationToken);

        /// <summary>Stages the mapping, such as a level a unit widened, to be saved with the caller's unit of work.</summary>
        Task Stage(ConnectionMapping mapping, CancellationToken cancellationToken);

        Task<IReadOnlyList<ConnectionMapping>> All(CancellationToken cancellationToken);

        Task Save(ConnectionMapping mapping, CancellationToken cancellationToken);
    }
}
