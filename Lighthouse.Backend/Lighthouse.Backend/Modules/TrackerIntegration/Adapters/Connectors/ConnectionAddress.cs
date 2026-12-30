using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Jira;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors
{
    internal sealed class ConnectionAddress : IConnectionAddress
    {
        public IReadOnlyList<WorkTrackingSystemConnectionOption> CleanedIn(WorkTrackingSystems tracker, IEnumerable<ConnectionOptionInput> sent)
            => [.. sent.Select(option => new WorkTrackingSystemConnectionOption
            {
                Key = option.Key,
                Value = JiraSiteAddress.ForOption(tracker, option.Key, option.Value),
                IsSecret = option.IsSecret,
                IsOptional = option.IsOptional,
            })];

        public bool IsHeldBy(WorkTrackingSystemConnection connection)
            => AuthenticationMethodSchema.GetAddressKeys(connection.WorkTrackingSystem) is var addressKeys
                && connection.Options.Exists(option => addressKeys.Contains(option.Key));
    }
}
