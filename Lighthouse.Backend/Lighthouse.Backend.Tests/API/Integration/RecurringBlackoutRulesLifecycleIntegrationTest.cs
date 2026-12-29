using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Lighthouse.Backend.Tests.TestHelpers;
using NUnit.Framework;

namespace Lighthouse.Backend.Tests.API.Integration
{
    [TestFixture]
    [Category("recurring-blackout-events")]
    public class RecurringBlackoutRulesLifecycleIntegrationTest : RecurringBlackoutRulesTestBase
    {
        [Test]
        public async Task EditRule_WeekendsBecomeEveryFourthFriday_TheListShowsTheRuleAsItIsAtEachMoment()
        {
            Client.AsSystemAdmin();
            var ruleId = await CreateWeekendsForeverRuleReturningId();
            var listedAfterCreating = await ListedRules();

            Client.AsSystemAdmin();
            var edited = new
            {
                weekdays = new[] { "Friday" },
                intervalWeeks = 4,
                start = DateOnly.FromDateTime(Today).ToString("yyyy-MM-dd"),
                end = (string?)null,
                description = "Every fourth Friday",
            };
            var updateResponse = await Client.PutAsJsonAsync($"/api/latest/recurring-blackout-rules/{ruleId}", edited);
            Assert.That(updateResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK),
                await updateResponse.Content.ReadAsStringAsync());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(listedAfterCreating, Is.EqualTo("Saturday, Sunday every 1 week(s)"));
                Assert.That(await ListedRules(), Is.EqualTo("Friday every 4 week(s)"));
            }
        }

        [Test]
        public async Task DeleteRule_RemovesItFromTheList()
        {
            Client.AsSystemAdmin();
            var ruleId = await CreateWeekendsForeverRuleReturningId();

            var deleteResponse = await Client.DeleteAsync($"/api/latest/recurring-blackout-rules/{ruleId}");
            Assert.That(deleteResponse.StatusCode, Is.EqualTo(HttpStatusCode.NoContent),
                await deleteResponse.Content.ReadAsStringAsync());

            Client.AsViewer();
            var listResponse = await Client.GetAsync("/api/latest/recurring-blackout-rules");
            var listBody = await listResponse.Content.ReadAsStringAsync();
            using var document = JsonDocument.Parse(listBody);
            Assert.That(document.RootElement.GetArrayLength(), Is.Zero, listBody);
        }

        [Test]
        public async Task DeleteRule_UnknownId_Returns404()
        {
            Client.AsSystemAdmin();

            var response = await Client.DeleteAsync("/api/latest/recurring-blackout-rules/999999");

            var body = await response.Content.ReadAsStringAsync();
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound), body);
        }

        [Test]
        public async Task CreateRule_WithNoWeekdays_RejectedWithWeekdayRequiredMessage()
        {
            Client.AsSystemAdmin();
            var rule = new
            {
                weekdays = Array.Empty<string>(),
                intervalWeeks = 1,
                start = DateOnly.FromDateTime(Today).ToString("yyyy-MM-dd"),
                end = (string?)null,
                description = "No weekday",
            };

            var response = await Client.PostAsJsonAsync("/api/latest/recurring-blackout-rules", rule);

            var body = await response.Content.ReadAsStringAsync();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), body);
                Assert.That(body, Does.Contain("Select at least one weekday for the rule to repeat on."), body);
            }
        }

        [Test]
        public async Task CreateRule_WithIntervalBelowOne_RejectedWithIntervalMessage()
        {
            Client.AsSystemAdmin();
            var rule = new
            {
                weekdays = new[] { "Friday" },
                intervalWeeks = 0,
                start = DateOnly.FromDateTime(Today).ToString("yyyy-MM-dd"),
                end = (string?)null,
                description = "Bad interval",
            };

            var response = await Client.PostAsJsonAsync("/api/latest/recurring-blackout-rules", rule);

            var body = await response.Content.ReadAsStringAsync();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), body);
                Assert.That(body, Does.Contain("Repeat interval must be at least 1 week."), body);
            }
        }

        [Test]
        public async Task CreateRule_WithEndBeforeStart_RejectedWithDateRangeMessage()
        {
            Client.AsSystemAdmin();
            var rule = new
            {
                weekdays = new[] { "Friday" },
                intervalWeeks = 1,
                start = "2026-12-31",
                end = "2026-06-12",
                description = "End before start",
            };

            var response = await Client.PostAsJsonAsync("/api/latest/recurring-blackout-rules", rule);

            var body = await response.Content.ReadAsStringAsync();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), body);
                Assert.That(body, Does.Contain("End date must be on or after the start date."), body);
            }
        }

        private async Task<string> ListedRules()
        {
            Client.AsViewer();
            var listBody = await Client.GetStringAsync("/api/latest/recurring-blackout-rules");
            using var document = JsonDocument.Parse(listBody);

            return string.Join("; ", document.RootElement.EnumerateArray().Select(rule =>
                $"{string.Join(", ", rule.GetProperty("weekdays").EnumerateArray())} every {rule.GetProperty("intervalWeeks")} week(s)"));
        }

        private async Task<int> CreateWeekendsForeverRuleReturningId()
        {
            var rule = new
            {
                weekdays = new[] { "Saturday", "Sunday" },
                intervalWeeks = 1,
                start = DateOnly.FromDateTime(Today).ToString("yyyy-MM-dd"),
                end = (string?)null,
                description = "Weekends",
            };

            var response = await Client.PostAsJsonAsync("/api/latest/recurring-blackout-rules", rule);
            var body = await response.Content.ReadAsStringAsync();
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created), body);

            using var document = JsonDocument.Parse(body);
            return document.RootElement.GetProperty("id").GetInt32();
        }
    }
}
