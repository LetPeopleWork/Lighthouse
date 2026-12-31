using Lighthouse.Backend.Models.Validation;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Application
{
    public abstract record ConnectionBoardsOutcome<TRead>
    {
        private ConnectionBoardsOutcome()
        {
        }

        public sealed record Answered(TRead Read) : ConnectionBoardsOutcome<TRead>;

        public sealed record NoBoards : ConnectionBoardsOutcome<TRead>;

        /// <summary>The tracker refused the read; the verdict says why.</summary>
        public sealed record Refused(ConnectionValidationResult Verdict) : ConnectionBoardsOutcome<TRead>;
    }
}
