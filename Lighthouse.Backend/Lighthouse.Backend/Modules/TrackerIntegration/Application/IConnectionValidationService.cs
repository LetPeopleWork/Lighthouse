using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Validation;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Application
{
    public interface IConnectionValidationService
    {
        /// <summary>Asks the tracker whether a connection works that is being created or edited. Stores nothing.</summary>
        Task<ConnectionValidationResult> Validate(WorkTrackingSystemConnection proposed);
    }
}
