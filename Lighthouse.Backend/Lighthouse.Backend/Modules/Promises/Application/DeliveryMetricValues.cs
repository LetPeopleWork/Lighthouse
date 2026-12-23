using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.Promises.Application
{
    /// <summary>
    /// What a Delivery reads as on a given day. The daily snapshot and the record pinned when a
    /// Delivery is archived are both written from this, so the two can never end up telling different
    /// stories about the same day.
    /// </summary>
    public sealed record DeliveryMetricValues
    {
        public DateTime TargetDate { get; init; }

        public int TotalWork { get; init; }

        public int DoneWork { get; init; }

        public int RemainingWork { get; init; }

        public int? EstimatedItemCount { get; init; }

        public double? LikelihoodPercentage { get; init; }

        public string? WhenDistributionJson { get; init; }

        public string? FeatureBreakdownJson { get; init; }

        public bool HasSufficientData { get; init; }

        public string? TeamsWithoutForecastJson { get; init; }

        public DeliverySelectionMode SelectionMode { get; init; }

        public string? RuleDefinitionJson { get; init; }

        public int? RuleSchemaVersion { get; init; }

        public void FillClosureRecord(DeliveryClosureRecord closureRecord, DateTime archivedOn)
        {
            closureRecord.ArchivedOn = archivedOn;
            closureRecord.TargetDateAtClosure = TargetDate;
            closureRecord.TotalWork = TotalWork;
            closureRecord.DoneWork = DoneWork;
            closureRecord.RemainingWork = RemainingWork;
            closureRecord.EstimatedItemCount = EstimatedItemCount;
            closureRecord.LikelihoodPercentage = LikelihoodPercentage;
            closureRecord.WhenDistributionJson = WhenDistributionJson;
            closureRecord.FeatureBreakdownJson = FeatureBreakdownJson;
            closureRecord.HasSufficientData = HasSufficientData;
            closureRecord.TeamsWithoutForecastJson = TeamsWithoutForecastJson;
            closureRecord.SelectionMode = SelectionMode;
            closureRecord.RuleDefinitionJson = RuleDefinitionJson;
            closureRecord.RuleSchemaVersion = RuleSchemaVersion;
        }
    }
}
