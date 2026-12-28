using System.Text.Json;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.WorkItemRules;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Platform.DemoData
{
    public class DemoDeliveries
    {
        private const string FeatureNameFieldKey = "feature.name";
        private const string FeatureReferenceIdFieldKey = "feature.referenceid";

        private const string DemoDeliveryPortfolioName = "Project Apollo";
        private const string DemoDeliveryName = "Apollo Release";

        // The Dependencies scenario is the only one where a delivery spans several teams, so it is the
        // only one that shows a delivery date rolled up from more than one of them. One contributing
        // team has no throughput, so the delivery reports "cannot forecast" until that team is dealt with.
        private const string MultiTeamDeliveryPortfolioName = "Project Ocean Explorer";
        private const string MultiTeamDeliveryName = "Ocean Explorer Milestone";
        private const int MultiTeamDeliveryDays = 60;

        // Named by reference id rather than by name so that renaming an Epic in the demo data cannot
        // silently put it back into the delivery.
        private const string MineralSurveyReferenceId = "OE-008";
        private const string CommunicationNetworkReferenceId = "OE-013";

        private const int DemoBurnupDays = 14;

        private static readonly int[] SnapshotPercentiles = [50, 70, 85, 95];

        private static readonly int[] BurnupTotalWorkByElapsedDay = [60, 62, 64, 66, 68, 92, 94, 96, 98, 86, 90, 94, 98, 100, 102];
        private static readonly int[] BurnupDoneWorkByElapsedDay = [0, 3, 6, 9, 12, 15, 18, 21, 24, 27, 30, 32, 34, 36, 37];
        private static readonly int[] BurnupEstimatedItemCountByElapsedDay = [22, 21, 20, 19, 18, 28, 27, 26, 25, 16, 18, 20, 22, 24, 25];

        // The three epics' sizes add up to BurnupTotalWorkByElapsedDay for the same day, so the stacked
        // bars top out where the burnup's total line sits. Heat Shield Testing carries the portfolio
        // default size until it is broken down on day 9 and turns out smaller - that is the day-9 dip.
        private const int HeatShieldBreakdownElapsedDay = 9;

        private static readonly int[] CrewLifeSupportSizeByElapsedDay = [20, 21, 22, 23, 24, 40, 41, 42, 43, 43, 45, 47, 49, 50, 51];
        private static readonly int[] OrbitalDockingSizeByElapsedDay = [10, 11, 12, 13, 14, 22, 23, 24, 25, 25, 27, 29, 31, 32, 33];
        private static readonly int[] HeatShieldSizeByElapsedDay = [30, 30, 30, 30, 30, 30, 30, 30, 30, 18, 18, 18, 18, 18, 18];

        private static readonly JsonSerializerOptions WhenDistributionJsonOptions = new();

        private readonly IDeliveryRepository deliveryRepository;
        private readonly IDeliveryMetricSnapshotRepository deliveryMetricSnapshotRepository;
        private readonly ILighthouseClock clock;

        public DemoDeliveries(
            IDeliveryRepository deliveryRepository, IDeliveryMetricSnapshotRepository deliveryMetricSnapshotRepository, ILighthouseClock clock)
        {
            this.deliveryRepository = deliveryRepository;
            this.deliveryMetricSnapshotRepository = deliveryMetricSnapshotRepository;
            this.clock = clock;
        }

        public async Task SeedDemoDeliveryWithBurnup(IReadOnlyDictionary<string, Portfolio> addedPortfolios)
        {
            if (!addedPortfolios.TryGetValue(DemoDeliveryPortfolioName, out var portfolio))
            {
                return;
            }

            var delivery = new Delivery(DemoDeliveryName, clock.TodayAsUtcMidnight.AddDays(DemoBurnupDays), portfolio.Id);
            delivery.SelectFeaturesByRule(BuildAllFeaturesRuleSet());

            deliveryRepository.Add(delivery);
            await deliveryRepository.Save();

            SeedBurnupSnapshots(delivery.Id);
            await deliveryMetricSnapshotRepository.Save();
        }

        // No burnup snapshots: this delivery exists to show the forecast rollup across teams, and one of
        // its contributing teams cannot be forecast at all, so there is no history worth inventing.
        public async Task SeedMultiTeamDelivery(IReadOnlyDictionary<string, Portfolio> addedPortfolios)
        {
            if (!addedPortfolios.TryGetValue(MultiTeamDeliveryPortfolioName, out var portfolio))
            {
                return;
            }

            var delivery = new Delivery(MultiTeamDeliveryName, clock.TodayAsUtcMidnight.AddDays(MultiTeamDeliveryDays), portfolio.Id);
            delivery.SelectFeaturesByRule(BuildMultiTeamDeliveryRuleSet());

            deliveryRepository.Add(delivery);
            await deliveryRepository.Save();
        }

        private static DeliveryRuleSet BuildAllFeaturesRuleSet()
        {
            return DeliveryRuleSet.Of(WorkItemRuleSet.ModeAnd, [EveryNamedFeature()]);
        }

        // The Deep Water Mineral Survey stays out of this delivery on purpose: another Epic here waits on
        // it, and the forecast honours that wait, so the timeline has to show a dependency whose blocker
        // has no bar to draw a line to. The other exclusion has no dependencies at all, so leaving it out
        // costs nothing and keeps this reading as a selection rather than one Epic surgically removed.
        private static DeliveryRuleSet BuildMultiTeamDeliveryRuleSet()
        {
            return DeliveryRuleSet.Of(WorkItemRuleSet.ModeAnd,
            [
                EveryNamedFeature(),
                Excluding(MineralSurveyReferenceId),
                Excluding(CommunicationNetworkReferenceId),
            ]);
        }

        private static WorkItemRuleCondition EveryNamedFeature()
        {
            return new WorkItemRuleCondition
            {
                FieldKey = FeatureNameFieldKey,
                Operator = RuleOperators.IsNotEmpty,
                Value = string.Empty,
            };
        }

        private static WorkItemRuleCondition Excluding(string referenceId)
        {
            return new WorkItemRuleCondition
            {
                FieldKey = FeatureReferenceIdFieldKey,
                Operator = RuleOperators.NotEquals,
                Value = referenceId,
            };
        }

        private void SeedBurnupSnapshots(int deliveryId)
        {
            const int targetReplanOnElapsedDay = 7;

            var currentTarget = clock.TodayAsUtcMidnight.AddDays(DemoBurnupDays);
            var originalTarget = currentTarget.AddDays(-targetReplanOnElapsedDay);

            for (var daysAgo = DemoBurnupDays; daysAgo >= 0; daysAgo--)
            {
                var recordedDay = clock.Today.AddDays(-daysAgo);
                var recordedAt = InstanceCalendar.AsUtcMidnight(recordedDay);
                var elapsedDays = DemoBurnupDays - daysAgo;
                var totalWork = BurnupTotalWorkByElapsedDay[elapsedDays];
                var doneWork = BurnupDoneWorkByElapsedDay[elapsedDays];

                var snapshot = deliveryMetricSnapshotRepository.GetOrCreateForDay(deliveryId, recordedDay);
                snapshot.TargetDateAtSnapshot = elapsedDays < targetReplanOnElapsedDay ? originalTarget : currentTarget;
                snapshot.TotalWork = totalWork;
                snapshot.DoneWork = doneWork;
                snapshot.RemainingWork = totalWork - doneWork;
                snapshot.EstimatedItemCount = BurnupEstimatedItemCountByElapsedDay[elapsedDays];
                snapshot.LikelihoodPercentage = LikelihoodForElapsedDays(elapsedDays);
                snapshot.WhenDistributionJson = BuildWhenDistributionJson(recordedAt, elapsedDays);
                snapshot.FeatureBreakdownJson = BuildFeatureBreakdownJson(elapsedDays);
            }
        }

        private static string BuildFeatureBreakdownJson(int elapsedDays)
        {
            var progress = (double)elapsedDays / DemoBurnupDays;
            var features = new[]
            {
                BuildFeatureMetric("DEMO-FEAT-1", "Crew Life Support", progress * 130, 65 + (elapsedDays * 2.5), CrewLifeSupportSizeByElapsedDay[elapsedDays], isUsingDefaultSize: false),
                BuildFeatureMetric("DEMO-FEAT-2", "Orbital Docking", progress * 50, 45 - (elapsedDays * 2.5), OrbitalDockingSizeByElapsedDay[elapsedDays], isUsingDefaultSize: false),
                BuildFeatureMetric("DEMO-FEAT-3", "Heat Shield Testing", progress * 60, 50, HeatShieldSizeByElapsedDay[elapsedDays], isUsingDefaultSize: elapsedDays < HeatShieldBreakdownElapsedDay),
            };

            return JsonSerializer.Serialize(features, WhenDistributionJsonOptions);
        }

        private static object BuildFeatureMetric(string referenceId, string name, double completion, double likelihood, int totalItems, bool isUsingDefaultSize) => new
        {
            ReferenceId = referenceId,
            Name = name,
            Completion = Math.Round(Math.Clamp(completion, 0, 100), 1),
            Likelihood = Math.Round(Math.Clamp(likelihood, 0, 100), 1),
            TotalItems = totalItems,
            IsUsingDefaultSize = isUsingDefaultSize,
        };

        private static double LikelihoodForElapsedDays(int elapsedDays)
        {
            const double startingLikelihood = 40d;
            const double dailyGain = 4d;
            var likelihood = startingLikelihood + (dailyGain * elapsedDays);
            return Math.Min(likelihood, 95d);
        }

        private static string BuildWhenDistributionJson(DateTime recordedAt, int elapsedDays)
        {
            var spread = Math.Max(DemoBurnupDays - elapsedDays, 1);
            var medianOffset = Math.Max(DemoBurnupDays - elapsedDays, 0);

            var distribution = SnapshotPercentiles.Select(percentile => new
            {
                Probability = (double)percentile,
                ExpectedDate = recordedAt.AddDays(medianOffset + PercentileOffset(percentile, spread)),
            });

            return JsonSerializer.Serialize(distribution, WhenDistributionJsonOptions);
        }

        private static int PercentileOffset(int percentile, int spread) => percentile switch
        {
            50 => 0,
            70 => spread / 2,
            85 => spread,
            _ => spread * 2,
        };
    }
}
