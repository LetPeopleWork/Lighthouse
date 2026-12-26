namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    /// <summary>One outcome per report, or why the whole run was refused and nothing changed.</summary>
    public sealed record BulkRemovalPayload
    {
        private BulkRemovalPayload(IReadOnlyList<BulkRemovalOutcomeDetails> outcomes, ReportRefusal? refusal)
        {
            Outcomes = outcomes;
            Refusal = refusal;
        }

        public IReadOnlyList<BulkRemovalOutcomeDetails> Outcomes { get; }

        public ReportRefusal? Refusal { get; }

        public static BulkRemovalPayload Refused(ReportRefusal refusal) => new([], refusal);

        public static BulkRemovalPayload Of(IReadOnlyList<BulkRemovalOutcomeDetails> outcomes) => new(outcomes, null);
    }
}
