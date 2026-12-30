using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Validation;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Application
{
    public interface IConnectionValidationService
    {
        /// <summary>Asks the tracker whether a connection works that is being created or edited. Stores nothing.</summary>
        Task<ConnectionValidationResult> Validate(WorkTrackingSystemConnection proposed);

        /// <summary>The same for a caller that sends no additional fields: those of the stored connection are checked. Null when the connection it names does not exist.</summary>
        Task<ConnectionValidationResult?> Validate(ConnectionToCheck entered);
    }
}
