using System.Text.Json.Nodes;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Tests.Acceptance.GraphQl
{
    /// <summary>One request may carry several changes. They run one after the other, and a refused one leaves nothing behind.</summary>
    [TestFixture]
    public class SeveralReportChangesInOneRequestTest : GraphQlAtThePortTest
    {
        private const string AnOutdatedEditThenACreationThenADeletion =
            """
            mutation {
              outdated: editReport(unit: { level: 1, number: 7 }, id: 1, edit: { name: "Mine", shownMetricKeys: ["wip"], concurrencyToken: "33333333-3333-3333-3333-333333333333" }) { refusal { reason } }
              created: createReport(unit: { level: 1, number: 7 }, report: { templateKey: "then-and-now", name: "Second", shownMetricKeys: ["wip"], thenAndNow: { thenEndDate: "2026-07-31", thenLengthDays: 30 } }) { refusal { reason } }
              deleted: deleteReport(unit: { level: 1, number: 7 }, id: 1) { refusal { reason } }
            }
            """;

        [Test]
        public async Task An_edit_refused_as_outdated_does_not_stop_the_changes_after_it()
        {
            await GivenAccessRulesAreOn();
            var unit = await GivenAUnit(1, 7, new ReportToStore(1, "First")
            {
                ConcurrencyToken = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                Captures = new Dictionary<string, JsonObject> { ["wip"] = JsonNode.Parse("""{"average":{"value":7,"sampleSize":30}}""")!.AsObject() },
            });

            var answer = await WhenAsked(Alex, AnOutdatedEditThenACreationThenADeletion);
            var listed = WhatItSays(await WhenTheReportsAreAsked(Alex, unit.Level.ToNumber(), unit.Number));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer, Is.EqualTo("""{"data":{"outdated":{"refusal":{"reason":"CHANGED_MEANWHILE"}},"created":{"refusal":null},"deleted":{"refusal":null}}}"""), "Only the outdated edit is refused.");
                Assert.That(listed, Is.EqualTo("level 1 number 7: [Second]"), "The report created after it is stored, and the one deleted after it is gone.");
            }
        }
    }
}
