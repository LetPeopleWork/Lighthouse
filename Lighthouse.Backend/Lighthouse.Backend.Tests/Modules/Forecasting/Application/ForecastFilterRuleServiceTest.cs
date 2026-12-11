using Lighthouse.Backend.Tests.API;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Models;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.Forecasting.Application
{
    /// <summary>The forecast filter a Team's stored rules give, on an instance that may use premium features.</summary>
    [TestFixture]
    public class ForecastFilterRuleServiceTest
    {
        private static ForecastFilterRuleService Subject()
            => new(new RuleEvaluator<WorkItem>(), new WorkItemFieldProvider(), Mock.Of<ILicenseService>(license => license.CanUsePremiumFeatures()));

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        public void No_stored_rules_mean_no_filter(string? storedRuleSetJson)
        {
            var throughput = RunChartDataGenerator.GenerateThroughput([1, 0, 2]);

            var filtered = Subject().Filter(throughput, storedRuleSetJson, ThroughputFilterMode.RespectTeamSetting);

            Assert.That(filtered, Is.EqualTo(new FilteredThroughput(throughput, false, null)));
        }
    }
}
