using HotChocolate;
using HotChocolate.CostAnalysis.Types;
using HotChocolate.Types;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.GraphQl
{
    /// <summary>The boards a connection offers. Both are asked of the tracker.</summary>
    [ExtendObjectType("Connection")]
    public class ConnectionBoardFields
    {
        [Cost(10)]
        [AsksTheTracker]
        public async Task<BoardsPayload> GetBoards([Parent] IConnectionKey connection, IServiceScopeFactory scopes, CancellationToken cancellationToken)
            => BoardsPayload.Of(await Ask(connection.ConnectionId, scopes, (boards, stored) => boards.BoardsOf(stored)).WaitAsync(cancellationToken));

        [Cost(10)]
        [AsksTheTracker]
        public async Task<BoardPayload> GetBoard([Parent] IConnectionKey connection, string id, IServiceScopeFactory scopes, CancellationToken cancellationToken)
            => BoardPayload.Of(await Ask(connection.ConnectionId, scopes, (boards, stored) => boards.BoardOf(stored, id)).WaitAsync(cancellationToken));

        // A tracker cannot be told that the caller has left. The question has services of its own, so that a sign-in
        // it is just renewing is still stored after the request is gone.
        private static async Task<TAnswer> Ask<TAnswer>(
            int connectionId,
            IServiceScopeFactory scopes,
            Func<ConnectionBoards, WorkTrackingSystemConnection, Task<TAnswer>> question)
        {
            await using var scope = scopes.CreateAsyncScope();
            var stored = scope.ServiceProvider.GetRequiredService<IConnectionReader>().Find(connectionId)
                ?? throw ConnectionFields.NoSuchConnection();

            return await question(scope.ServiceProvider.GetRequiredService<ConnectionBoards>(), stored);
        }
    }
}
