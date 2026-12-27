using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.ConnectionHealth;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Application.ConnectionHealth
{
    /// <summary>
    /// How the connections are, as recorded. It asks no tracker and writes nothing.
    /// </summary>
    public interface IConnectionHealthQuery
    {
        Task<IReadOnlyList<ConnectionHealthDto>> GetHealthAsync();

        /// <summary>The health of one connection, as it is shown in the list of all of them.</summary>
        ConnectionHealthDto HealthOf(WorkTrackingSystemConnection connection);
    }
}
