using ArchitectureModel = ArchUnitNET.Domain.Architecture;

namespace Lighthouse.Backend.Tests.Architecture
{
    [TestFixture]
    public class FlowEfficiencySeamArchUnitTest
    {
        private static readonly ArchitectureModel Architecture = LighthouseArchitecture.Production;

        [Test]
        public void NoFlowEfficiencyAggregationService_WasIntroduced()
        {
            var flowEfficiencyServiceTypes = Architecture.Types
                .Where(t => t.Name.Contains("FlowEfficiency", StringComparison.Ordinal)
                    && (t.Name.EndsWith("Service", StringComparison.Ordinal) || t.Name.EndsWith("ServiceImpl", StringComparison.Ordinal)))
                .Select(t => t.FullName)
                .ToList();

            Assert.That(flowEfficiencyServiceTypes, Is.Empty,
                "ADR-024 architectural enforcement: no IFlowEfficiencyService / FlowEfficiencyService / per-state " +
                "aggregation service may exist. Flow efficiency is a fold on CumulativeStateTimeCalculator computed from the " +
                "team's/portfolio's WaitStates labelling overlay, not a standalone aggregation service. The following " +
                "FlowEfficiency*Service types were found and violate the seam: " +
                string.Join(", ", flowEfficiencyServiceTypes) + ". " +
                "Fold the computation into CumulativeStateTimeCalculator, or update ADR-024 first and amend this test.");
        }
    }
}
