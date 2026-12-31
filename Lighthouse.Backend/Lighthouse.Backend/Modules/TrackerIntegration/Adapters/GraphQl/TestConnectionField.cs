using HotChocolate.Types;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models.ConnectionHealth;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Application.ConnectionHealth;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.GraphQl
{
    [ExtendObjectType("Mutation")]
    public class TestConnectionField
    {
        [NeedsRight(RbacGuardRequirement.SystemAdmin)]
        [AsksTheTracker]
        public async Task<ConnectionHealth> TestConnection(int id, IServiceScopeFactory scopes, CancellationToken cancellationToken)
            => await QuestionThatOutlivesTheRequest.Ask(id, scopes).WaitAsync(cancellationToken) is { } health
                ? ConnectionHealth.Of(health)
                : throw ConnectionFields.NoSuchConnection();

        /// <summary>
        /// A tracker cannot be told that the caller has left. The question has services of its own, so that its verdict
        /// and a sign-in it is just renewing are still stored after the request is gone.
        /// </summary>
        private static class QuestionThatOutlivesTheRequest
        {
            public static async Task<ConnectionHealthDto?> Ask(int id, IServiceScopeFactory scopes)
            {
                await using var scope = scopes.CreateAsyncScope();
                return await scope.ServiceProvider.GetRequiredService<IConnectionHealthCheck>().TestConnectionAsync(id);
            }
        }
    }
}
