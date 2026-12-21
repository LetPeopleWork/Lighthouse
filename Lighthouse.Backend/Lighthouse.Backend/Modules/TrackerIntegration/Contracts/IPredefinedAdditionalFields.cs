using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Contracts
{
    /// <summary>
    /// The additional fields a connection's tracker contributes by itself, so a caller that stores connections can
    /// register them without reaching the connectors.
    /// </summary>
    public interface IPredefinedAdditionalFields
    {
        IReadOnlyList<AdditionalFieldDefinition> For(WorkTrackingSystemConnection connection);
    }
}
