namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    /// <summary>One outcome per unit, or why the whole run was refused and nothing changed.</summary>
    public sealed record BulkCreationPayload
    {
        private BulkCreationPayload(IReadOnlyList<BulkCreationOutcomeDetails> outcomes, ReportRefusal? refusal)
        {
            Outcomes = outcomes;
            Refusal = refusal;
        }

        public IReadOnlyList<BulkCreationOutcomeDetails> Outcomes { get; }

        public ReportRefusal? Refusal { get; }

        public static BulkCreationPayload Refused(ReportRefusal refusal) => new([], refusal);

        public static BulkCreationPayload Of(IReadOnlyList<BulkCreationOutcomeDetails> outcomes) => new(outcomes, null);
    }
}
