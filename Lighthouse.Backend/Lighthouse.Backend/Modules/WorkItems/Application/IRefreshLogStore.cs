using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.WorkItems.Application
{
    /// <summary>Keeps the refresh log: what each refresh of a Team, Portfolio or forecast round recorded.</summary>
    public interface IRefreshLogStore
    {
        void Add(RefreshLog entry);

        void Remove(RefreshLog entry);

        Task Save();

        IReadOnlyList<RefreshLog> GetAll();

        /// <summary>The rows of one entity and type, newest first: by time of execution, then by id.</summary>
        IReadOnlyList<RefreshLog> HistoryOf(RefreshType type, int entityId);

        IReadOnlyList<RefreshLog> AllOf(RefreshType type, int entityId);
    }
}
