using System.Text.Json.Nodes;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Acceptance.KanbanAsCode
{
    /// <summary>
    /// Kanban as Code is offered only by a server whose setting Preview__KanbanAsCode is on. Switching it off again takes nothing
    /// away from who already uses it.
    /// </summary>
    [TestFixture]
    public class AHiddenTrackerTest : CardRepositoriesAtThePortTest
    {
        private const string NotAvailable = "Kanban as Code is not available on this server.";

        private const int Stored = 7;

        private static readonly string[] BothWays =
        [
            "HTTPS, no sign-in: Repository URL, Branch (optional)",
            "HTTPS with access token: Repository URL, Branch (optional), Access token",
        ];

        private const string TheEditPageQuestion =
            "query Connection($id: Int!) { connection(id: $id) { version signIn { method methods { key displayName options { key displayName isSecret isOptional isAddress } } } } }";

        private const string EditConnection =
            "mutation EditConnection($id: Int!, $edit: ConnectionEdit!) { editConnection(id: $id, edit: $edit) { connection { id } refusal { reason message } } }";

        private static readonly string[] TheOnlyCard =
            ["LH1-1 | Export a report | Card | Backlog (ToDo) | started - | closed - | parent - | tags -"];

        [Test]
        public async Task A_server_with_the_setting_on_offers_both_ways_to_reach_a_repository_for_the_lowest_level()
        {
            await GivenLighthouseRuns(withTheTrackerOffered: true);

            var offered = TheTrackerIn(await WhenTheTrackersAreAsked());

            using var _ = Assert.EnterMultipleScope();
            Assert.That(WaysIn(offered?["signInMethods"]), Is.EqualTo(BothWays), "WHAT: GraphQL does not offer the tracker with its two ways in. WHY: the form is built from this answer. HOW: list the tracker with the confirmed names when the setting is on.");
            Assert.That(offered?["highestPlace"]?.GetValue<int>(), Is.EqualTo(1), "WHAT: the tracker is offered for another level than the lowest. WHY: it reads no level above yet, so such a unit would fail at its first refresh. HOW: let it reach the lowest level only.");
            Assert.That(WaysInOverRest(), Is.EqualTo(BothWays), "WHAT: REST offers something else than GraphQL. WHY: both answer the same question. HOW: ask one place which trackers are offered.");
        }

        [Test]
        public async Task A_server_without_the_setting_neither_offers_the_tracker_nor_lets_anyone_check_or_create_a_connection()
        {
            await GivenLighthouseRuns(withTheTrackerOffered: false);
            var repository = Repositories.Add("backlog").CommitABoardOfFeatures();
            var way = AWayInTheListDoesNotTell();

            var checkedOne = await WhenANewConnectionIsChecked(way, repository.Address);
            var created = await WhenANewConnectionIsCreated(way, repository.Address);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(TheTrackerIn(await WhenTheTrackersAreAsked()), Is.Null, "WHAT: GraphQL names the hidden tracker. WHY: it is not ready for users. HOW: leave it out while the setting is off.");
            Assert.That(WaysInOverRest(), Is.Empty, "WHAT: REST names the hidden tracker. WHY: it is not ready for users. HOW: leave it out while the setting is off.");
            Assert.That(checkedOne.Message, Is.EqualTo(NotAvailable), "WHAT: checking a new connection does not say that the tracker is not available. WHY: whoever knows its name must get a clear answer. HOW: refuse the check of a connection that is not stored.");
            Assert.That(created["refusal"]?["message"]?.GetValue<string>(), Is.EqualTo(NotAvailable), $"WHAT: creating was not refused with the sentence but answered {created.ToJsonString()}. WHY: the setting would only hide the tracker, not keep it out. HOW: refuse it where every way of creating passes.");
            Assert.That(Read(context => context.WorkTrackingSystemConnections.Count()), Is.Zero, "WHAT: a connection was stored. WHY: it was refused. HOW: store nothing.");
            Assert.That(Repositories.Requests, Is.Empty, "WHAT: the server asked the repository. WHY: a tracker that is not offered sends nothing. HOW: refuse before the first request.");
        }

        [Test]
        public async Task A_stored_connection_can_still_be_checked_at_a_new_address_after_the_setting_was_switched_off()
        {
            await GivenAStoredConnectionOnAServerWithoutTheSetting();
            var movedTo = Repositories.Add("moved").CommitABoardOfFeatures();

            var verdict = await WhenAStoredConnectionIsChecked(Stored, AWayInTheListDoesNotTell(), movedTo.Address);

            Assert.That(verdict.Code, Is.EqualTo("valid"),
                $"WHAT: the check of a stored connection was refused: {verdict.Message}. WHY: who already uses the tracker must be able to follow a repository that moved. HOW: ask whether the tracker is offered only for a connection that is not stored, also when its address changed.");
        }

        [Test]
        public async Task A_stored_connection_still_tells_its_ways_in_and_can_be_edited_after_the_setting_was_switched_off()
        {
            await GivenAStoredConnectionOnAServerWithoutTheSetting();
            var stored = await WhatTheEditPageReads();

            var answer = await WhenItsBranchIsChanged(stored, "kanban");

            using var _ = Assert.EnterMultipleScope();
            Assert.That(WaysIn(stored["signIn"]!["methods"]), Is.EqualTo(BothWays), "WHAT: the stored connection does not tell its ways in. WHY: the list of trackers no longer names the tracker, so the edit page would show no fields. HOW: answer the ways in together with the connection.");
            Assert.That(ValuesStored(), Does.Contain("kanban"), $"WHAT: the edit was not stored but answered {answer}. WHY: who already uses the tracker must be able to change the connection. HOW: ask whether the tracker is offered only when a connection is created.");
        }

        [Test]
        public async Task A_unit_still_shows_its_cards_after_the_setting_was_switched_off()
        {
            await GivenAStoredConnectionOnAServerWithoutTheSetting();
            var unit = await GivenAUnitReading(Stored);

            var refresh = await WhenTheUnitIsRefreshed(unit);

            Assert.That(ItemsOf(unit), Is.EqualTo(TheOnlyCard),
                $"WHAT: the unit does not show its card; the refresh ended with {refresh.Failure?.Message ?? "no failure"}. WHY: switching the setting off hides the tracker from new connections only. HOW: never ask for the setting in a refresh.");
        }

        private async Task GivenAStoredConnectionOnAServerWithoutTheSetting()
        {
            await GivenLighthouseRuns(withTheTrackerOffered: false);
            var repository = Repositories.Add("backlog").CommitABoardOfFeatures();
            var way = AWayInTheListDoesNotTell();
            var connection = AConnection(Stored, "Lighthouse backlog", TheStoredTracker(), way.Key);
            connection.Options.AddRange(way.Fields.Select(field => Plain(field.Key, field.IsAddress ? repository.Address : string.Empty, field.IsOptional)));
            await GivenConnections(connection);
        }

        private async Task<JsonNode> WhatTheEditPageReads()
        {
            var answer = await WhenAsked(Alex, TheEditPageQuestion, new Dictionary<string, object?> { ["id"] = Stored });
            var connection = JsonNode.Parse(answer)?["data"]?["connection"];
            Assert.That(connection, Is.Not.Null, $"WHAT: the edit page cannot read the stored connection with its ways in: {answer}. WHY: without them it has no fields to show. HOW: answer signIn.methods for every stored connection.");
            return connection!;
        }

        private Task<string> WhenItsBranchIsChanged(JsonNode stored, string branch)
        {
            var signIn = stored["signIn"]!;
            var method = signIn["method"]!.GetValue<string>();
            var way = signIn["methods"]!.AsArray().Select(one => TheWayInOf(one!)).Single(one => one.Key == method);
            return WhenAsked(Alex, EditConnection, new Dictionary<string, object?>
            {
                ["id"] = Stored,
                ["edit"] = new Dictionary<string, object?>
                {
                    ["name"] = "Lighthouse backlog",
                    ["signInMethod"] = method,
                    ["options"] = way.FilledIn(Repositories.AddressOf("backlog"), branch),
                    ["version"] = stored["version"]!.GetValue<string>(),
                },
            });
        }

        private List<string> ValuesStored()
            => Read(context => context.WorkTrackingSystemConnections.Where(one => one.Id == Stored).SelectMany(one => one.Options).Select(option => option.Value).ToList());

        /// <summary>The way in without a token. A server that hides the tracker does not tell it, so it is read where the server keeps it.</summary>
        private static WayIn AWayInTheListDoesNotTell()
            => AuthenticationMethodSchema.GetMethodsForSystem(TheStoredTracker())
                .Select(method => new WayIn(method.Key, [.. method.Options.Select(option => new Field(option.Key, option.IsAddress, option.IsSecret, option.IsOptional))]))
                .Single(way => !way.AsksForAToken);

        private static WorkTrackingSystems TheStoredTracker()
        {
            var isKnown = Enum.TryParse<WorkTrackingSystems>("KanbanAsCode", out var tracker);
            Assert.That(isKnown, Is.True, "WHAT: Lighthouse knows no tracker called KanbanAsCode. WHY: no connection to a card repository can be stored. HOW: add it as the last tracker.");
            return tracker;
        }

        private static string[] WaysIn(JsonNode? ways)
            => [.. ways?.AsArray().Select(way => WayLine(
                way!["displayName"]!.GetValue<string>(),
                way["options"]!.AsArray().Select(field => field!["displayName"]!.GetValue<string>()))) ?? []];

        private string[] WaysInOverRest()
        {
            using var scope = TheHarness.NewScope();
            var answer = ActivatorUtilities.CreateInstance<WorkTrackingSystemConnectionsController>(scope.ServiceProvider).GetSupportedWorkTrackingSystemConnections();
            var offered = (IEnumerable<WorkTrackingSystemConnectionDto>)((OkObjectResult)answer.Result!).Value!;
            return [.. offered
                .Where(one => $"{one.WorkTrackingSystem}" == "KanbanAsCode")
                .SelectMany(one => one.AvailableAuthenticationMethods)
                .Select(way => WayLine(way.DisplayName, way.Options.Select(field => field.DisplayName)))];
        }

        private static string WayLine(string name, IEnumerable<string> fields) => $"{name}: {string.Join(", ", fields)}";
    }
}
