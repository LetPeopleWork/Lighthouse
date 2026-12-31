using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Application
{
    /// <summary>The boards of a connection. It has them when its connector can tell about boards.</summary>
    public sealed class ConnectionBoards(IWorkTrackingConnectorFactory connectorFactory)
    {
        public Task<ConnectionBoardsOutcome<IEnumerable<Board>>> BoardsOf(WorkTrackingSystemConnection connection)
            => Ask(connection, provider => provider.GetBoards(connection));

        public Task<ConnectionBoardsOutcome<BoardInformation>> BoardOf(WorkTrackingSystemConnection connection, string boardId)
            => Ask(connection, provider => provider.GetBoardInformation(connection, boardId));

        private async Task<ConnectionBoardsOutcome<TRead>> Ask<TRead>(
            WorkTrackingSystemConnection connection,
            Func<IBoardInformationProvider, Task<TRead>> read)
        {
            if (connectorFactory.GetWorkTrackingConnector(connection.WorkTrackingSystem) is not IBoardInformationProvider provider)
            {
                return new ConnectionBoardsOutcome<TRead>.NoBoards();
            }

            try
            {
                return new ConnectionBoardsOutcome<TRead>.Answered(await read(provider));
            }
            catch (WorkTrackingReadException refusal)
            {
                return new ConnectionBoardsOutcome<TRead>.Refused(refusal.Verdict);
            }
        }
    }
}
