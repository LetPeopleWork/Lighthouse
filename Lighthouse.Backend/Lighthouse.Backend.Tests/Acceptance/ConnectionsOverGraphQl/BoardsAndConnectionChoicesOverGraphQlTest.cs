using System.Data.Common;
using System.Security.Claims;
using System.Text.Json.Nodes;
using HotChocolate.Types;
using Lighthouse.Backend.API;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Validation;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Tests.Acceptance.GraphQl;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.ConnectionsOverGraphQl
{
    /// <summary>
    /// The boards a connection offers and the connections a unit chooses from, asked over GraphQL. The trackers' answers are
    /// made up; the access rules and the database are the product's own.
    /// </summary>
    [TestFixture]
    public class BoardsAndConnectionChoicesOverGraphQlTest : ConnectionsWithAStandInTracker
    {
        private const int Payments = 11;

        private const int Ideas = 12;

        private const int Files = 13;

        private const string StoredSecret = "made-up-secret-of-the-boards";

        private const string BoardsQuestion =
            "query Boards($id: Int!) { connection(id: $id) { boards { boards { id name } refusal { code message technicalDetails field } } } }";

        private const string BoardQuestion =
            "query Board($id: Int!, $board: String!) { connection(id: $id) { board(id: $board) { board { dataRetrievalValue workItemTypes toDoStates doingStates doneStates } refusal { code message technicalDetails field } } } }";

        private const string WhatAUnitFormNeeds =
            "id name tracker highestPlace additionalFields { id displayName reference isPredefined } "
            + "defaults { parentSourcesForLeafUnits { kind additionalFieldId } parentSourcesForNonLeafUnits { kind additionalFieldId } "
            + "dependencyFieldForNonLeafUnits sizeEstimateFieldForNonLeafUnits featureOwnerFieldForNonLeafUnits "
            + "estimationForLeafUnits { additionalFieldId unit useNonNumericEstimation estimationCategoryValues } "
            + "estimationForNonLeafUnits { additionalFieldId unit useNonNumericEstimation estimationCategoryValues } } "
            + "supportedDefaults";

        private const string ChoicesQuestion = $"query Choices {{ connectionChoices {{ {WhatAUnitFormNeeds} }} }}";

        private const string TheThreeConnections =
            """
            [
              {"id":11,"name":"Payments","tracker":"JIRA","highestPlace":null,
               "additionalFields":[
                 {"id":601,"displayName":"Story Points","reference":"customfield_1","isPredefined":false},
                 {"id":602,"displayName":"Caused by","reference":"customfield_2","isPredefined":false},
                 {"id":603,"displayName":"Flagged","reference":"flagged","isPredefined":true}],
               "defaults":{
                 "parentSourcesForLeafUnits":[{"kind":"ADDITIONAL_FIELD","additionalFieldId":602},{"kind":"TRACKER_PARENT","additionalFieldId":null}],
                 "parentSourcesForNonLeafUnits":[{"kind":"TRACKER_PARENT","additionalFieldId":null}],
                 "dependencyFieldForNonLeafUnits":601,"sizeEstimateFieldForNonLeafUnits":602,"featureOwnerFieldForNonLeafUnits":603,
                 "estimationForLeafUnits":{"additionalFieldId":601,"unit":"points","useNonNumericEstimation":false,"estimationCategoryValues":[]},
                 "estimationForNonLeafUnits":{"additionalFieldId":602,"unit":"size","useNonNumericEstimation":true,"estimationCategoryValues":["S","M","L"]}},
               "supportedDefaults":["DEPENDENCY_FIELD_FOR_NON_LEAF_UNITS","ESTIMATION_FOR_LEAF_UNITS","ESTIMATION_FOR_NON_LEAF_UNITS","FEATURE_OWNER_FIELD_FOR_NON_LEAF_UNITS","PARENT_SOURCES_FOR_LEAF_UNITS","PARENT_SOURCES_FOR_NON_LEAF_UNITS","SIZE_ESTIMATE_FIELD_FOR_NON_LEAF_UNITS"]},
              {"id":12,"name":"Ideas","tracker":"LINEAR","highestPlace":2,"additionalFields":[],
               "defaults":{"parentSourcesForLeafUnits":null,"parentSourcesForNonLeafUnits":null,"dependencyFieldForNonLeafUnits":null,"sizeEstimateFieldForNonLeafUnits":null,"featureOwnerFieldForNonLeafUnits":null,"estimationForLeafUnits":null,"estimationForNonLeafUnits":null},
               "supportedDefaults":[]},
              {"id":13,"name":"Files","tracker":"CSV","highestPlace":null,"additionalFields":[],
               "defaults":{"parentSourcesForLeafUnits":null,"parentSourcesForNonLeafUnits":null,"dependencyFieldForNonLeafUnits":null,"sizeEstimateFieldForNonLeafUnits":null,"featureOwnerFieldForNonLeafUnits":null,"estimationForLeafUnits":null,"estimationForNonLeafUnits":null},
               "supportedDefaults":["ESTIMATION_FOR_LEAF_UNITS","ESTIMATION_FOR_NON_LEAF_UNITS","FEATURE_OWNER_FIELD_FOR_NON_LEAF_UNITS"]}
            ]
            """;

        private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

        private static readonly string[] TheListsOfASettings = ["workItemTypes", "toDoStates", "doingStates", "doneStates"];

        private static readonly string[] TheFieldsOfAChoice = ["additionalFields", "defaults", "highestPlace", "id", "name", "supportedDefaults", "tracker"];

        private Mock<IJiraWorkTrackingConnector> jira = null!;

        private Mock<IAzureDevOpsWorkTrackingConnector> azureDevOps = null!;

        private Mock<ILinearWorkTrackingConnector> linear = null!;

        private Mock<IServiceNowWorkTrackingConnector> serviceNow = null!;

        private Mock<IWorkTrackingConnector> withoutBoards = null!;

        private FakeTimeProvider clock = null!;

        private CommandsCounted commands = null!;

        [SetUp]
        public Task GivenTrackersThatHaveBoardsAndOneThatHasNone()
        {
            jira = new Mock<IJiraWorkTrackingConnector>();
            azureDevOps = new Mock<IAzureDevOpsWorkTrackingConnector>();
            linear = new Mock<ILinearWorkTrackingConnector>();
            serviceNow = new Mock<IServiceNowWorkTrackingConnector>();
            withoutBoards = new Mock<IWorkTrackingConnector>();
            jira.Setup(one => one.GetPredefinedAdditionalFields(It.IsAny<WorkTrackingSystemConnection>())).Returns([]);
            azureDevOps.Setup(one => one.GetPredefinedAdditionalFields(It.IsAny<WorkTrackingSystemConnection>())).Returns([]);
            linear.Setup(one => one.GetPredefinedAdditionalFields(It.IsAny<WorkTrackingSystemConnection>())).Returns([]);
            serviceNow.Setup(one => one.GetPredefinedAdditionalFields(It.IsAny<WorkTrackingSystemConnection>())).Returns([]);
            withoutBoards.Setup(one => one.GetPredefinedAdditionalFields(It.IsAny<WorkTrackingSystemConnection>())).Returns([]);
            clock = new FakeTimeProvider(DateTimeOffset.UtcNow);
            commands = new CommandsCounted();

            var factory = new Mock<IWorkTrackingConnectorFactory>();
            factory.Setup(one => one.GetWorkTrackingConnector(WorkTrackingSystems.Jira)).Returns(jira.Object);
            factory.Setup(one => one.GetWorkTrackingConnector(WorkTrackingSystems.AzureDevOps)).Returns(azureDevOps.Object);
            factory.Setup(one => one.GetWorkTrackingConnector(WorkTrackingSystems.Linear)).Returns(linear.Object);
            factory.Setup(one => one.GetWorkTrackingConnector(WorkTrackingSystems.ServiceNow)).Returns(serviceNow.Object);
            factory.Setup(one => one.GetWorkTrackingConnector(WorkTrackingSystems.Csv)).Returns(withoutBoards.Object);

            return GivenConnectionsCanBeChanged(services =>
            {
                services.AddSingleton(factory.Object);
                services.AddSingleton(jira.Object);
                services.AddSingleton(azureDevOps.Object);
                services.AddSingleton(linear.Object);
                services.AddSingleton(serviceNow.Object);
                services.AddSingleton<TimeProvider>(clock);
                services.ConfigureDbContext<LighthouseAppContext>(options => options.AddInterceptors(commands));
            });
        }

        // --- Boards ---

        [TestCase(WorkTrackingSystems.Jira)]
        [TestCase(WorkTrackingSystems.AzureDevOps)]
        [TestCase(WorkTrackingSystems.Linear)]
        [TestCase(WorkTrackingSystems.ServiceNow)]
        public async Task The_boards_and_the_settings_of_one_board_are_the_ones_REST_gives(WorkTrackingSystems tracker)
        {
            await GivenConnections(AConnection(Payments, "Payments", tracker, "some.method"));
            GivenTheTrackerHasBoards(tracker);

            var boards = await WhenTheBoardsAreAsked(Alex, Payments);
            var settings = await WhenTheBoardIsAsked(Alex, Payments, "b-2");
            var (restBoards, restSettings) = await WhatRestReads(Payments, "b-2");

            const string TheBoards = "b-1 Delivery, b-2 Support";
            const string TheSettings = "project = PAY | User Story, Bug | New | Active, Review | Closed";
            using var _ = Assert.EnterMultipleScope();
            Assert.That(BoardsIn(boards), Is.EqualTo(TheBoards), "WHAT: the boards differ from the tracker's. WHY: the picker offers them. HOW: answer connection.boards with every board and its id.");
            Assert.That(SettingsIn(settings), Is.EqualTo(TheSettings), "WHAT: the settings of the board differ. WHY: they fill in the unit. HOW: answer connection.board(id) for the board that was asked for.");
            Assert.That((restBoards, restSettings), Is.EqualTo((TheBoards, TheSettings)), "WHAT: REST answers something else. WHY: both ways give the same. HOW: keep the REST answer as it was.");
        }

        [Test]
        public async Task A_tracker_without_boards_answers_NO_BOARDS_to_both_questions_and_is_never_asked()
        {
            await GivenConnections(AConnection(Files, "Files", WorkTrackingSystems.Csv, "none"));

            var boards = await WhenTheBoardsAreAsked(Alex, Files);
            var board = await WhenTheBoardIsAsked(Alex, Files, "b-2");

            using var _ = Assert.EnterMultipleScope();
            Assert.That(RefusedIn(boards, "boards"), Does.StartWith("NO_BOARDS | ").And.Not.StartWith("NO_BOARDS |  |"), "WHAT: the boards of a tracker without boards are not refused as NO_BOARDS with a sentence. WHY: an empty list would read as a tracker with no board yet. HOW: answer the refusal NO_BOARDS.");
            Assert.That(RefusedIn(board, "board"), Does.StartWith("NO_BOARDS | "), "WHAT: one board of a tracker without boards is not refused as NO_BOARDS. WHY: there is nothing to read. HOW: answer the refusal NO_BOARDS.");
            Assert.That(TrackerCalls(), Is.Zero, "WHAT: a connector was asked. WHY: this tracker has no boards. HOW: refuse before asking.");
            Assert.That(withoutBoards.Invocations, Is.Empty, "WHAT: the connector of the tracker without boards was asked. WHY: it has no boards to give. HOW: refuse before asking.");
        }

        [Test]
        public async Task A_refusal_of_the_tracker_keeps_its_own_reason_and_no_secret_leaves_with_it()
        {
            await GivenConnections(AConnection(Payments, "Payments", WorkTrackingSystems.ServiceNow, "servicenow.basic", Secret("Password", Sealed(StoredSecret))));
            var refusal = new TrackerRefusalException(new ConnectionValidationResult
            {
                Code = "board_table_refused",
                Message = "ServiceNow refused to read the table 'vtb_board' with this account.",
                TechnicalDetails = "403 from vtb_board",
                FieldName = "Username",
            });
            serviceNow.Setup(one => one.GetBoards(It.IsAny<WorkTrackingSystemConnection>())).ThrowsAsync(refusal);
            serviceNow.Setup(one => one.GetBoardInformation(It.IsAny<WorkTrackingSystemConnection>(), "b-2")).ThrowsAsync(refusal);

            var boards = await WhenTheBoardsAreAsked(Alex, Payments);
            var board = await WhenTheBoardIsAsked(Alex, Payments, "b-2");

            const string TheReason = "board_table_refused | ServiceNow refused to read the table 'vtb_board' with this account. | 403 from vtb_board | Username";
            using var _ = Assert.EnterMultipleScope();
            Assert.That(RefusedIn(boards, "boards"), Is.EqualTo(TheReason), "WHAT: the tracker's reason did not arrive with the boards. WHY: a general message tells the admin nothing to repair. HOW: answer the verdict's code, message, details and field.");
            Assert.That(RefusedIn(board, "board"), Is.EqualTo(TheReason), "WHAT: the tracker's reason did not arrive with the board. WHY: a general message tells the admin nothing to repair. HOW: answer the verdict's code, message, details and field.");
            Assert.That(
                string.Join('\n', [boards, board, .. EverythingLogged, .. ErrorsLogged]),
                Does.Not.Contain(StoredSecret).And.Not.Contain(Sealed(StoredSecret)),
                "WHAT: the stored secret left the server. WHY: whoever reads an answer or a log could sign in with it. HOW: answer and log the verdict only.");
        }

        [TestCase(false, TestName = "A reader of a unit is refused the boards of a stored and of a missing connection alike, before a tracker is asked")]
        [TestCase(true, TestName = "An admin of a unit is refused the boards of a stored and of a missing connection alike, before a tracker is asked")]
        public async Task Without_the_right_of_a_System_Admin_the_boards_are_refused_and_with_it_a_missing_connection_is_not_found(bool isAdminOfAUnit)
        {
            await GivenConnections(AConnection(Payments, "Payments", WorkTrackingSystems.Jira, "jira.cloud"));
            GivenTheTrackerHasBoards(WorkTrackingSystems.Jira);
            var unit = await GivenAUnitOn(Payments, level: 1, number: 7);
            await (isAdminOfAUnit ? GivenInesMayChange(unit) : GivenInesMayRead(unit));

            string[] refused =
            [
                RefusalIn(await WhenTheBoardsAreAsked(Ines, Payments)),
                RefusalIn(await WhenTheBoardsAreAsked(Ines, NotStored)),
                RefusalIn(await WhenTheBoardIsAsked(Ines, Payments, "b-2")),
                RefusalIn(await WhenTheBoardIsAsked(Ines, NotStored, "b-2")),
            ];
            string[] missing =
            [
                RefusalIn(await WhenTheBoardsAreAsked(Alex, NotStored)),
                RefusalIn(await WhenTheBoardIsAsked(Alex, NotStored, "b-2")),
            ];

            using var _ = Assert.EnterMultipleScope();
            Assert.That(refused, Is.All.EqualTo("not-allowed"), "WHAT: the refusals differ. WHY: nobody else may find out which connections exist or see their boards. HOW: reach boards only through a connection a System Admin may read.");
            Assert.That(missing, Is.All.EqualTo("not-found"), "WHAT: a missing connection is answered otherwise than for every question about one connection. WHY: the app reads not-found. HOW: answer not-found.");
            Assert.That(TrackerCalls(), Is.Zero, "WHAT: a tracker was asked. WHY: nothing may leave the server for a refused question. HOW: check the right and the connection first.");
        }

        [TestCase(false, TestName = "A question for the boards waits for its tracker longer than thirty seconds")]
        [TestCase(true, TestName = "A question for one board waits for its tracker longer than thirty seconds")]
        public async Task A_board_question_waits_for_its_tracker(bool oneBoard)
        {
            await GivenConnections(AConnection(Payments, "Payments", WorkTrackingSystems.Jira, "jira.cloud"));
            var asked = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var boardsLate = new TaskCompletionSource<IEnumerable<Board>>(TaskCreationOptions.RunContinuationsAsynchronously);
            var boardLate = new TaskCompletionSource<BoardInformation>(TaskCreationOptions.RunContinuationsAsynchronously);
            jira.Setup(one => one.GetBoards(It.IsAny<WorkTrackingSystemConnection>())).Callback(() => asked.TrySetResult()).Returns(boardsLate.Task);
            jira.Setup(one => one.GetBoardInformation(It.IsAny<WorkTrackingSystemConnection>(), "b-2")).Callback(() => asked.TrySetResult()).Returns(boardLate.Task);

            var request = oneBoard ? WhenTheBoardIsAsked(Alex, Payments, "b-2") : WhenTheBoardsAreAsked(Alex, Payments);
            await Task.WhenAny(request, asked.Task).WaitAsync(Patience);
            clock.Advance(TimeSpan.FromMinutes(10));
            boardsLate.TrySetResult(TheBoards());
            boardLate.TrySetResult(TheSettings());
            var answer = await request.WaitAsync(Patience);

            Assert.That(
                oneBoard ? SettingsIn(answer) : BoardsIn(answer),
                Is.EqualTo(oneBoard ? "project = PAY | User Story, Bug | New | Active, Review | Closed" : "b-1 Delivery, b-2 Support"),
                "WHAT: the tracker's late answer did not arrive. WHY: how long a tracker may take is set on its connection. HOW: mark the field as one that asks the tracker.");
        }

        // --- The connections to choose from ---

        [TestCase("connectionChoices", false, TestName = "A System Admin reads the connections to choose from with everything a unit form needs")]
        [TestCase("connectionChoices", true, TestName = "An admin of a unit reads the connections to choose from with everything a unit form needs")]
        [TestCase("connections", false, TestName = "The list of a System Admin holds the same fields and defaults as the choices")]
        public async Task The_connections_come_with_their_fields_and_defaults(string question, bool asAdminOfAUnit)
        {
            await GivenThreeConnections();
            if (asAdminOfAUnit)
            {
                await GivenInesMayChange(await GivenAUnitOn(Payments, level: 1, number: 7));
            }

            var answer = await WhenAsked(asAdminOfAUnit ? Ines : Alex, $"query Asked {{ {question} {{ {WhatAUnitFormNeeds} }} }}");

            Assert.That(
                InOneOrder(JsonNode.Parse(answer)?["data"]?[question]) ?? answer,
                Is.EqualTo(InOneOrder(JsonNode.Parse(TheThreeConnections))),
                "WHAT: a connection, a field or a default is missing or differs. WHY: the unit form is built from them. HOW: answer name, tracker, highest level, fields, defaults and supported defaults of every connection, in leaf and upper units.");
        }

        [Test]
        public async Task Someone_who_only_reads_a_unit_is_refused_the_connections_to_choose_from()
        {
            await GivenThreeConnections();
            await GivenInesMayRead(await GivenAUnitOn(Payments, level: 1, number: 7));

            var answer = await WhenAsked(Ines, ChoicesQuestion);

            Assert.That(RefusalIn(answer), Is.EqualTo("not-allowed"), "WHAT: a reader was not refused. WHY: only an admin chooses a connection. HOW: ask for the right of any scoped admin.");
        }

        [Test]
        public async Task A_connection_to_choose_from_has_no_options_no_sign_in_and_no_use_to_ask_for()
        {
            var schema = await TheSchemaLighthouseBuilds.With();

            var offered = schema.Types.TryGetType<ObjectType>("ConnectionChoice", out var choice)
                ? choice.Fields.Select(field => field.Name).Where(name => !name.StartsWith("__", StringComparison.Ordinal)).Order(StringComparer.Ordinal).ToArray()
                : [];

            Assert.That(
                offered,
                Is.EqualTo(TheFieldsOfAChoice),
                "WHAT: ConnectionChoice does not offer exactly these fields. WHY: an admin of a unit may not see options, sign-in or use, and a field that does not exist cannot be asked for. HOW: give ConnectionChoice these fields only.");
        }

        [Test]
        public async Task The_choices_cost_the_same_number_of_database_commands_for_30_connections_as_for_3()
        {
            await GivenConnectionsWithAFieldAndADefault(from: 101, count: 3);
            await WhenAsked(Alex, ChoicesQuestion);
            commands.Count = 0;
            var few = await WhenAsked(Alex, ChoicesQuestion);
            var commandsForFew = commands.Count;
            await GivenConnectionsWithAFieldAndADefault(from: 104, count: 27);
            commands.Count = 0;

            var many = await WhenAsked(Alex, ChoicesQuestion);

            var commandsForMany = commands.Count;
            using var _ = Assert.EnterMultipleScope();
            Assert.That(WithAFieldAndItsDefault(few), Is.EqualTo(3), "WHAT: the 3 choices are wrong. WHY: the cost counts only for a right answer. HOW: answer each connection with its field and default.");
            Assert.That(WithAFieldAndItsDefault(many), Is.EqualTo(30), "WHAT: the 30 choices are wrong. WHY: the cost counts only for a right answer. HOW: answer each connection with its field and default.");
            Assert.That(commandsForFew, Is.GreaterThan(0), "WHAT: no database command was counted. WHY: a count that sees nothing proves no cost. HOW: read through the database context whose commands are counted.");
            Assert.That(commandsForMany, Is.EqualTo(commandsForFew), $"WHAT: 30 connections took {commandsForMany} commands and 3 took {commandsForFew}. WHY: a command per connection makes every unit form slow. HOW: load fields and defaults for all connections at once.");
        }

        // --- Given ---

        private void GivenTheTrackerHasBoards(WorkTrackingSystems tracker)
        {
            var boards = tracker switch
            {
                WorkTrackingSystems.Jira => jira.As<IBoardInformationProvider>(),
                WorkTrackingSystems.AzureDevOps => azureDevOps.As<IBoardInformationProvider>(),
                WorkTrackingSystems.Linear => linear.As<IBoardInformationProvider>(),
                _ => serviceNow.As<IBoardInformationProvider>(),
            };
            boards.Setup(one => one.GetBoards(It.Is<WorkTrackingSystemConnection>(asked => asked.Id == Payments))).ReturnsAsync(TheBoards());
            boards.Setup(one => one.GetBoardInformation(It.Is<WorkTrackingSystemConnection>(asked => asked.Id == Payments), "b-2")).ReturnsAsync(TheSettings());
        }

        private static Board[] TheBoards() => [new() { Id = "b-1", Name = "Delivery" }, new() { Id = "b-2", Name = "Support" }];

        private static BoardInformation TheSettings() => new()
        {
            DataRetrievalValue = "project = PAY",
            WorkItemTypes = ["User Story", "Bug"],
            ToDoStates = ["New"],
            DoingStates = ["Active", "Review"],
            DoneStates = ["Closed"],
        };

        private Task GivenThreeConnections()
        {
            var payments = AConnection(Payments, "Payments", WorkTrackingSystems.Jira, "jira.cloud", Secret("Api Token", Sealed(StoredSecret)));
            payments.AdditionalFieldDefinitions.AddRange(
            [
                new AdditionalFieldDefinition { Id = 601, DisplayName = "Story Points", Reference = "customfield_1" },
                new AdditionalFieldDefinition { Id = 602, DisplayName = "Caused by", Reference = "customfield_2" },
                new AdditionalFieldDefinition { Id = 603, DisplayName = "Flagged", Reference = "flagged", IsPredefined = true },
            ]);
            payments.SetParentSourcesDefaultForTeams(ParentSources.Of([ParentSourceEntry.Field(602), ParentSourceEntry.TrackerParent]).List!);
            payments.SetParentSourcesDefaultForPortfolios(ParentSources.Of([ParentSourceEntry.TrackerParent]).List!);
            payments.DependencyFieldForPortfolios = 601;
            payments.SizeEstimateFieldForPortfolios = 602;
            payments.FeatureOwnerFieldForPortfolios = 603;
            payments.EstimationForTeams = new EstimationBundle(601, "points", false, []);
            payments.EstimationForPortfolios = new EstimationBundle(602, "size", true, ["S", "M", "L"]);

            return GivenConnections(
                payments,
                AConnection(Ideas, "Ideas", WorkTrackingSystems.Linear, "linear.apikey"),
                AConnection(Files, "Files", WorkTrackingSystems.Csv, "none"));
        }

        private async Task GivenConnectionsWithAFieldAndADefault(int from, int count)
        {
            foreach (var id in Enumerable.Range(from, count))
            {
                var connection = AConnection(id, $"Connection {id}", WorkTrackingSystems.Jira, "jira.cloud");
                connection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { Id = id + 1000, DisplayName = "Story Points", Reference = "customfield_1" });
                connection.DependencyFieldForPortfolios = id + 1000;
                connection.EstimationForTeams = new EstimationBundle(id + 1000, "points", false, []);
                await GivenConnections(connection);
            }
        }

        // --- When ---

        private Task<string> WhenTheBoardsAreAsked(ClaimsPrincipal who, int connection)
            => WhenAsked(who, BoardsQuestion, new Dictionary<string, object?> { ["id"] = connection });

        private Task<string> WhenTheBoardIsAsked(ClaimsPrincipal who, int connection, string board)
            => WhenAsked(who, BoardQuestion, new Dictionary<string, object?> { ["id"] = connection, ["board"] = board });

        private async Task<(string Boards, string Settings)> WhatRestReads(int connection, string board)
        {
            using var scope = TheHarness.NewScope();
            var rest = ActivatorUtilities.CreateInstance<WizardsController>(scope.ServiceProvider);
            var boards = (IEnumerable<Board>)((OkObjectResult)(await rest.GetBoards(connection)).Result!).Value!;
            var settings = (BoardInformation)((OkObjectResult)(await rest.GetBoardInformation(connection, board)).Result!).Value!;
            return (
                string.Join(", ", boards.Select(one => $"{one.Id} {one.Name}")),
                SettingsLine(settings.DataRetrievalValue, [settings.WorkItemTypes, settings.ToDoStates, settings.DoingStates, settings.DoneStates]));
        }

        // --- Reading the answer ---

        /// <summary>The boards in their order, or the whole answer when it holds none or also names a refusal.</summary>
        private static string BoardsIn(string answer)
            => JsonNode.Parse(answer)?["data"]?["connection"]?["boards"] is JsonObject payload && payload["boards"] is JsonArray boards && payload["refusal"] is null
                ? string.Join(", ", boards.Select(one => $"{one!["id"]} {one["name"]}"))
                : answer;

        private static string SettingsIn(string answer)
            => JsonNode.Parse(answer)?["data"]?["connection"]?["board"] is JsonObject payload && payload["board"] is JsonObject board && payload["refusal"] is null
                ? SettingsLine(
                    $"{board["dataRetrievalValue"]}",
                    [.. TheListsOfASettings.Select(list => board[list]!.AsArray().Select(one => $"{one}"))])
                : answer;

        /// <summary>Code, message, details and field of a refusal, or the whole answer when it was not refused or also holds what was asked.</summary>
        private static string RefusedIn(string answer, string asked)
            => JsonNode.Parse(answer)?["data"]?["connection"]?[asked] is JsonObject payload && payload["refusal"] is JsonObject refusal && payload[asked] is null
                ? $"{refusal["code"]} | {refusal["message"]} | {refusal["technicalDetails"]} | {refusal["field"]}"
                : answer;

        private static string SettingsLine(string query, IEnumerable<string>[] lists)
            => string.Join(" | ", [query, .. lists.Select(list => string.Join(", ", list))]);

        /// <summary>The supported defaults are a set, so their order says nothing.</summary>
        private static string? InOneOrder(JsonNode? connections)
        {
            if (connections is not JsonArray listed)
            {
                return null;
            }

            foreach (var one in listed)
            {
                one!["supportedDefaults"] = new JsonArray([.. one["supportedDefaults"]!.AsArray().Select(name => $"{name}").Order(StringComparer.Ordinal).Select(name => JsonValue.Create(name))]);
            }

            return listed.ToJsonString();
        }

        private static int WithAFieldAndItsDefault(string answer)
            => JsonNode.Parse(answer)?["data"]?["connectionChoices"] is JsonArray listed
                ? listed.Count(one => one!["additionalFields"]!.AsArray().Count == 1
                    && one["defaults"]?["dependencyFieldForNonLeafUnits"]?.GetValue<int>() == one["id"]!.GetValue<int>() + 1000)
                : 0;

        private int TrackerCalls()
            => jira.Invocations.Count + azureDevOps.Invocations.Count + linear.Invocations.Count + serviceNow.Invocations.Count;

        private sealed class TrackerRefusalException(ConnectionValidationResult verdict) : WorkTrackingReadException(verdict);

        private sealed class CommandsCounted : DbCommandInterceptor
        {
            private int count;

            public int Count
            {
                get => Volatile.Read(ref count);
                set => Volatile.Write(ref count, value);
            }

            public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
            {
                Interlocked.Increment(ref count);
                return result;
            }

            public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
            {
                Interlocked.Increment(ref count);
                return ValueTask.FromResult(result);
            }
        }
    }
}
