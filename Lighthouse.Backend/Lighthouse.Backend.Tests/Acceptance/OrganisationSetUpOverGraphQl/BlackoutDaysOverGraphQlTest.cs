using System.Text.Json.Nodes;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup;
using Lighthouse.Backend.Tests.Acceptance.GraphQl;

namespace Lighthouse.Backend.Tests.Acceptance.OrganisationSetUpOverGraphQl
{
    /// <summary>
    /// The days of a range that are blackout days, read over GraphQL with no web host. Ines is signed in and holds no role.
    /// </summary>
    [TestFixture]
    public class BlackoutDaysOverGraphQlTest : GraphQlAtThePortTest
    {
        private static readonly string[] BlackoutDaysOfTheRange =
        [
            "2026-03-10", "2026-03-11", "2026-03-16", "2026-03-18", "2026-03-20", "2026-03-21", "2026-03-22", "2026-03-23",
        ];

        [Test]
        public async Task Periods_and_recurring_rules_give_each_of_their_days_in_the_range_once_and_in_order()
        {
            await GivenPeriodsAndAWednesdayRule();

            var answer = await WhenAsked(Ines, DaysBetween("2026-03-10", "2026-03-23"));

            Assert.That(DaysIn(answer), Is.EqualTo(BlackoutDaysOfTheRange), $"WHAT: the days differ. WHY: charts mark these days. HOW: expand periods and rules, cut to the range, both ends included. {answer}");
        }

        [Test]
        public async Task A_range_of_one_day_is_answered_too()
        {
            await GivenPeriodsAndAWednesdayRule();

            var answer = await WhenAsked(Ines, DaysBetween("2026-03-16", "2026-03-16"));

            Assert.That(DaysIn(answer)?.SingleOrDefault(), Is.EqualTo("2026-03-16"), answer);
        }

        [Test]
        public async Task A_range_that_ends_before_it_starts_is_refused_as_the_other_reads_with_a_range_refuse_it()
        {
            await GivenPeriodsAndAWednesdayRule();

            var answer = await WhenAsked(Ines, DaysBetween("2026-03-23", "2026-03-10"));

            var error = JsonNode.Parse(answer)?["errors"]?[0];
            Assert.That($"{error?["extensions"]?["code"]}: {error?["message"]}", Is.EqualTo("invalid-request: Start date must be before end date."), answer);
        }

        private async Task GivenPeriodsAndAWednesdayRule()
        {
            await GivenAccessRulesAreOn(services => services.AddOrganisationSetup());
            await Seed(context =>
            {
                context.Add(new BlackoutPeriod(new DateOnly(2026, 3, 20), new DateOnly(2026, 3, 24), "Conference"));
                context.Add(new BlackoutPeriod(new DateOnly(2026, 3, 9), new DateOnly(2026, 3, 11), "Offsite"));
                context.Add(new BlackoutPeriod(new DateOnly(2026, 3, 16), new DateOnly(2026, 3, 16), "Holiday"));
                context.Add(new BlackoutPeriod(new DateOnly(2026, 4, 1), new DateOnly(2026, 4, 2), "After the range"));
                context.Add(new RecurringBlackoutRule([DayOfWeek.Wednesday], 1, new DateOnly(2026, 3, 2), null, "Planning Wednesday"));
            });
        }

        private static List<string>? DaysIn(string answer)
            => JsonNode.Parse(answer)?["data"]?["blackoutDays"]?.AsArray().Select(day => day!.GetValue<string>()).ToList();

        private static string DaysBetween(string from, string to) => $"query Days {{ blackoutDays(from: \"{from}\", to: \"{to}\") }}";
    }
}
