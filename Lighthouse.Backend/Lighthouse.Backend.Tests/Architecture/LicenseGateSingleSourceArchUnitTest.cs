using ArchUnitNET.NUnit;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using ArchitectureModel = ArchUnitNET.Domain.Architecture;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace Lighthouse.Backend.Tests.Architecture
{
    [TestFixture]
    public class LicenseGateSingleSourceArchUnitTest
    {
        private static readonly ArchitectureModel Architecture = LighthouseArchitecture.Production;

        [Test]
        public void TheMetricsThatRespectTheThroughputFilter_DoNotDependOnTheLicenseService()
        {
            Classes().That().Are(typeof(TeamMetricsService), typeof(UnitMetrics), typeof(UnitThroughput), typeof(LeafUnitThroughputMetrics))
                .Should().NotDependOnAny(typeof(ILicenseService))
                .Because(
                    "the premium gate must flow through " +
                    "IForecastFilterRuleService.GetEffectiveRuleSet, not via a direct ILicenseService " +
                    "dependency on TeamMetricsService, UnitMetrics, UnitThroughput or LeafUnitThroughputMetrics (constructor parameter, field, or method body). " +
                    "If a direct dependency is genuinely needed, update the architectural decision record " +
                    "first and amend this test.")
                .Check(Architecture);
        }
    }
}
