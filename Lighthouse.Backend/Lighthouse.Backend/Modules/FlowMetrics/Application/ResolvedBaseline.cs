using Lighthouse.Backend.Modules.FlowMetrics.Domain;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    public sealed record ResolvedBaseline(DateTime? Start, DateTime? End, bool Configured, BaselineValidationResult Validation);
}
