using System.Text.Json.Nodes;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.OAuth;
using Lighthouse.Backend.Models.WriteBack;

namespace Lighthouse.Backend.Tests.Acceptance.ConnectionsOverGraphQl
{
    /// <summary>A System Admin reads the connections and deletes the ones no unit uses; nobody else learns anything about them.</summary>
    [TestFixture]
    public class ConnectionListAndDeletionOverGraphQlTest : ConnectionsAtThePortTest
    {
        private const string StillInUse = "Cannot delete this connection because it is currently used by one or more teams or portfolios.";

        private static readonly int[] TheUsedAndTheUnusedOne = [21, 22];

        private static readonly int[] TheUsedOne = [21];

        private static readonly string[] MadeUpSecrets =
            ["made-up-client-secret", "made-up-other-client-secret", "made-up-third-client-secret", Unreadable, "made-up-key", "made-up-password", "made-up-token"];

        private static readonly string[] EveryConnection =
        [
            "11 Northwind Jira (jira, up to any) by jira.oauth, may readandwrite [ClientId=northwind-app, ClientSecret=<stored>, Jira Url=https://northwind.example] used by 2+1",
            "12 Contoso DevOps (azuredevops, up to any) by ado.oauth, reconnect, may read, asks to write [Azure DevOps Url=https://contoso.example, ClientSecret=<stored>] used by 0+1",
            "13 Fabrikam Jira (jira, up to any) by jira.oauth, reconnect [ClientSecret=<stored>, Jira Url=https://fabrikam.example] used by 0+0",
            "14 Tailspin Linear (linear, up to 2) by linear.apikey [ApiKey=<unreadable>] used by 0+0",
            "15 Adventure Desk (servicenow, up to 1) by servicenow.basic [Password=<stored>, Request Timeout?=90] used by 0+0",
            "16 Files (csv, up to any) by none [] used by 0+0",
        ];

        [Test]
        public async Task A_System_Admin_sees_every_connection_with_its_sign_in_its_options_and_who_uses_it_as_over_REST()
        {
            await GivenOneConnectionOfEachKind();

            var answer = await WhenTheListIsAsked(Alex);

            var (overRest, versionsOverRest) = WhatRestLists();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(overRest, Is.EqualTo(EveryConnection), "WHAT: the REST list changed. WHY: scripts read it until it is gone. HOW: move the code without changing what it answers.");
                Assert.That(ConnectionsIn(answer), Is.EqualTo(EveryConnection), "WHAT: the connections differ from what is stored, or come in another order. WHY: the page shows the sign-in to repair and an unreadable secret from this list. HOW: answer the field connections from the same class as REST.");
                Assert.That(VersionsIn(answer), Is.EqualTo(versionsOverRest), "WHAT: the versions differ from REST. WHY: an edit names the version it was made on. HOW: answer the stored version.");
            }
        }

        [Test]
        public async Task A_System_Admin_reads_one_connection_by_its_number_as_the_list_shows_it()
        {
            await GivenOneConnectionOfEachKind();

            var answer = await WhenOneIsAsked(Alex, 12);

            Assert.That(TheConnectionIn(answer), Is.EqualTo(EveryConnection[1]), "WHAT: the connection read by its number differs from the one in the list. WHY: both are the same connection. HOW: answer both from one type.");
        }

        [Test]
        public async Task No_stored_secret_is_in_an_answer_a_refusal_or_the_log()
        {
            await GivenOneConnectionOfEachKind();

            var list = await WhenTheListIsAsked(Alex);
            var one = await WhenOneIsAsked(Alex, 14);
            var missing = await WhenOneIsAsked(Alex, NotStored);
            var refused = await WhenOneIsDeleted(Alex, 11);

            var everythingSaid = string.Join('\n', [list, one, missing, refused, .. EverythingLogged]);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(ConnectionsIn(list), Has.Length.EqualTo(EveryConnection.Length), "WHAT: the list holds other connections than the stored ones. WHY: an answer without connections proves nothing about their secrets. HOW: answer the field connections.");
                Assert.That(MadeUpSecrets.Where(secret => everythingSaid.Contains(secret, StringComparison.Ordinal)), Is.Empty, "WHAT: these stored secrets left the server. WHY: whoever reads the answer or the log could sign in to the tracker. HOW: give a secret option a state and no value, and log no stored value.");
            }
        }

        [Test]
        public async Task The_list_costs_the_same_number_of_database_commands_for_30_connections_as_for_3()
        {
            await GivenConnectionsCanBeAsked();
            await GivenUsedConnections(from: 101, count: 3);
            await WhenTheListIsAsked(Alex);
            var (few, commandsForFew) = await WhenTheListIsAskedAndCommandsAreCounted();
            await GivenUsedConnections(from: 104, count: 27);

            var (many, commandsForMany) = await WhenTheListIsAskedAndCommandsAreCounted();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ConnectionsIn(few), Has.Length.EqualTo(3).And.All.EndsWith("used by 1+0"), "WHAT: the list of 3 is wrong. WHY: the cost counts only for a right answer. HOW: answer each connection with its use.");
                Assert.That(ConnectionsIn(many), Has.Length.EqualTo(30).And.All.EndsWith("used by 1+0"), "WHAT: the list of 30 is wrong. WHY: the cost counts only for a right answer. HOW: answer each connection with its use.");
                Assert.That(commandsForFew, Is.GreaterThan(0), "WHAT: no database command was counted for the list of 3. WHY: a count that sees nothing is equal for any list and proves no cost. HOW: read the list through the database context whose commands are counted.");
                Assert.That(commandsForMany, Is.EqualTo(commandsForFew), $"WHAT: 30 connections took {commandsForMany} commands and 3 took {commandsForFew}. WHY: a command per connection makes the page slow. HOW: load the connections, their sign-ins and their use once per request.");
            }
        }

        [TestCase(false, TestName = "A reader of a unit may not read or delete a connection and does not learn whether it exists")]
        [TestCase(true, TestName = "An admin of a unit may not read or delete a connection and does not learn whether it exists")]
        public async Task Without_the_right_of_a_System_Admin_every_question_is_refused_alike(bool isAdminOfAUnit)
        {
            var unit = await GivenOneUsedAndOneUnusedConnection(level: 1);
            await (isAdminOfAUnit ? GivenInesMayChange(unit) : GivenInesMayRead(unit));

            var list = await WhenTheListIsAsked(Ines);
            var stored = await WhenOneIsAsked(Ines, 22);
            var missing = await WhenOneIsAsked(Ines, NotStored);
            var deleteStored = await WhenOneIsDeleted(Ines, 22);
            var deleteMissing = await WhenOneIsDeleted(Ines, NotStored);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(new[] { list, stored, missing, deleteStored, deleteMissing }.Select(RefusalIn), Is.All.EqualTo("not-allowed"), "WHAT: not every one of list, one, a missing one, delete and delete of a missing one was refused. WHY: connections hold addresses and sign-ins of the trackers. HOW: ask for the right of a System Admin on each of these fields.");
                Assert.That((missing, deleteMissing), Is.EqualTo((stored, deleteStored)), "WHAT: the refusal changes with whether the connection exists. WHY: a stranger could find out which connections there are. HOW: check the right before the connection is looked for.");
                Assert.That(ConnectionsStored(), Is.EqualTo(TheUsedAndTheUnusedOne), "WHAT: a refused delete changed what is stored. WHY: somebody without the right removed a connection. HOW: check the right before anything is deleted.");
            }
        }

        [Test]
        public async Task A_System_Admin_is_told_that_a_connection_does_not_exist()
        {
            await GivenOneUsedAndOneUnusedConnection(level: 1);

            var read = await WhenOneIsAsked(Alex, NotStored);
            var delete = await WhenOneIsDeleted(Alex, NotStored);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(RefusalIn(read), Is.EqualTo("not-found"), "WHAT: reading a missing connection does not say so. WHY: the page must tell it from a failure. HOW: answer the error not-found.");
                Assert.That(RefusalIn(delete), Is.EqualTo("not-found"), "WHAT: deleting a missing connection does not say so. WHY: nothing was deleted. HOW: answer the error not-found.");
                Assert.That(ConnectionsStored(), Is.EqualTo(TheUsedAndTheUnusedOne), "WHAT: deleting a missing connection changed what is stored. WHY: the admin is told that nothing was there, while another connection is gone. HOW: remove only the connection that was named, and nothing when there is none.");
            }
        }

        [TestCase(1, TestName = "A connection that a leaf unit uses is not deleted and the answer says why")]
        [TestCase(2, TestName = "A connection that an upper unit uses is not deleted and the answer says why")]
        public async Task A_connection_in_use_stays_and_the_answer_says_why(int level)
        {
            var unit = await GivenOneUsedAndOneUnusedConnection(level);

            var answer = await WhenOneIsDeleted(Alex, 21);

            using (Assert.EnterMultipleScope())
            {
                ThenTheAnswerIs(answer, $$$$$"""{"data":{"deleteConnection":{"refusal":{"reason":"IN_USE","message":"{{{{{StillInUse}}}}}"}}}}""");
                Assert.That(ConnectionsStored(), Is.EqualTo(TheUsedAndTheUnusedOne), "WHAT: a connection in use was deleted. WHY: its units can no longer be refreshed. HOW: ask whether a unit uses it before removing it.");
                Assert.That(ConnectionStoredOn(unit), Is.EqualTo(21), "WHAT: the unit lost its connection. WHY: a refused delete changes nothing. HOW: refuse before anything is changed.");
            }
        }

        [Test]
        public async Task A_connection_no_unit_uses_is_deleted_and_the_others_stay()
        {
            await GivenOneUsedAndOneUnusedConnection(level: 1);

            var answer = await WhenOneIsDeleted(Alex, 22);

            using (Assert.EnterMultipleScope())
            {
                ThenTheAnswerIs(answer, """{"data":{"deleteConnection":{"refusal":null}}}""");
                Assert.That(ConnectionsStored(), Is.EqualTo(TheUsedOne), "WHAT: the unused connection is still stored, or another one is gone. WHY: the admin deleted exactly this one. HOW: remove the connection that was named and save.");
            }
        }

        // --- Given ---

        private async Task GivenOneConnectionOfEachKind()
        {
            await GivenConnectionsCanBeAsked();
            var writesBack = AConnection(12, "Contoso DevOps", WorkTrackingSystems.AzureDevOps, "ado.oauth", Plain("Azure DevOps Url", "https://contoso.example"), Secret("ClientSecret", "made-up-other-client-secret"));
            var forecast = new AdditionalFieldDefinition { DisplayName = "Forecast", Reference = "Custom.Forecast" };
            writesBack.AdditionalFieldDefinitions.Add(forecast);
            writesBack.WriteBackMappingDefinitions.Add(new WriteBackMappingDefinition { AdditionalFieldDefinition = forecast });

            await GivenConnections(
                AConnection(11, "Northwind Jira", WorkTrackingSystems.Jira, "jira.oauth", Plain("Jira Url", "https://northwind.example"), Plain("ClientId", "northwind-app"), Secret("ClientSecret", "made-up-client-secret")),
                writesBack,
                AConnection(13, "Fabrikam Jira", WorkTrackingSystems.Jira, "jira.oauth", Plain("Jira Url", "https://fabrikam.example"), Secret("ClientSecret", "made-up-third-client-secret")),
                AConnection(14, "Tailspin Linear", WorkTrackingSystems.Linear, "linear.apikey", Secret("ApiKey", $"{Unreadable}made-up-key")),
                AConnection(15, "Adventure Desk", WorkTrackingSystems.ServiceNow, "servicenow.basic", Secret("Password", "made-up-password"), Plain("Request Timeout", "90", optional: true)),
                AConnection(16, "Files", WorkTrackingSystems.Csv, "none"));
            await GivenASignIn(11, OAuthCredentialStatus.Valid, WorkItemRights.ReadAndWrite, "made-up-token");
            await GivenASignIn(12, OAuthCredentialStatus.RefreshFailed, WorkItemRights.Read, "made-up-token");
            await GivenAUnitOn(11, level: 1, number: 7);
            await GivenAUnitOn(11, level: 1, number: 8);
            await GivenAUnitOn(11, level: 2, number: 12);
            await GivenAUnitOn(12, level: 2, number: 13);
        }

        private async Task GivenUsedConnections(int from, int count)
        {
            foreach (var id in Enumerable.Range(from, count))
            {
                await GivenConnections(AConnection(id, $"Connection {id}", WorkTrackingSystems.Jira, "jira.oauth", Plain("Jira Url", "https://northwind.example"), Secret("ClientSecret", "made-up-client-secret")));
                await GivenASignIn(id, OAuthCredentialStatus.Valid, WorkItemRights.Read, "made-up-token");
                await GivenAUnitOn(id, level: 1, number: id);
            }
        }

        /// <summary>The unit is on connection 21; nobody uses connection 22.</summary>
        private async Task<UnitId> GivenOneUsedAndOneUnusedConnection(int level)
        {
            await GivenConnectionsCanBeAsked();
            await GivenConnections(AConnection(21, "Used", WorkTrackingSystems.Csv, "none"), AConnection(22, "Unused", WorkTrackingSystems.Csv, "none"));
            return await GivenAUnitOn(21, level, number: 7);
        }

        // --- Then ---

        private static void ThenTheAnswerIs(string answer, string expected)
            => Assert.That(JsonNode.DeepEquals(JsonNode.Parse(answer), JsonNode.Parse(expected)), Is.True, $"WHAT: the delete was answered {answer} instead of {expected}. WHY: the dialog closes when there is no refusal and shows the message when there is one. HOW: answer a payload with the refusal, or without one once the connection is gone.");
    }
}
