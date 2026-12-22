using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Validation;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Contracts
{
    public interface IConnectionCheck
    {
        Task<ConnectionValidationResult> Check(WorkTrackingSystemConnection connection);
    }
}
