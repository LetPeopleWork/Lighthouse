using ArchUnitNET.NUnit;
using ArchitectureModel = ArchUnitNET.Domain.Architecture;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace Lighthouse.Backend.Tests.Architecture
{
    [TestFixture]
    public class MetricsArchitectureTests
    {
        private static readonly ArchitectureModel Architecture = LighthouseArchitecture.Production;

        [Test]
        public void NoPerStateAggregationServiceExists_InProductionAssembly()
        {
            Types().That().HaveNameContaining("PerStateAggregation")
                .Should().NotExist()
                .Because(
                    "the repositories are the one place both scopes share for per-state data, " +
                    "so no class or interface named *PerStateAggregation* may exist. Per-state percentiles are " +
                    "computed by each metrics service through " +
                    "AgeInStateCalculator.ComputeAgeInStatePercentiles. Remove the aggregation service, or " +
                    "change the architecture decision record first and amend this test.")
                .Check(Architecture);
        }
    }
}
