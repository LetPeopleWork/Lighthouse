using Lighthouse.Backend.Modules.TrackerIntegration.Application;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.GraphQl
{
    /// <summary>The boards of a connection, or why there are none to show.</summary>
    public sealed record BoardsPayload(IReadOnlyList<Board>? Boards, BoardRefusal? Refusal)
    {
        internal static BoardsPayload Of(ConnectionBoardsOutcome<IEnumerable<Board>> outcome) => outcome switch
        {
            ConnectionBoardsOutcome<IEnumerable<Board>>.Answered answered => new([.. answered.Read], null),
            ConnectionBoardsOutcome<IEnumerable<Board>>.Refused refused => new(null, BoardRefusal.Of(refused.Verdict)),
            _ => new(null, BoardRefusal.NoBoards()),
        };
    }
}
