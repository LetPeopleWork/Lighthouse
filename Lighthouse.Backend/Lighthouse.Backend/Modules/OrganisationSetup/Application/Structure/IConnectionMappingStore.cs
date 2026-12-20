using Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;
using Lighthouse.Backend.Models;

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

        /// <summary>
        /// Deletes at once the connection's stored rows on exactly these levels. A row on any other level stays, even one
        /// written after the caller chose the levels.
        /// </summary>
        Task DeleteRowsOn(int connectionId, IReadOnlyCollection<LevelId> levels, CancellationToken cancellationToken);

        /// <returns>The stored mapping, or the create defaults of the connection, with the version its level rows were read at.</returns>
        Task<MappingForChange> LoadForChange(int connectionId, CancellationToken cancellationToken);

        /// <summary>
        /// Inside the open transaction, takes each level row by a conditional update on the version it was read at.
        /// </summary>
        /// <returns>False, with nothing taken, when any of the rows moved since that version.</returns>
        Task<bool> TakeIfUnchanged(int connectionId, IReadOnlyCollection<LevelId> levels, string version, CancellationToken cancellationToken);

        /// <summary>
        /// Stages the tracked level row so that the caller's save updates it only while it still carries the token it was read with.
        /// </summary>
        Task ConfirmUnchanged(int connectionId, LevelId level, CancellationToken cancellationToken);

        /// <summary>Runs the work in one transaction, retried as the database's execution strategy asks.</summary>
        /// <returns>The work's answer; the transaction commits when it is true and rolls back otherwise.</returns>
        Task<bool> InOneTransaction(Func<CancellationToken, Task<bool>> work, CancellationToken cancellationToken);
    }
}
