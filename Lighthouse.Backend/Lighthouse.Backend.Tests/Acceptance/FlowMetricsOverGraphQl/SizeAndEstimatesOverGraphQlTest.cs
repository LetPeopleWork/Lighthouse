using System.Globalization;
using System.Text.Json.Nodes;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Acceptance.FlowMetricsOverGraphQl
{
    /// <summary>
    /// A client asks a unit on any level how big its Features are, how size and Cycle Time compare with the estimates and
    /// which items work distribution draws, and learns what the REST addresses of that unit answer. The leaf unit works on
    /// five Features, two of which are only in a unit that Ines may not read.
    /// </summary>
    public class SizeAndEstimatesOverGraphQlTest : FlowMetricsAtThePortTest
    {
        private const int LeafUnitNumber = 7;

        private const int UpperUnitNumber = 12;

        private const int OpenHolder = 31;

        private const int HiddenHolder = 32;

        private const int OtherLeafUnit = 908;

        private const int FirstFeature = 500;

        private static readonly DateOnly PastDay = new(2026, 9, 27);

        private const string ItemFields =
            "id referenceId name type state stateCategory url parentReferenceId isFeature isBlocked startedDate closedDate currentStateEnteredAt startedDay closedDay currentStateEnteredDay cycleTime workItemAge estimate { value displayValue unit } size owningUnitName";

        private const string ForecastFields =
            "forecasts { dates { percentile expectedDate beyondHorizon horizonYears filterApplied excludedSummary } unitsWithoutForecast outlookReasons { kind count names level } }";

        private const string ClosedItemFields = $"{ItemFields} namedCycleTimes {{ definitionId days endDate }} {ForecastFields}";

        private const string ItemInProgressFields = $"{ItemFields} blockedSince staleness {{ isStale reasons {{ kind days stateName }} }} {ForecastFields}";

        private const string Percentiles = "percentiles { percentile value }";

        private const string SizeFields =
            $"featureSizes {{ items {{ {ItemFields} {ForecastFields} }} hiddenCount {Percentiles} comparison {{ {Percentiles} comparison {{ direction metricLabel currentLabel currentValue previousLabel previousValue percentageDelta detailRows {{ label currentValue previousValue }} }} }} }}";

        private const string SizeAgainstEstimateFields =
            "sizeAgainstEstimate { status estimationUnit useNonNumericEstimation categoryValues featureEstimations { featureId estimationNumericValue estimationDisplayValue } }";

        private const string EstimateAgainstCycleTimeFields =
            $"estimateAgainstCycleTime {{ status diagnostics {{ totalCount mappedCount unmappedCount invalidCount }} estimationUnit useNonNumericEstimation categoryValues dataPoints {{ workItemIds estimationNumericValue estimationDisplayValue cycleTime }} items {{ {ItemFields} {ForecastFields} }} }}";

        [TestCase(1, LeafUnitNumber, "2026-09-21", "2026-09-30")]
        [TestCase(2, UpperUnitNumber, "2026-09-21", "2026-09-30")]
        [TestCase(1, LeafUnitNumber, "2026-06-01", "2026-06-05")]
        [TestCase(2, UpperUnitNumber, "2026-06-01", "2026-06-05")]
        public async Task Feature_sizes_and_both_estimate_comparisons_are_what_REST_answers(int level, int number, string from, string to)
        {
            await GivenMetricsCanBeAsked();
            var unit = await GivenTheUnit(level, number);
            var (start, end) = (Day(from), Day(to));

            var answer = await WhenAsked(Alex, RangeQuestion(unit, start, end));

            var rest = await WhatRestSays(unit, start, end);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(CodesIn(answer), Is.Empty, "WHAT: a question a reader may ask was refused in part. WHY: a metric the level lacks is null without an error. HOW: answer null there.");
                Assert.That(InOneForm(Answered(answer, "flowMetrics")), Is.EqualTo(InOneForm(rest)), "WHAT: GraphQL and REST answer sizes or estimates of the same unit and range differently. WHY: the charts move from one to the other and nobody may see another number or item. HOW: answer both from the same calculations.");
            }
        }

        [TestCase(1, LeafUnitNumber)]
        [TestCase(2, UpperUnitNumber)]
        public async Task A_unit_without_estimates_says_that_none_are_configured(int level, int number)
        {
            await GivenMetricsCanBeAsked();
            var unit = await GivenTheUnit(level, number);
            await Seed(context =>
            {
                foreach (var connection in context.WorkTrackingSystemConnections.ToList())
                {
                    connection.HoldDefaultsOn(unit.Level, Backend.Models.LevelDefaults.Empty);
                }
            });

            var answer = await WhenAsked(Alex, $"{{ {UnitField(unit, RangeField(FirstDay, LastDay, $"{SizeAgainstEstimateFields} {EstimateAgainstCycleTimeFields}"))} }}");

            var rest = await WhatRestSays(unit, FirstDay, LastDay);
            var expected = new JsonObject { ["sizeAgainstEstimate"] = rest["sizeAgainstEstimate"]?.DeepClone(), ["estimateAgainstCycleTime"] = rest["estimateAgainstCycleTime"]!.DeepClone() };
            using (Assert.EnterMultipleScope())
            {
                Assert.That(expected["estimateAgainstCycleTime"]!["status"]!.GetValue<string>(), Is.EqualTo("NOT_CONFIGURED"), "The unit must really keep no estimates.");
                Assert.That(InOneForm(Answered(answer, "flowMetrics")), Is.EqualTo(InOneForm(expected)), "WHAT: a unit without estimates is not answered as REST answers it. WHY: the charts ask to be set up then, and only an upper unit has sizes against estimates. HOW: hand on the status of the calculation.");
            }
        }

        [Test]
        public async Task Features_the_reader_may_not_open_are_left_out_counted_and_not_named()
        {
            await GivenMetricsCanBeAsked();
            var unit = await GivenTheUnit(1, LeafUnitNumber);
            await GivenInesMayReadTheLeafUnitAndOneHolder(unit);

            var answer = await WhenAsked(Ines, RangeQuestion(unit, FirstDay, LastDay));

            var flowMetrics = Answered(answer, "flowMetrics");
            var sizes = flowMetrics["featureSizes"]!;
            var againstCycleTime = flowMetrics["estimateAgainstCycleTime"]!;
            var closedWorkItemsWithAnEstimate = new[] { 10071, 10073 };
            using (Assert.EnterMultipleScope())
            {
                Assert.That(CodesIn(answer), Is.Empty);
                Assert.That(sizes["items"]!.AsArray().Select(item => item!["id"]!.GetValue<int>()).Order(), Is.EqualTo(new[] { FirstFeature, FirstFeature + 1, FirstFeature + 2 }), "WHAT: the list does not hold exactly the Features Ines may open. WHY: Features of other units are not hers to see. HOW: ask Access which Features she may open.");
                Assert.That(sizes["hiddenCount"]!.GetValue<int>(), Is.EqualTo(2), "WHAT: the number of Features left out is wrong. WHY: a shortened list must never pass for the whole. HOW: count what was left out.");
                Assert.That(answer, Does.Not.Contain("LOAN-").And.Not.Contain("Loan calculator").And.Not.Contain("Credit check"), "WHAT: the answer names a hidden Feature. WHY: Ines may not open it. HOW: leave it out of every list.");
                Assert.That(answer, Does.Not.Contain($"Checkout 2-{HiddenHolder}").And.Not.Contain($"Checkout 1-{OtherLeafUnit}"), "WHAT: the answer names a unit Ines may not read. WHY: unit names are for their readers. HOW: name only units open to her.");
                Assert.That(againstCycleTime["dataPoints"]!.AsArray().SelectMany(point => point!["workItemIds"]!.AsArray()).Select(id => id!.GetValue<int>()).Order(), Is.EqualTo(closedWorkItemsWithAnEstimate), "WHAT: the points do not stand for exactly the closed Work Items of the leaf unit. WHY: a hidden Feature in a point would disclose it. HOW: keep the points to the unit's own Work Items.");
                Assert.That(againstCycleTime["items"]!.AsArray().Select(item => item!["id"]!.GetValue<int>()).Order(), Is.EqualTo(closedWorkItemsWithAnEstimate), "WHAT: the items behind the points are not exactly the closed Work Items of the leaf unit. WHY: a hidden Feature among them would disclose it. HOW: list only the items the points name.");
            }
        }

        [TestCase(1, LeafUnitNumber)]
        [TestCase(2, UpperUnitNumber)]
        public async Task A_unit_with_nothing_in_it_answers_empty_lists(int level, int number)
        {
            await GivenMetricsCanBeAsked();
            var unit = await GivenAUnit(level, number);

            var answer = await WhenAsked(Alex, RangeQuestion(unit, FirstDay, LastDay));

            var found = Answered(answer, "flowMetrics");
            using (Assert.EnterMultipleScope())
            {
                Assert.That(CodesIn(answer), Is.Empty);
                Assert.That(Length(found["featureSizes"]?["items"]), Is.Zero, "WHAT: no Feature must read as an empty list. WHY: null means the level lacks the metric. HOW: answer [].");
                Assert.That(Length(found["featureSizes"]?["percentiles"]), Is.Zero);
                Assert.That(found["featureSizes"]?["hiddenCount"]?.GetValue<int>(), Is.Zero);
                Assert.That(Length(found["estimateAgainstCycleTime"]?["dataPoints"]), Is.Zero);
                Assert.That(Length(found["estimateAgainstCycleTime"]?["items"]), Is.Zero);
                Assert.That(found["sizeAgainstEstimate"] is null, Is.EqualTo(!unit.Level.IsUpper), "WHAT: sizes against estimates are null on an upper unit or answered on a leaf unit. WHY: null means the level lacks the metric. HOW: answer it on upper units only.");
                if (unit.Level.IsUpper)
                {
                    Assert.That(Length(found["sizeAgainstEstimate"]?["featureEstimations"]), Is.Zero);
                }
            }
        }

        [Test]
        public async Task Somebody_who_may_only_read_is_answered_the_sample_the_size_and_estimate_charts_are_tested_with()
        {
            await GivenMetricsCanBeAsked();
            var leafUnit = await GivenTheUnit(1, LeafUnitNumber);
            var upperUnit = await GivenTheUnit(2, UpperUnitNumber);
            await GivenInesMayReadTheLeafUnitAndOneHolder(leafUnit);
            await GivenInesMayRead(upperUnit);

            var answered = new JsonObject();
            foreach (var (name, unit) in new[] { ("leafUnit", leafUnit), ("upperUnit", upperUnit) })
            {
                answered[name] = new JsonObject
                {
                    ["flowMetrics"] = Answered(await WhenAsked(Ines, SampleRangeQuestion(unit)), "flowMetrics"),
                    ["flowMetricsOn"] = Answered(await WhenAsked(Ines, SampleDayQuestion(unit)), "flowMetricsOn"),
                };
            }

            var sample = JsonNode.Parse(File.ReadAllText(SamplePath()));
            Assert.That(InOneForm(answered), Is.EqualTo(InOneForm(sample)), "WHAT: the answers differ from the sample the frontend's tests read. WHY: those tests prove nothing about an answer the server does not give. HOW: give the names, values and formats of the sample, or change the sample together with the frontend.");
        }

        [TestCase(1, LeafUnitNumber)]
        [TestCase(2, UpperUnitNumber)]
        public async Task Somebody_without_the_right_learns_no_size_and_no_estimate(int level, int number)
        {
            await GivenMetricsCanBeAsked();
            var unit = await GivenTheUnit(level, number);

            var answer = await WhenAsked(Ines, RangeQuestion(unit, FirstDay, LastDay));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(CodesIn(answer), Is.EqualTo("not-allowed"), $"WHAT: Ines asked for sizes of a unit she may not read and was answered {Short(answer)}. WHY: its numbers are for its readers only. HOW: keep the fields below the guarded range.");
                Assert.That(answer, Does.Not.Contain("PAY-").And.Not.Contain("Loan calculator"));
            }
        }

        [TestCase(1, UpperUnitNumber)]
        [TestCase(2, LeafUnitNumber)]
        public async Task A_unit_number_that_is_not_on_the_named_level_has_no_size_and_is_not_found(int level, int number)
        {
            await GivenMetricsCanBeAsked();
            await GivenTheUnit(1, LeafUnitNumber);
            await GivenTheUnit(2, UpperUnitNumber);

            var answer = await WhenAsked(Alex, $"{{ unit(level: {level}, number: {number}) {{ {RangeField(FirstDay, LastDay, $"{SizeFields} {SizeAgainstEstimateFields}")} }} }}");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(CodesIn(answer), Is.EqualTo("not-found"), $"WHAT: Alex asked for sizes of unit {number} of level {level}, which only the other level has, and was answered {Short(answer)}. WHY: the Features of another unit would mislead. HOW: keep the fields below the unit of the named level.");
                Assert.That(answer, Does.Not.Contain("PAY-"));
            }
        }

        [Test]
        public async Task A_range_that_starts_after_its_end_is_an_invalid_request_for_sizes_and_estimates()
        {
            await GivenMetricsCanBeAsked();
            var unit = await GivenTheUnit(1, LeafUnitNumber);

            var answer = await WhenAsked(Alex, RangeQuestion(unit, LastDay, FirstDay));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(CodesIn(answer), Is.EqualTo("invalid-request"), $"WHAT: a range from 30 Sep to 21 Sep was answered {Short(answer)}. WHY: empty charts would read as nothing to show. HOW: put these fields under the range that is refused.");
                Assert.That(JsonNode.Parse(answer)?["data"]?["unit"]?["flowMetrics"], Is.Null);
            }
        }

        private Task GivenMetricsCanBeAsked() => GivenAccessRulesAreOnAndMetricsCanBeAsked();

        private async Task<UnitId> GivenTheUnit(int level, int number)
        {
            if (level == 1)
            {
                var leafUnit = await GivenALeafUnitWithItems(number);
                await GivenFiveFeaturesWorkedOn(leafUnit);
                await GivenAForecast(FirstFeature + 1, number);
                await Seed(context => context.WorkItemBlockedTransitions.Add(new WorkItemBlockedTransition { WorkItemId = 10000 + (number * 10) + 4, EnteredAt = new DateTime(2026, 9, 25, 7, 0, 0, DateTimeKind.Utc) }));
                return leafUnit;
            }

            var upperUnit = await GivenAnUpperUnitWithItems(level, number);
            var place = (level * 10000) + (number * 10);
            await GivenAForecast(place + 4, 900 + number);
            await Seed(context =>
            {
                var worksOnThem = context.Teams.Single(stored => stored.Id == 900 + number);
                foreach (var (item, items) in new[] { (place + 3, 11), (place + 5, 2) })
                {
                    context.Features.Single(feature => feature.Id == item).AddOrUpdateWorkForTeam(worksOnThem, 0, items);
                }
            });
            return upperUnit;
        }

        /// <summary>The open Feature is forecast to be done in ten days.</summary>
        private Task GivenAForecast(int featureId, int leafUnitId)
            => Seed(context => context.Set<WhenForecast>().Add(new WhenForecast(new Dictionary<int, int> { [10] = 100 })
            {
                FeatureId = featureId,
                TeamId = leafUnitId,
                NumberOfItems = 3,
                HasSufficientData = true,
                CreationTime = At(30),
            }));

        private async Task GivenFiveFeaturesWorkedOn(UnitId leafUnit)
        {
            await GivenAUnit(2, OpenHolder);
            await GivenAUnit(2, HiddenHolder);
            await GivenAUnit(1, OtherLeafUnit);
            await Seed(context =>
            {
                var worksOnThem = context.Teams.Single(stored => stored.Id == leafUnit.Number);
                var alsoWorks = context.Teams.Single(stored => stored.Id == OtherLeafUnit);
                var open = context.Portfolios.Single(stored => stored.Id == OpenHolder);
                var hidden = context.Portfolios.Single(stored => stored.Id == HiddenHolder);
                (string Reference, string Name, int Own, int Others, DateTime? Closed, Portfolio[] Holders)[] features =
                [
                    ("EP-1", "Pay by invoice", 3, 4, At(23), [open]),
                    ("EP-2", "Address search", 2, 0, null, []),
                    ("EP-3", "Shared basket", 5, 1, At(28), [open, hidden]),
                    ("LOAN-1", "Loan calculator", 8, 0, At(24), [hidden]),
                    ("LOAN-2", "Credit check", 13, 0, null, [hidden]),
                ];

                foreach (var ((reference, name, own, others, closed, holders), place) in features.Select((feature, place) => (feature, place)))
                {
                    var feature = new Feature
                    {
                        Id = FirstFeature + place,
                        ReferenceId = reference,
                        Name = name,
                        Type = "Epic",
                        State = closed is null ? "In Progress" : "Done",
                        StateCategory = closed is null ? StateCategories.Doing : StateCategories.Done,
                        Order = $"{place}",
                        CreatedDate = At(14),
                        StartedDate = At(16),
                        ClosedDate = closed,
                        CurrentStateEnteredAt = closed ?? At(16),
                        OwningTeam = string.Empty,
                    };
                    feature.AddOrUpdateWorkForTeam(worksOnThem, 0, own);
                    if (others > 0)
                    {
                        feature.AddOrUpdateWorkForTeam(alsoWorks, 0, others);
                    }

                    foreach (var holder in holders)
                    {
                        feature.IsHeldBy(holder);
                    }

                    context.Features.Add(feature);
                }
            });
        }

        private async Task GivenInesMayReadTheLeafUnitAndOneHolder(UnitId leafUnit)
        {
            await GivenInesMayRead(leafUnit);
            await GivenInesMayRead(new UnitId(LevelId.FromNumber(2), OpenHolder));
        }

        private static string RangeQuestion(UnitId unit, DateOnly from, DateOnly to)
            => $"{{ {UnitField(unit, RangeField(from, to, $"{SizeFields} {SizeAgainstEstimateFields} {EstimateAgainstCycleTimeFields}"))} }}";

        private static string SampleRangeQuestion(UnitId unit)
            => $"{{ {UnitField(unit, RangeField(FirstDay, LastDay, $"{SizeFields} {SizeAgainstEstimateFields} {EstimateAgainstCycleTimeFields} cycleTimes {{ items {{ {ClosedItemFields} }} }}"))} }}";

        private static string SampleDayQuestion(UnitId unit)
            => $"{{ {UnitField(unit, $"flowMetricsOn(day: \"{PastDay:yyyy-MM-dd}\") {{ itemsInProgress {{ {ItemInProgressFields} }} }}")} }}";

        private static string UnitField(UnitId unit, string asked) => $"unit(level: {unit.Level.ToNumber()}, number: {unit.Number}) {{ {asked} }}";

        private static string RangeField(DateOnly from, DateOnly to, string asked) => $"flowMetrics(from: \"{from:yyyy-MM-dd}\", to: \"{to:yyyy-MM-dd}\") {{ {asked} }}";

        private static string Short(string answer) => answer.Length > 400 ? $"{answer[..400]}..." : answer;

        private static int Length(JsonNode? list)
        {
            Assert.That(list, Is.InstanceOf<JsonArray>(), "WHAT: a list was answered as null or is missing. WHY: null means the level lacks the metric. HOW: answer an empty list.");
            return list!.AsArray().Count;
        }

        private static DateTime At(int dayOfSeptember) => new(2026, 9, dayOfSeptember, 9, 0, 0, DateTimeKind.Utc);

        private static DateOnly Day(string day) => DateOnly.ParseExact(day, "yyyy-MM-dd", CultureInfo.InvariantCulture);

        private static JsonNode Answered(string answer, string entry)
        {
            var found = JsonNode.Parse(answer)?["data"]?["unit"]?[entry];
            Assert.That(found, Is.Not.Null, $"WHAT: sizes and estimates of a unit the caller may read were answered {Short(answer)}. WHY: its readers see how big the Features are. HOW: answer featureSizes, sizeAgainstEstimate and estimateAgainstCycleTime of the range.");
            return found!.DeepClone();
        }

        private static string SamplePath()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory is not null && !Directory.Exists(Path.Combine(directory.FullName, "Lighthouse.Frontend")))
            {
                directory = directory.Parent;
            }

            Assert.That(directory, Is.Not.Null, "The repository was not found above the test assembly.");
            return Path.Combine(directory!.FullName, "Lighthouse.Frontend", "src", "modules", "flow-metrics", "samples", "size-and-estimates-answers.json");
        }

        private async Task<JsonObject> WhatRestSays(UnitId unit, DateOnly from, DateOnly to, Func<FeatureDto, bool>? open = null)
        {
            using var scope = TheHarness.NewScope();
            var openToReader = OpenToTheReader.EveryUnitOf(scope.ServiceProvider);
            var sizes = ActivatorUtilities.CreateInstance<FeatureSizeReader>(scope.ServiceProvider, openToReader);
            var context = new ControllerContext { HttpContext = new DefaultHttpContext() };
            var (number, start, end) = (unit.Number, from.ToDateTime(TimeOnly.MinValue), to.ToDateTime(TimeOnly.MinValue));

            if (unit.Level.IsUpper)
            {
                var upper = ActivatorUtilities.CreateInstance<PortfolioMetricsController>(scope.ServiceProvider, openToReader, sizes);
                upper.ControllerContext = context;
                var features = Shown(await upper.GetAllFeaturesForSizeChart(number, start, end)).ToList();
                return Answers(
                    features,
                    0,
                    Shown(upper.GetSizePercentiles(number, start, end)),
                    Shown(upper.GetFeatureSizePercentilesInfo(number, start, end)),
                    Against(Shown(upper.GetFeatureSizeEstimationData(number, start, end))),
                    Shown(upper.GetEstimationVsCycleTimeData(number, start, end)),
                    [.. Shown(await upper.GetCycleTimeData(number, start, end))]);
            }

            var sizeController = ActivatorUtilities.CreateInstance<TeamFeatureSizeMetricsController>(scope.ServiceProvider, sizes);
            sizeController.ControllerContext = context;
            var leaf = ActivatorUtilities.CreateInstance<TeamMetricsController>(scope.ServiceProvider, openToReader);
            leaf.ControllerContext = context;
            var listed = Shown(await sizeController.GetAllFeaturesForSizeChart(number, start, end));
            var kept = listed.Items.Where(open ?? (_ => true)).ToList();
            return Answers(
                kept,
                listed.HiddenCount + listed.Items.Count - kept.Count,
                Shown(sizeController.GetSizePercentiles(number, start, end)),
                Shown(sizeController.GetFeatureSizePercentilesInfo(number, start, end)),
                null,
                Shown(leaf.GetEstimationVsCycleTimeData(number, start, end)),
                [.. Shown(leaf.GetCycleTimeDataForTeam(number, start, end))]);
        }

        private static T Shown<T>(ActionResult<T> response) => (T)((ObjectResult)response.Result!).Value!;

        private static JsonObject Answers(
            List<FeatureDto> features,
            int hidden,
            IEnumerable<PercentileValue> percentiles,
            FeatureSizePercentilesInfoDto comparison,
            JsonObject? againstSize,
            EstimationVsCycleTimeResponse againstCycleTime,
            List<WorkItemDto> closed)
        {
            var named = againstCycleTime.DataPoints.SelectMany(point => point.WorkItemIds).ToHashSet();
            return new JsonObject
            {
                ["featureSizes"] = new JsonObject
                {
                    ["items"] = new JsonArray([.. features.Select(Row)]),
                    ["hiddenCount"] = hidden,
                    ["percentiles"] = new JsonArray([.. percentiles.Select(entry => Percentile(entry.Percentile, entry.Value))]),
                    ["comparison"] = new JsonObject
                    {
                        ["percentiles"] = new JsonArray([.. comparison.Percentiles.Select(entry => Percentile(entry.Percentile, entry.Value))]),
                        ["comparison"] = Comparison(comparison.Comparison),
                    },
                },
                ["sizeAgainstEstimate"] = againstSize,
                ["estimateAgainstCycleTime"] = new JsonObject
                {
                    ["status"] = Status(againstCycleTime.Status),
                    ["diagnostics"] = new JsonObject
                    {
                        ["totalCount"] = againstCycleTime.Diagnostics.TotalCount,
                        ["mappedCount"] = againstCycleTime.Diagnostics.MappedCount,
                        ["unmappedCount"] = againstCycleTime.Diagnostics.UnmappedCount,
                        ["invalidCount"] = againstCycleTime.Diagnostics.InvalidCount,
                    },
                    ["estimationUnit"] = againstCycleTime.EstimationUnit,
                    ["useNonNumericEstimation"] = againstCycleTime.UseNonNumericEstimation,
                    ["categoryValues"] = Texts(againstCycleTime.CategoryValues),
                    ["dataPoints"] = new JsonArray([.. againstCycleTime.DataPoints.Select(point => new JsonObject
                    {
                        ["workItemIds"] = new JsonArray([.. point.WorkItemIds.Select(id => JsonValue.Create(id))]),
                        ["estimationNumericValue"] = point.EstimationNumericValue,
                        ["estimationDisplayValue"] = point.EstimationDisplayValue,
                        ["cycleTime"] = point.CycleTime,
                    })]),
                    ["items"] = new JsonArray([.. closed.Where(item => named.Contains(item.Id)).Select(Row)]),
                },
            };
        }

        private static JsonObject Against(FeatureSizeEstimationResponse estimation) => new()
        {
            ["status"] = Status(estimation.Status),
            ["estimationUnit"] = estimation.EstimationUnit,
            ["useNonNumericEstimation"] = estimation.UseNonNumericEstimation,
            ["categoryValues"] = Texts(estimation.CategoryValues),
            ["featureEstimations"] = new JsonArray([.. estimation.FeatureEstimations.Select(entry => new JsonObject
            {
                ["featureId"] = entry.FeatureId,
                ["estimationNumericValue"] = entry.EstimationNumericValue,
                ["estimationDisplayValue"] = entry.EstimationDisplayValue,
            })]),
        };

        private static string Status(EstimationVsCycleTimeStatus status) => status switch
        {
            EstimationVsCycleTimeStatus.NotConfigured => "NOT_CONFIGURED",
            EstimationVsCycleTimeStatus.NoData => "NO_DATA",
            _ => "READY",
        };

        private static JsonArray Texts(IEnumerable<string> values) => new([.. values.Select(value => JsonValue.Create(value))]);

        private static JsonObject Percentile(int percentile, int value) => new() { ["percentile"] = percentile, ["value"] = value };

        private static JsonObject Comparison(InfoWidgetComparisonDto comparison) => new()
        {
            ["direction"] = comparison.Direction.ToUpperInvariant(),
            ["metricLabel"] = comparison.MetricLabel,
            ["currentLabel"] = comparison.CurrentLabel,
            ["currentValue"] = comparison.CurrentValue,
            ["previousLabel"] = comparison.PreviousLabel,
            ["previousValue"] = comparison.PreviousValue,
            ["percentageDelta"] = comparison.PercentageDelta,
            ["detailRows"] = comparison.DetailRows is { } rows
                ? new JsonArray([.. rows.Select(row => new JsonObject { ["label"] = row.Label, ["currentValue"] = row.CurrentValue, ["previousValue"] = row.PreviousValue })])
                : null,
        };

        private static JsonObject Row(WorkItemDto item) => new()
        {
            ["id"] = item.Id,
            ["referenceId"] = item.ReferenceId,
            ["name"] = item.Name,
            ["type"] = item.Type,
            ["state"] = item.State,
            ["stateCategory"] = item.StateCategory.ToString().ToUpperInvariant(),
            ["url"] = item.Url,
            ["parentReferenceId"] = item.ParentWorkItemReference,
            ["isFeature"] = item is FeatureDto,
            ["isBlocked"] = item.IsBlocked,
            ["startedDate"] = Instant(item.StartedDate),
            ["closedDate"] = Instant(item.ClosedDate),
            ["currentStateEnteredAt"] = Instant(item.CurrentStateEnteredAt),
            ["startedDay"] = DayText(item.StartedDay),
            ["closedDay"] = DayText(item.ClosedDay),
            ["currentStateEnteredDay"] = DayText(item.CurrentStateEnteredDay),
            ["cycleTime"] = item.CycleTime,
            ["workItemAge"] = item.WorkItemAge,
            ["estimate"] = item.Estimate is { } estimate ? new JsonObject { ["value"] = estimate.Value, ["displayValue"] = estimate.DisplayValue, ["unit"] = estimate.Unit } : null,
            ["size"] = (item as FeatureDto)?.Size,
            ["owningUnitName"] = (item as FeatureDto)?.OwningTeam,
            ["forecasts"] = item is FeatureDto feature ? Forecasts(feature) : null,
        };

        private static JsonObject Forecasts(FeatureDto feature) => new()
        {
            ["dates"] = new JsonArray([.. feature.Forecasts.Select(date => new JsonObject
            {
                ["percentile"] = date.Probability,
                ["expectedDate"] = date.ExpectedDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                ["beyondHorizon"] = date.BeyondHorizon,
                ["horizonYears"] = date.HorizonYears,
                ["filterApplied"] = date.FilterApplied,
                ["excludedSummary"] = date.ExcludedSummary,
            })]),
            ["unitsWithoutForecast"] = Texts(feature.TeamsWithoutForecast),
            ["outlookReasons"] = new JsonArray([.. feature.OutlookReasons.Select(reason => new JsonObject
            {
                ["kind"] = reason.Kind switch { "TeamHasNoForecast" => "UNIT_HAS_NO_FORECAST", "ItemHasNoWorkItems" => "ITEM_HAS_NO_WORK_ITEMS", _ => "ITEM_HAS_NO_CHILDREN" },
                ["count"] = reason.Count,
                ["names"] = Texts(reason.Names),
                ["level"] = reason.Level,
            })]),
        };

        private static string? DayText(DateOnly? day) => day?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        private static string? Instant(DateTime? moment)
            => moment is { } known ? DateTime.SpecifyKind(known, DateTimeKind.Utc).ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture) : null;
    }
}
