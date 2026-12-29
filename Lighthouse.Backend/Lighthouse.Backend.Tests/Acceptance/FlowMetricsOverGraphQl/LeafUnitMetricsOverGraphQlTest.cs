using System.Globalization;
using System.Security.Claims;
using System.Text.Json.Nodes;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Models.WorkItemRules;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Acceptance.FlowMetricsOverGraphQl
{
    /// <summary>
    /// A client asks a unit for what only a leaf unit has: the Features it is working on, the risk of missing its Service
    /// Level Expectation and what a forecast starts from. It learns what the REST addresses of that unit answer. Today is
    /// 30 Sep 2026. The leaf unit works on Features of which two are only in a unit that Ines may not read.
    /// </summary>
    public class LeafUnitMetricsOverGraphQlTest : FlowMetricsAtThePortTest
    {
        private const int LeafUnitNumber = 7;

        private const int UpperUnitNumber = 12;

        private const int OpenHolder = 31;

        private const int HiddenHolder = 32;

        private const int OtherLeafUnit = 908;

        private const int FirstFeature = 500;

        private const int FirstItemUnderAFeature = 600;

        private static readonly string[] WorkedOn = ["EP-1", "EP-2", "EP-3", "EP-404", "LOAN-1", "Unknown"];

        private static readonly bool[] OneWithoutAndOneWithDates = [false, true];

        private const string RowFields =
            "id referenceId name type state stateCategory url parentReferenceId isFeature isBlocked blockedSince startedDate closedDate currentStateEnteredAt startedDay closedDay currentStateEnteredDay cycleTime workItemAge estimate { value displayValue unit } size owningUnitName staleness { isStale reasons { kind days stateName } } " +
            "forecasts { dates { percentile expectedDate beyondHorizon horizonYears filterApplied excludedSummary } unitsWithoutForecast outlookReasons { kind count names level } }";

        private const string InProgressFields = $"featuresInProgress {{ items {{ {RowFields} }} hiddenCount }}";

        private const string ComparisonFields =
            "featuresWorkedOnComparison { count comparison { direction metricLabel currentLabel currentValue previousLabel previousValue percentageDelta detailRows { label currentValue previousValue } } }";

        private const string SleRiskFields = "sleRisk { referenceId risk finishedItemsStillOpenAtThisAge finishedItemsThatWentOnToMiss }";

        private const string CandidateFields = "forecastInputCandidates { currentWipCount backlogCount features { id name remainingWork } }";

        [Test]
        public async Task What_only_a_leaf_unit_has_is_what_REST_answers()
        {
            await GivenMetricsCanBeAsked();
            var unit = await GivenTheLeafUnit(serviceLevelDays: 5);

            var answer = await WhenAsked(Alex, Question(unit));

            var rest = await WhatRestSays(Alex, unit);
            var rows = rest["flowMetricsOn"]!["featuresInProgress"]!["items"]!.AsArray();
            var risks = rest["sleRisk"]!.AsArray();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(rows.Select(row => Text(row!["referenceId"])).Order(StringComparer.Ordinal), Is.EqualTo(WorkedOn), "The unit must really work on stored and unstored Features.");
                Assert.That(rows.Count(row => row!["isBlocked"]!.GetValue<bool>()), Is.EqualTo(1), "One Feature must really be blocked.");
                Assert.That(rows.Where(row => Text(row!["referenceId"]) is "EP-1" or "EP-2").Select(row => row!["forecasts"]!["dates"]!.AsArray().Count > 0).Order(), Is.EqualTo(OneWithoutAndOneWithDates), "One Feature must really have forecast dates and another none.");
                Assert.That(risks.Select(entry => (entry!["risk"]!.GetValue<int>(), entry["finishedItemsStillOpenAtThisAge"]!.GetValue<int>(), entry["finishedItemsThatWentOnToMiss"]?.GetValue<int>())), Does.Contain((50, 4, (int?)2)).And.Contain((100, 2, (int?)null)), "The unit must really have an item inside the target and one past it.");
                Assert.That(CodesIn(answer), Is.Empty, "WHAT: a question a reader may ask was refused. WHY: these are numbers of the unit. HOW: answer all four on a leaf unit.");
                Assert.That(InOneForm(Answered(answer)), Is.EqualTo(InOneForm(rest)), "WHAT: GraphQL and REST answer the Features in progress, the SLE risk or the forecast inputs differently. WHY: the charts move from one to the other and nobody may see another number or item. HOW: answer both from the same calculations and rows.");
            }
        }

        [Test]
        public async Task Features_the_reader_may_not_open_are_left_out_counted_and_not_named()
        {
            await GivenMetricsCanBeAsked();
            var unit = await GivenTheLeafUnit(serviceLevelDays: 5);
            await GivenInesMayReadTheLeafUnitAndOneHolder(unit);

            var answer = await WhenAsked(Ines, Question(unit));

            var found = Answered(answer);
            var rest = await WhatRestSays(Ines, unit);
            var inProgress = found["flowMetricsOn"]!["featuresInProgress"]!;
            using (Assert.EnterMultipleScope())
            {
                Assert.That(CodesIn(answer), Is.Empty);
                Assert.That(InOneForm(found), Is.EqualTo(InOneForm(rest)), "WHAT: a reader with fewer rights is answered other numbers than REST gives her. WHY: nobody may see more or less than before. HOW: ask Access which Features she may open.");
                Assert.That(inProgress["hiddenCount"]!.GetValue<int>(), Is.EqualTo(1), "WHAT: the number of Features left out is wrong. WHY: a shortened list must never pass for the whole. HOW: count what was left out.");
                Assert.That(found["forecastInputCandidates"]!["features"]!.AsArray().Select(feature => feature!["id"]!.GetValue<int>()).Order(), Is.EqualTo(new[] { FirstFeature, FirstFeature + 1, FirstFeature + 2 }), "WHAT: the candidates are not exactly the Features with open work that Ines may open. WHY: Features of other units are not hers to see. HOW: leave the others out.");
                Assert.That(answer, Does.Not.Contain("LOAN-").And.Not.Contain("Loan calculator").And.Not.Contain("Credit check"), "WHAT: the answer names a hidden Feature. WHY: Ines may not open it. HOW: leave it out of every list.");
                Assert.That(answer, Does.Not.Contain($"Checkout 2-{HiddenHolder}").And.Not.Contain($"Checkout 1-{OtherLeafUnit}"), "WHAT: the answer names a unit Ines may not read. WHY: unit names are for their readers. HOW: name only units open to her.");
            }
        }

        [Test]
        public async Task A_unit_that_published_no_target_has_no_item_at_risk()
        {
            await GivenMetricsCanBeAsked();
            var unit = await GivenTheLeafUnit(serviceLevelDays: 0);

            var answer = await WhenAsked(Alex, $"{{ {UnitField(unit, SleRiskFields)} }}");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(CodesIn(answer), Is.Empty);
                Assert.That(JsonNode.Parse(answer)?["data"]?["unit"]?["sleRisk"]?.ToJsonString(), Is.EqualTo("[]"), "WHAT: a unit without a target is not answered an empty list. WHY: it made no promise, and null means the level lacks the metric. HOW: answer [].");
            }
        }

        [Test]
        public async Task A_leaf_unit_with_nothing_in_it_answers_empty_lists_and_zeros()
        {
            await GivenMetricsCanBeAsked();
            var unit = await GivenAUnit(1, LeafUnitNumber);

            var answer = await WhenAsked(Alex, Question(unit));

            var found = Answered(answer);
            var candidates = found["forecastInputCandidates"];
            using (Assert.EnterMultipleScope())
            {
                Assert.That(CodesIn(answer), Is.Empty);
                Assert.That(found["flowMetricsOn"]?["featuresInProgress"]?.ToJsonString(), Is.EqualTo("""{"items":[],"hiddenCount":0}"""), "WHAT: no Feature in progress must read as an empty list. WHY: null means the level lacks the metric. HOW: answer [] and 0.");
                Assert.That(found["flowMetrics"]?["featuresWorkedOnComparison"]?["count"]?.GetValue<int>(), Is.Zero);
                Assert.That(found["sleRisk"]?.ToJsonString(), Is.EqualTo("[]"));
                Assert.That(candidates?.ToJsonString(), Is.EqualTo("""{"currentWipCount":0,"backlogCount":0,"features":[]}"""), "WHAT: a unit with no work must answer zeros and no Feature. WHY: a forecast starts from them. HOW: answer 0, 0 and [].");
            }
        }

        [Test]
        public async Task An_upper_unit_answers_null_for_what_only_a_leaf_unit_has()
        {
            await GivenMetricsCanBeAsked();
            var unit = await GivenAnUpperUnitWithItems(2, UpperUnitNumber);

            var answer = await WhenAsked(Alex, Question(unit));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(CodesIn(answer), Is.Empty, "WHAT: a metric the level lacks was refused. WHY: it is null without an error. HOW: answer null.");
                Assert.That(InOneForm(Answered(answer)), Is.EqualTo(InOneForm(NothingOfALeafUnit())), "WHAT: an upper unit answers something for a metric of leaf units. WHY: an empty list would read as nothing to show. HOW: answer null for each of the four.");
            }
        }

        [Test]
        public async Task Somebody_who_may_only_read_is_answered_the_sample_the_leaf_unit_charts_are_tested_with()
        {
            await GivenMetricsCanBeAsked();
            var leafUnit = await GivenTheLeafUnit(serviceLevelDays: 5);
            var upperUnit = await GivenAnUpperUnitWithItems(2, UpperUnitNumber);
            await GivenInesMayReadTheLeafUnitAndOneHolder(leafUnit);
            await GivenInesMayRead(upperUnit);

            var answered = new JsonObject
            {
                ["leafUnit"] = Answered(await WhenAsked(Ines, Question(leafUnit))),
                ["upperUnit"] = Answered(await WhenAsked(Ines, Question(upperUnit))),
            };

            var sample = JsonNode.Parse(File.ReadAllText(SamplePath()));
            Assert.That(InOneForm(answered), Is.EqualTo(InOneForm(sample)), "WHAT: the answers differ from the sample the frontend's tests read. WHY: those tests prove nothing about an answer the server does not give. HOW: give the names, values and formats of the sample, or change the sample together with the frontend.");
        }

        [TestCase(SleRiskFields)]
        [TestCase(CandidateFields)]
        public async Task Somebody_without_the_right_learns_nothing_the_unit_field_holds(string asked)
        {
            await GivenMetricsCanBeAsked();
            var unit = await GivenTheLeafUnit(serviceLevelDays: 5);

            var answer = await WhenAsked(Ines, $"{{ {UnitField(unit, asked)} }}");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(CodesIn(answer), Is.EqualTo("not-allowed"), $"WHAT: Ines asked a unit she may not read and was answered {Short(answer)}. WHY: its numbers are for its readers only. HOW: guard the field as the ranges are guarded.");
                Assert.That(answer, Does.Not.Contain("PAY-").And.Not.Contain("Loan calculator").And.Not.Contain("currentWipCount\":"));
            }
        }

        [Test]
        public async Task A_unit_that_does_not_exist_has_no_risk_and_no_forecast_input()
        {
            await GivenMetricsCanBeAsked();
            await GivenTheLeafUnit(serviceLevelDays: 5);

            var answer = await WhenAsked(Alex, $"{{ unit(level: 1, number: 999) {{ {SleRiskFields} {CandidateFields} }} }}");

            Assert.That(CodesIn(answer), Is.EqualTo("not-found"), $"WHAT: an unknown unit was answered {Short(answer)}. WHY: empty lists would read as a unit with no work. HOW: keep the fields below the unit.");
        }

        private Task GivenMetricsCanBeAsked()
            => GivenAccessRulesAreOnAndMetricsCanBeAsked(services => services.AddSingleton<ILighthouseClock>(
                new FakeLighthouseClock(new DateTimeOffset(At(30, 10), TimeSpan.Zero), TimeZoneInfo.FindSystemTimeZoneById("Europe/Zurich"))));

        /// <summary>
        /// On 30 Sep the leaf unit has items in progress under EP-1, EP-2, EP-3, LOAN-1, a Feature nobody stored and none
        /// at all, one item started the day before, and one item still to do. EP-1 is blocked and forecast. LOAN-2 has open
        /// work and nothing in progress; EP-5 has no open work.
        /// </summary>
        private async Task<UnitId> GivenTheLeafUnit(int serviceLevelDays)
        {
            var unit = await GivenALeafUnitWithItems(LeafUnitNumber);
            await GivenAUnit(2, OpenHolder);
            await GivenAUnit(2, HiddenHolder);
            await GivenAUnit(1, OtherLeafUnit);
            await Seed(context =>
            {
                var leafUnit = context.Teams.Single(stored => stored.Id == unit.Number);
                leafUnit.ServiceLevelExpectationProbability = 85;
                leafUnit.ServiceLevelExpectationRange = serviceLevelDays;
                var alsoWorks = context.Teams.Single(stored => stored.Id == OtherLeafUnit);
                var open = context.Portfolios.Single(stored => stored.Id == OpenHolder);
                open.BlockedRuleSetJson = WorkItemRuleSetJson.Serialize(new WorkItemRuleSet { Mode = WorkItemRuleSet.ModeOr, Conditions = [new WorkItemRuleCondition { FieldKey = "feature.tags", Operator = RuleOperators.Contains, Value = "blocked" }] });
                var hidden = context.Portfolios.Single(stored => stored.Id == HiddenHolder);

                (string Reference, string Name, int Remaining, int Total, int Others, Portfolio[] Holders)[] features =
                [
                    ("EP-1", "Pay by invoice", 3, 7, 0, [open]),
                    ("EP-2", "Address search", 2, 2, 0, []),
                    ("EP-3", "Shared basket", 5, 6, 1, [open, hidden]),
                    ("LOAN-1", "Loan calculator", 8, 9, 0, [hidden]),
                    ("LOAN-2", "Credit check", 13, 13, 0, [hidden]),
                    ("EP-5", "Gift cards", 0, 4, 0, []),
                ];

                foreach (var ((reference, name, remaining, total, others, holders), place) in features.Select((feature, place) => (feature, place)))
                {
                    var feature = new Feature
                    {
                        Id = FirstFeature + place,
                        ReferenceId = reference,
                        Name = name,
                        Type = "Epic",
                        State = "In Progress",
                        StateCategory = StateCategories.Doing,
                        Url = $"https://tracker.example/{reference}",
                        Order = $"{place}",
                        CreatedDate = At(14, 9),
                        StartedDate = At(16, 9),
                        CurrentStateEnteredAt = At(18, 9),
                        OwningTeam = place == 0 ? "Payments" : string.Empty,
                        Tags = place == 0 ? ["blocked"] : [],
                    };
                    feature.AddOrUpdateWorkForTeam(leafUnit, remaining, total);
                    if (others > 0)
                    {
                        feature.AddOrUpdateWorkForTeam(alsoWorks, others, others);
                    }

                    foreach (var holder in holders)
                    {
                        feature.IsHeldBy(holder);
                    }

                    context.Features.Add(feature);
                }

                (string Parent, DateTime? Started)[] items =
                [
                    ("EP-1", At(25, 7)),
                    ("EP-2", At(25, 7)),
                    ("EP-3", At(25, 7)),
                    ("LOAN-1", At(25, 7)),
                    ("EP-404", At(25, 7)),
                    (string.Empty, At(29, 7)),
                    (string.Empty, null),
                ];

                foreach (var ((parent, started), place) in items.Select((item, place) => (item, place)))
                {
                    var id = FirstItemUnderAFeature + place;
                    var item = new WorkItemBase
                    {
                        Id = id,
                        ReferenceId = $"PAY-{id}",
                        ParentReferenceId = parent,
                        Name = $"Step {place} of the work",
                        Type = "User Story",
                        State = started is null ? "New" : "In Progress",
                        StateCategory = started is null ? StateCategories.ToDo : StateCategories.Doing,
                        Order = $"{id}",
                        CreatedDate = At(20, 9),
                        StartedDate = started,
                        CurrentStateEnteredAt = started,
                    };
                    context.WorkItems.Add(new WorkItem(item, leafUnit) { Id = id, CurrentStateEnteredAt = started });
                }

                context.Set<WhenForecast>().Add(new WhenForecast(new Dictionary<int, int> { [10] = 100 })
                {
                    FeatureId = FirstFeature,
                    TeamId = unit.Number,
                    NumberOfItems = 3,
                    HasSufficientData = true,
                    CreationTime = At(30, 8),
                });
            });

            return unit;
        }

        private async Task GivenInesMayReadTheLeafUnitAndOneHolder(UnitId leafUnit)
        {
            await GivenInesMayRead(leafUnit);
            await GivenInesMayRead(new UnitId(LevelId.FromNumber(2), OpenHolder));
        }

        private static string Question(UnitId unit)
            => $"{{ {UnitField(unit, $"flowMetrics(from: \"{FirstDay:yyyy-MM-dd}\", to: \"{LastDay:yyyy-MM-dd}\") {{ {ComparisonFields} }} flowMetricsOn(day: \"{LastDay:yyyy-MM-dd}\") {{ {InProgressFields} }} {SleRiskFields} {CandidateFields}")} }}";

        private static string UnitField(UnitId unit, string asked) => $"unit(level: {unit.Level.ToNumber()}, number: {unit.Number}) {{ {asked} }}";

        private static JsonNode Answered(string answer)
        {
            var found = JsonNode.Parse(answer)?["data"]?["unit"];
            Assert.That(found, Is.Not.Null, $"WHAT: the Features in progress, SLE risk and forecast inputs of a unit the caller may read were answered {Short(answer)}. WHY: its readers see what it works on. HOW: answer featuresInProgress, featuresWorkedOnComparison, sleRisk and forecastInputCandidates.");
            return found!.DeepClone();
        }

        private static JsonObject NothingOfALeafUnit() => new()
        {
            ["flowMetrics"] = new JsonObject { ["featuresWorkedOnComparison"] = null },
            ["flowMetricsOn"] = new JsonObject { ["featuresInProgress"] = null },
            ["sleRisk"] = null,
            ["forecastInputCandidates"] = null,
        };

        private async Task<JsonObject> WhatRestSays(ClaimsPrincipal reader, UnitId unit)
        {
            using var scope = TheHarness.NewScope();
            var controller = ActivatorUtilities.CreateInstance<TeamMetricsController>(scope.ServiceProvider);
            controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = reader, RequestServices = scope.ServiceProvider } };
            var (number, start, end) = (unit.Number, FirstDay.ToDateTime(TimeOnly.MinValue), LastDay.ToDateTime(TimeOnly.MinValue));

            var inProgress = Shown(await controller.GetFeaturesInProgress(number, end));
            var comparison = Shown(controller.GetFeaturesWorkedOnInfo(number, start, end));
            var risks = Shown(controller.GetSleRiskForTeam(number));
            var candidates = Shown(await controller.GetForecastInputCandidates(number));

            return new JsonObject
            {
                ["flowMetrics"] = new JsonObject { ["featuresWorkedOnComparison"] = new JsonObject { ["count"] = comparison.Count, ["comparison"] = Comparison(comparison.Comparison) } },
                ["flowMetricsOn"] = new JsonObject { ["featuresInProgress"] = new JsonObject { ["items"] = new JsonArray([.. inProgress.Items.Select(Row)]), ["hiddenCount"] = inProgress.HiddenCount } },
                ["sleRisk"] = new JsonArray([.. risks.Select(risk => new JsonObject
                {
                    ["referenceId"] = risk.ReferenceId,
                    ["risk"] = risk.Risk,
                    ["finishedItemsStillOpenAtThisAge"] = risk.FinishedItemsStillOpenAtThisAge,
                    ["finishedItemsThatWentOnToMiss"] = risk.FinishedItemsThatWentOnToMiss,
                })]),
                ["forecastInputCandidates"] = new JsonObject
                {
                    ["currentWipCount"] = candidates.CurrentWipCount,
                    ["backlogCount"] = candidates.BacklogCount,
                    ["features"] = new JsonArray([.. candidates.Features.Select(feature => new JsonObject { ["id"] = feature.Id, ["name"] = feature.Name, ["remainingWork"] = feature.RemainingWork })]),
                },
            };
        }

        private static T Shown<T>(ActionResult<T> response) => (T)((ObjectResult)response.Result!).Value!;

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

        private static JsonObject Row(FeatureDto item) => new()
        {
            ["id"] = item.Id,
            ["referenceId"] = item.ReferenceId,
            ["name"] = item.Name,
            ["type"] = item.Type,
            ["state"] = item.State,
            ["stateCategory"] = item.StateCategory.ToString().ToUpperInvariant(),
            ["url"] = item.Url,
            ["parentReferenceId"] = item.ParentWorkItemReference,
            ["isFeature"] = true,
            ["isBlocked"] = item.IsBlocked,
            ["blockedSince"] = Instant(item.BlockedSince),
            ["startedDate"] = Instant(item.StartedDate),
            ["closedDate"] = Instant(item.ClosedDate),
            ["currentStateEnteredAt"] = Instant(item.CurrentStateEnteredAt),
            ["startedDay"] = DayText(item.StartedDay),
            ["closedDay"] = DayText(item.ClosedDay),
            ["currentStateEnteredDay"] = DayText(item.CurrentStateEnteredDay),
            ["cycleTime"] = item.CycleTime,
            ["workItemAge"] = item.WorkItemAge,
            ["estimate"] = item.Estimate is { } estimate ? new JsonObject { ["value"] = estimate.Value, ["displayValue"] = estimate.DisplayValue, ["unit"] = estimate.Unit } : null,
            ["size"] = item.Size,
            ["owningUnitName"] = item.OwningTeam,
            ["staleness"] = new JsonObject
            {
                ["isStale"] = item.IsStale ?? false,
                ["reasons"] = new JsonArray([.. (item.StaleReasons ?? []).Select(reason => new JsonObject { ["kind"] = reason.Kind.ToString(), ["days"] = reason.Days, ["stateName"] = reason.StateName })]),
            },
            ["forecasts"] = new JsonObject
            {
                ["dates"] = new JsonArray([.. item.Forecasts.Select(date => new JsonObject
                {
                    ["percentile"] = date.Probability,
                    ["expectedDate"] = date.ExpectedDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    ["beyondHorizon"] = date.BeyondHorizon,
                    ["horizonYears"] = date.HorizonYears,
                    ["filterApplied"] = date.FilterApplied,
                    ["excludedSummary"] = date.ExcludedSummary,
                })]),
                ["unitsWithoutForecast"] = new JsonArray([.. item.TeamsWithoutForecast.Select(name => JsonValue.Create(name))]),
                ["outlookReasons"] = new JsonArray([.. item.OutlookReasons.Select(reason => new JsonObject
                {
                    ["kind"] = reason.Kind switch { "TeamHasNoForecast" => "UNIT_HAS_NO_FORECAST", "ItemHasNoWorkItems" => "ITEM_HAS_NO_WORK_ITEMS", _ => "ITEM_HAS_NO_CHILDREN" },
                    ["count"] = reason.Count,
                    ["names"] = new JsonArray([.. reason.Names.Select(name => JsonValue.Create(name))]),
                    ["level"] = reason.Level,
                })]),
            },
        };

        private static string Short(string answer) => answer.Length > 400 ? $"{answer[..400]}..." : answer;

        private static string Text(JsonNode? value) => value!.GetValue<string>();

        private static DateTime At(int dayOfSeptember, int hour) => new(2026, 9, dayOfSeptember, hour, 0, 0, DateTimeKind.Utc);

        private static string? DayText(DateOnly? day) => day?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        private static string? Instant(DateTime? moment)
            => moment is { } known ? DateTime.SpecifyKind(known, DateTimeKind.Utc).ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture) : null;

        private static string SamplePath()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory is not null && !Directory.Exists(Path.Combine(directory.FullName, "Lighthouse.Frontend")))
            {
                directory = directory.Parent;
            }

            Assert.That(directory, Is.Not.Null, "The repository was not found above the test assembly.");
            return Path.Combine(directory!.FullName, "Lighthouse.Frontend", "src", "modules", "flow-metrics", "samples", "leaf-unit-metrics-answers.json");
        }
    }
}
