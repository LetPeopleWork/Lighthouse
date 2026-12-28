using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Acceptance.FlowMetricsOverGraphQl
{
    /// <summary>A client asks a leaf unit for a metric only upper units have, and is told there is none.</summary>
    public class AMetricALevelDoesNotHaveOverGraphQlTest : FlowMetricsAtThePortTest
    {
        private const int LeafUnitNumber = 7;

        [Test]
        public async Task A_metric_a_level_does_not_have_is_answered_as_none_and_not_as_a_failure()
        {
            await GivenAccessRulesAreOnAndMetricsCanBeAsked(services => services.AddSingleton(TimeProvider.System));
            var unit = await GivenALeafUnitWithItems(LeafUnitNumber);

            var answer = await WhenAsked(Alex, $"{{ unit(level: {unit.Level.ToNumber()}, number: {unit.Number}) {{ flowMetrics(from: \"2026-09-20\", to: \"2026-09-30\") {{ processBehaviour(metric: FEATURE_SIZE) {{ status items {{ id }} }} }} }} }}");

            var parsed = JsonNode.Parse(answer)!.AsObject();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(parsed.ContainsKey("errors"), Is.False, $"WHAT: the size chart of a leaf unit was answered {answer}. WHY: a page shows a failed answer as could not load, though the level simply has no such chart. HOW: answer null and no error.");
                Assert.That(parsed["data"]?["unit"]?["flowMetrics"]?["processBehaviour"], Is.Null);
            }
        }
    }
}
