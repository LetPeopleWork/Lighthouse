namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    public static class ReportRefusalReasons
    {
        /// <summary>A refusal code is the name of its member with the words joined by hyphens.</summary>
        public static ReportRefusalReason Of(string code)
            => Enum.Parse<ReportRefusalReason>(code.Replace("-", "", StringComparison.Ordinal), ignoreCase: true);
    }
}
