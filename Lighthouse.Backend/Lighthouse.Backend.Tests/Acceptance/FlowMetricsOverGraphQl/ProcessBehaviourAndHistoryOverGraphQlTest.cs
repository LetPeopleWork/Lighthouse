using System.Globalization;
using System.Text.Json.Nodes;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.Forecasting.Domain;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Acceptance.FlowMetricsOverGraphQl
{
    /// <summary>
    /// A client asks a unit on any level for its process behaviour charts with the items behind their points and for the
    /// charts over time, and learns what the REST addresses of that unit answer.
    /// </summary>
    public class ProcessBehaviourAndHistoryOverGraphQlTest : FlowMetricsAtThePortTest
    {
        private const int LeafUnitNumber = 7;

        private const int UpperUnitNumber = 12;

        private static readonly string[] Metrics = ["THROUGHPUT", "ARRIVALS", "WORK_IN_PROGRESS", "TOTAL_WORK_ITEM_AGE", "CYCLE_TIME", "FEATURE_SIZE"];

        private static readonly string[] WithItemsToFind = ["THROUGHPUT", "ARRIVALS", "WORK_IN_PROGRESS", "TOTAL_WORK_ITEM_AGE", "CYCLE_TIME"];

        /// <summary>One before the range that is asked about, two in it and one after it.</summary>
        private static readonly DateOnly[] RecordedDays = [new(2026, 9, 18), new(2026, 9, 24), new(2026, 9, 29), new(2026, 10, 1)];

        private const string Chart = "status statusReason xAxisKind average upperNaturalProcessLimit lowerNaturalProcessLimit baselineConfigured points { xValue yValue specialCauses itemIds isBlackout }";

        /// <summary>What a list of items shows of each item.</summary>
        private const string ListedFields = "id referenceId name type state stateCategory url parentReferenceId isFeature isBlocked startedDate closedDate currentStateEnteredAt startedDay closedDay currentStateEnteredDay cycleTime workItemAge estimate { value displayValue unit } size owningUnitName";

        private const string Histories =
            """
            percentilesCycleTime: percentilesOverTime(metric: CYCLE_TIME, horizon: 30) { recordedAt p50 p70 p85 p95 }
            percentilesCycleTime60: percentilesOverTime(metric: CYCLE_TIME, horizon: 60) { recordedAt p50 p70 p85 p95 }
            percentilesAge: percentilesOverTime(metric: WORK_ITEM_AGE) { recordedAt p50 p70 p85 p95 }
            limitsThroughput: processBehaviourOverTime(metric: THROUGHPUT) { recordedAt unpl average lnpl }
            limitsWorkInProgress: processBehaviourOverTime(metric: WORK_IN_PROGRESS) { recordedAt unpl average lnpl }
            limitsCycleTime: processBehaviourOverTime(metric: CYCLE_TIME) { recordedAt unpl average lnpl }
            limitsFeatureSize: processBehaviourOverTime(metric: FEATURE_SIZE) { recordedAt unpl average lnpl }
            withinSleOverTime(horizon: 30) { currentSlePercentile currentSleDays minimumClosed days { recordedAt horizon closedCount withinCount slePercentile sleDays origin verdict sharePercent } }
            """;

        [TestCase(1, LeafUnitNumber)]
        [TestCase(3, UpperUnitNumber)]
        public async Task Every_process_behaviour_chart_is_what_REST_answers_and_brings_one_row_for_each_item_of_its_points(int level, int number)
        {
            await GivenMetricsCanBeAsked();
            var unit = await GivenTheUnit(level, number);
            var names = NamesByItem(unit);

            var answer = await WhenAsked(Alex, Question(unit, Charts(_ => "id name state startedDate closedDate cycleTime workItemAge size")));

            var metrics = Answered(answer);
            var rest = RestCharts(unit);
            var shown = await WhatTheListsShow(unit);
            using (Assert.EnterMultipleScope())
            {
                foreach (var metric in Metrics.Append("THROUGHPUT_FILTERED"))
                {
                    var asked = metrics[metric];
                    if (rest[metric] is null)
                    {
                        Assert.That(asked, Is.Null, $"WHAT: {metric} of a leaf unit answers a chart. WHY: a leaf unit has no such metric, which differs from nothing in this range. HOW: answer null.");
                        continue;
                    }

                    var withoutItems = asked?.DeepClone() as JsonObject;
                    withoutItems?.Remove("items");
                    Assert.That(InOneForm(withoutItems), Is.EqualTo(InOneForm(rest[metric])), $"WHAT: the {metric} chart differs from REST. WHY: the page moves from one to the other with the same numbers, limits, blackout days and items. HOW: answer the same calculation for the unit, range and view.");

                    var named = asked?["points"]?.AsArray().SelectMany(point => point!["itemIds"]!.AsArray()).Select(id => id!.GetValue<int>()).Distinct().Order().ToArray() ?? [];
                    var rows = asked?["items"]?.AsArray().Select(row => (Id: row!["id"]!.GetValue<int>(), Name: row["name"]!.GetValue<string>())).OrderBy(row => row.Id).ToArray() ?? [];
                    Assert.That(rows, Is.EqualTo(named.Select(id => (Id: id, Name: names[id])).ToArray()), $"WHAT: the rows behind {metric} are not one per stored item its points name. WHY: a click on a point lists exactly those items. HOW: read them from what the metric itself counts.");

                    var listed = new JsonArray([.. (asked?["items"]?.AsArray() ?? []).Select(row => metric == "FEATURE_SIZE" ? WithSize(WhatAPointsListShows(row!.AsObject()), row["size"]?.GetValue<int>()) : WhatAPointsListShows(row!.AsObject()))]);
                    var expected = new JsonArray([.. named.Select(id => shown[metric.Replace("_FILTERED", string.Empty, StringComparison.Ordinal)][id].DeepClone())]);
                    Assert.That(InOneForm(listed), Is.EqualTo(InOneForm(expected)), $"WHAT: the rows behind {metric} show another state, date, age or Cycle Time than the list of this metric does. WHY: a click on a point lists the items as before; one still open is aged to the end of the range. HOW: take each row from what the metric itself counts.");
                }

                Assert.That(Metrics.Where(metric => rest[metric] is JsonObject chart && chart["points"]!.AsArray().Any(point => point!["itemIds"]!.AsArray().Count > 0)), Is.SupersetOf(unit.Level.IsUpper ? WithItemsToFind.Append("FEATURE_SIZE") : WithItemsToFind), "The setting gives every one of these charts items to find.");
                Assert.That(rest["THROUGHPUT"]!["points"]!.AsArray().Any(point => point!["isBlackout"]!.GetValue<bool>()), Is.True, "The setting has a blackout day in the range.");
            }
        }

        /// <summary>An item that is still open shows its age, a closed one its Cycle Time.</summary>
        private static JsonObject WhatAPointsListShows(JsonObject row) => Listed(
            row["id"]!.GetValue<int>(),
            row["state"]!.GetValue<string>(),
            row["startedDate"]?.GetValue<string>(),
            row["closedDate"]?.GetValue<string>(),
            row["cycleTime"]!.GetValue<int>(),
            row["workItemAge"]!.GetValue<int>());

        /// <summary>The list of the size chart also shows how big each item is.</summary>
        private static JsonObject WithSize(JsonObject row, int? size)
        {
            row["size"] = size;
            return row;
        }

        private static JsonObject Listed(int id, string state, string? started, string? closed, int cycleTime, int age) => new()
        {
            ["id"] = id,
            ["state"] = state,
            ["startedDate"] = started,
            ["closedDate"] = closed,
            ["days"] = closed is null ? age : cycleTime,
        };

        private static JsonObject Listed(WorkItemDto item) => Listed(item.Id, item.State, Instant(item.StartedDate), Instant(item.ClosedDate), item.CycleTime, item.WorkItemAge);

        private static JsonObject Listed(RunChartWorkItemDto item) => Listed(item.Id, item.State, Instant(item.StartedDate), Instant(item.ClosedDate), item.CycleTime, item.WorkItemAge);

        private static string? Instant(DateTime? moment)
            => moment is { } known ? DateTime.SpecifyKind(known, DateTimeKind.Utc).ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture) : null;

        /// <summary>
        /// For each metric, its items as the REST list that goes with it shows them. Work in progress and total age list the
        /// open items as they stood on the last day of the range.
        /// </summary>
        private async Task<Dictionary<string, Dictionary<int, JsonObject>>> WhatTheListsShow(UnitId unit)
        {
            using var scope = TheHarness.NewScope();
            var (number, start, end) = (unit.Number, FirstDay.ToDateTime(TimeOnly.MinValue), LastDay.ToDateTime(TimeOnly.MinValue));
            var openToReader = OpenToTheReader.EveryUnitOf(scope.ServiceProvider);
            List<JsonObject> closed, arrived, overTime, openAtTheEnd, sized = [];
            if (unit.Level.IsUpper)
            {
                var upper = ActivatorUtilities.CreateInstance<PortfolioMetricsController>(scope.ServiceProvider, openToReader);
                upper.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
                closed = [.. Shown(await upper.GetCycleTimeData(number, start, end)).Select(Listed)];
                arrived = [.. Shown(upper.GetArrivals(number, start, end)).WorkItemsPerUnitOfTime.Values.SelectMany(day => day).Select(Listed)];
                overTime = [.. Shown(upper.GetFeaturesInProgressOverTime(number, start, end)).WorkItemsPerUnitOfTime.Values.SelectMany(day => day).Select(Listed)];
                openAtTheEnd = [.. Shown(await upper.GetInProgressFeatures(number, end)).Select(Listed)];
                sized = [.. Shown(await upper.GetAllFeaturesForSizeChart(number, start, end)).Select(item => WithSize(Listed(item), item.Size))];
            }
            else
            {
                var leaf = ActivatorUtilities.CreateInstance<TeamMetricsController>(scope.ServiceProvider, openToReader);
                closed = [.. Shown(leaf.GetCycleTimeDataForTeam(number, start, end)).Select(Listed)];
                arrived = [.. Shown(leaf.GetArrivals(number, start, end)).WorkItemsPerUnitOfTime.Values.SelectMany(day => day).Select(Listed)];
                overTime = [.. Shown(leaf.GetWorkInProgressOverTime(number, start, end)).WorkItemsPerUnitOfTime.Values.SelectMany(day => day).Select(Listed)];
                openAtTheEnd = [.. Shown(leaf.GetCurrentWipForTeam(number, end)).Select(Listed)];
            }

            var inProgress = ById(overTime);
            foreach (var (id, open) in ById(openAtTheEnd))
            {
                Assert.That(open["days"]!.GetValue<int>(), Is.Not.EqualTo(ById(arrived)[id]["days"]!.GetValue<int>()), "The setting tells an item aged to the end of the range from one aged to today.");
                inProgress[id] = open;
            }

            Assert.That(openAtTheEnd, Is.Not.Empty, "The setting has an item still open at the end of the range.");
            return new Dictionary<string, Dictionary<int, JsonObject>>
            {
                ["THROUGHPUT"] = ById(closed),
                ["CYCLE_TIME"] = ById(closed),
                ["ARRIVALS"] = ById(arrived),
                ["WORK_IN_PROGRESS"] = inProgress,
                ["TOTAL_WORK_ITEM_AGE"] = inProgress,
                ["FEATURE_SIZE"] = ById(sized),
            };
        }

        private static Dictionary<int, JsonObject> ById(IEnumerable<JsonObject> rows)
            => rows.DistinctBy(row => row["id"]!.GetValue<int>()).ToDictionary(row => row["id"]!.GetValue<int>());

        private static TAnswer Shown<TAnswer>(ActionResult<TAnswer> response) => (TAnswer)((ObjectResult)response.Result!).Value!;

        [Test]
        public async Task An_upper_unit_without_any_sized_item_answers_an_empty_size_chart_with_its_status()
        {
            await GivenMetricsCanBeAsked();
            var unit = await GivenAUnit(3, UpperUnitNumber);

            var answer = await WhenAsked(Alex, Question(unit, $"sizes: processBehaviour(metric: FEATURE_SIZE) {{ status points {{ itemIds }} items {{ id }} }}"));

            var sizes = Answered(answer)["sizes"];
            using (Assert.EnterMultipleScope())
            {
                Assert.That(sizes?["status"]?.GetValue<string>(), Is.Not.Null, "WHAT: an upper unit without sizes answers no chart. WHY: null says the level has no such metric. HOW: answer the chart with its status.");
                Assert.That(sizes?["items"]?.AsArray(), Is.Empty);
            }
        }

        [TestCase(1, LeafUnitNumber)]
        [TestCase(3, UpperUnitNumber)]
        public async Task The_charts_over_time_are_what_REST_answers(int level, int number)
        {
            await GivenMetricsCanBeAsked();
            var unit = await GivenTheUnit(level, number);

            var answer = await WhenAsked(Alex, Question(unit, Histories));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(RestHistories(unit)["percentilesCycleTime"]!.AsArray(), Has.Count.EqualTo(2), "The setting records days outside the range that is asked about.");
                Assert.That(InOneForm(Answered(answer)), Is.EqualTo(InOneForm(RestHistories(unit))), "WHAT: the recorded days differ from REST. WHY: the charts over time move with the same values. HOW: read them from the same recorded history, for the metric, horizon and range asked about.");
            }
        }

        [Test]
        public async Task A_horizon_the_share_within_the_SLE_is_not_kept_for_is_an_invalid_request()
        {
            await GivenMetricsCanBeAsked();
            var unit = await GivenTheUnit(1, LeafUnitNumber);

            var answer = await WhenAsked(Alex, Question(unit, "withinSleOverTime(horizon: 7) { minimumClosed }"));

            Assert.That(CodesIn(answer), Is.EqualTo("invalid-request"), "WHAT: a horizon REST refuses is not refused as an invalid request. WHY: the reader must not take it for a history with nothing in it. HOW: translate the refusal of the history.");
        }

        [Test]
        public async Task The_charts_and_histories_are_the_sample_the_frontend_is_tested_with()
        {
            await GivenMetricsCanBeAsked();
            var leafUnit = await GivenTheUnit(1, LeafUnitNumber);
            var upperUnit = await GivenTheUnit(3, UpperUnitNumber);

            var answered = new JsonObject
            {
                ["leafUnit"] = await AnswerOfTheSample(leafUnit),
                ["upperUnit"] = await AnswerOfTheSample(upperUnit),
            };

            Assert.That(InOneForm(answered), Is.EqualTo(InOneForm(TheCommittedSample())), "WHAT: the answers differ from the sample the frontend's tests read. WHY: those tests prove nothing about an answer the server does not give. HOW: give the names, values and formats of the sample.");
        }

        [TestCase("leafUnit", 1, LeafUnitNumber)]
        [TestCase("upperUnit", 3, UpperUnitNumber)]
        public async Task The_REST_addresses_of_the_process_behaviour_charts_answer_as_before(string kind, int level, int number)
        {
            await GivenMetricsCanBeAsked();
            var unit = await GivenTheUnit(level, number);
            var before = TheCommittedSample()[kind]!;

            var charts = RestCharts(unit);
            var histories = RestHistories(unit);

            using (Assert.EnterMultipleScope())
            {
                foreach (var (name, chart) in charts)
                {
                    var expected = before[name]?.DeepClone() as JsonObject;
                    expected?.Remove("items");
                    Assert.That(InOneForm(chart), Is.EqualTo(InOneForm(expected)), $"WHAT: the REST address of {name} answers something else than before. WHY: clients outside the page read it. HOW: leave the answer as it was.");
                }

                foreach (var (name, days) in histories)
                {
                    Assert.That(InOneForm(days), Is.EqualTo(InOneForm(before[name])), $"WHAT: the recorded days of {name} are read differently than before. WHY: the REST address answers from the same history. HOW: leave the history as it was.");
                }

                if (unit.Level.IsUpper)
                {
                    var sizes = (await WhatTheListsShow(unit))["FEATURE_SIZE"];
                    foreach (var row in before["FEATURE_SIZE"]!["items"]!.AsArray())
                    {
                        Assert.That(row!["size"]!.GetValue<int>(), Is.EqualTo(sizes[row["id"]!.GetValue<int>()]["size"]!.GetValue<int>()), "WHAT: the REST list of the size chart gives another size than before. WHY: a click on a point lists these sizes. HOW: leave the size of an item as it was.");
                    }
                }
            }
        }

        private async Task<JsonObject> AnswerOfTheSample(UnitId unit)
            => Answered(await WhenAsked(Alex, Question(unit, $"{Charts(metric => metric is "THROUGHPUT" or "FEATURE_SIZE" ? ListedFields : null)}\n{Histories}")));

        private async Task GivenMetricsCanBeAsked()
        {
            await GivenAccessRulesAreOnAndMetricsCanBeAsked(services =>
            {
                services.AddSingleton<IDrawStreamFactory>(new DrawsFromAPinnedStartingNumber(7));
                services.AddSingleton(TimeProvider.System);
                services.AddScoped<IOrganisationStructureQuery>(_ => BuiltLevels.UpTo(3));
            });
            await GivenABlackoutDay();
        }

        private async Task<UnitId> GivenTheUnit(int level, int number)
        {
            var unit = level == 1 ? await GivenALeafUnitWithItems(number) : await GivenAnUpperUnitWithItems(level, number);
            await Seed(context =>
            {
                Unit stored = level == 1 ? context.Teams.Single(entry => entry.Id == number) : context.Portfolios.Single(entry => entry.Id == number);
                stored.ProcessBehaviourChartBaselineStartDate = new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc);
                stored.ProcessBehaviourChartBaselineEndDate = new DateTime(2026, 9, 20, 0, 0, 0, DateTimeKind.Utc);

                foreach (var (recordedAt, value) in RecordedDays.Select((recorded, place) => (recorded, 30 + (place * 5))))
                {
                    var percentiles = new[]
                    {
                        new PercentilesOverTimeSnapshot { RecordedAt = recordedAt, MetricType = MetricType.CycleTime, Horizon = 30, P50 = value - 22, P70 = value - 21, P85 = value - 20, P95 = value - 19 },
                        new PercentilesOverTimeSnapshot { RecordedAt = recordedAt, MetricType = MetricType.CycleTime, Horizon = 60, P50 = value - 12, P70 = value - 11, P85 = value - 10, P95 = value - 9 },
                        new PercentilesOverTimeSnapshot { RecordedAt = recordedAt, MetricType = MetricType.WorkItemAge, Horizon = PercentilesOverTimeSnapshot.NoHorizon, P50 = value - 23, P70 = value - 18, P85 = value - 17, P95 = value - 16 },
                    };
                    foreach (var snapshot in percentiles)
                    {
                        snapshot.StoreUnder(unit);
                        context.PercentilesOverTimeSnapshots.Add(snapshot);
                    }

                    var limitsOfEachMetric = new[]
                    {
                        new ProcessBehaviorSnapshot { RecordedAt = recordedAt, MetricType = ProcessBehaviorMetricType.Throughput, Unpl = value - 18, Average = value - 22, Lnpl = value - 24 },
                        new ProcessBehaviorSnapshot { RecordedAt = recordedAt, MetricType = ProcessBehaviorMetricType.Wip, Unpl = value - 8, Average = value - 12, Lnpl = value - 14 },
                        new ProcessBehaviorSnapshot { RecordedAt = recordedAt, MetricType = ProcessBehaviorMetricType.CycleTime, Unpl = value + 10, Average = value + 6, Lnpl = value + 4 },
                    };
                    foreach (var limits in limitsOfEachMetric)
                    {
                        limits.StoreUnder(unit);
                        context.ProcessBehaviorSnapshots.Add(limits);
                    }

                    var share = new WithinSleSnapshot { RecordedAt = recordedAt, Horizon = 30, ClosedCount = value - 14, WithinCount = value - 20, SlePercentile = 85, SleDays = 5 };
                    share.StoreUnder(unit);
                    context.WithinSleSnapshots.Add(share);
                }
            });
            if (unit.Level.IsUpper)
            {
                await GivenItemsBelowThoseOf(unit);
            }

            return unit;
        }

        /// <summary>
        /// The size of an item of an upper unit is how many items of the level directly below name it as their parent: here two
        /// for the one closed before the range, three, one and four for those closed in it.
        /// </summary>
        private async Task GivenItemsBelowThoseOf(UnitId unit)
        {
            var directlyBelow = await GivenAUnit(unit.Level.ToNumber() - 1, 800 + unit.Number);
            var place = (unit.Level.ToNumber() * 10000) + (unit.Number * 10);
            await Seed(context =>
            {
                var holder = context.Portfolios.Single(entry => entry.Id == directlyBelow.Number);
                foreach (var (parent, children) in new[] { (place + 5, 2), (place + 1, 3), (place + 2, 1), (place + 3, 4) })
                {
                    for (var child = 1; child <= children; child++)
                    {
                        var id = (parent * 10) + child;
                        var item = new Feature
                        {
                            Id = id,
                            ReferenceId = $"PAY-{id}",
                            ParentReferenceId = $"PAY-{parent}",
                            Name = $"Part {child} of PAY-{parent}",
                            Type = "Story",
                            State = "To Do",
                            StateCategory = StateCategories.ToDo,
                            Order = id.ToString(CultureInfo.InvariantCulture),
                        };
                        item.IsHeldBy(holder);
                        context.Features.Add(item);
                    }
                }
            });
        }

        private Dictionary<int, string> NamesByItem(UnitId unit)
        {
            using var scope = TheHarness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<Backend.Data.LighthouseAppContext>();
            return unit.Level.IsUpper
                ? context.Features.ToDictionary(item => item.Id, item => item.Name)
                : context.WorkItems.ToDictionary(item => item.Id, item => item.Name);
        }

        /// <summary>Every chart in both views, each with the fields of its rows that are asked for, when any are.</summary>
        private static string Charts(Func<string, string?> rowFields)
        {
            string Asked(string alias, string metric, string view)
                => $"{alias}: processBehaviour(metric: {metric}{view}) {{ {Chart} {(rowFields(alias) is { } fields ? $"items {{ {fields} }}" : string.Empty)} }}";

            return string.Join("\n", Metrics.Select(metric => Asked(metric, metric, string.Empty))
                .Concat(Metrics.Select(metric => Asked($"{metric}_FILTERED", metric, ", view: FILTERED"))));
        }

        private static string Question(UnitId unit, string asked)
            => $"{{ unit(level: {unit.Level.ToNumber()}, number: {unit.Number}) {{ flowMetrics(from: \"{FirstDay:yyyy-MM-dd}\", to: \"{LastDay:yyyy-MM-dd}\") {{ {asked} }} }} }}";

        private static JsonObject Answered(string answer)
        {
            var found = JsonNode.Parse(answer)?["data"]?["unit"]?["flowMetrics"];
            Assert.That(found, Is.Not.Null, $"WHAT: process behaviour charts and charts over time were answered {(answer.Length > 400 ? answer[..400] : answer)}. WHY: the page reads them from here. HOW: answer processBehaviour, percentilesOverTime, processBehaviourOverTime and withinSleOverTime.");
            return (JsonObject)found!.DeepClone();
        }

        /// <summary>The charts as REST answers them, and for the other metrics the filtered view being no different.</summary>
        private JsonObject RestCharts(UnitId unit)
        {
            using var scope = TheHarness.NewScope();
            var (number, start, end) = (unit.Number, FirstDay.ToDateTime(TimeOnly.MinValue), LastDay.ToDateTime(TimeOnly.MinValue));
            var charts = new JsonObject();
            if (unit.Level.IsUpper)
            {
                var upper = ActivatorUtilities.CreateInstance<PortfolioMetricsController>(scope.ServiceProvider, OpenToTheReader.EveryUnitOf(scope.ServiceProvider));
                charts["THROUGHPUT"] = Written(upper.GetThroughputProcessBehaviourChart(number, start, end));
                charts["THROUGHPUT_FILTERED"] = Written(upper.GetThroughputProcessBehaviourChart(number, start, end));
                charts["ARRIVALS"] = Written(upper.GetArrivalsProcessBehaviourChart(number, start, end));
                charts["WORK_IN_PROGRESS"] = Written(upper.GetWipProcessBehaviourChart(number, start, end));
                charts["TOTAL_WORK_ITEM_AGE"] = Written(upper.GetTotalWorkItemAgeProcessBehaviourChart(number, start, end));
                charts["CYCLE_TIME"] = Written(upper.GetCycleTimeProcessBehaviourChart(number, start, end));
                charts["FEATURE_SIZE"] = Written(upper.GetFeatureSizeProcessBehaviourChart(number, start, end));
            }
            else
            {
                var leaf = ActivatorUtilities.CreateInstance<TeamMetricsController>(scope.ServiceProvider, OpenToTheReader.EveryUnitOf(scope.ServiceProvider));
                charts["THROUGHPUT"] = Written(leaf.GetThroughputProcessBehaviourChart(number, start, end));
                charts["THROUGHPUT_FILTERED"] = Written(leaf.GetThroughputProcessBehaviourChart(number, start, end, "filtered"));
                charts["ARRIVALS"] = Written(leaf.GetArrivalsProcessBehaviourChart(number, start, end));
                charts["WORK_IN_PROGRESS"] = Written(leaf.GetWipProcessBehaviourChart(number, start, end));
                charts["TOTAL_WORK_ITEM_AGE"] = Written(leaf.GetTotalWorkItemAgeProcessBehaviourChart(number, start, end));
                charts["CYCLE_TIME"] = Written(leaf.GetCycleTimeProcessBehaviourChart(number, start, end));
                charts["FEATURE_SIZE"] = null;
            }

            return charts;
        }

        private static JsonObject Written(ActionResult<ProcessBehaviourChart> response)
        {
            var chart = (ProcessBehaviourChart)((ObjectResult)response.Result!).Value!;
            return new JsonObject
            {
                ["status"] = Word(chart.Status),
                ["statusReason"] = chart.StatusReason,
                ["xAxisKind"] = Word(chart.XAxisKind),
                ["average"] = chart.Average,
                ["upperNaturalProcessLimit"] = chart.UpperNaturalProcessLimit,
                ["lowerNaturalProcessLimit"] = chart.LowerNaturalProcessLimit,
                ["baselineConfigured"] = chart.BaselineConfigured,
                ["points"] = new JsonArray([.. chart.DataPoints.Select(point => new JsonObject
                {
                    ["xValue"] = point.XValue,
                    ["yValue"] = point.YValue,
                    ["specialCauses"] = new JsonArray([.. point.SpecialCauses.Select(cause => JsonValue.Create(Word(cause)))]),
                    ["itemIds"] = new JsonArray([.. point.WorkItemIds.Select(id => JsonValue.Create(id))]),
                    ["isBlackout"] = point.IsBlackout,
                })]),
            };
        }

        /// <summary>BaselineMissing is written BASELINE_MISSING.</summary>
        private static string Word<TValue>(TValue value)
            where TValue : struct, Enum
            => string.Concat(value.ToString().Select((letter, place) => place > 0 && char.IsUpper(letter) ? $"_{letter}" : char.ToUpper(letter, CultureInfo.InvariantCulture).ToString()));

        private JsonObject RestHistories(UnitId unit)
        {
            using var scope = TheHarness.NewScope();
            var history = scope.ServiceProvider.GetRequiredService<IOverTimeHistory>();
            var (start, end) = ((DateTime?)FirstDay.ToDateTime(TimeOnly.MinValue), (DateTime?)LastDay.ToDateTime(TimeOnly.MinValue));
            var share = Recorded(history.WithinSle(unit, 30, start, end));
            return new JsonObject
            {
                ["percentilesCycleTime"] = Percentiles(Recorded(history.Percentiles(unit, MetricType.CycleTime, 30, start, end))),
                ["percentilesCycleTime60"] = Percentiles(Recorded(history.Percentiles(unit, MetricType.CycleTime, 60, start, end))),
                ["percentilesAge"] = Percentiles(Recorded(history.Percentiles(unit, MetricType.WorkItemAge, null, start, end))),
                ["limitsThroughput"] = Limits(Recorded(history.ProcessBehavior(unit, ProcessBehaviorMetricType.Throughput, start, end))),
                ["limitsWorkInProgress"] = Limits(Recorded(history.ProcessBehavior(unit, ProcessBehaviorMetricType.Wip, start, end))),
                ["limitsCycleTime"] = Limits(Recorded(history.ProcessBehavior(unit, ProcessBehaviorMetricType.CycleTime, start, end))),
                ["limitsFeatureSize"] = unit.Level.IsUpper ? Limits(Recorded(history.ProcessBehavior(unit, ProcessBehaviorMetricType.FeatureSize, start, end))) : null,
                ["withinSleOverTime"] = new JsonObject
                {
                    ["currentSlePercentile"] = share.CurrentSlePercentile,
                    ["currentSleDays"] = share.CurrentSleDays,
                    ["minimumClosed"] = share.MinimumClosed,
                    ["days"] = new JsonArray([.. share.Days.Select(day => new JsonObject
                    {
                        ["recordedAt"] = Text(day.RecordedAt),
                        ["horizon"] = day.Horizon,
                        ["closedCount"] = day.ClosedCount,
                        ["withinCount"] = day.WithinCount,
                        ["slePercentile"] = day.SlePercentile,
                        ["sleDays"] = day.SleDays,
                        ["origin"] = Word(day.Origin),
                        ["verdict"] = Word(day.Verdict),
                        ["sharePercent"] = day.SharePercent,
                    })]),
                },
            };
        }

        private static TRecorded Recorded<TRecorded>(OverTimeAnswer<TRecorded> answer)
            => answer.Match(refused => throw new InvalidOperationException($"Refused: {refused}"), () => throw new InvalidOperationException("No such unit."), recorded => recorded);

        private static JsonArray Percentiles(IReadOnlyList<PercentilesOverTimeSnapshot> days)
            => new([.. days.Select(day => new JsonObject { ["recordedAt"] = Text(day.RecordedAt), ["p50"] = day.P50, ["p70"] = day.P70, ["p85"] = day.P85, ["p95"] = day.P95 })]);

        private static JsonArray Limits(IReadOnlyList<ProcessBehaviorSnapshot> days)
            => new([.. days.Select(day => new JsonObject { ["recordedAt"] = Text(day.RecordedAt), ["unpl"] = day.Unpl, ["average"] = day.Average, ["lnpl"] = day.Lnpl })]);

        private static string Text(DateOnly day) => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        private static JsonNode TheCommittedSample()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory is not null && !Directory.Exists(Path.Combine(directory.FullName, "Lighthouse.Frontend")))
            {
                directory = directory.Parent;
            }

            Assert.That(directory, Is.Not.Null, "The repository was not found above the test assembly.");
            return JsonNode.Parse(File.ReadAllText(Path.Combine(directory!.FullName, "Lighthouse.Frontend", "src", "modules", "flow-metrics", "samples", "process-behaviour-answers.json")))!;
        }
    }
}
