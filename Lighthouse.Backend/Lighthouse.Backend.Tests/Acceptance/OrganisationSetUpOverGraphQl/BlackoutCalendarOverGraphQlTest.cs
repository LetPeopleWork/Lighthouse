using System.Globalization;
using System.Text.Json.Nodes;
using Lighthouse.Backend.API;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Tests.Acceptance.GraphQl;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.OrganisationSetUpOverGraphQl
{
    /// <summary>
    /// The organisation's blackout days and recurring blackout rules, read and changed over GraphQL with no web host.
    /// Alex is System Admin; Ines is signed in and holds no role. Two periods and two rules are already stored.
    /// </summary>
    [TestFixture]
    public class BlackoutCalendarOverGraphQlTest : GraphQlAtThePortTest
    {
        private const string PremiumNeeded = "Access Denied: Premium Features Required";

        private const string Periods = "query Periods { blackoutPeriods { id start end description } }";

        private const string Rules = "query Rules { recurringBlackoutRules { id weekdays intervalWeeks start end description summary } }";

        private const string CreatePeriod = "createBlackoutPeriod(start: \"2026-11-02\", end: \"2026-11-02\", description: \"Offsite\")";

        private const string EditPeriod = "editBlackoutPeriod(id: 11, start: \"2026-12-21\", end: \"2026-12-31\", description: \"Winter break\")";

        private const string DeletePeriod = "deleteBlackoutPeriod(id: 11)";

        private const string CreateRule = "createRecurringBlackoutRule(weekdays: [FRIDAY], intervalWeeks: 1, start: \"2026-11-06\", end: \"2026-11-06\", description: \"Release Friday\")";

        private const string EditRule = "editRecurringBlackoutRule(id: 21, weekdays: [TUESDAY, THURSDAY], intervalWeeks: 3, start: \"2026-02-02\", end: null, description: \"Training\")";

        private const string DeleteRule = "deleteRecurringBlackoutRule(id: 21)";

        private static readonly string[] EveryChange = [CreatePeriod, EditPeriod, DeletePeriod, CreateRule, EditRule, DeleteRule];

        private static readonly string[] SeededPeriods =
        [
            "12|2026-04-03|2026-04-03|Founders day",
            "11|2026-12-24|2026-12-26|Christmas",
        ];

        private static readonly string[] SeededRules =
        [
            "22|SATURDAY,SUNDAY|1|2026-01-03|open|Weekend|Every Saturday, Sunday — weekly — from 2026-01-03 — no end",
            "21|MONDAY|2|2026-02-02|2026-06-29|Planning Monday|Every Monday — every 2 weeks — from 2026-02-02 — 2026-06-29",
        ];

        private static readonly string[] WithTheNewPeriod =
        [
            "2026-04-03|2026-04-03|Founders day",
            "2026-11-02|2026-11-02|Offsite",
            "2026-12-24|2026-12-26|Christmas",
        ];

        private int calendarChangesAnnounced;

        // --- Reading ---

        [Test]
        public async Task A_signed_in_reader_is_told_the_same_blackout_days_as_over_REST()
        {
            await GivenACalendar(premium: false);

            var answer = await WhenAsked(Ines, Periods);

            var told = Data(answer, "blackoutPeriods").AsArray().Select(PeriodLine).ToList();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(PeriodsOverRest(), Is.EqualTo(SeededPeriods), "Setting up the scenario: the two periods, earliest first.");
                Assert.That(told, Is.EqualTo(SeededPeriods), "WHAT: the blackout days differ from REST. WHY: charts and settings read them here. HOW: answer from the same service, earliest first.");
            }
        }

        [Test]
        public async Task A_signed_in_reader_is_told_the_same_recurring_rules_as_over_REST()
        {
            await GivenACalendar(premium: false);

            var answer = await WhenAsked(Ines, Rules);

            var told = Data(answer, "recurringBlackoutRules").AsArray().Select(RuleLine).ToList();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(RulesOverRest(), Is.EqualTo(SeededRules), "Setting up the scenario: the two rules, earliest first.");
                Assert.That(told, Is.EqualTo(SeededRules), "WHAT: the rules differ from REST. WHY: Settings lists and edits them from this answer. HOW: answer from the same service.");
            }
        }

        // --- Who may change ---

        [Test]
        public async Task Someone_without_the_right_changes_nothing_with_or_without_Premium(
            [ValueSource(nameof(EveryChange))] string change, [Values] bool premium)
        {
            await GivenACalendar(premium);

            var answer = await WhenAsked(Ines, Mutation(change));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(CodeIn(answer), Is.EqualTo("not-allowed"), $"WHAT: the change was not refused for the missing right. WHY: only a System Admin changes the calendar, and a viewer is not sent to buy a licence. HOW: ask the right before anything else. {answer}");
                ThenTheCalendarIsAsItWas();
            }
        }

        [Test]
        public async Task Without_Premium_a_System_Admin_changes_nothing_and_is_told_why(
            [ValueSource(nameof(EveryChange))] string change)
        {
            await GivenACalendar(premium: false);

            var answer = await WhenAsked(Alex, Mutation(change));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(RefusalIn(answer, change), Is.EqualTo($"NOT_PREMIUM: {PremiumNeeded}"), "WHAT: the refusal does not say Premium is missing. WHY: the calendar is a Premium change, and REST refuses it with these words. HOW: answer it from the service.");
                ThenTheCalendarIsAsItWas();
            }
        }

        // --- Changing ---

        [Test]
        public async Task A_new_blackout_period_is_stored_and_announced_once()
        {
            await GivenACalendar(premium: true);

            var answer = await WhenAsked(Alex, Mutation(CreatePeriod));

            using (Assert.EnterMultipleScope())
            {
                ThenItIsAccepted(answer, CreatePeriod);
                Assert.That(PeriodsOverRest().Select(WithoutId), Is.EqualTo(WithTheNewPeriod), "WHAT: the one-day period is not stored. WHY: charts and forecasts would not skip it. HOW: save it.");
            }
        }

        [Test]
        public async Task An_edited_blackout_period_is_stored_and_announced_once()
        {
            await GivenACalendar(premium: true);

            var answer = await WhenAsked(Alex, Mutation(EditPeriod));

            using (Assert.EnterMultipleScope())
            {
                ThenItIsAccepted(answer, EditPeriod);
                Assert.That(PeriodsOverRest(), Is.EqualTo(new[] { SeededPeriods[0], "11|2026-12-21|2026-12-31|Winter break" }), "WHAT: the period that was edited does not hold the new values, or another one changed. WHY: the charts would keep the old days. HOW: change that period.");
            }
        }

        [Test]
        public async Task A_deleted_blackout_period_is_gone_and_announced_once()
        {
            await GivenACalendar(premium: true);

            var answer = await WhenAsked(Alex, Mutation(DeletePeriod));

            using (Assert.EnterMultipleScope())
            {
                ThenItIsAccepted(answer, DeletePeriod);
                Assert.That(PeriodsOverRest(), Is.EqualTo(new[] { SeededPeriods[0] }), "WHAT: the period is still there, or another one went. WHY: the charts would keep marking it. HOW: delete that period.");
            }
        }

        [Test]
        public async Task A_new_recurring_rule_is_stored_and_announced_once()
        {
            await GivenACalendar(premium: true);

            var answer = await WhenAsked(Alex, Mutation(CreateRule));

            using (Assert.EnterMultipleScope())
            {
                ThenItIsAccepted(answer, CreateRule);
                Assert.That(RulesOverRest().Select(WithoutId), Is.EqualTo(new[] { WithoutId(SeededRules[0]), WithoutId(SeededRules[1]), "FRIDAY|1|2026-11-06|2026-11-06|Release Friday|Every Friday — weekly — from 2026-11-06 — 2026-11-06" }), "WHAT: the rule that ends on the day it starts is not stored. WHY: forecasts would not skip that day. HOW: save it.");
            }
        }

        [Test]
        public async Task An_edited_recurring_rule_is_stored_and_announced_once()
        {
            await GivenACalendar(premium: true);

            var answer = await WhenAsked(Alex, Mutation(EditRule));

            using (Assert.EnterMultipleScope())
            {
                ThenItIsAccepted(answer, EditRule);
                Assert.That(RulesOverRest(), Is.EqualTo(new[] { SeededRules[0], "21|TUESDAY,THURSDAY|3|2026-02-02|open|Training|Every Tuesday, Thursday — every 3 weeks — from 2026-02-02 — no end" }), "WHAT: the rule that was edited does not hold the new values, or keeps its old end. WHY: forecasts would skip the old days. HOW: replace the whole rule.");
            }
        }

        [Test]
        public async Task A_deleted_recurring_rule_is_gone_and_announced_once()
        {
            await GivenACalendar(premium: true);

            var answer = await WhenAsked(Alex, Mutation(DeleteRule));

            using (Assert.EnterMultipleScope())
            {
                ThenItIsAccepted(answer, DeleteRule);
                Assert.That(RulesOverRest(), Is.EqualTo(new[] { SeededRules[0] }), "WHAT: the rule is still there, or another one went. WHY: forecasts would keep skipping its days. HOW: delete that rule.");
            }
        }

        // --- Refused by the calendar's own rules ---

        [TestCase("createBlackoutPeriod(start: \"2026-11-03\", end: \"2026-11-02\", description: \"Offsite\")", "Start date must be on or before end date.")]
        [TestCase("editBlackoutPeriod(id: 11, start: \"2026-12-27\", end: \"2026-12-26\", description: \"Christmas\")", "Start date must be on or before end date.")]
        [TestCase("createRecurringBlackoutRule(weekdays: [], intervalWeeks: 1, start: \"2026-11-06\", end: null, description: \"None\")", "Select at least one weekday for the rule to repeat on.")]
        [TestCase("createRecurringBlackoutRule(weekdays: [FRIDAY], intervalWeeks: 0, start: \"2026-11-06\", end: null, description: \"Never\")", "Repeat interval must be at least 1 week.")]
        [TestCase("createRecurringBlackoutRule(weekdays: [FRIDAY], intervalWeeks: 1, start: \"2026-11-06\", end: \"2026-11-05\", description: \"Backwards\")", "End date must be on or after the start date.")]
        [TestCase("editRecurringBlackoutRule(id: 21, weekdays: [], intervalWeeks: 2, start: \"2026-02-02\", end: null, description: \"Planning Monday\")", "Select at least one weekday for the rule to repeat on.")]
        public async Task A_period_or_rule_the_calendar_cannot_keep_is_refused_with_the_sentence_of_today(string change, string sentence)
        {
            await GivenACalendar(premium: true);

            var answer = await WhenAsked(Alex, Mutation(change));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(RefusalIn(answer, change), Is.EqualTo($"NOT_ACCEPTED: {sentence}"), "WHAT: the reason or the sentence of today is missing. WHY: it says what to change. HOW: answer the sentence the calendar gives.");
                ThenTheCalendarIsAsItWas();
            }
        }

        [TestCase("editBlackoutPeriod(id: 99, start: \"2026-11-02\", end: \"2026-11-03\", description: \"Offsite\")", "Blackout period with id 99 not found.")]
        [TestCase("deleteBlackoutPeriod(id: 99)", "Blackout period with id 99 not found.")]
        [TestCase("editRecurringBlackoutRule(id: 99, weekdays: [FRIDAY], intervalWeeks: 1, start: \"2026-11-06\", end: null, description: \"Gone\")", "Recurring blackout rule with id 99 not found.")]
        [TestCase("deleteRecurringBlackoutRule(id: 99)", "Recurring blackout rule with id 99 not found.")]
        public async Task A_period_or_rule_that_does_not_exist_is_refused_as_not_found(string change, string sentence)
        {
            await GivenACalendar(premium: true);

            var answer = await WhenAsked(Alex, Mutation(change));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(RefusalIn(answer, change), Is.EqualTo($"NOT_FOUND: {sentence}"), "WHAT: the missing entry was not refused as not found. WHY: someone else may have deleted it. HOW: answer the sentence of today.");
                ThenTheCalendarIsAsItWas();
            }
        }

        // --- The replaced REST addresses ---

        [TestCase("get", "/api/v1/blackout-periods")]
        [TestCase("post", "/api/v1/blackout-periods")]
        [TestCase("put", "/api/v1/blackout-periods/{id}")]
        [TestCase("delete", "/api/v1/blackout-periods/{id}")]
        [TestCase("get", "/api/v1/recurring-blackout-rules")]
        [TestCase("post", "/api/v1/recurring-blackout-rules")]
        [TestCase("put", "/api/v1/recurring-blackout-rules/{id}")]
        [TestCase("delete", "/api/v1/recurring-blackout-rules/{id}")]
        public void The_published_API_marks_a_replaced_address_deprecated(string method, string path)
        {
            var operation = PublishedApi()["paths"]?[path]?[method];

            Assert.That(operation, Is.Not.Null, $"WHAT: {method} {path} is not published. WHY: the address must answer as before. HOW: keep it.");
            Assert.That(operation!["deprecated"]?.GetValue<bool>(), Is.True, $"WHAT: {method} {path} is not marked deprecated. WHY: script writers must learn it is going. HOW: mark the action obsolete and publish the document again.");
        }

        // --- Given ---

        private async Task GivenACalendar(bool premium)
        {
            calendarChangesAnnounced = 0;
            var told = new Mock<IDomainEventHandler<BlackoutConfigurationChanged>>();
            told.Setup(handler => handler.HandleAsync(It.IsAny<BlackoutConfigurationChanged>(), It.IsAny<CancellationToken>()))
                .Callback(() => calendarChangesAnnounced++)
                .Returns(Task.CompletedTask);

            await GivenAccessRulesAreOn(services =>
            {
                services.AddOrganisationSetup();
                services.AddSingleton(told.Object);
                services.AddSingleton(Mock.Of<ILicenseService>(licence => licence.CanUsePremiumFeatures() == premium));
            });

            await Seed(context =>
            {
                context.Add(new BlackoutPeriod(new DateOnly(2026, 12, 24), new DateOnly(2026, 12, 26), "Christmas") { Id = 11 });
                context.Add(new BlackoutPeriod(new DateOnly(2026, 4, 3), new DateOnly(2026, 4, 3), "Founders day") { Id = 12 });
                context.Add(new RecurringBlackoutRule([DayOfWeek.Monday], 2, new DateOnly(2026, 2, 2), new DateOnly(2026, 6, 29), "Planning Monday") { Id = 21 });
                context.Add(new RecurringBlackoutRule([DayOfWeek.Saturday, DayOfWeek.Sunday], 1, new DateOnly(2026, 1, 3), null, "Weekend") { Id = 22 });
            });
        }

        // --- When ---

        private static string Mutation(string change) => $"mutation M {{ {change} {{ refusal {{ reason message }} }} }}";

        // --- Then ---

        private void ThenItIsAccepted(string answer, string change)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(RefusalIn(answer, change), Is.EqualTo("none"), "WHAT: the change was refused. WHY: a System Admin with Premium may change the calendar. HOW: store it.");
                Assert.That(calendarChangesAnnounced, Is.EqualTo(1), "WHAT: the change of the calendar was not announced exactly once. WHY: forecasts and charts follow it. HOW: change through the service REST uses.");
            }
        }

        private void ThenTheCalendarIsAsItWas()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(PeriodsOverRest(), Is.EqualTo(SeededPeriods), "WHAT: a refused change altered the blackout periods. WHY: a refused change stores nothing. HOW: refuse before storing.");
                Assert.That(RulesOverRest(), Is.EqualTo(SeededRules), "WHAT: a refused change altered the recurring rules. WHY: a refused change stores nothing. HOW: refuse before storing.");
                Assert.That(calendarChangesAnnounced, Is.Zero, "WHAT: a refused change was announced. WHY: forecasts would be redone for nothing. HOW: announce only what was stored.");
            }
        }

        // --- Reading the answer and what REST answers ---

        private static JsonNode Data(string answer, string field)
        {
            var root = JsonNode.Parse(answer)!;
            // Thrown rather than asserted, so that a scenario that collects several failures stops at this one.
            return root["errors"] is null && root["data"]?[field] is { } answered
                ? answered
                : throw new AssertionException($"WHAT: {field} was not answered. WHY: the app reads and changes it here. HOW: offer it on the schema. {answer}");
        }

        private static string RefusalIn(string answer, string change)
        {
            var refusal = Data(answer, change[..change.IndexOf('(', StringComparison.Ordinal)])["refusal"];
            return refusal is null ? "none" : $"{refusal["reason"]}: {refusal["message"]}";
        }

        private static string CodeIn(string answer)
            => JsonNode.Parse(answer)?["errors"]?[0]?["extensions"]?["code"]?.GetValue<string>() ?? "no code";

        private static string PeriodLine(JsonNode? period)
            => $"{period!["id"]}|{period["start"]}|{period["end"]}|{period["description"]}";

        private static string RuleLine(JsonNode? rule)
            => $"{rule!["id"]}|{string.Join(",", rule["weekdays"]!.AsArray().Select(day => day!.GetValue<string>()))}|{rule["intervalWeeks"]}|{rule["start"]}|{rule["end"]?.ToString() ?? "open"}|{rule["description"]}|{rule["summary"]}";

        private static string WithoutId(string line) => line[(line.IndexOf('|', StringComparison.Ordinal) + 1)..];

        private static string Day(DateOnly day) => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        private List<string> PeriodsOverRest()
        {
            using var scope = TheHarness.NewScope();
            var answered = ActivatorUtilities.CreateInstance<BlackoutPeriodsController>(scope.ServiceProvider).GetAll();
            var periods = (IEnumerable<BlackoutPeriod>)((OkObjectResult)answered.Result!).Value!;
            return [.. periods.Select(period => $"{period.Id}|{Day(period.Start)}|{Day(period.End)}|{period.Description}")];
        }

        private List<string> RulesOverRest()
        {
            using var scope = TheHarness.NewScope();
            var answered = ActivatorUtilities.CreateInstance<RecurringBlackoutRulesController>(scope.ServiceProvider).GetAll();
            var rules = (IEnumerable<RecurringBlackoutRuleDto>)((OkObjectResult)answered.Result!).Value!;
            return [.. rules.Select(rule => $"{rule.Id}|{string.Join(",", rule.Weekdays.Select(day => day.ToString().ToUpperInvariant()))}|{rule.IntervalWeeks}|{Day(rule.Start)}|{(rule.End is { } end ? Day(end) : "open")}|{rule.Description}|{rule.Summary}")];
        }

        private static JsonNode PublishedApi()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "openapi", "v1.json")) && !File.Exists(Path.Combine(directory.FullName, "Lighthouse.Backend", "openapi", "v1.json")))
            {
                directory = directory.Parent;
            }

            Assert.That(directory, Is.Not.Null, "The published API document was not found above the test assembly.");
            var beside = Path.Combine(directory!.FullName, "openapi", "v1.json");
            return JsonNode.Parse(File.ReadAllText(File.Exists(beside) ? beside : Path.Combine(directory.FullName, "Lighthouse.Backend", "openapi", "v1.json")))!;
        }
    }
}
