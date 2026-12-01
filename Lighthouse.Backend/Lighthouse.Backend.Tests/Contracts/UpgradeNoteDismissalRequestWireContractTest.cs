using System.Net;
using System.Net.Http.Json;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Lighthouse.Backend.Tests.Contracts
{
    /// <summary>
    /// A dismissal that does not say which line it dismisses is a malformed request: it is refused 400 as bad input,
    /// before anything looks for an upgrade note, so the caller is never told that a type with no name is not on
    /// both levels.
    /// </summary>
    public class UpgradeNoteDismissalRequestWireContractTest : WireContractTest
    {
        private const string DismissalsRoute = "/api/latest/levels/upgrade-notes/dismissals";

        private const string UpgradeNoteNotFoundCode = "upgrade-note-not-found";

        protected override WebApplicationFactory<Program> AdjustTheHost(TestWebApplicationFactory<Program> unchanged)
            => TestWebApplicationFactory<Program>.WithTestAuthentication(unchanged);

        [Test]
        public Task A_dismissal_without_a_type_is_refused_as_bad_input()
            => TheDismissalIsRefusedAsBadInput(new { connectionId = 1 }, "without a type");

        [Test]
        public Task A_dismissal_with_an_empty_type_is_refused_as_bad_input()
            => TheDismissalIsRefusedAsBadInput(new { connectionId = 1, type = "" }, "with an empty type");

        [Test]
        public Task A_dismissal_without_a_connection_is_refused_as_bad_input()
            => TheDismissalIsRefusedAsBadInput(new { type = "Epic" }, "without a connection");

        private async Task TheDismissalIsRefusedAsBadInput(object body, string whatIsMissing)
        {
            using var response = await Client.AsSystemAdmin().PostAsJsonAsync(DismissalsRoute, body);
            var answer = await response.Content.ReadAsStringAsync();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest),
                    $"WHAT: POST {DismissalsRoute} {whatIsMissing} answered {(int)response.StatusCode} {answer}. WHY: the request names no line to dismiss. HOW: require connectionId and a non-empty type on the request.");
                Assert.That(answer, Does.Not.Contain(UpgradeNoteNotFoundCode),
                    $"WHAT: POST {DismissalsRoute} {whatIsMissing} was answered {answer}. WHY: a request that names no line is bad input, not a line that is not shown. HOW: let model validation refuse it before the dismissal is looked for.");
                Assert.That(answer, Does.Contain("\"errors\""),
                    $"WHAT: POST {DismissalsRoute} {whatIsMissing} was answered {answer}. WHY: a caller reads which field is wrong from the validation errors. HOW: let model validation refuse it.");
            }
        }
    }
}
