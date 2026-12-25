using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Reports.Application;
using Lighthouse.Backend.Modules.Reports.Domain;

namespace Lighthouse.Backend.API.DTO.Reports
{
    public class NewReportRequest
    {
        public const string ThenAndNowIncomplete = NewReportFactory.ThenAndNowIncomplete;

        public string? TemplateKey { get; set; }

        public string? Name { get; set; }

        public List<string>? ShownMetricKeys { get; set; }

        public NewThenAndNowRequest? ThenAndNow { get; set; }

        /// <summary>The report to create; null when a Then &amp; Now report lacks the day Then ends or its length.</summary>
        public NewReport? ToNewReport()
        {
            var thenAndNow = ThenAndNow is { ThenEndDate: DateOnly thenEndDate, ThenLengthDays: int thenLengthDays }
                ? new NewThenAndNow(thenEndDate, thenLengthDays, ThenAndNow.NowLengthDays)
                : null;

            return NewReportFactory.Of(TemplateKey, Name, ShownMetricKeys, thenAndNow);
        }
    }

    public sealed class NewThenAndNowRequest
    {
        public DateOnly? ThenEndDate { get; set; }

        public int? ThenLengthDays { get; set; }

        public int? NowLengthDays { get; set; }
    }
}
