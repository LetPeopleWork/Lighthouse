using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json.Nodes;
using HotChocolate.Types;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Tests.Acceptance.GraphQl;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Acceptance.FlowMetricsOverGraphQl
{
    /// <summary>
    /// A client asks a unit on any level for the finished and started items of a range in one GraphQL request, and learns
    /// exactly what the REST addresses of that unit answer.
    /// </summary>
    public class ThroughputAndArrivalsOverGraphQlTest : FlowMetricsAtThePortTest
    {
        private const string Everything =
            """
            throughput { ...perDay }
            throughputFiltered: throughput(view: FILTERED) { ...perDay }
            throughputComparison { ...total }
            arrivals { ...perDay }
            arrivalsComparison { ...total }
            """;

        private const string Parts =
            """
            fragment perDay on ItemsPerDay {
              total days { itemIds } blackoutDays
              items {
                id referenceId name type state stateCategory url parentReferenceId isFeature isBlocked
                startedDate closedDate currentStateEnteredAt startedDay closedDay currentStateEnteredDay cycleTime workItemAge
                estimate { value displayValue unit } tags additionalFieldValues { definitionId value } size owningUnitName
              }
            }
            fragment total on MetricTotal {
              total dailyAverage
              comparison { direction metricLabel currentLabel currentValue previousLabel previousValue percentageDelta detailRows { label currentValue previousValue } }
            }
            """;

        private const string TotalByAnotherWay = "query Total($from: LocalDate!, $to: LocalDate!) { unitByAnotherWay { flowMetrics(from: $from, to: $to) { throughput { total } } } }";

        [TestCase("2026-09-23", "2026-09-23")]
        [TestCase("2026-08-03", "2026-08-05")]
        public async Task One_day_and_days_without_items_are_answered_what_REST_answers(string from, string to)
        {
            await GivenAccessRulesAreOnAndMetricsCanBeAsked();
            await GivenABlackoutDay();
            var unit = await GivenAUnitWithItems(1, 7);
            var (start, end) = (Day(from), Day(to));

            var metrics = MetricsIn(await WhenAsked(Alex, OneUnit(unit, start, end)));

            Assert.That(InOneForm(metrics), Is.EqualTo(InOneForm(WhatRestAnswers(unit, start, end))), "WHAT: GraphQL and REST answer the same unit and range differently. WHY: the page moves from one to the other and nobody may see another number, item, day or label. HOW: answer both from the same rows, days and comparisons, with the forecast filter on a leaf unit only.");
        }

        [Test]
        public async Task Somebody_who_may_only_read_is_answered_the_sample_the_charts_are_tested_with()
        {
            await GivenAccessRulesAreOnAndMetricsCanBeAsked();
            await GivenABlackoutDay();
            var leafUnit = await GivenAUnitWithItems(1, 7);
            var upperUnit = await GivenAUnitWithItems(3, 12);
            await GivenInesMayRead(leafUnit);
            await GivenInesMayRead(upperUnit);

            var answered = new JsonObject
            {
                ["leafUnit"] = MetricsIn(await WhenAsked(Ines, OneUnit(leafUnit, FirstDay, LastDay))),
                ["upperUnit"] = MetricsIn(await WhenAsked(Ines, OneUnit(upperUnit, FirstDay, LastDay))),
            };

            Assert.That(InOneForm(answered), Is.EqualTo(InOneForm(TheCommittedSample())), "WHAT: the answers differ from the sample the frontend's tests read. WHY: those tests prove nothing about an answer the server does not give. HOW: give the names, values and formats of the sample, or change the sample together with the frontend.");
        }

        [Test]
        public async Task Several_units_with_every_answer_at_once_are_answered_completely()
        {
            await GivenAccessRulesAreOnAndMetricsCanBeAsked();
            await GivenABlackoutDay();
            UnitId[] units = [await GivenAUnitWithItems(1, 7), await GivenAUnitWithItems(1, 8), await GivenAUnitWithItems(3, 12)];
            var asked = string.Join("\n", units.Select((unit, place) => $"unit{place}: {UnitField(unit, FirstDay, LastDay)}"));

            var answer = await WhenAsked(Alex, $"{{ {asked} }}\n{Parts}");

            Assert.That(CodesIn(answer), Is.Empty, $"WHAT: asking three units for everything at once was refused or broke: {Start(answer)}. WHY: one request may ask several units and several metrics. HOW: keep the cost of this request under the limit.");
            var data = JsonNode.Parse(answer)!["data"]!;
            Assert.That(
                units.Select((_, place) => InOneForm(data[$"unit{place}"]!["flowMetrics"])),
                Is.EqualTo(units.Select(unit => InOneForm(WhatRestAnswers(unit, FirstDay, LastDay)))),
                "WHAT: a unit asked together with others got another answer than it has alone. WHY: the units of one request must not mix. HOW: read every field for the unit it sits on.");
        }

        [Test]
        public async Task Somebody_without_the_right_learns_neither_a_number_nor_whether_the_unit_exists()
        {
            await GivenAccessRulesAreOnAndMetricsCanBeAsked(moreSchema: schema => schema.AddTypeExtension<AnotherWayToAUnit>());
            await GivenInesMayRead(await GivenAUnit(1, 7));

            var missing = await WhenAsked(Ines, TotalByAnotherWay, Range(FirstDay, LastDay));
            var missingReversed = await WhenAsked(Ines, TotalByAnotherWay, Range(LastDay, FirstDay));
            await GivenAUnitWithItems(2, 7);
            var stored = await WhenAsked(Ines, TotalByAnotherWay, Range(FirstDay, LastDay));
            var storedReversed = await WhenAsked(Ines, TotalByAnotherWay, Range(LastDay, FirstDay));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(CodesIn(stored), Is.EqualTo("not-allowed"), $"WHAT: Ines asked for the metrics of a unit she may not read and was answered {Start(stored)}. WHY: whichever field leads to a unit, its numbers are for its readers only. HOW: check the read right on the metrics field itself, on the level of the unit it sits on.");
                Assert.That(new[] { missing, missingReversed, storedReversed }, Is.All.EqualTo(stored), "WHAT: the refusal changes with whether the unit exists or with the range. WHY: a stranger could find out which units exist. HOW: check the right before the unit is looked for and before the range is judged.");
            }
        }

        [Test]
        public async Task A_reader_of_every_unit_is_told_that_a_unit_is_not_on_that_level()
        {
            await GivenAccessRulesAreOnAndMetricsCanBeAsked(moreSchema: schema => schema.AddTypeExtension<AnotherWayToAUnit>());

            await GivenAUnitWithItems(3, 7);

            var answer = await WhenAsked(Alex, TotalByAnotherWay, Range(FirstDay, LastDay));

            Assert.That(CodesIn(answer), Is.EqualTo("not-found"), $"WHAT: Alex asked for the metrics of unit 7 of level 2, which only level 3 has, and was answered {Start(answer)}. WHY: the numbers of another unit, zeros or an unexplained failure would mislead. HOW: turn a unit that is not stored on the level asked about into the code not-found.");
        }

        [Test]
        public async Task A_range_that_starts_after_it_ends_is_refused_the_way_REST_refuses_it()
        {
            await GivenAccessRulesAreOnAndMetricsCanBeAsked();
            var unit = await GivenAUnitWithItems(1, 7);

            var answer = await WhenAsked(Alex, OneUnit(unit, LastDay, FirstDay));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(CodesIn(answer), Is.EqualTo("invalid-request"), $"WHAT: a range from 30 Sep to 21 Sep was answered {Start(answer)}. WHY: an empty answer would read as nothing finished. HOW: refuse it once for the whole range with the code invalid-request.");
                Assert.That(JsonNode.Parse(answer)!["errors"]?[0]?["message"]?.GetValue<string>(), Is.EqualTo("Start date must be before end date."), "WHAT: the refusal says something else than REST says. WHY: the client shows it as it is. HOW: answer with the text REST answers.");
            }
        }

        [Test]
        public async Task Two_metrics_of_one_unit_can_use_the_database_at_the_same_time()
        {
            var bothAtWork = new BothAtWork();
            await GivenAccessRulesAreOnAndMetricsCanBeAsked(
                services => services.AddSingleton(bothAtWork),
                schema => schema.AddTypeExtension<TwoMetricsThatWaitForEachOther>());
            var unit = await GivenAUnit(1, 7);

            var answer = await WhenAsked(Alex, $"{{ unit(level: {unit.Level.ToNumber()}, number: {unit.Number}) {{ flowMetrics(from: \"2026-09-21\", to: \"2026-09-30\") {{ oneMetric anotherMetric }} }} }}");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer, Does.Contain("\"oneMetric\":1").And.Contain("\"anotherMetric\":1"), $"WHAT: two metrics that read the database while the other is at work were answered {Start(answer)}. WHY: a page asks many metrics at once and waits for the slowest, not for all of them in a row. HOW: let the metric fields of a unit run at the same time.");
                Assert.That(bothAtWork.Contexts.Distinct().Count(), Is.EqualTo(2), "WHAT: two metrics did not each work with a database context of their own. WHY: a context serves one read at a time, so metrics that share one fail at random under load. HOW: give every metric field its own scope of services.");
            }
        }

        private Task<UnitId> GivenAUnitWithItems(int level, int number)
            => level == 1 ? GivenALeafUnitWithItems(number) : GivenAnUpperUnitWithItems(level, number);

        private static string OneUnit(UnitId unit, DateOnly from, DateOnly to) => $"{{ {UnitField(unit, from, to)} }}\n{Parts}";

        private static string UnitField(UnitId unit, DateOnly from, DateOnly to)
            => $"unit(level: {unit.Level.ToNumber()}, number: {unit.Number}) {{ flowMetrics(from: \"{from:yyyy-MM-dd}\", to: \"{to:yyyy-MM-dd}\") {{ {Everything} }} }}";

        private static Dictionary<string, object?> Range(DateOnly from, DateOnly to)
            => new() { ["from"] = from.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), ["to"] = to.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) };

        private static DateOnly Day(string day) => DateOnly.ParseExact(day, "yyyy-MM-dd", CultureInfo.InvariantCulture);

        private static JsonNode MetricsIn(string answer)
        {
            var metrics = JsonNode.Parse(answer)?["data"]?["unit"]?["flowMetrics"];
            Assert.That(metrics, Is.Not.Null, $"WHAT: the metrics of a unit the caller may read were answered {Start(answer)}. WHY: whoever may read a unit sees its throughput and arrivals, without a right to change anything. HOW: ask for the read right only and answer flowMetrics of the unit for the range, with both views of throughput, arrivals and both comparisons.");
            return metrics!.DeepClone();
        }

        private static string Start(string answer) => answer.Length > 400 ? $"{answer[..400]}..." : answer;

        private static JsonNode? TheCommittedSample()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory is not null && !Directory.Exists(Path.Combine(directory.FullName, "Lighthouse.Frontend")))
            {
                directory = directory.Parent;
            }

            Assert.That(directory, Is.Not.Null, "The repository was not found above the test assembly.");
            return JsonNode.Parse(File.ReadAllText(Path.Combine(directory!.FullName, "Lighthouse.Frontend", "src", "modules", "flow-metrics", "samples", "throughput-and-arrivals-answers.json")));
        }

        /// <summary>Lets two fields go on only once both have started, each holding its database context.</summary>
        private sealed class BothAtWork
        {
            private readonly TaskCompletionSource bothStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);

            private readonly ConcurrentQueue<LighthouseAppContext> contexts = new();

            public IReadOnlyCollection<LighthouseAppContext> Contexts => contexts;

            public async Task<int> ReadOnceTheOtherHasStarted(LighthouseAppContext context, CancellationToken cancellationToken)
            {
                contexts.Enqueue(context);
                if (contexts.Count == 2)
                {
                    bothStarted.SetResult();
                }

                // Fields that run one after the other would wait for ever, so the wait ends in an error the answer shows.
                await bothStarted.Task.WaitAsync(TimeSpan.FromSeconds(5), cancellationToken);
                return await context.Teams.CountAsync(cancellationToken);
            }
        }

        [ExtendObjectType("FlowMetrics")]
        private sealed class TwoMetricsThatWaitForEachOther
        {
            public Task<int> OneMetric(BothAtWork bothAtWork, LighthouseAppContext context, CancellationToken cancellationToken)
                => bothAtWork.ReadOnceTheOtherHasStarted(context, cancellationToken);

            public Task<int> AnotherMetric(BothAtWork bothAtWork, LighthouseAppContext context, CancellationToken cancellationToken)
                => bothAtWork.ReadOnceTheOtherHasStarted(context, cancellationToken);
        }
    }
}
