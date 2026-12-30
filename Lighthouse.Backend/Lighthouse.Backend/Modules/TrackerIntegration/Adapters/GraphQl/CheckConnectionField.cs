using HotChocolate.Types;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models.Validation;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.GraphQl
{
    [ExtendObjectType("Mutation")]
    public class CheckConnectionField
    {
        [NeedsRight(RbacGuardRequirement.SystemAdmin)]
        [AsksTheTracker]
        public async Task<ConnectionVerdict> CheckConnection(ConnectionToCheckInput connection, IServiceScopeFactory scopes, CancellationToken cancellationToken)
            => await QuestionThatOutlivesTheRequest.Ask(connection.Entered(), scopes).WaitAsync(cancellationToken) is { } result
                ? ConnectionVerdict.Of(result)
                : throw ConnectionFields.NoSuchConnection();

        /// <summary>
        /// A tracker cannot be told that the caller has left. The question therefore has services of its own, so that a sign-in
        /// it is just renewing is still stored after the request and its services are gone.
        /// </summary>
        private static class QuestionThatOutlivesTheRequest
        {
            public static async Task<ConnectionValidationResult?> Ask(ConnectionToCheck entered, IServiceScopeFactory scopes)
            {
                await using var scope = scopes.CreateAsyncScope();
                return await scope.ServiceProvider.GetRequiredService<IConnectionValidationService>().Validate(entered);
            }
        }
    }
}
