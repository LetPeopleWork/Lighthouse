using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.ConnectionHealth;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Application.ConnectionHealth;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Application.ConnectionHealth
{
    [TestFixture]
    public class ConnectionHealthQueryTest : ConnectionHealthScenario
    {
        [Test]
        public async Task TheHealthReadListsEveryConnectionTheReaderReturnsAsUnknownUntilOneIsRecorded()
        {
            AConnectionStored("First");
            AConnectionStored("Second");

            var health = await TheQueryOf(Harness.NewScope()).GetHealthAsync();

            Assert.That(health.Select(row => (row.ConnectionName, row.State)),
                Is.EqualTo(new[] { ("First", nameof(ConnectionHealthState.Unknown)), ("Second", nameof(ConnectionHealthState.Unknown)) }));
        }

        [TestCase(AuthenticationMethodKeys.AzureDevOpsOAuth, TestName = "An Azure DevOps connection nobody signed in to yet is shown as needing a sign-in")]
        [TestCase(AuthenticationMethodKeys.JiraOAuth, TestName = "A Jira connection nobody signed in to yet is shown as needing a sign-in")]
        public async Task AConnectionThatSignsInAndHasNoSignInIsShownAsNeedingOne(string method)
        {
            var connection = AConnectionStored("Payments", method: method);

            var shown = (await TheQueryOf(Harness.NewScope()).GetHealthAsync()).Single(row => row.ConnectionId == connection.Id);

            Assert.That(shown.State, Is.EqualTo(nameof(ConnectionHealthState.AuthenticationFailed)), "WHAT: the health shows another state. WHY: a connection without its sign-in fetches nothing, and unknown says nobody has to act. HOW: show a missing sign-in like a lost one, for every method that signs in at the tracker.");
        }
    }
}
