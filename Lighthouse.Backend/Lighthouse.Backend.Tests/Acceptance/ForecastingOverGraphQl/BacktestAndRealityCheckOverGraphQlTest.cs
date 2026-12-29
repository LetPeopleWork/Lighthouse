using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.WorkItemRules;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Domain;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Tests.Acceptance.FlowMetricsOverGraphQl;
using Lighthouse.Backend.Tests.TestDoubles;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.ForecastingOverGraphQl
{
    /// <summary>
    /// A client asks a unit for a backtest of its forecast and for a reality check of its sampling window. Today is Friday
    /// 2 Oct 2026 in Zurich. The draws are fixed, so every figure can be written out: they are the figures REST answered for
    /// the same questions before it shared its calculation with GraphQL.
    /// </summary>
    public class BacktestAndRealityCheckOverGraphQlTest : FlowMetricsAtThePortTest
    {
        private const int LeafUnitNumber = 7;

        private const int UpperUnitNumber = 12;

        private const int HighestUnitNumber = 15;

        private const int NotStored = 999;

        private const string BacktestFields =
            "{ backtest { startDate endDate historicalStartDate historicalEndDate percentiles { percentile count } actualThroughput filterApplied excludedSummary } refusal { reason } }";

        private const string RealityCheckFields =
            "{ anchorDate standardWindowDays sampledWindowDays sampledHorizonDays confidenceLevels filterApplied excludedSummary minimumActiveDays "
            + "denominator { runsAttempted runsEvaluated levelsPerRun scoresEvaluated } "
            + "soundWindow { soundWindowDays unevaluatedWindowDays determination currentSettingDays currentSettingWasTested currentSettingStanding currentSettingNotTestedReason } "
            + "levelCoverage { confidenceLevel heldCount expectedHeldCount reading } "
            + "scoredPeriods { horizonDays scoredPeriodStart scoredPeriodEnd actualCompleted } "
            + "cells { horizonDays samplingWindowDays scoredPeriodStart scoredPeriodEnd historyWindowStart historyWindowEnd sufficiency { isSufficient reason daysWithCompletedWork } "
            + "forecast { probability value } actualCompleted outcome levelOutcomes { confidenceLevel forecastValue held } } }";

        private const string RealityCheck = $"realityCheck {RealityCheckFields}";

        private const string Backtest =
            $"backtest(input: {{ startDate: \"2026-09-10\", endDate: \"2026-09-30\", historicalStartDate: \"2026-08-01\", historicalEndDate: \"2026-09-09\" }}) {BacktestFields}";

        private const string BacktestOfTooShortAPeriod =
            $"backtest(input: {{ startDate: \"2026-09-10\", endDate: \"2026-09-11\", historicalStartDate: \"2026-08-01\", historicalEndDate: \"2026-09-09\" }}) {BacktestFields}";

        private const string DoneInTwoWeeks = "manualForecast(targetDate: \"2026-10-16\") { itemCounts { percentile count } }";

        private const string NewStories =
            "newItemForecast(historyFrom: \"2026-09-10\", historyTo: \"2026-09-30\", targetDate: \"2026-10-23\", itemTypes: [\"User Story\"]) { itemCounts { percentile count } }";

                private const string TheCheckWithTheFilter =
            "SOME_WINDOWS_SOUND OUTSIDE tested sound [14] of 20/20 [50 NEVER_HELD 0, 70 SOMETIMES_HELD 5, 85 SOMETIMES_HELD 7, 95 SOMETIMES_HELD 10] SUFFICIENT; over,within; finished [5,12,26,69]; "
            + "14/7 6,5,3,2 within | 30/7 6,5,3,2 within | 45/7 7,6,4,3 within | 60/7 9,7,6,4 within | 90/7 10,8,7,5 within | "
            + "14/14 13,11,9,7 within | 30/14 14,12,10,8 within | 45/14 18,16,14,11 within | 60/14 20,18,16,13 over | 90/14 21,19,17,15 over | "
            + "14/28 29,26,23,20 within | 30/28 41,38,35,32 over | 45/28 47,44,40,37 over | 60/28 49,46,43,39 over | 90/28 44,42,38,35 over | "
            + "14/56 102,98,94,90 over | 30/56 102,98,94,90 over | 45/56 100,97,93,88 over | 60/56 90,86,81,77 over | 90/56 76,71,67,62 within; filter true (Excluded 4 work items via team forecast filter)";

        private const string TheCheckWithoutTheFilter =
            "SOME_WINDOWS_SOUND OUTSIDE tested sound [14] of 20/20 [50 NEVER_HELD 0, 70 SOMETIMES_HELD 3, 85 SOMETIMES_HELD 7, 95 SOMETIMES_HELD 9] SUFFICIENT; over,within; finished [5,13,29,75]; "
            + "14/7 7,6,4,3 within | 30/7 7,5,4,3 within | 45/7 8,6,5,4 within | 60/7 9,8,6,5 within | 90/7 10,9,7,6 over | "
            + "14/14 15,13,11,9 within | 30/14 16,14,12,9 within | 45/14 19,17,15,13 within | 60/14 22,19,17,14 over | 90/14 23,20,18,16 over | "
            + "14/28 31,28,25,22 within | 30/28 45,41,38,34 over | 45/28 50,47,43,40 over | 60/28 52,49,46,43 over | 90/28 48,45,42,37 over | "
            + "14/56 105,101,97,92 over | 30/56 107,103,99,94 over | 45/56 106,102,98,94 over | 60/56 95,90,86,81 over | 90/56 82,77,72,67 within; filter false ()";

        private const string TheBacktestWithTheFilter = "counts [50: 29, 70: 26, 85: 24, 95: 20] finished 21 filter true (Excluded 4 work items via team forecast filter)";

        private const string TheBacktestWithoutTheFilter = "counts [50: 31, 70: 28, 85: 25, 95: 22] finished 23 filter false ()";

        private const string WorkDoneInTwoWeeks = "counts [50: 14, 70: 12, 85: 10, 95: 8]";

        private const string NewStoriesToCome = "counts [95: 3, 85: 2, 70: 1, 50: 1]";

        private static readonly JsonSerializerOptions AsTheSchemaSpells = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseUpper) },
        };

        private RunsCounted draws = new();

        private LinesOfTheCheck lines = new();

        [TestCase(null, null, TheBacktestWithTheFilter, TestName = "{m}(the filter choice left out)")]
        [TestCase("AS_CONFIGURED", null, TheBacktestWithTheFilter, TestName = "{m}(as the settings say)")]
        [TestCase("ON", true, TheBacktestWithTheFilter, TestName = "{m}(with the filter)")]
        [TestCase("OFF", false, TheBacktestWithoutTheFilter, TestName = "{m}(without the filter)")]
        public async Task A_backtest_gives_the_same_figures_as_before(string? filter, bool? applyFilter, string figures)
        {
            await GivenForecastsCanBeAsked();
            var unit = await GivenALeafUnit(UnevenWork);
            var chosen = filter is null ? string.Empty : $", filter: {filter}";

            var answer = await WhenAsked(Alex, Question(unit, $"backtest(input: {{ startDate: \"2026-09-10\", endDate: \"2026-09-30\", historicalStartDate: \"2026-08-01\", historicalEndDate: \"2026-09-09\"{chosen} }}) {BacktestFields}"));

            ThenTheBacktestIs(figures, answer, unit, Dates("2026-09-10", "2026-09-30", "2026-08-01", "2026-09-09", applyFilter));
        }

        [Test]
        public async Task A_backtest_from_too_little_data_gives_the_same_figures_as_before()
        {
            await GivenForecastsCanBeAsked();
            var unit = await GivenALeafUnit(WorkFinishedOnTwoDaysOnly);

            var answer = await WhenAsked(Alex, Question(unit, Backtest));

            ThenTheBacktestIs("counts [50: 1, 70: 0, 85: 0, 95: 0] finished 2 filter true (Excluded 4 work items via team forecast filter)", answer, unit, Dates("2026-09-10", "2026-09-30", "2026-08-01", "2026-09-09", null));
        }

        [TestCase("2026-09-18", "2026-10-02", "2026-08-01", "2026-09-17", null, null, TestName = "{m}(A start exactly 14 days ago is accepted)")]
        [TestCase("2026-09-19", "2026-10-03", "2026-08-01", "2026-09-17", "START_TOO_RECENT", "StartDate must be at least 14 days in the past.", TestName = "{m}(A start 13 days ago is refused as too recent)")]
        [TestCase("2026-09-01", "2026-09-15", "2026-08-01", "2026-08-31", null, null, TestName = "{m}(An end 14 days after the start is accepted)")]
        [TestCase("2026-09-01", "2026-09-14", "2026-08-01", "2026-08-31", "PERIOD_TOO_SHORT", "EndDate must be at least 14 days after StartDate.", TestName = "{m}(An end 13 days after the start is refused as too short a period)")]
        [TestCase("2026-09-10", "2026-09-30", "2026-08-01", "2026-09-10", null, null, TestName = "{m}(A history ending on the start day is accepted)")]
        [TestCase("2026-09-10", "2026-09-30", "2026-08-01", "2026-09-11", "HISTORY_ENDS_AFTER_START", "HistoricalEndDate must not be after StartDate.", TestName = "{m}(A history ending the day after the start is refused)")]
        [TestCase("2026-09-10", "2026-09-30", "2026-08-30", "2026-08-31", null, null, TestName = "{m}(A history starting the day before its end is accepted)")]
        [TestCase("2026-09-10", "2026-09-30", "2026-08-31", "2026-08-31", "HISTORY_START_NOT_BEFORE_ITS_END", "HistoricalStartDate must be before HistoricalEndDate.", TestName = "{m}(A history starting on its end day is refused)")]
        [TestCase("2026-09-19", "2026-09-20", "2026-09-22", "2026-09-21", "START_TOO_RECENT", "StartDate must be at least 14 days in the past.", TestName = "{m}(With all four date rules broken the too recent start is named)")]
        [TestCase("2026-09-10", "2026-09-11", "2026-09-22", "2026-09-21", "PERIOD_TOO_SHORT", "EndDate must be at least 14 days after StartDate.", TestName = "{m}(With the other three date rules broken the short period is named)")]
        [TestCase("2026-09-10", "2026-09-30", "2026-09-22", "2026-09-21", "HISTORY_ENDS_AFTER_START", "HistoricalEndDate must not be after StartDate.", TestName = "{m}(A history ending after the start and before it begins is refused for ending after the start)")]
        public async Task A_backtest_names_the_first_date_rule_that_is_broken(string start, string end, string historyStart, string historyEnd, string? reason, string? sentence)
        {
            await GivenForecastsCanBeAsked();
            var unit = await GivenALeafUnit(UnevenWork);

            var answer = await WhenAsked(Alex, Question(unit, $"backtest(input: {{ startDate: \"{start}\", endDate: \"{end}\", historicalStartDate: \"{historyStart}\", historicalEndDate: \"{historyEnd}\" }}) {BacktestFields}"));
            var runs = draws.Runs;

            var said = Field(answer, "backtest");
            using (Assert.EnterMultipleScope())
            {
                Assert.That(WhatRestRefuses(unit, Dates(start, end, historyStart, historyEnd, null)), Is.EqualTo(sentence), "WHAT: REST refuses these dates with another sentence than before, or no longer refuses them. WHY: scripts read this address until it is gone. HOW: map each broken rule to its sentence, in the order of the rules.");
                Assert.That(CodesIn(answer), Is.Empty, $"WHAT: the question was answered {Short(answer)}. WHY: dates that do not fit are an answer a reader can act on, not an error. HOW: answer backtest on a leaf unit with a backtest or a refusal.");
                Assert.That(said?["refusal"]?["reason"]?.GetValue<string>(), Is.EqualTo(reason), $"WHAT: the reason is wrong for {start} to {end} with a history from {historyStart} to {historyEnd}, asked on 2 Oct. WHY: the reader is told what to change. HOW: check the four rules in their order, each accepting a date exactly on its border.");
                Assert.That(said?["backtest"] is null, Is.EqualTo(reason is not null), "WHAT: the answer holds both a backtest and a refusal, or neither. WHY: the page shows one of the two. HOW: fill exactly one.");
                Assert.That(runs > 0, Is.EqualTo(reason is null), "WHAT: a refused question ran a simulation, or an accepted one ran none. WHY: dates are looked at before anything is calculated. HOW: calculate only from dates that passed.");
            }
        }

        [TestCase(null, null, TheCheckWithTheFilter, TestName = "{m}(the filter choice left out)")]
        [TestCase("AS_CONFIGURED", null, TheCheckWithTheFilter, TestName = "{m}(as the settings say)")]
        [TestCase("ON", true, TheCheckWithTheFilter, TestName = "{m}(with the filter)")]
        [TestCase("OFF", false, TheCheckWithoutTheFilter, TestName = "{m}(without the filter)")]
        public async Task A_reality_check_gives_the_same_figures_as_before(string? filter, bool? applyFilter, string figures)
        {
            await GivenForecastsCanBeAsked();
            var unit = await GivenALeafUnit(UnevenWork);
            var chosen = filter is null ? string.Empty : $"(filter: {filter})";

            var answer = await WhenAsked(Alex, Question(unit, $"realityCheck{chosen} {RealityCheckFields}"));

            var rest = WhatRestSaysOfTheCheck(unit, applyFilter);
            var found = Field(answer, "realityCheck");
            using (Assert.EnterMultipleScope())
            {
                Assert.That(Figures(rest), Is.EqualTo(figures), "WHAT: REST answers other figures than before. WHY: scripts read this address until it is gone. HOW: the check reads the same days and the same sampling window wherever it is asked from.");
                Assert.That(CodesIn(answer), Is.Empty, $"WHAT: a question a reader may ask was answered {Short(answer)}. WHY: the reality check is asked over GraphQL. HOW: answer realityCheck on a leaf unit.");
                Assert.That(Figures(found), Is.EqualTo(figures), "WHAT: the figures are not the ones REST gave for this question. WHY: nobody may see another check because the page asks another way. HOW: run the check REST runs, with the filter choice that was asked for.");
                Assert.That(InOneForm(found), Is.EqualTo(InOneForm(rest)), "WHAT: GraphQL and REST tell different things about the same check. WHY: the table shows every check, its days and its reading. HOW: fill every field from the one result.");
            }
        }

        [TestCase("steady", "ALL_WINDOWS_ALIKE INSIDE tested sound [14,30,45,60,90] of 20/20 [50 ALWAYS_HELD 20, 70 ALWAYS_HELD 20, 85 ALWAYS_HELD 20, 95 ALWAYS_HELD 20] SUFFICIENT; under,within", TestName = "{m}(a steady history)")]
        [TestCase("slowing down", "NO_WINDOW_SOUND OUTSIDE tested sound [] of 20/20 [50 SOMETIMES_HELD 1, 70 SOMETIMES_HELD 1, 85 SOMETIMES_HELD 1, 95 SOMETIMES_HELD 1] SUFFICIENT; over,within", TestName = "{m}(a unit that is slowing down)")]
        [TestCase("faster long ago", "SOME_WINDOWS_SOUND INSIDE tested sound [14,30,45] of 20/20 [50 SOMETIMES_HELD 12, 70 SOMETIMES_HELD 12, 85 SOMETIMES_HELD 12, 95 SOMETIMES_HELD 13] SUFFICIENT; over,under,within", TestName = "{m}(a unit that was faster long ago)")]
        [TestCase("two Stories among many Bugs", "SOME_WINDOWS_SOUND INSIDE tested sound [45,60,90] of 3/20 [50 NEVER_HELD 0, 70 NEVER_HELD 0, 85 NEVER_HELD 0, 95 SOMETIMES_HELD 3] SUFFICIENT,TOO_FEW_ACTIVE_DAYS; none,within", TestName = "{m}(two Stories among many Bugs)")]
        [TestCase("fixed dates", "SOME_WINDOWS_SOUND NOT_TESTED USES_FIXED_DATES sound [14] of 16/16 [50 NEVER_HELD 0, 70 SOMETIMES_HELD 5, 85 SOMETIMES_HELD 6, 95 SOMETIMES_HELD 8] SUFFICIENT; over,within", TestName = "{m}(a unit that forecasts from fixed dates)")]
        [TestCase("no window of its own", "SOME_WINDOWS_SOUND NOT_TESTED NOT_A_POSITIVE_LENGTH sound [14] of 16/16 [50 NEVER_HELD 0, 70 SOMETIMES_HELD 5, 85 SOMETIMES_HELD 6, 95 SOMETIMES_HELD 8] SUFFICIENT; over,within", TestName = "{m}(a unit without a window of its own)")]
        [TestCase("no forecast to read", "NOT_ENOUGH_EVIDENCE NOT_DETERMINED tested sound [] of 0/20 [50 NOT_EVALUATED 0, 70 NOT_EVALUATED 0, 85 NOT_EVALUATED 0, 95 NOT_EVALUATED 0] DEGENERATE_FORECAST; none", TestName = "{m}(a history with no forecast to read)")]
        public async Task A_reality_check_gives_the_same_readings_as_before(string history, string reading)
        {
            await GivenForecastsCanBeAsked(history == "no forecast to read" ? services => services.AddScoped<IHowManySimulation, NothingToReadOff>() : null);
            var unit = await GivenTheLeafUnitWhoseHistoryIs(history);

            var answer = await WhenAsked(Alex, Question(unit, RealityCheck));

            var rest = WhatRestSaysOfTheCheck(unit, null);
            var found = Field(answer, "realityCheck");
            using (Assert.EnterMultipleScope())
            {
                Assert.That(Reading(rest), Is.EqualTo(reading), "WHAT: REST reads this history differently than before. WHY: the readings are the point of the check. HOW: move the check without changing how it reads.");
                Assert.That(Reading(found), Is.EqualTo(reading), $"WHAT: the readings are not the ones REST gave; the question was answered {Short(answer)}. WHY: the page words its verdict from them. HOW: give every reading its own word in the schema.");
                Assert.That(InOneForm(found), Is.EqualTo(InOneForm(rest)), "WHAT: GraphQL and REST tell different things about the same check. WHY: a reading that is mapped wrongly shows another verdict. HOW: fill every field from the one result.");
            }
        }

        [TestCase("realityCheck", "none", TestName = "{m}(the filter choice left out)")]
        [TestCase("realityCheck(filter: AS_CONFIGURED)", "none", TestName = "{m}(as the settings say)")]
        [TestCase("realityCheck(filter: ON)", "on", TestName = "{m}(with the filter)")]
        [TestCase("realityCheck(filter: OFF)", "off", TestName = "{m}(without the filter)")]
        public async Task An_operator_finds_each_reality_check_in_the_log_once(string asked, string filterNamed)
        {
            await GivenForecastsCanBeAsked();
            var unit = await GivenALeafUnit(UnevenWork);

            var answer = await WhenAsked(Alex, Question(unit, $"{asked} {{ anchorDate }}"));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(CodesIn(answer), Is.Empty, $"WHAT: the check was answered {Short(answer)}. WHY: the line is about a check that ran. HOW: answer realityCheck on a leaf unit.");
                Assert.That(lines.Written, Is.EqualTo(new[] { $"Reality check run for Team {LeafUnitNumber} (filter override: {filterNamed})" }), "WHAT: the log does not hold exactly this one line. WHY: an operator counts and finds the checks by it, and its words are what they search for. HOW: write the line once for each check, where REST and GraphQL both pass.");
            }
        }

        [TestCase(null, "none", TestName = "{m}(the filter choice left out)")]
        [TestCase(true, "on", TestName = "{m}(with the filter)")]
        [TestCase(false, "off", TestName = "{m}(without the filter)")]
        public async Task A_reality_check_asked_over_the_old_address_is_in_the_log_once(bool? applyFilter, string filterNamed)
        {
            await GivenForecastsCanBeAsked();
            var unit = await GivenALeafUnit(UnevenWork);

            WhatRestSaysOfTheCheck(unit, applyFilter);

            Assert.That(lines.Written, Is.EqualTo(new[] { $"Reality check run for Team {LeafUnitNumber} (filter override: {filterNamed})" }), "WHAT: the log does not hold exactly this one line. WHY: a check asked over REST is found by the same words, once. HOW: take the line out of the controller when the check writes it.");
        }

        [TestCase(2, TestName = "{m}(a unit on level 2)")]
        [TestCase(3, TestName = "{m}(a unit on level 3)")]
        public async Task An_upper_unit_has_neither_a_backtest_nor_a_reality_check(int level)
        {
            await GivenForecastsCanBeAsked();
            var unit = await GivenAUnit(level, UpperUnitNumber);

            var answer = await WhenAsked(Alex, Question(unit, $"{BacktestOfTooShortAPeriod} {RealityCheck}"));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer, Is.EqualTo("""{"data":{"unit":{"backtest":null,"realityCheck":null}}}"""), "WHAT: an upper unit is not answered null for both. WHY: it finishes no items of its own, and what the level lacks counts before what is wrong with the dates. HOW: answer null without an error and without reading the dates.");
                Assert.That(lines.Written, Is.Empty, "WHAT: a check that did not run is in the log. WHY: the line says a check ran. HOW: write it only for a check that runs.");
            }
        }

        [TestCase("backtest", Backtest, TestName = "{m}(a backtest)")]
        [TestCase("backtest", BacktestOfTooShortAPeriod, TestName = "{m}(a backtest over too short a period)")]
        [TestCase("realityCheck", RealityCheck, TestName = "{m}(a reality check)")]
        public async Task Somebody_without_the_right_learns_nothing_of_a_backtest_or_a_check(string field, string asked)
        {
            await GivenForecastsCanBeAsked();
            var unit = await GivenALeafUnit(UnevenWork);

            var stored = await WhenAsked(Ines, Question(unit, asked));
            var missing = await WhenAsked(Ines, Question(UnitId.ForTeam(NotStored), asked));
            var (runsWhileRefused, linesWhileRefused) = (draws.Runs, lines.Written.Count);
            await GivenInesMayRead(unit);
            var withTheRight = await WhenAsked(Ines, Question(unit, asked));
            var alwaysCould = await WhenAsked(Alex, Question(unit, asked));
            var known = asked switch
            {
                Backtest => TheBacktestWithTheFilter,
                BacktestOfTooShortAPeriod => "refused PERIOD_TOO_SHORT",
                _ => TheCheckWithTheFilter,
            };

            using (Assert.EnterMultipleScope())
            {
                Assert.That(CodesIn(stored), Is.EqualTo("not-allowed"), $"WHAT: Ines asked a unit she may not read and was answered {Short(stored)}. WHY: its figures are for its readers only. HOW: guard {field} with the read right, before the unit and the dates are looked at.");
                Assert.That(missing, Is.EqualTo(stored), "WHAT: the refusal changes with whether the unit exists. WHY: a stranger could find out which units exist. HOW: check the right before the unit is looked for.");
                Assert.That(runsWhileRefused, Is.Zero, "WHAT: a refused question ran a simulation. WHY: somebody without the right could keep the server busy. HOW: check the right before the calculation starts.");
                Assert.That(linesWhileRefused, Is.Zero, "WHAT: a refused check is in the log. WHY: no check ran. HOW: write the line only for a check that runs.");
                Assert.That(CodesIn(withTheRight), Is.Empty, $"WHAT: with the read right Ines was answered {Short(withTheRight)}. WHY: reading is enough to ask. HOW: ask for no more than the read right.");
                Assert.That(Content(Field(withTheRight, field)), Is.EqualTo(known), "WHAT: a reader is not told what the unit has to say. WHY: reading is enough to ask, and an empty answer is no answer. HOW: answer the figures, or the reason for refusing the dates.");
                Assert.That(withTheRight, Is.EqualTo(alwaysCould), "WHAT: a reader who was just given the right is answered otherwise than one who always had it. WHY: the right to read is all that counts. HOW: let nothing else about the reader change the answer.");
            }
        }

        [TestCase(1, NotStored, BacktestOfTooShortAPeriod, TestName = "{m}(a backtest over too short a period of a leaf unit that is not stored)")]
        [TestCase(1, NotStored, RealityCheck, TestName = "{m}(a reality check of a leaf unit that is not stored)")]
        [TestCase(2, LeafUnitNumber, Backtest, TestName = "{m}(a backtest on level 2 of a number only level 1 has)")]
        [TestCase(2, LeafUnitNumber, RealityCheck, TestName = "{m}(a reality check on level 2 of a number only level 1 has)")]
        [TestCase(3, NotStored, RealityCheck, TestName = "{m}(a reality check on level 3 of a number it does not have)")]
        public async Task A_backtest_or_a_check_of_a_unit_that_does_not_exist_is_not_found(int level, int number, string asked)
        {
            await GivenForecastsCanBeAsked();
            await GivenALeafUnit(UnevenWork);
            await GivenAUnit(2, UpperUnitNumber);
            await GivenAUnit(3, HighestUnitNumber);

            var answer = await WhenAsked(Alex, Question(level, number, asked));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(CodesIn(answer), Is.EqualTo("not-found"), $"WHAT: unit {number} of level {level}, which that level does not have, was answered {Short(answer)}. WHY: null would read as a level without the forecast, and a refusal of the dates as a unit that is there. HOW: look the unit up on its level before anything else is said.");
                Assert.That(lines.Written, Is.Empty, "WHAT: a check of a missing unit is in the log. WHY: no check ran. HOW: write the line only for a check that runs.");
            }
        }

        [Test]
        public async Task One_request_may_ask_all_four_calculations_but_no_fifth()
        {
            await GivenForecastsCanBeAsked();
            var unit = await GivenALeafUnit(UnevenWork);
            const string four = $"{DoneInTwoWeeks} {NewStories} {Backtest} {RealityCheck}";

            var answered = await WhenAsked(Alex, Question(unit, four));
            var (runsOfFour, linesOfFour) = (draws.Runs, lines.Written.Count);
            var refused = await WhenAsked(Alex, Question(unit, $"{four} fifth: {DoneInTwoWeeks}"));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(CodesIn(answered), Is.Empty, $"WHAT: the four calculations of the tab in one request were answered {Short(answered)}. WHY: a page may ask for all it shows at once. HOW: give each calculation a cost of which four fit into one request.");
                string[] contents = [Content(Field(answered, "manualForecast")), Content(Field(answered, "newItemForecast")), Content(Field(answered, "backtest")), Content(Field(answered, "realityCheck"))];
                string[] known = [WorkDoneInTwoWeeks, NewStoriesToCome, TheBacktestWithTheFilter, TheCheckWithTheFilter];
                Assert.That(contents, Is.EqualTo(known), "WHAT: not all four hold their figures. WHY: each was asked for, and an empty answer is no answer. HOW: answer each on its own, as when it is asked alone.");
                Assert.That(CodesIn(refused), Is.Not.Empty, "WHAT: five calculations in one request were answered. WHY: each runs simulations, so one request could keep the server busy. HOW: give each a cost of which five do not fit.");
                Assert.That((draws.Runs, lines.Written.Count), Is.EqualTo((runsOfFour, linesOfFour)), "WHAT: the refused request ran a simulation or a check. WHY: the refusal is there to spare the server that work. HOW: refuse by the cost, before anything runs.");
            }
        }

        [TearDown]
        public void ForgetTheLines() => lines.Dispose();

        // --- Given ---

        private async Task GivenForecastsCanBeAsked(Action<IServiceCollection>? standIns = null)
        {
            draws = new RunsCounted();
            lines = new LinesOfTheCheck();
            await GivenAccessRulesAreOnAndMetricsCanBeAsked(services =>
            {
                services.AddSingleton<IDrawStreamFactory>(draws);
                services.AddSingleton(new ForecastSimulationLimits(1_000, ForecastHorizon.Days));
                services.AddSingleton(Mock.Of<IForecastInputFingerprintStore>());
                services.AddSingleton(Mock.Of<IForecastUpdater>());
                services.AddSingleton<IWhatTheForecastWaitsFor, NothingWaitsForAnything>();
                services.AddSingleton<ILoggerProvider>(lines);
                standIns?.Invoke(services);
            });
            await GivenABlackoutDay();
            await Seed(context => context.BlackoutPeriods.Add(new BlackoutPeriod(new DateOnly(2026, 8, 14), new DateOnly(2026, 8, 17), "Summer closing")));
        }

        private async Task<UnitId> GivenTheLeafUnitWhoseHistoryIs(string history)
        {
            switch (history)
            {
                case "steady":
                    return await GivenALeafUnit(_ => 1);
                case "slowing down":
                    return await GivenALeafUnit(daysAgo => 1 + (daysAgo / 20));
                case "faster long ago":
                    return await GivenALeafUnit(daysAgo => daysAgo > 75 ? 5 : 1 + (daysAgo % 2));
                case "two Stories among many Bugs":
                    return await GivenALeafUnit(WorkFinishedOnTwoDaysOnly);
                case "fixed dates":
                    return await GivenALeafUnit(UnevenWork, leafUnit =>
                    {
                        leafUnit.UseFixedDatesForThroughput = true;
                        leafUnit.ThroughputHistoryStartDate = new DateTime(2026, 7, 1, 0, 0, 0, DateTimeKind.Utc);
                        leafUnit.ThroughputHistoryEndDate = new DateTime(2026, 8, 31, 0, 0, 0, DateTimeKind.Utc);
                    });
                case "no window of its own":
                    return await GivenALeafUnit(UnevenWork, leafUnit => leafUnit.ThroughputHistory = 0);
                default:
                    return await GivenALeafUnit(UnevenWork);
            }
        }

        /// <summary>Some days much is finished and some days nothing, and more was finished a few months ago than lately.</summary>
        private static int UnevenWork(int daysAgo)
        {
            int[] week = [2, 0, 1, 3, 0, 0, 1];
            var more = daysAgo is > 40 and < 100 ? 1 : 0;
            return week[daysAgo % week.Length] + more;
        }

        private static int WorkFinishedOnTwoDaysOnly(int daysAgo) => daysAgo is 25 or 40 ? 1 : 0;

        /// <summary>
        /// A leaf unit whose forecasts sample the last 45 days and leave out Bugs. It finished, on each of the last 160 days,
        /// as many items as the history says, and on every ninth day a Bug as well.
        /// </summary>
        private async Task<UnitId> GivenALeafUnit(Func<int, int> finishedOn, Action<Team>? settings = null)
        {
            var unit = await GivenAUnit(1, LeafUnitNumber);
            await Seed(context =>
            {
                var leafUnit = context.Teams.Single(stored => stored.Id == unit.Number);
                leafUnit.ThroughputHistory = 45;
                leafUnit.ForecastFilterRuleSetJson = WorkItemRuleSetJson.Serialize(new WorkItemRuleSet
                {
                    Mode = WorkItemRuleSet.ModeOr,
                    Conditions = [new WorkItemRuleCondition { FieldKey = "workitem.type", Operator = RuleOperators.Contains, Value = "Bug" }],
                });
                settings?.Invoke(leafUnit);

                var items = Enumerable.Range(1, 160).SelectMany(daysAgo => Finished(daysAgo, "User Story", finishedOn(daysAgo))
                    .Concat(Finished(daysAgo, "Bug", daysAgo % 9 == 0 ? 1 : 0)));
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

        private static IEnumerable<WorkItemBase> Finished(int daysAgo, string type, int count)
        {
            var finished = new DateTime(2026, 10, 2, 9, 0, 0, DateTimeKind.Utc).AddDays(-daysAgo);
            return Enumerable.Range(0, count).Select(_ => new WorkItemBase
            {
                Type = type,
                State = "Done",
                StateCategory = StateCategories.Done,
                CreatedDate = finished.AddDays(-20),
                StartedDate = finished.AddDays(-10),
                ClosedDate = finished,
            });
        }

        // --- When ---

        private static string Question(UnitId unit, string asked) => Question(unit.Level.ToNumber(), unit.Number, asked);

        private static string Question(int level, int number, string asked) => $"{{ unit(level: {level}, number: {number}) {{ {asked} }} }}";

        private static BacktestInputDto Dates(string start, string end, string historyStart, string historyEnd, bool? applyFilter) => new()
        {
            StartDate = Day(start),
            EndDate = Day(end),
            HistoricalStartDate = Day(historyStart),
            HistoricalEndDate = Day(historyEnd),
            ApplyFilterOverride = applyFilter,
        };

        private static DateOnly Day(string text) => DateOnly.Parse(text, CultureInfo.InvariantCulture);

        private ActionResult<BacktestResultDto> AskRest(UnitId unit, BacktestInputDto input)
        {
            using var scope = TheHarness.NewScope();
            return TheController<ForecastController>(scope.ServiceProvider, Alex).RunBacktest(unit.Number, input);
        }

        private string? WhatRestRefuses(UnitId unit, BacktestInputDto input)
            => (AskRest(unit, input).Result as BadRequestObjectResult)?.Value as string;

        private JsonObject WhatRestSaysOfTheCheck(UnitId unit, bool? applyFilter)
        {
            using var scope = TheHarness.NewScope();
            var input = new RealityCheckInputDto { ApplyFilterOverride = applyFilter };
            var result = Shown(TheController<ForecastRealityCheckController>(scope.ServiceProvider, Alex).RunRealityCheck(unit.Number, input));

            var said = JsonSerializer.SerializeToNode(result, AsTheSchemaSpells)!.AsObject();
            said.Remove("teamId");
            said.Remove("teamName");
            return said;
        }

        private static TController TheController<TController>(IServiceProvider services, ClaimsPrincipal reader)
            where TController : ControllerBase
        {
            var controller = ActivatorUtilities.CreateInstance<TController>(services);
            controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = reader, RequestServices = services } };
            return controller;
        }

        private static T Shown<T>(ActionResult<T> response) => (T)((ObjectResult)response.Result!).Value!;

        // --- Then ---

        private void ThenTheBacktestIs(string figures, string answer, UnitId unit, BacktestInputDto input)
        {
            var found = Field(answer, "backtest")?["backtest"];
            var result = Shown(AskRest(unit, input));
            var rest = JsonSerializer.SerializeToNode(result, AsTheSchemaSpells)!.AsObject();
            rest["percentiles"] = new JsonArray([.. result.Percentiles.Select(entry => new JsonObject { ["percentile"] = entry.Probability, ["count"] = entry.Value })]);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(BacktestFigures(rest), Is.EqualTo(figures), "WHAT: REST answers other figures than before. WHY: scripts read this address until it is gone. HOW: calculate as before: the history without blackout days, over the working days of the period.");
                Assert.That(CodesIn(answer), Is.Empty, $"WHAT: a question a reader may ask was answered {Short(answer)}. WHY: the backtest is asked over GraphQL. HOW: answer backtest on a leaf unit.");
                Assert.That(BacktestFigures(found), Is.EqualTo(figures), "WHAT: the figures are not the ones REST gave for these dates. WHY: nobody may see another backtest because the page asks another way. HOW: use the calculation REST uses, with the filter choice that was asked for.");
                Assert.That(InOneForm(found), Is.EqualTo(InOneForm(rest)), "WHAT: GraphQL and REST tell different things about the same backtest. WHY: the page also shows the periods and the filter notice. HOW: fill every field from the one backtest.");
            }
        }

        private static JsonNode? Field(string answer, string field) => JsonNode.Parse(answer)?["data"]?["unit"]?[field];

        /// <summary>What one calculation of an answer says, so that an empty object never passes for an answer.</summary>
        private static string Content(JsonNode? calculation) => calculation switch
        {
            null => "nothing",
            _ when calculation["itemCounts"] is JsonArray counts => $"counts [{string.Join(", ", counts.Select(entry => $"{entry!["percentile"]}: {entry["count"]}"))}]",
            _ when calculation["refusal"]?["reason"] is { } reason => $"refused {reason}",
            _ when calculation["backtest"] is { } backtest => BacktestFigures(backtest),
            _ when calculation["cells"] is not null => Figures(calculation),
            _ => "empty",
        };

        private static string BacktestFigures(JsonNode? backtest)
        {
            if (backtest is null)
            {
                return "no backtest";
            }

            var counts = string.Join(", ", backtest["percentiles"]!.AsArray().Select(entry => $"{entry!["percentile"]}: {entry["count"]}"));
            return $"counts [{counts}] finished {backtest["actualThroughput"]} filter {backtest["filterApplied"]} ({backtest["excludedSummary"]})";
        }

        /// <summary>Every check of the table: its sampling window and horizon, the four forecasts and what it says of them.</summary>
        private static string Figures(JsonNode? check)
        {
            if (check is null)
            {
                return "no check";
            }

            var cells = string.Join(" | ", check["cells"]!.AsArray().Select(cell => cell!["forecast"] is JsonArray forecast
                ? $"{cell["samplingWindowDays"]}/{cell["horizonDays"]} {string.Join(",", forecast.Select(level => level!["value"]!.ToString()))} {Short(cell["outcome"])}"
                : $"{cell["samplingWindowDays"]}/{cell["horizonDays"]} {cell["sufficiency"]!["reason"]}"));
            var finished = string.Join(",", check["scoredPeriods"]!.AsArray().Select(period => period!["actualCompleted"]!.ToString()));
            return $"{Reading(check)}; finished [{finished}]; {cells}; filter {check["filterApplied"]} ({check["excludedSummary"]})";
        }

        /// <summary>The verdict in one line: the sound window, how each confidence level held and how the checks ended.</summary>
        private static string Reading(JsonNode? check)
        {
            if (check is null)
            {
                return "no check";
            }

            var window = check["soundWindow"]!;
            var levels = string.Join(", ", check["levelCoverage"]!.AsArray().Select(level => $"{level!["confidenceLevel"]} {level["reading"]} {level["heldCount"]}"));
            var reasons = string.Join(",", check["cells"]!.AsArray().Select(cell => cell!["sufficiency"]!["reason"]!.ToString()).Distinct().Order(StringComparer.Ordinal));
            var outcomes = string.Join(",", check["cells"]!.AsArray().Select(cell => Short(cell!["outcome"])).Distinct().Order(StringComparer.Ordinal));
            return $"{window["determination"]} {window["currentSettingStanding"]} {window["currentSettingNotTestedReason"]?.ToString() ?? "tested"} "
                + $"sound [{string.Join(",", window["soundWindowDays"]!.AsArray().Select(days => days!.ToString()))}] of {check["denominator"]!["runsEvaluated"]}/{check["denominator"]!["runsAttempted"]} "
                + $"[{levels}] {reasons}; {outcomes}";
        }

        private static string Short(JsonNode? outcome) => outcome?.ToString() switch
        {
            "OVER_FORECAST" => "over",
            "UNDER_FORECAST" => "under",
            "WITHIN_BAND" => "within",
            var other => other ?? "none",
        };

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

        /// <summary>A simulation that holds nothing to read a level off, which the shipped one only does when it cannot tell.</summary>
        private sealed class NothingToReadOff : IHowManySimulation
        {
            public HowManyForecast HowMany(Throughput throughput, int days) => new();

            public HowManyForecast PredictWorkItemCreation(Team team, string[] workItemTypes, DateTime startDate, DateTime endDate, int daysToForecast) => new();
        }

        /// <summary>The lines an operator searches for, whoever writes them.</summary>
        private sealed class LinesOfTheCheck : ILoggerProvider, ILogger
        {
            private readonly List<string> written = [];

            public IReadOnlyList<string> Written
            {
                get
                {
                    lock (written)
                    {
                        return [.. written];
                    }
                }
            }

            public ILogger CreateLogger(string categoryName) => this;

            public IDisposable? BeginScope<TState>(TState state)
                where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Information;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            {
                var line = formatter(state, exception);
                if (IsEnabled(logLevel) && line.StartsWith("Reality check run", StringComparison.Ordinal))
                {
                    lock (written)
                    {
                        written.Add(line);
                    }
                }
            }

            public void Dispose()
            {
                // Nothing is held: the lines end with the scenario.
            }
        }
    }
}
