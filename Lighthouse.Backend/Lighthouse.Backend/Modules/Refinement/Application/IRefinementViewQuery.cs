using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Refinement;

namespace Lighthouse.Backend.Modules.Refinement.Application
{
    public interface IRefinementViewQuery
    {
        /// <param name="connection">The connection the Team is stored on. A Team without refinement states needs none.</param>
        /// <param name="presentedVoterKey">The key the reader's browser keeps, used only to mark the reader's own votes.</param>
        /// <returns>Null when the Team has refinement states and no connection was handed in.</returns>
        RefinementView? ForTeam(Team team, WorkTrackingSystemConnection? connection, string? presentedVoterKey);

        /// <param name="presentedVoterKey">The key the reader's browser keeps, used only to mark the reader's own entries.</param>
        /// <returns>Null when there is no such Team or the Work Item is not in its refinement.</returns>
        SizingLog? LogOf(int teamId, string workItemReference, string? presentedVoterKey);

        /// <summary>Whether the Team has chosen at least one state to refine in, so its refinement needs its connection.</summary>
        bool Refines(int teamId);
    }

    /// <summary>Everything said about one Work Item, oldest first, and who currently votes each answer. Every reader sees every entry.</summary>
    public sealed record SizingLog(List<SizingLogLine> Entries, VoterNames Voters);

    /// <summary>
    /// The names of the people whose current vote is each answer, in the order those votes were cast. Each list
    /// holds one name per voter, never one per distinct name, because two people may give the same name.
    /// </summary>
    public sealed record VoterNames(List<string> Yes, List<string> YesBut, List<string> No)
    {
        public VoteSplit Split => new(Yes.Count, YesBut.Count, No.Count);
    }

    /// <param name="VoterName">The name as it stood when the entry was written; the voter's key is never handed out.</param>
    /// <param name="RecordedAt">When the entry was written, in UTC.</param>
    /// <param name="IsOpenQuestion">Whether this entry is a question still waiting for its asker's vote.</param>
    public sealed record SizingLogLine(
        SizingEntryKind Kind,
        SizingAnswer? Answer,
        string? Comment,
        string VoterName,
        SizingChannel Channel,
        DateTime RecordedAt,
        bool IsMine,
        bool IsOpenQuestion);

    /// <param name="StagesConfigured">Whether the Team sets any stage rule; without one no row has a stage.</param>
    /// <param name="Calendar">When the Team next refines, and whether it does today; no date without a cadence.</param>
    public sealed record RefinementView(
        bool RefinementConfigured,
        List<RefinementRow> WorkItems,
        Yardstick Yardstick,
        VoterIdentityKind VoterIdentity,
        RefinementNeed Need,
        bool StagesConfigured = false,
        RefinementCalendarFacts? Calendar = null)
    {
        public RefinementCalendarFacts CalendarFacts => Calendar ?? RefinementCalendarFacts.None;

        public int ReadyByVotesCount => RefinementResolution.ReadyByVotesCountOf(WorkItems);

        public ReadySource ReadySource => RefinementResolution.ReadySourceOf(StagesConfigured);

        public int ReadyCount => RefinementResolution.ReadyCountOf(StagesConfigured, WorkItems);
    }

    /// <param name="Stage">The stage the Team's rules give the row; null when the Team sets no stage rule.</param>
    /// <param name="SignalsDisagree">Whether the stage and the votes cast differ on the row being Ready.</param>
    public sealed record RefinementRow(WorkItem WorkItem, RowVotes Votes, RowStanding Standing, RefinementStage? Stage = null, bool SignalsDisagree = false)
    {
        public RowConversation Conversation { get; init; } = RowConversation.None;
    }

    /// <summary>Whether anybody has said something on the row, and whether somebody without a vote is waiting for an answer.</summary>
    public sealed record RowConversation(bool HasComments, bool HasOpenQuestion)
    {
        public static RowConversation None { get; } = new(false, false);
    }

    /// <summary>When the Team next refines, and how its ready Work Items compare with what it is likely to pull over one Refinement cycle.</summary>
    public sealed record RefinementOutlook(RefinementCalendarFacts Calendar, RefinementNeed Need);

    /// <param name="Verdict">Null exactly when <paramref name="UnavailableReason"/> says why there is no range.</param>
    public sealed record RefinementNeed(RefinementVerdict? Verdict, NeedUnavailableReason? UnavailableReason, NeedRange? Range)
    {
        public static RefinementNeed Unavailable(NeedUnavailableReason reason) => new(null, reason, null);
    }

    /// <summary>
    /// How many Work Items the Team is likely to pull over the <paramref name="HorizonWorkingDays"/> of one
    /// Refinement <paramref name="Cycle"/>, read at the two likelihoods of its band. The high end is stated as
    /// forecast, never cut down to the Work Items listed.
    /// </summary>
    public sealed record NeedRange(int Low, int High, int LowPercentile, int HighPercentile, int HorizonWorkingDays, RefinementCycle Cycle);

    /// <summary>Which signal the tab's ready count follows.</summary>
    public enum ReadySource
    {
        Votes = 0,
        Stages = 1,
    }

    /// <summary>What the votes make of a row, and how many more votes it needs when that is what stands in the way.</summary>
    public sealed record RowStanding(RowReadiness Readiness, int? MissingVotes)
    {
        public static RowStanding Ready { get; } = new(RowReadiness.Ready, null);
    }

    /// <summary>How many people currently have a vote on the row, the reader's own vote, if any, and how the votes split.</summary>
    public sealed record RowVotes(int VoteCount, SizingAnswer? MyVote, VoteSplit Split)
    {
        public static RowVotes None { get; } = new(0, null, VoteSplit.None);
    }

    /// <summary>How many current votes say each answer.</summary>
    public sealed record VoteSplit(int Yes, int YesBut, int No)
    {
        public static VoteSplit None { get; } = new(0, 0, 0);
    }

    /// <summary>The number every voter answers against: so many days, with so much probability.</summary>
    public sealed record Yardstick(YardstickSource Source, int? Days, int? Probability)
    {
        public static Yardstick None { get; } = new(YardstickSource.Unavailable, null, null);
    }

    /// <summary>How a voter is known on this instance: by their account, or by a name they declare.</summary>
    public enum VoterIdentityKind
    {
        Account = 0,
        SelfDeclared = 1,
    }
}
