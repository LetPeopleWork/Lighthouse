using ArchUnitNET.NUnit;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using ArchitectureModel = ArchUnitNET.Domain.Architecture;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace Lighthouse.Backend.Tests.Architecture
{
    [TestFixture]
    public class ForecastFilterSeamArchUnitTest
    {
        private static readonly ArchitectureModel Architecture = LighthouseArchitecture.Production;

        [Test]
        public void OnlyTheUnitThroughputTheForecastThroughputAndTheRuleService_FilterThroughput()
        {
            var filterMethod = MethodMembers().That()
                .AreDeclaredIn(typeof(IThroughputFilter), typeof(IForecastFilterRuleService))
                .And().HaveNameStartingWith(nameof(IThroughputFilter.Filter) + "(");

            Classes().That().AreNot(typeof(UnitThroughput)).And().AreNot(typeof(ForecastFilterRuleService)).And().AreNot(typeof(ForecastThroughput))
                .Should().NotCallAny(filterMethod)
                .Because(
                    "a Team's forecast filter is applied in one place, so every forecast and every metric that respects " +
                    "the filter counts the same work items: only UnitThroughput, ForecastThroughput and " +
                    "ForecastFilterRuleService may call " +
                    "Filter on IThroughputFilter or IForecastFilterRuleService. Ask IUnitThroughput inside Flow metrics, ITeamMetricsService.GetThroughputForTeam " +
                    "or IForecastThroughput.StatusOf for the filtered throughput instead of filtering work items yourself.")
                .Check(Architecture);
        }
    }
}
