using ArchUnitNET.NUnit;
using ArchitectureModel = ArchUnitNET.Domain.Architecture;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace Lighthouse.Backend.Tests.Architecture
{
    // Forecasts are combined by the minimum only WITHIN a team's bucket and by the product only ACROSS buckets, which is
    // a property of the CALL SITE, not of the combinators. The weaker "neither combinator depends on the other" would
    // forbid only what nobody would write; this rule forbids exactly the mistake, a Delivery or the calculation of its
    // numbers reaching for the minimum over cross-team rows.
    [TestFixture]
    public class DeliveryGrainSeamArchUnitTest
    {
        private const string DeliveryEntity = "Lighthouse.Backend.Models.Delivery";
        private const string DeliveryNumbers = "Lighthouse.Backend.Modules.Promises.Domain.DeliveryMetrics";
        private const string ComonotonicCombinator = "Lighthouse.Backend.Modules.Promises.Domain.ComonotonicCompletionDistribution";
        private const string JointCombinator = "Lighthouse.Backend.Models.Forecast.JointCompletionDistribution";

        private static readonly ArchitectureModel Architecture = LighthouseArchitecture.Production;

        [Test]
        public void DeliveryAndItsNumbers_DoNotReachForACompletionCombinatorDirectly()
        {
            Classes().That().HaveFullName(DeliveryEntity).Or().HaveFullName(DeliveryNumbers)
                .Should().NotDependOnAny(Types().That().HaveFullName(ComonotonicCombinator).Or().HaveFullName(JointCombinator))
                .Because(
                    "only DeliveryCompletionForecast may compose the two combinators. DeliveryMetrics keeps the guards - " +
                    "empty / cannot forecast / all done are delivery policy - and delegates the combination, so neither it nor the entity " +
                    "can apply the elementwise minimum at the wrong grain (across teams instead of within a team).")
                .Check(Architecture);
        }
    }
}
