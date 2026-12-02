using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Contracts
{
    /// <summary>
    /// What a caller that only reads work tracking connections may ask. A connection comes back tracked, with its
    /// options, additional field definitions and write-back mappings loaded.
    /// </summary>
    public interface IConnectionReader
    {
        WorkTrackingSystemConnection? Find(int connectionId);

        bool Exists(int connectionId);

        IReadOnlyList<WorkTrackingSystemConnection> All();
    }
}
