using Lighthouse.Backend.Modules.Reports.Domain;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    /// <summary>The saved note, or why nothing was changed. A removed note leaves both empty.</summary>
    public sealed record ReportNotePayload
    {
        private ReportNotePayload(ReportNoteDetails? note, ReportRefusal? refusal)
        {
            Note = note;
            Refusal = refusal;
        }

        public ReportNoteDetails? Note { get; }

        public ReportRefusal? Refusal { get; }

        public static ReportNotePayload Saved(ReportOutcome<ReportNoteRead> outcome, ILighthouseClock clock)
            => outcome.Value is { } note
                ? new(ReportNoteDetails.Of(note, clock), null)
                : new(null, ReportRefusal.Of(outcome.Code, null));

        public static ReportNotePayload Removed(ReportOutcome<ReportNoteRead> outcome)
            => new(null, outcome.Status == ReportOutcomeStatus.Done ? null : ReportRefusal.Of(outcome.Code, null));
    }
}
