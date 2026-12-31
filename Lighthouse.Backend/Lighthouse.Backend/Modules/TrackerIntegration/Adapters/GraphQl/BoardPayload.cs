using Lighthouse.Backend.Modules.TrackerIntegration.Application;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.GraphQl
{
    /// <summary>The settings one board holds, or why they could not be read.</summary>
    public sealed record BoardPayload(BoardInformation? Board, BoardRefusal? Refusal)
    {
        internal static BoardPayload Of(ConnectionBoardsOutcome<BoardInformation> outcome) => outcome switch
        {
            ConnectionBoardsOutcome<BoardInformation>.Answered answered => new(answered.Read, null),
            ConnectionBoardsOutcome<BoardInformation>.Refused refused => new(null, BoardRefusal.Of(refused.Verdict)),
            _ => new(null, BoardRefusal.NoBoards()),
        };
    }
}
