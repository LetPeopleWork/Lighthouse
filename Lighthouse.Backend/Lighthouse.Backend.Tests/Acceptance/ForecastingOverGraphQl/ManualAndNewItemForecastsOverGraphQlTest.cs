using System.Globalization;
using System.Security.Claims;
using System.Text.Json.Nodes;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.WorkItemRules;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Domain;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Tests.Acceptance.FlowMetricsOverGraphQl;
using Lighthouse.Backend.Tests.TestDoubles;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.ForecastingOverGraphQl
{
    /// <summary>
    /// A client asks a unit when a number of items will be done, how many will be done by a day, and how many new ones will
    /// be added by a day. Today is Friday 2 Oct 2026 in Zurich. The draws are fixed, so every figure can be written out:
    /// they are the figures REST answered for the same questions before it shared its calculation with GraphQL.
    /// </summary>
    public class ManualAndNewItemForecastsOverGraphQlTest : FlowMetricsAtThePortTest
    {
        private const int LeafUnitNumber = 7;

        private const int UpperUnitNumber = 12;

        private const int HighestUnitNumber = 15;

        private const int NotStored = 999;

        private const string ManualFields =
            "{ dates { percentile expectedDate beyondHorizon horizonYears filterApplied excludedSummary } itemCounts { percentile count } likelihood filterApplied excludedSummary hasSufficientData }";

        private const string NewItemFields = "{ itemCounts { percentile count } }";

        private const string DoneInTwoWeeks = $"manualForecast(targetDate: \"2026-10-16\") {ManualFields}";

        private const string NewStories =
            $"newItemForecast(historyFrom: \"2026-09-10\", historyTo: \"2026-09-30\", targetDate: \"2026-10-23\", itemTypes: [\"User Story\"]) {NewItemFields}";

        private const string NewStoriesFromAHistoryThatEndsBeforeItStarts =
            $"newItemForecast(historyFrom: \"2026-09-30\", historyTo: \"2026-09-10\", targetDate: \"2026-10-23\", itemTypes: [\"User Story\"]) {NewItemFields}";

        private RunsCounted draws = new();

        [TestCase("remainingItems: 12", 12, null, null, "days [50: 2026-10-24, 70: 2026-10-29, 85: 2026-11-04, 95: 2026-11-12] counts [] likelihood none filter true (Excluded 3 work items via team forecast filter) enough data true")]
        [TestCase("targetDate: \"2026-10-16\"", null, "2026-10-16", null, "days [] counts [50: 7, 70: 5, 85: 3, 95: 1] likelihood none filter true (Excluded 3 work items via team forecast filter) enough data true")]
        [TestCase("remainingItems: 12, targetDate: \"2026-10-16\", filter: AS_CONFIGURED", 12, "2026-10-16", null, "days [50: 2026-10-24, 70: 2026-10-29, 85: 2026-11-04, 95: 2026-11-12] counts [50: 7, 70: 5, 85: 3, 95: 1] likelihood 18.1 filter true (Excluded 3 work items via team forecast filter) enough data true")]
        [TestCase("remainingItems: 12, targetDate: \"2026-10-16\", filter: ON", 12, "2026-10-16", true, "days [50: 2026-10-24, 70: 2026-10-29, 85: 2026-11-04, 95: 2026-11-12] counts [50: 7, 70: 5, 85: 3, 95: 1] likelihood 18.1 filter true (Excluded 3 work items via team forecast filter) enough data true")]
        [TestCase("remainingItems: 12, targetDate: \"2026-10-16\", filter: OFF", 12, "2026-10-16", false, "days [50: 2026-10-21, 70: 2026-10-25, 85: 2026-10-30, 95: 2026-11-07] counts [50: 8, 70: 6, 85: 3, 95: 1] likelihood 26.2 filter false () enough data true")]
        [TestCase("remainingItems: 12, targetDate: \"2026-10-02\"", 12, "2026-10-02", null, "days [50: 2026-10-24, 70: 2026-10-29, 85: 2026-11-04, 95: 2026-11-12] counts [] likelihood none filter true (Excluded 3 work items via team forecast filter) enough data true")]
        [TestCase("remainingItems: 0, targetDate: \"2026-10-16\"", 0, "2026-10-16", null, "days [] counts [50: 7, 70: 5, 85: 3, 95: 1] likelihood none filter true (Excluded 3 work items via team forecast filter) enough data true")]
        public async Task A_manual_forecast_gives_the_figures_REST_gave(string asked, int? remainingItems, string? targetDate, bool? applyFilter, string figures)
        {
            await GivenForecastsCanBeAsked();
            var unit = await GivenALeafUnitWithAnUnevenHistory();

            var answer = await WhenAsked(Alex, Question(unit, $"manualForecast({asked}) {ManualFields}"));

            await ThenTheManualForecastIs(figures, answer, unit, remainingItems, targetDate, applyFilter);
        }

        [TestCase(2, "days [50: 2026-11-11, 70: 2026-11-24, 85: 2026-12-12, 95: 2027-01-03] counts [50: 1, 70: 0, 85: 0, 95: 0] likelihood 4.8 filter true (Excluded 0 work items via team forecast filter) enough data false")]
        [TestCase(0, "days [50: 2026-10-02, 70: 2026-10-02, 85: 2026-10-02, 95: 2026-10-02] counts [50: 0, 70: 0, 85: 0, 95: 0] likelihood none filter true (Excluded 0 work items via team forecast filter) enough data false")]
        public async Task A_manual_forecast_from_too_little_data_says_so(int daysWithFinishedItems, string figures)
        {
            await GivenForecastsCanBeAsked();
            var unit = await GivenALeafUnitThatFinishedOneItemOnEachOf(daysWithFinishedItems);

            var answer = await WhenAsked(Alex, Question(unit, $"manualForecast(remainingItems: 3, targetDate: \"2026-10-16\") {ManualFields}"));

            await ThenTheManualForecastIs(figures, answer, unit, 3, "2026-10-16", null);
        }

        [TestCase("2026-09-10", "2026-09-30", "User Story", "2026-09-10T00:00", "2026-09-30T00:00", "95: 32, 85: 27, 70: 23, 50: 19")]
        [TestCase("2026-09-10", "2026-09-30", "User Story,Bug", "2026-09-10T00:00", "2026-09-30T00:00", "95: 37, 85: 32, 70: 27, 50: 22")]
        [TestCase("2026-09-10", "2026-09-30", "User Story", "2026-09-10T01:00", "2026-09-30T23:00", "95: 32, 85: 27, 70: 23, 50: 19")]
        [TestCase("2026-09-10", "2026-09-29", "User Story", "2026-09-10T23:00", "2026-09-30T01:00", "95: 28, 85: 23, 70: 19, 50: 16")]
        [TestCase("2026-09-14", "2026-09-14", "User Story", "2026-09-14T12:00", "2026-09-13T13:00", "95: 21, 85: 21, 70: 21, 50: 21")]
        public async Task A_new_item_forecast_counts_the_days_and_gives_the_figures_REST_gave(string from, string to, string types, string restStart, string restEnd, string figures)
        {
            await GivenForecastsCanBeAsked();
            var unit = await GivenALeafUnitWithAnUnevenHistory();
            var itemTypes = types.Split(',');

            var answer = await WhenAsked(Alex, Question(unit, $"newItemForecast(historyFrom: \"{from}\", historyTo: \"{to}\", targetDate: \"2026-10-23\", itemTypes: [{string.Join(", ", itemTypes.Select(type => $"\"{type}\""))}]) {NewItemFields}"));

            var rest = CountsOf(WhatRestSaysOfNewItems(unit, Moment(restStart), Moment(restEnd), Moment("2026-10-23T14:35"), itemTypes));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(Counts(rest), Is.EqualTo(figures), "WHAT: REST answers other figures than before. WHY: scripts read this address until it is gone, and it counts whole days between two points in time. HOW: hand the calculation the day of the start and as many days as REST counted.");
                Assert.That(CodesIn(answer), Is.Empty, $"WHAT: a question a reader may ask was answered {Short(answer)}. WHY: the forecast of new items is asked over GraphQL. HOW: answer newItemForecast on a leaf unit.");
                Assert.That(Counts(Field(answer, "newItemForecast")?["itemCounts"]), Is.EqualTo(figures), "WHAT: the figures are not the ones REST gave for these days. WHY: the same question must have the same answer, both days of the history included, and '85 %' means so many or fewer. HOW: count both days, turn the percentiles round and list them from high to low.");
            }
        }

        [TestCase(2)]
        [TestCase(3)]
        public async Task An_upper_unit_has_neither_forecast(int level)
        {
            await GivenForecastsCanBeAsked();
            var unit = await GivenAUnit(level, UpperUnitNumber);

            var answer = await WhenAsked(Alex, Question(unit, $"{DoneInTwoWeeks} {NewStoriesFromAHistoryThatEndsBeforeItStarts}"));

            Assert.That(answer, Is.EqualTo("""{"data":{"unit":{"manualForecast":null,"newItemForecast":null}}}"""), "WHAT: an upper unit is not answered null for both forecasts. WHY: it finishes no items of its own, an empty forecast would read as nothing to expect, and what the level lacks counts before what is wrong with the days. HOW: answer null without an error.");
        }

        [TestCase("manualForecast", DoneInTwoWeeks)]
        [TestCase("newItemForecast", NewStories)]
        public async Task Somebody_without_the_right_learns_neither_a_figure_nor_whether_the_unit_exists(string field, string asked)
        {
            await GivenForecastsCanBeAsked();
            var unit = await GivenALeafUnitWithAnUnevenHistory();

            var stored = await WhenAsked(Ines, Question(unit, asked));
            var missing = await WhenAsked(Ines, Question(UnitId.ForTeam(NotStored), asked));
            var runsWhileRefused = draws.Runs;
            await GivenInesMayRead(unit);
            var withTheRight = await WhenAsked(Ines, Question(unit, asked));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(CodesIn(stored), Is.EqualTo("not-allowed"), $"WHAT: Ines asked a unit she may not read and was answered {Short(stored)}. WHY: its forecasts are for its readers only. HOW: guard {field} with the read right.");
                Assert.That(stored, Does.Not.Contain("percentile"), "WHAT: the refusal carries figures. WHY: they are what is refused. HOW: calculate nothing for her.");
                Assert.That(runsWhileRefused, Is.Zero, "WHAT: a refused question ran a simulation. WHY: somebody without the right could keep the server busy. HOW: check the right before the calculation starts.");
                Assert.That(missing, Is.EqualTo(stored), "WHAT: the refusal changes with whether the unit exists. WHY: a stranger could find out which units exist. HOW: check the right before the unit is looked for.");
                Assert.That(Field(withTheRight, field)?["itemCounts"]?.AsArray().Count, Is.EqualTo(4), $"WHAT: with the read right Ines was answered {Short(withTheRight)}. WHY: reading is enough to forecast. HOW: ask for no more than the read right.");
            }
        }

        [TestCase(1, NotStored, DoneInTwoWeeks)]
        [TestCase(1, NotStored, NewStories)]
        [TestCase(2, NotStored, DoneInTwoWeeks)]
        [TestCase(2, NotStored, NewStories)]
        [TestCase(3, NotStored, DoneInTwoWeeks)]
        [TestCase(3, NotStored, NewStories)]
        [TestCase(2, LeafUnitNumber, DoneInTwoWeeks)]
        [TestCase(2, LeafUnitNumber, NewStories)]
        public async Task A_unit_that_does_not_exist_on_its_level_is_not_found(int level, int number, string asked)
        {
            await GivenForecastsCanBeAsked();
            await GivenALeafUnitWithAnUnevenHistory();
            await GivenAUnit(2, UpperUnitNumber);
            await GivenAUnit(3, HighestUnitNumber);

            var answer = await WhenAsked(Alex, Question(level, number, asked));

            Assert.That(CodesIn(answer), Is.EqualTo("not-found"), $"WHAT: unit {number} of level {level}, which that level does not have, was answered {Short(answer)}. WHY: null would read as a level without the forecast. HOW: look the unit up on its level before asking whether the level has a forecast.");
        }

        [Test]
        public async Task A_history_that_ends_before_it_starts_is_refused()
        {
            await GivenForecastsCanBeAsked();
            var unit = await GivenALeafUnitWithAnUnevenHistory();

            var answer = await WhenAsked(Alex, Question(unit, NewStoriesFromAHistoryThatEndsBeforeItStarts));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(CodesIn(answer), Is.EqualTo("invalid-request"), $"WHAT: a history from 30 Sep to 10 Sep was answered {Short(answer)}. WHY: zeros would read as no new items, and it is a wrong question, not a failure of the server. HOW: refuse it with the code invalid-request.");
                Assert.That(draws.Runs, Is.Zero, "WHAT: a wrong question ran a simulation. WHY: there is nothing to forecast from. HOW: look at the days before the calculation starts.");
            }
        }

        [Test]
        public async Task One_request_may_ask_both_forecasts_twice_but_no_fifth()
        {
            await GivenForecastsCanBeAsked();
            var unit = await GivenALeafUnitWithAnUnevenHistory();
            const string four = $"{DoneInTwoWeeks} {NewStories} third: {DoneInTwoWeeks} fourth: {NewStories}";

            var answered = await WhenAsked(Alex, Question(unit, four));
            var runsOfFour = draws.Runs;
            var refused = await WhenAsked(Alex, Question(unit, $"{four} fifth: {DoneInTwoWeeks}"));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(CodesIn(answered), Is.Empty, $"WHAT: four forecasts in one request were answered {Short(answered)}. WHY: a page may ask for all it shows at once. HOW: give a forecast a cost of which four fit into one request.");
                Assert.That(FiguresPerForecast(answered), Is.EqualTo("4, 4, 4, 4"), "WHAT: not every forecast of the request holds its four figures. WHY: each one was asked for. HOW: answer each on its own.");
                Assert.That(runsOfFour, Is.EqualTo(4), "WHAT: four forecasts did not take four simulations. WHY: a simulation that is not seen here could not be missed in the refused request either. HOW: run each forecast once.");
                Assert.That(CodesIn(refused), Is.Not.Empty, "WHAT: five forecasts in one request were answered. WHY: each runs a simulation, so one request could keep the server busy. HOW: give a forecast a cost of which five do not fit.");
                Assert.That(draws.Runs, Is.EqualTo(runsOfFour), "WHAT: the refused request ran a simulation. WHY: the refusal is there to spare the server that work. HOW: refuse by the cost, before anything runs.");
            }
        }

        // --- Given ---

        private async Task GivenForecastsCanBeAsked()
        {
            draws = new RunsCounted();
            await GivenAccessRulesAreOnAndMetricsCanBeAsked(services =>
            {
                services.AddSingleton<IDrawStreamFactory>(draws);
                services.AddSingleton(new ForecastSimulationLimits(1_000, ForecastHorizon.Days));
                services.AddSingleton(Mock.Of<IForecastInputFingerprintStore>());
                services.AddSingleton(Mock.Of<IForecastUpdater>());
                services.AddSingleton<IWhatTheForecastWaitsFor, NothingWaitsForAnything>();
            });
            await GivenABlackoutDay();
            await Seed(context => context.BlackoutPeriods.Add(new BlackoutPeriod(new DateOnly(2026, 10, 8), new DateOnly(2026, 10, 9), "Two days away together")));
        }

        /// <summary>
        /// The last 30 days count. Items were finished unevenly, most of them on the blackout day 26 Sep, and three were
        /// Bugs, which the forecast filter leaves out. New items came in unevenly too: many of them the day before the
        /// history that is asked about and the day after it, and some of a type nobody asks for.
        /// </summary>
        private Task<UnitId> GivenALeafUnitWithAnUnevenHistory()
            => GivenALeafUnitWith(
            [
                .. Finished(4, "User Story", 3), .. Finished(8, "User Story", 1), .. Finished(8, "Bug", 2), .. Finished(11, "User Story", 5),
                .. Finished(15, "User Story", 1), .. Finished(17, "User Story", 2), .. Finished(17, "Bug", 1), .. Finished(22, "User Story", 4),
                .. Finished(26, "User Story", 9), .. Finished(29, "User Story", 2),
                .. Added(9, "User Story", 8), .. Added(10, "User Story", 2), .. Added(14, "User Story", 1), .. Added(14, "Bug", 3), .. Added(16, "Task", 5),
                .. Added(18, "User Story", 3), .. Added(21, "User Story", 1), .. Added(21, "Bug", 1), .. Added(26, "User Story", 6), .. Added(28, "User Story", 2),
                .. Added(30, "User Story", 4), .. Added(31, "User Story", 8),
            ]);

        private Task<UnitId> GivenALeafUnitThatFinishedOneItemOnEachOf(int days)
            => GivenALeafUnitWith([.. Enumerable.Range(0, days).SelectMany(day => Finished(15 + (day * 7), "User Story", 1))]);

        private async Task<UnitId> GivenALeafUnitWith(IReadOnlyList<WorkItemBase> items)
        {
            var unit = await GivenAUnit(1, LeafUnitNumber);
            await Seed(context =>
            {
                var leafUnit = context.Teams.Single(stored => stored.Id == unit.Number);
                leafUnit.ThroughputHistory = 30;
                leafUnit.ForecastFilterRuleSetJson = WorkItemRuleSetJson.Serialize(new WorkItemRuleSet
                {
                    Mode = WorkItemRuleSet.ModeOr,
                    Conditions = [new WorkItemRuleCondition { FieldKey = "workitem.type", Operator = RuleOperators.Contains, Value = "Bug" }],
                });

                foreach (var (item, place) in items.Select((item, place) => (item, place)))
                {
                    item.ReferenceId = $"PAY-{place}";
                    item.Name = $"Step {place} of the work";
                    item.Order = $"{place}";
                    context.WorkItems.Add(new WorkItem(item, leafUnit));
                }
            });

            return unit;
        }

        private static IEnumerable<WorkItemBase> Finished(int daysAfterTheEndOfAugust, string type, int count)
            => Enumerable.Range(0, count).Select(_ => new WorkItemBase
            {
                Type = type,
                State = "Done",
                StateCategory = StateCategories.Done,
                CreatedDate = At(-20),
                StartedDate = At(-10),
                ClosedDate = At(daysAfterTheEndOfAugust),
            });

        private static IEnumerable<WorkItemBase> Added(int daysAfterTheEndOfAugust, string type, int count)
            => Enumerable.Range(0, count).Select(_ => new WorkItemBase
            {
                Type = type,
                State = "To Do",
                StateCategory = StateCategories.ToDo,
                CreatedDate = At(daysAfterTheEndOfAugust),
            });

        private static DateTime At(int daysAfterTheEndOfAugust) => new DateTime(2026, 8, 31, 9, 0, 0, DateTimeKind.Utc).AddDays(daysAfterTheEndOfAugust);

        // --- When ---

        private static string Question(UnitId unit, string asked) => Question(unit.Level.ToNumber(), unit.Number, asked);

        private static string Question(int level, int number, string asked) => $"{{ unit(level: {level}, number: {number}) {{ {asked} }} }}";

        private async Task<JsonObject> WhatRestSays(UnitId unit, int? remainingItems, DateTime? targetDate, bool? applyFilter)
        {
            using var scope = TheHarness.NewScope();
            var input = new ForecastController.ManualForecastInputDto { RemainingItems = remainingItems, TargetDate = targetDate, ApplyFilterOverride = applyFilter };
            var forecast = Shown(await TheController(scope.ServiceProvider, Alex).RunManualForecastAsync(unit.Number, input));

            return new JsonObject
            {
                ["dates"] = new JsonArray([.. forecast.WhenForecasts.Select(date => new JsonObject
                {
                    ["percentile"] = date.Probability,
                    ["expectedDate"] = date.ExpectedDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    ["beyondHorizon"] = date.BeyondHorizon,
                    ["horizonYears"] = date.HorizonYears,
                    ["filterApplied"] = date.FilterApplied,
                    ["excludedSummary"] = date.ExcludedSummary,
                })]),
                ["itemCounts"] = CountsOf(forecast),
                ["likelihood"] = forecast.Likelihood,
                ["filterApplied"] = forecast.FilterApplied,
                ["excludedSummary"] = forecast.ExcludedSummary,
                ["hasSufficientData"] = forecast.HasSufficientData,
            };
        }

        private ManualForecastDto WhatRestSaysOfNewItems(UnitId unit, DateTime start, DateTime end, DateTime targetDate, string[] itemTypes)
        {
            using var scope = TheHarness.NewScope();
            var input = new ForecastController.ItemCreationPredictionInputDto { StartDate = start, EndDate = end, TargetDate = targetDate, WorkItemTypes = itemTypes };
            return Shown(TheController(scope.ServiceProvider, Alex).RunItemCreationPrediction(unit.Number, input));
        }

        private static ForecastController TheController(IServiceProvider services, ClaimsPrincipal reader)
        {
            var controller = ActivatorUtilities.CreateInstance<ForecastController>(services);
            controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = reader, RequestServices = services } };
            return controller;
        }

        private static T Shown<T>(ActionResult<T> response) => (T)((ObjectResult)response.Result!).Value!;

        private static JsonArray CountsOf(ManualForecastDto forecast)
            => new([.. forecast.HowManyForecasts.Select(entry => new JsonObject { ["percentile"] = entry.Probability, ["count"] = entry.Value })]);

        // --- Then ---

        private async Task ThenTheManualForecastIs(string figures, string answer, UnitId unit, int? remainingItems, string? targetDate, bool? applyFilter)
        {
            var found = Field(answer, "manualForecast");
            var rest = await WhatRestSays(unit, remainingItems, targetDate is null ? null : Moment($"{targetDate}T14:35"), applyFilter);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(Figures(rest), Is.EqualTo(figures), "WHAT: REST answers other figures than before. WHY: scripts read this address until it is gone. HOW: calculate as before: working days from today to the picked day, without blackout days.");
                Assert.That(CodesIn(answer), Is.Empty, $"WHAT: a question a reader may ask was answered {Short(answer)}. WHY: the manual forecast is asked over GraphQL. HOW: answer manualForecast on a leaf unit.");
                Assert.That(Figures(found), Is.EqualTo(figures), "WHAT: the figures are not the ones REST gave for this question. WHY: nobody may see another forecast because the page asks another way. HOW: use the calculation REST uses, with the filter choice that was asked for.");
                Assert.That(InOneForm(found), Is.EqualTo(InOneForm(rest)), "WHAT: GraphQL and REST tell different things about the same forecast. WHY: the page also shows the horizon, the filter and whether there was enough data. HOW: fill every field from the one forecast.");
            }
        }

        private static JsonNode? Field(string answer, string field) => JsonNode.Parse(answer)?["data"]?["unit"]?[field];

        private static string FiguresPerForecast(string answer)
            => JsonNode.Parse(answer)?["data"]?["unit"] is JsonObject unit ? string.Join(", ", unit.Select(forecast => forecast.Value?["itemCounts"]?.AsArray().Count)) : "no forecast";

        /// <summary>One line that says what a reader is told: the days, the counts, the likelihood, the filter and the data.</summary>
        private static string Figures(JsonNode? forecast)
        {
            if (forecast is null)
            {
                return "no forecast";
            }

            var dates = string.Join(", ", forecast["dates"]!.AsArray().Select(date => $"{date!["percentile"]}: {date["expectedDate"]}"));
            var likelihood = forecast["likelihood"] is { } known ? double.Parse(known.ToJsonString(), CultureInfo.InvariantCulture).ToString("0.0#", CultureInfo.InvariantCulture) : "none";
            return $"days [{dates}] counts [{Counts(forecast["itemCounts"])}] likelihood {likelihood} filter {forecast["filterApplied"]} ({forecast["excludedSummary"]}) enough data {forecast["hasSufficientData"]}";
        }

        private static string Counts(JsonNode? itemCounts)
            => itemCounts is null ? "no forecast" : string.Join(", ", itemCounts.AsArray().Select(entry => $"{entry!["percentile"]}: {entry["count"]}"));

        private static DateTime Moment(string text)
            => DateTime.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);

        private static string Short(string answer) => answer.Length > 400 ? $"{answer[..400]}..." : answer;

        /// <summary>The real draws from a fixed starting number, counting how many simulations asked for them.</summary>
        private sealed class RunsCounted : IDrawStreamFactory
        {
            private readonly DrawsFromAPinnedStartingNumber fixedDraws = new(7);

            private int runs;

            public int Runs => Volatile.Read(ref runs);

            public IDrawStream ForOneRun()
            {
                Interlocked.Increment(ref runs);
                return fixedDraws.ForOneRun();
            }
        }
    }
}
