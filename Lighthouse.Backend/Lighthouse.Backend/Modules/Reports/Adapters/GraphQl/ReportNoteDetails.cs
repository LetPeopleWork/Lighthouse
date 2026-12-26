using HotChocolate;
using Lighthouse.Backend.Modules.Reports.Domain;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    [GraphQLName("ReportNote")]
    public sealed record ReportNoteDetails(int Id, string Text, DateOnly CreatedOn, DateOnly? LastEditedOn, string? AuthorDisplayName, bool CanModify)
    {
        public static ReportNoteDetails Of(ReportNoteRead note, ILighthouseClock clock)
            => new(
                note.Id,
                note.Text,
                clock.ToInstanceDay(note.CreatedAt),
                note.LastEditedAt is { } edited ? clock.ToInstanceDay(edited) : null,
                note.AuthorDisplayName,
                note.CanModify);
    }
}
