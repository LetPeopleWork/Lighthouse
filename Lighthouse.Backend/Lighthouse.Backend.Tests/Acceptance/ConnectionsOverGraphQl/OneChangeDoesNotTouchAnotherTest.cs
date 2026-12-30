using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.WriteBack;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Jira;

namespace Lighthouse.Backend.Tests.Acceptance.ConnectionsOverGraphQl
{
    /// <summary>What an edit meets that the edit page never sends: a second change in the same request, and mappings stored before their rule.</summary>
    [TestFixture]
    public class OneChangeDoesNotTouchAnotherTest : ConnectionsWithAStandInTracker
    {
        private const int Payments = 7;

        private const string Site = "https://payments.atlassian.net";

        private static readonly string[] PaymentsAsItWasAndCheckout = ["7 Payments", "8 Checkout"];

        [SetUp]
        public Task GivenATrackerWithMadeUpAnswers() => GivenConnectionsCanBeChanged();

        [Test]
        public async Task A_refused_edit_is_not_stored_by_the_next_change_of_the_same_request()
        {
            var version = await GivenPayments();
            const string both = "mutation Both($edit: ConnectionEdit!, $new: NewConnection!) { editConnection(id: 7, edit: $edit) { refusal { reason message } } createConnection(connection: $new) { connection { id } } }";

            var answer = await WhenAsked(Alex, both, new Dictionary<string, object?>
            {
                ["edit"] = AnEdit(version, "https://billing.atlassian.net"),
                ["new"] = new Dictionary<string, object?> { ["name"] = "Checkout", ["tracker"] = "JIRA", ["signInMethod"] = "jira.cloud", ["options"] = OptionsAt(Site, "made-up", "alex@example.test") },
            });

            using var _ = Assert.EnterMultipleScope();
            Assert.That(RefusedChangeIn(answer, "editConnection"), Does.StartWith("SECRET_NEEDED"));
            Assert.That(WhatIsStored().Select(stored => stored.Split(" (")[0]), Is.EqualTo(PaymentsAsItWasAndCheckout), "WHAT: the refused edit was stored after all. WHY: the second change saved what the first had already filled in. HOW: give each change services of its own.");
        }

        [Test]
        public async Task An_edit_of_a_connection_whose_stored_mappings_break_a_rule_says_which_one_and_stores_nothing()
        {
            var version = await GivenPayments(new WriteBackMappingDefinition { ValueSource = WriteBackValueSource.WorkItemAgeCycleTime, AppliesTo = WriteBackAppliesTo.Team });

            var answer = await WhenAsked(Alex, EditConnection, new Dictionary<string, object?> { ["id"] = Payments, ["edit"] = AnEdit(version, Site) });

            using var _ = Assert.EnterMultipleScope();
            Assert.That(RefusedChangeIn(answer, "editConnection"), Is.EqualTo("NOT_ACCEPTED: An additional field is required for every write-back mapping."));
            Assert.That(VersionsStored(), Is.EqualTo(new[] { version }));
        }

        private async Task<string> GivenPayments(params WriteBackMappingDefinition[] mappings)
        {
            var connection = AConnection(
                Payments, "Payments", WorkTrackingSystems.Jira, "jira.cloud",
                Plain(JiraWorkTrackingOptionNames.Url, Site), Plain(JiraWorkTrackingOptionNames.Username, "alex@example.test"), Secret(JiraWorkTrackingOptionNames.ApiToken, Sealed("made-up")));
            connection.WriteBackMappingDefinitions.AddRange(mappings);
            await GivenConnections(connection);
            return VersionsStored().Single();
        }

        private static Dictionary<string, object?> AnEdit(string version, string address) => new()
        {
            ["name"] = "Payments EU",
            ["signInMethod"] = "jira.cloud",
            ["options"] = OptionsAt(address, "", "alex@example.test"),
            ["version"] = version,
        };
    }
}
