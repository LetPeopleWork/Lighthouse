using Lighthouse.Backend.Models.Validation;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Application
{
    /// <summary>
    /// A read a connector refused, carrying the verdict that says why. <see cref="ConnectionBoards"/> catches this rather
    /// than a provider's own exception type, so the refusal keeps the name the connector gave it.
    /// </summary>
    public abstract class WorkTrackingReadException(ConnectionValidationResult verdict)
        : Exception(verdict.Message)
    {
        public ConnectionValidationResult Verdict { get; } = verdict;
    }
}
