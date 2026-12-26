using Lighthouse.Backend.Modules.Reports.Domain;

namespace Lighthouse.Backend.Modules.Reports.Application
{
    public interface IReportNoteCallerSource
    {
        /// <summary>Who is writing a note in this request.</summary>
        Task<ReportNoteCaller> NoteCaller(CancellationToken cancellationToken);
    }
}
