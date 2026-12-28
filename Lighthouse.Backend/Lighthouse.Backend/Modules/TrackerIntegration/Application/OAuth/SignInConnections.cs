using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Application.OAuth
{
    internal static class SignInConnections
    {
        public static WorkTrackingSystemConnection LoadConnectionOrThrow(this IConnectionReader connections, int connectionId)
        {
            var connection = connections.Find(connectionId);
            if (connection is null)
            {
                throw new ArgumentException(
                    $"WorkTrackingSystemConnection with Id {connectionId} was not found.",
                    nameof(connectionId));
            }
            return connection;
        }
    }
}
