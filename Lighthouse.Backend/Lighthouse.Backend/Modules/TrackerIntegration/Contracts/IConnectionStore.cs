using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Contracts
{
    /// <summary>
    /// What a caller that also writes work tracking connections may do. Changes reach the database only when
    /// <see cref="SaveChanges"/> is awaited; secrets are stored encrypted by that save.
    /// </summary>
    public interface IConnectionStore
    {
        void Add(WorkTrackingSystemConnection connection);

        void Update(WorkTrackingSystemConnection connection);

        void Remove(int connectionId);

        /// <summary>Removes the sign-in stored for the connection, in the same save as every other change.</summary>
        void SignOut(int connectionId);

        void ApplyConcurrencyTokenForEdit(IConcurrencyTokenEntity connection, Guid clientToken);

        Task SaveChanges();
    }
}
