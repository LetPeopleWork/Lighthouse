using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Models.DeliverySources;
using Lighthouse.Backend.Modules.Promises.Application;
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

        public List<OutlookReasonDto> OutlookReasons { get; set; } = [];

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

        public static DeliveryWithLikelihoodDto FromDelivery(DeliveryContents contents, DateOnly today, IReadOnlyList<BlackoutPeriod> blackoutPeriods, UnitNames unitNames)
        {
            var delivery = contents.Delivery;
            var featureLikelihoods = CalculateFeatureLikelihoods(contents, today, blackoutPeriods, unitNames);

            var metrics = contents.Metrics(today, blackoutPeriods, 70, 85, 95);
            var completionDates = metrics.WhenDistribution.Select(ToWhenForecastDto).ToList();

            var (progress, remainingWork, totalWork) = CalculateDeliveryWork(contents);

            return new DeliveryWithLikelihoodDto
            {
                Id = delivery.Id,
                Name = delivery.Name,
                Date = delivery.Date,
                PortfolioId = delivery.UpperUnitId,
                LikelihoodPercentage = metrics.LikelihoodPercentage,
                CompletionDates = completionDates,
                Progress = progress,
                RemainingWork = remainingWork,
                TotalWork = totalWork,
                Features = contents.Features.Select(f => f.Id).ToList(),
                FeatureLikelihoods = featureLikelihoods,
                TeamsWithoutForecast = unitNames.NamesOf(contents.LeafUnitsWithoutForecast()),
                OutlookReasons = OutlookReasonDto.Of(contents.ReasonsWithoutForecast(), unitNames, Feature.LevelNumbersOf(contents.Features)),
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

        // Counted one level below each item: its Work Items, or for an item above the Teams the items directly below it.
        private static (double progress, int remainingWork, int totalWork) CalculateDeliveryWork(DeliveryContents contents)
        {
            var totalWork = 0;
            var remainingWork = 0;

            foreach (var feature in contents.Features)
            {
                if (contents.ItemsBelow(feature) is { } below)
                {
                    totalWork += below.Total;
                    remainingWork += below.Remaining;
                    continue;
                }

                foreach (var featureWork in feature.FeatureWork)
                {
                    totalWork += featureWork.TotalWorkItems;
                    remainingWork += featureWork.RemainingWorkItems;
                }
            }

            var progress = totalWork == 0 ? 0.0 : Math.Round((double)(totalWork - remainingWork) / totalWork * 100.0, 2);

            return (progress, remainingWork, totalWork);
        }

        private static WorkItemRuleSet GetRuleSet(string? ruleDefinitionJson)
        {
            if (string.IsNullOrEmpty(ruleDefinitionJson))
            {
                return new WorkItemRuleSet();
            }

            return WorkItemRuleSetJson.Deserialize(ruleDefinitionJson) ?? new WorkItemRuleSet();
        }

        private static List<FeatureLikelihoodDto> CalculateFeatureLikelihoods(DeliveryContents contents, DateOnly today, IReadOnlyList<BlackoutPeriod> blackoutPeriods, UnitNames unitNames)
        {
            var featureLikelihoods = new List<FeatureLikelihoodDto>();

            foreach (var feature in contents.Features)
            {
                var forecast = contents.ForecastOf(feature);
                var teamsWithoutForecast = ItemOutlook.LeafUnitsWithoutForecastIn(ItemOutlook.Of(feature, forecast));

                var completionDates = teamsWithoutForecast.Count == 0
                    ? forecast.Completion().CreateForecastDtos(today, blackoutPeriods, 70, 85, 95).ToList()
                    : [];

                featureLikelihoods.Add(new FeatureLikelihoodDto
                {
                    FeatureId = feature.Id,
                    LikelihoodPercentage = ItemOutlook.LikelihoodOn(feature, forecast, contents.Delivery.Date, today, blackoutPeriods),
                    TeamsWithoutForecast = unitNames.NamesOf(teamsWithoutForecast),
                    CompletionDates = completionDates,
                    HasSufficientData = forecast.Completion().HasSufficientData,
                });
            }

            return featureLikelihoods;
        }
    }
}
