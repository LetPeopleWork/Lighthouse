using Lighthouse.Backend.Models.Refinement;

namespace Lighthouse.Backend.Modules.Refinement.Application
{
    public interface ISizingLogQuery
    {
        /// <param name="presentedVoterKey">The key the reader's browser keeps, used only to mark the reader's own entries.</param>
        /// <returns>Null when there is no such Team or the Work Item is not in its refinement.</returns>
        SizingLog? LogOf(int teamId, string workItemReference, string? presentedVoterKey);
    }

    /// <summary>Everything said about one Work Item, oldest first, and who currently votes each answer. Every reader sees every entry.</summary>
    public sealed record SizingLog(List<SizingLogLine> Entries, VoterNames Voters);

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
}
