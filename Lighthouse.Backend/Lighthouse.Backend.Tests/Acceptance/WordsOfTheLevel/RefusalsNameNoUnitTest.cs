using System.Net;
using System.Text;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Validation;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Jira;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Linear;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.ServiceNow;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.Logging;
using Moq;
using Moq.Protected;

namespace Lighthouse.Backend.Tests.Acceptance.WordsOfTheLevel
{
    public class RefusalsNameNoUnitTest
    {
        private const string NothingFound = "No items were found for this configuration.";

        private const string ValidationFailed = "Validation failed due to an unexpected error.";

        private const string Table = "task";

        private const string LinearTeamName = "Demo";

        [Test]
        public async Task Say_that_no_items_were_found_when_Jira_holds_none_for_an_upper_unit()
        {
            var jira = JiraConnectorTestSetup.AConnectorOver(AJiraWhoseSearch(
                () => Json("{\"startAt\":0,\"maxResults\":50,\"total\":0,\"issues\":[]}")));

            var result = await jira.ValidatePortfolioSettings(JiraConnectorTestSetup.APortfolioOnJiraCloud().OnItsConnection());

            ThenItSays(result, NothingFound);
        }

        [Test]
        public async Task Say_that_validation_failed_when_Jira_cannot_be_reached_for_an_upper_unit()
        {
            var jira = JiraConnectorTestSetup.AConnectorOver(AJiraWhoseSearch(
                () => throw new HttpRequestException("No such host is known.")));

            var result = await jira.ValidatePortfolioSettings(JiraConnectorTestSetup.APortfolioOnJiraCloud().OnItsConnection());

            ThenItSays(result, ValidationFailed);
        }

        [Test]
        public async Task Say_that_no_items_were_found_when_Linear_holds_none_for_a_leaf_unit()
        {
            var linear = ALinearThatAnswers(() => Json(
                "{\"data\":{\"teams\":{\"nodes\":[{\"id\":\"team-1\",\"name\":\"Demo\"}],\"pageInfo\":{\"hasNextPage\":false}},"
                + "\"team\":{\"id\":\"team-1\",\"name\":\"Demo\",\"issues\":{\"nodes\":[],\"pageInfo\":{\"hasNextPage\":false}}}}}"));

            var result = await linear.ValidateTeamSettings(ALeafUnitOnLinear().OnItsConnection());

            ThenItSays(result, NothingFound);
        }

        [Test]
        public async Task Say_that_no_items_were_found_when_Linear_holds_none_for_an_upper_unit()
        {
            var linear = ALinearThatAnswers(() => Json("{\"data\":{\"projects\":{\"nodes\":[],\"pageInfo\":{\"hasNextPage\":false}}}}"));

            var result = await linear.ValidatePortfolioSettings(AnUpperUnitOnLinear().OnItsConnection());

            ThenItSays(result, NothingFound);
        }

        [Test]
        public async Task Say_that_validation_failed_when_Linear_cannot_answer_for_a_leaf_unit()
        {
            var linear = ALinearThatAnswers(() => new HttpResponseMessage(HttpStatusCode.InternalServerError));

            var result = await linear.ValidateTeamSettings(ALeafUnitOnLinear().OnItsConnection());

            ThenItSays(result, ValidationFailed);
        }

        [Test]
        public async Task Say_that_validation_failed_when_Linear_cannot_answer_for_an_upper_unit()
        {
            var linear = ALinearThatAnswers(() => new HttpResponseMessage(HttpStatusCode.InternalServerError));

            var result = await linear.ValidatePortfolioSettings(AnUpperUnitOnLinear().OnItsConnection());

            ThenItSays(result, ValidationFailed);
        }

        [Test]
        public async Task Say_that_no_items_were_found_when_Azure_DevOps_holds_none_for_a_leaf_unit()
        {
            var (azureDevOps, leafUnit, _) = AzureDevOpsOrganisation.AnAzureDevOpsThatHolds();

            var result = await azureDevOps.ValidateTeamSettings(leafUnit.OnItsConnection());

            ThenItSays(result, NothingFound);
        }

        [Test]
        public async Task Say_that_no_items_were_found_when_Azure_DevOps_holds_none_for_an_upper_unit()
        {
            var (azureDevOps, upperUnit, _) = AzureDevOpsOrganisation.AnAzureDevOpsPortfolioThatHolds();

            var result = await azureDevOps.ValidatePortfolioSettings(upperUnit.OnItsConnection());

            ThenItSays(result, NothingFound);
        }

        [Test]
        public async Task Say_that_validation_failed_when_Azure_DevOps_cannot_be_asked_for_a_leaf_unit()
        {
            var (azureDevOps, leafUnit, organisation) = AzureDevOpsOrganisation.AnAzureDevOpsThatHolds();
            organisation.RejectTheQuery = true;

            var result = await azureDevOps.ValidateTeamSettings(leafUnit.OnItsConnection());

            ThenItSays(result, ValidationFailed);
        }

        [Test]
        public async Task Say_that_validation_failed_when_Azure_DevOps_cannot_be_asked_for_an_upper_unit()
        {
            var (azureDevOps, upperUnit, organisation) = AzureDevOpsOrganisation.AnAzureDevOpsPortfolioThatHolds();
            organisation.RejectTheQuery = true;

            var result = await azureDevOps.ValidatePortfolioSettings(upperUnit.OnItsConnection());

            ThenItSays(result, ValidationFailed);
        }

        [Test]
        public async Task Tell_how_to_go_on_without_naming_a_unit_when_Jira_hides_the_filter_behind_a_board()
        {
            var jira = JiraConnectorTestSetup.AConnectorOver(AJiraWhoseBoardFilterIsHidden());
            var connection = JiraConnectorTestSetup.ATeamOnJiraCloud().StoredOn;

            var refusal = await Assert.ThrowsAsync<JiraReadException>(async () => await jira.GetBoardInformation(connection, "42"));

            ThenItSays(refusal!.Verdict,
                "Lighthouse could not read the filter behind this board. Jira answered 403 (Forbidden). The account this connection signs in with may not have permission to see that saved filter - a board stays visible even when the filter behind it is shared with a smaller group. Ask a Jira administrator to share filter 10001 with that account, or configure a JQL query instead of a board.");
        }

        [Test]
        public void Ask_for_work_item_types_without_naming_a_unit_when_ServiceNow_is_given_none()
        {
            var result = ServiceNowTeamQueryVerdict.FromMissingWorkItemTypes();

            ThenItSays(result,
                "No work item types are named, so nothing would be read. Enter them as work item types, using the system names ServiceNow stores — 'change_request', not 'Change Request'.");
        }

        [Test]
        public void Ask_for_a_query_without_naming_a_unit_when_ServiceNow_is_given_none()
        {
            var result = ServiceNowTeamQueryVerdict.FromMissingQuery();

            ThenItSays(result,
                "No ServiceNow query is set. Enter the encoded query that selects the records, for example 'assignment_group.name=Service Desk^active=true'.");
        }

        [Test]
        public void Say_that_nothing_would_be_synced_when_a_ServiceNow_table_is_not_work()
        {
            var result = ServiceNowTeamQueryVerdict.FromClassTableProbe(
                "sys_user", Table, HttpStatusCode.OK, carriesRecords: true, recordsTheInstanceHolds: 5, visibleRowCount: 1);

            ThenItSays(result,
                "'sys_user' is a real table on this instance and holds records, but none of them are work: nothing of that kind sits under 'task', which is where Lighthouse reads every ServiceNow record from. Nothing of that kind would be synced, and nothing would say so. Name kinds of work instead — 'incident', 'change_request', 'problem', 'sc_task' and their siblings all qualify; a table like 'sys_user' or 'cmdb_ci' does not.");
        }

        [Test]
        public void Say_what_the_sync_would_leave_out_when_ServiceNow_hides_a_kind_of_work()
        {
            var result = ServiceNowTeamQueryVerdict.FromWorkHierarchyProbe(
                "problem", Table, HttpStatusCode.OK, carriesRecords: true, recordsTheInstanceHolds: 32, visibleRowCount: 0);

            ThenItSays(result,
                "ServiceNow says it holds records of the kind 'problem', but this account was shown none of them. Either it lacks read access to 'problem' — grant the matching per-table role — or every one of those records is hidden from it by a record-level rule. Until one of those changes, the sync would run as though that kind of work did not exist.");
        }

        [Test]
        public void Name_no_unit_when_a_ServiceNow_query_selects_the_whole_table()
        {
            var result = ServiceNowTeamQueryVerdict.FromTeamProbe(Table, matchedCount: 96, tableTotalCount: 96);

            ThenItSays(result,
                "This query selects every record in 'task'. ServiceNow drops a query term naming a field the table does not have and answers with the whole table in silence, so either a field name is misspelled or the query genuinely selects the entire table. Check the field names before saving.");
        }

        [Test]
        public void Say_that_a_ServiceNow_board_can_no_longer_be_used()
        {
            var result = ServiceNowBoardVerdict.FromBoardRead(HttpStatusCode.OK, carriesRecords: true, boardCount: 0, Table);

            ThenItSays(result,
                "This ServiceNow board can no longer be used. Lighthouse can only use a board that is active and carries both a table and a filter, and this one no longer does — its table or its filter was cleared, it was deactivated, or it stopped being shared with the account this connection signs in with. Set a table and a filter on it in ServiceNow, or pick another board.");
        }

        [Test]
        public async Task Say_that_ServiceNow_cannot_feed_an_upper_level()
        {
            var serviceNow = new ServiceNowWorkTrackingConnector(
                Mock.Of<ILogger<ServiceNowWorkTrackingConnector>>(),
                Mock.Of<IWorkTrackingAuthStrategyFactory>(),
                Mock.Of<HttpMessageHandler>());
            var upperUnit = new Portfolio { Name = "Upper", StoredOn = new WorkTrackingSystemConnection { WorkTrackingSystem = WorkTrackingSystems.ServiceNow } };

            var result = await serviceNow.ValidatePortfolioSettings(upperUnit.OnItsConnection());

            ThenItSays(result,
                "ServiceNow cannot feed this level, and that is not planned. ServiceNow's ITSM tables carry no parent record that Lighthouse could forecast over: parent references sit empty in practice, and the project, portfolio and demand tables are not exposed to reporting credentials. Rather than show you a forecast it cannot compute, Lighthouse declines. Use another work tracking system for this level.");
        }

        private static void ThenItSays(ConnectionValidationResult result, string sentence)
        {
            Assert.That(result.Message, Is.EqualTo(sentence),
                "A refusal is read on every level, so it must name no unit. Say the agreed sentence.");
        }

        private static HttpResponseMessage Json(string body)
        {
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        }

        private static HttpMessageHandler AJiraWhoseSearch(Func<HttpResponseMessage> answersSearch)
        {
            return AHandler(request =>
            {
                var path = request.RequestUri?.AbsolutePath ?? string.Empty;

                if (path.Contains("/search", StringComparison.Ordinal))
                {
                    return answersSearch();
                }

                return Json(path switch
                {
                    _ when path.EndsWith("rest/api/2/serverInfo", StringComparison.Ordinal) => "{\"deploymentType\":\"Server\"}",
                    _ when path.EndsWith("rest/api/latest/field", StringComparison.Ordinal) => "[]",
                    _ when JiraWireFormat.TheNameListAnsweredAt(path) is { } theNameList => theNameList,
                    _ => "{}",
                });
            });
        }

        private static HttpMessageHandler AJiraWhoseBoardFilterIsHidden()
        {
            return AHandler(request =>
            {
                var path = request.RequestUri?.AbsolutePath ?? string.Empty;

                if (path.Contains("/filter/", StringComparison.Ordinal))
                {
                    return new HttpResponseMessage(HttpStatusCode.Forbidden);
                }

                return Json(path.EndsWith("/configuration", StringComparison.Ordinal)
                    ? "{\"columnConfig\":{\"columns\":[]},\"filter\":{\"id\":\"10001\"}}"
                    : "{}");
            });
        }

        private static HttpMessageHandler AHandler(Func<HttpRequestMessage, HttpResponseMessage> answer)
        {
            var handler = new Mock<HttpMessageHandler>();
            handler.Protected()
                .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
                .Returns<HttpRequestMessage, CancellationToken>((request, _) => Task.FromResult(answer(request)));

            return handler.Object;
        }

        private static LinearWorkTrackingConnector ALinearThatAnswers(Func<HttpResponseMessage> answer)
        {
            return new LinearWorkTrackingConnector(
                Mock.Of<ILogger<LinearWorkTrackingConnector>>(),
                new FakeCryptoService(),
                AHandler(_ => answer()));
        }

        private static Team ALeafUnitOnLinear()
        {
            return new Team { Name = "Leaf", DataRetrievalValue = LinearTeamName, StoredOn = ALinearConnection() };
        }

        private static Portfolio AnUpperUnitOnLinear()
        {
            return new Portfolio { Name = "Upper", StoredOn = ALinearConnection() };
        }

        private static WorkTrackingSystemConnection ALinearConnection()
        {
            var connection = new WorkTrackingSystemConnection { WorkTrackingSystem = WorkTrackingSystems.Linear, Name = "Linear" };
            connection.Options.Add(new WorkTrackingSystemConnectionOption { Key = LinearWorkTrackingOptionNames.ApiKey, Value = "made-up-key", IsSecret = true });

            return connection;
        }
    }
}
