using Lighthouse.Backend.Models.Reports;

namespace Lighthouse.Backend.Modules.Reports.Domain
{
    public static class NewReportFactory
    {
        /// <summary>The one type of report that is created from two windows of time.</summary>
        public const string ThenAndNowTemplateKey = "then-and-now";

        public const string ThenAndNowIncomplete = "A report needs the day Then ends and how many days it spans.";

        /// <summary>The report to create; null when a Then &amp; Now report comes without its windows.</summary>
        public static NewReport? Of(string? templateKey, string? name, IReadOnlyList<string>? shownMetricKeys, NewThenAndNow? thenAndNow)
            => thenAndNow is null && templateKey == ThenAndNowTemplateKey
                ? null
                : new NewReport(templateKey ?? string.Empty, name ?? string.Empty, shownMetricKeys ?? [], thenAndNow);
    }
}
