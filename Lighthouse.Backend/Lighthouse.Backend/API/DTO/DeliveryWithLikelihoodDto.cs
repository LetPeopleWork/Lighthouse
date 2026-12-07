using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Models.DeliverySources;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.WorkItemRules;

namespace Lighthouse.Backend.API.DTO
{
    public class DeliveryWithLikelihoodDto
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public DateTime Date { get; set; }

        public int PortfolioId { get; set; }

        public double? LikelihoodPercentage { get; set; }

        public List<string> TeamsWithoutForecast { get; set; } = [];

        public List<WhenForecastDto> CompletionDates { get; set; } = [];

        public double Progress { get; set; }

        public int RemainingWork { get; set; }

        public int TotalWork { get; set; }

        public List<int> Features { get; set; } = [];

        public List<FeatureLikelihoodDto> FeatureLikelihoods { get; set; } = [];

        public bool HasSufficientData { get; set; } = true;

        public int MetricSnapshotCount { get; set; }

        public DeliverySelectionMode SelectionMode { get; set; }

        public string? SourceKey { get; set; }

        public string? SourceReference { get; set; }

        public DateTime? SourceLastSyncedOn { get; set; }

        public DeliverySourceUnavailableReason? SourceUnavailableReason { get; set; }

        public bool PublishForecastToSource { get; set; }

        public DateTime? LastPublishRefusedOn { get; set; }

        public string? LastPublishRefusalReason { get; set; }

        public bool IsOverdue { get; set; }

        public List<WorkItemRuleCondition> Rules { get; set; } = [];

        public string Mode { get; set; } = WorkItemRuleSet.ModeAnd;

        public Guid ConcurrencyToken { get; set; }

        public static DeliveryWithLikelihoodDto FromDelivery(Delivery delivery, IReadOnlyDictionary<int, ItemForecast> forecasts, DateOnly today, IReadOnlyList<BlackoutPeriod> blackoutPeriods, UnitNames unitNames)
        {
            var featureLikelihoods = CalculateFeatureLikelihoods(delivery, forecasts, today, blackoutPeriods, unitNames);

            var metrics = delivery.CalculateMetrics(forecasts, today, blackoutPeriods, 70, 85, 95);
            var completionDates = metrics.WhenDistribution.Select(ToWhenForecastDto).ToList();

            var (progress, remainingWork, totalWork) = CalculateDeliveryWork(delivery);

            return new DeliveryWithLikelihoodDto
            {
                Id = delivery.Id,
                Name = delivery.Name,
                Date = delivery.Date,
                PortfolioId = delivery.PortfolioId,
                LikelihoodPercentage = metrics.LikelihoodPercentage,
                CompletionDates = completionDates,
                Progress = progress,
                RemainingWork = remainingWork,
                TotalWork = totalWork,
                Features = delivery.Features.Select(f => f.Id).ToList(),
                FeatureLikelihoods = featureLikelihoods,
                TeamsWithoutForecast = unitNames.NamesOf(delivery.LeafUnitsWithoutForecast(forecasts)),
                HasSufficientData = metrics.HasSufficientData,
                SelectionMode = delivery.SelectionMode,
                SourceKey = delivery.SourceKey,
                SourceReference = delivery.SourceReference,
                SourceLastSyncedOn = delivery.SourceLastSyncedOn,
                SourceUnavailableReason = delivery.SourceUnavailableReason,
                PublishForecastToSource = delivery.PublishForecastToSource,
                LastPublishRefusedOn = delivery.LastPublishRefusedOn,
                LastPublishRefusalReason = delivery.LastPublishRefusalReason,
                IsOverdue = delivery.IsOverdue(today),
                Rules = GetRuleSet(delivery.RuleDefinitionJson).Conditions,
                Mode = GetRuleSet(delivery.RuleDefinitionJson).Mode,
                ConcurrencyToken = delivery.ConcurrencyToken,
            };
        }

        private static WhenForecastDto ToWhenForecastDto(DeliveryWhenPercentile percentile)
        {
            return new WhenForecastDto
            {
                Probability = percentile.Percentile,
                ExpectedDate = percentile.ExpectedDate,
                BeyondHorizon = percentile.BeyondHorizon,
                HorizonYears = percentile.HorizonYears,
                FilterApplied = percentile.FilterApplied,
                ExcludedSummary = percentile.ExcludedSummary,
            };
        }

        private static WorkItemRuleSet GetRuleSet(string? ruleDefinitionJson)
        {
            if (string.IsNullOrEmpty(ruleDefinitionJson))
            {
                return new WorkItemRuleSet();
            }

            return WorkItemRuleSetJson.Deserialize(ruleDefinitionJson) ?? new WorkItemRuleSet();
        }

        private static (double progress, int remainingWork, int totalWork) CalculateDeliveryWork(Delivery delivery)
        {
            var totalWork = 0;
            var remainingWork = 0;

            foreach (var feature in delivery.Features)
            {
                foreach (var featureWork in feature.FeatureWork)
                {
                    totalWork += featureWork.TotalWorkItems;
                    remainingWork += featureWork.RemainingWorkItems;
                }
            }

            var progress = totalWork == 0 ? 0.0 : Math.Round((double)(totalWork - remainingWork) / totalWork * 100.0, 2);

            return (progress, remainingWork, totalWork);
        }

        private static List<FeatureLikelihoodDto> CalculateFeatureLikelihoods(Delivery delivery, IReadOnlyDictionary<int, ItemForecast> forecasts, DateOnly today, IReadOnlyList<BlackoutPeriod> blackoutPeriods, UnitNames unitNames)
        {
            var featureLikelihoods = new List<FeatureLikelihoodDto>();

            foreach (var feature in delivery.Features)
            {
                var forecast = forecasts[feature.Id];
                var teamsWithoutForecast = forecast.LeafUnitsWithoutForecast(feature.FeatureWork).ToList();

                var completionDates = teamsWithoutForecast.Count == 0
                    ? forecast.Completion().CreateForecastDtos(today, blackoutPeriods, 70, 85, 95).ToList()
                    : [];

                featureLikelihoods.Add(new FeatureLikelihoodDto
                {
                    FeatureId = feature.Id,
                    LikelihoodPercentage = forecast.LikelihoodOn(delivery.Date, today, blackoutPeriods, feature.FeatureWork),
                    TeamsWithoutForecast = unitNames.NamesOf(teamsWithoutForecast),
                    CompletionDates = completionDates,
                    HasSufficientData = forecast.Completion().HasSufficientData,
                });
            }

            return featureLikelihoods;
        }
    }
}
