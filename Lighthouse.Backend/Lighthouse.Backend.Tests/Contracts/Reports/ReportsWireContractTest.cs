using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Modules.Reports.Application;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;

namespace Lighthouse.Backend.Tests.Contracts.Reports
{
    /// <summary>
    /// What a caller is told on the wire about a Team's reports: who may make or see one, how a request the route
    /// cannot read is answered, and what status a refusal carries. What a report is made of is asserted at the port.
    /// </summary>
    public class ReportsWireContractTest : WireContractTest
    {
        private const string LaterTemplate = "signal";

        private const string EngagementStart = "Then & Now — engagement start";

        private const string BulkCreation = "/api/latest/reports/bulk";

        private const string BulkRemoval = "/api/latest/reports/bulk-removal";

        private static readonly string[] OnlyOceanExplorer = ["Ocean Explorer"];

        private static readonly string[] OnlyLightspeed = ["Lightspeed"];

        private const string TheAnswerTheBrowserIsCheckedAgainst = "Lighthouse.Frontend/src/tests/bulkCreationAnswer.json";

        private static readonly string[] IdsThatDifferPerDatabase = ["ownerId", "reportId"];

        private DateTimeOffset scenarioStartedAt;

        private bool premium;

        protected override WebApplicationFactory<Program> AdjustTheHost(TestWebApplicationFactory<Program> unchanged)
            => TestWebApplicationFactory<Program>.WithTestAuthentication(unchanged)
            .WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            {
                var licence = new Mock<ILicenseService>();
                licence.Setup(service => service.CanUsePremiumFeatures()).Returns(() => premium);
                services.RemoveAll<ILicenseService>();
                services.AddScoped(_ => licence.Object);
            }));

        [SetUp]
        public void NoteWhenTheScenarioStarted()
        {
            scenarioStartedAt = DateTimeOffset.UtcNow;
            premium = false;
        }

        [Test]
        public async Task A_Team_admin_creates_a_report_and_a_reader_of_the_Team_reads_it_but_is_forbidden_to_create_one()
        {
            var team = await ATeam();
            var request = AReportEndingOn(await TodayOf(team));

            using var created = await Send(Client.AsTeamAdmin(team), HttpMethod.Post, ReportsOf(team), request);
            var createdBody = await created.Content.ReadAsStringAsync();
            using var refused = await Send(Client.AsTeamViewer(team), HttpMethod.Post, ReportsOf(team), request);
            using var listed = await Client.AsTeamViewer(team).GetAsync(ReportsOf(team));
            var listedReports = JsonElement.Parse(await listed.Content.ReadAsStringAsync()).GetProperty("reports").EnumerateArray().ToList();
            var names = listedReports.Select(report => report.GetProperty("name").GetString()).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(created.StatusCode, Is.EqualTo(HttpStatusCode.Created), $"WHAT: the Team admin's create was answered {(int)created.StatusCode}: {createdBody}. WHY: an admin of the Team makes its reports. HOW: answer 201.");
                Assert.That(created.Headers.Location?.ToString(), Does.EndWith($"{ReportsOf(team)}/{JsonElement.Parse(createdBody).GetProperty("id").GetInt32()}"), "WHAT: the created report names no place. WHY: a created resource says where it lives. HOW: answer the report's address as the location.");
                Assert.That(refused.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden), $"WHAT: a reader's create was answered {(int)refused.StatusCode}. WHY: making a report takes write access on the Team. HOW: guard the POST with write access on the Team named in the route.");
                Assert.That(listed.StatusCode, Is.EqualTo(HttpStatusCode.OK), "WHAT: the reader could not read the list. WHY: every reader of the Team sees its reports, so the refusal above is about writing. HOW: guard the GET with read access only.");
                Assert.That(names, Is.EqualTo(new[] { EngagementStart }), "WHAT: the refused create left a report behind, or the made one is missing. WHY: a refused request changes nothing. HOW: refuse before writing.");
                Assert.That(listedReports.Select(report => report.TryGetProperty("ownerName", out _)), Has.All.False, "WHAT: the Team's own list names the owner. WHY: older clients read this list and it must not gain a member. HOW: write no ownerName when it is not set.");
            }
        }

        // Without a role on the Team, its reports are not there at all, the way the Team itself is not.
        [Test]
        public async Task Somebody_with_no_role_on_the_Team_cannot_see_that_it_has_reports()
        {
            var team = await ATeam();
            var reportId = await AReportOf(team);

            using var list = await Client.AsViewer().GetAsync(ReportsOf(team));
            using var report = await Client.AsViewer().GetAsync($"{ReportsOf(team)}/{reportId}");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(list.StatusCode, Is.EqualTo(HttpStatusCode.NotFound), $"WHAT: the list was answered {(int)list.StatusCode} to somebody with no role. WHY: a Team they cannot see has no reports for them. HOW: answer 404.");
                Assert.That(report.StatusCode, Is.EqualTo(HttpStatusCode.NotFound), $"WHAT: the report was answered {(int)report.StatusCode} to somebody with no role. WHY: a Team they cannot see has no reports for them. HOW: answer 404.");
            }
        }

        // Now follows Then's length; a reader cannot change it in the address, not even for one view.
        [Test]
        public async Task A_read_report_names_its_Now_and_how_long_ago_Then_ended_and_a_Now_length_in_the_address_changes_nothing()
        {
            var team = await ATeam();
            var thenEnd = DateOnly.Parse(await TodayOf(team), CultureInfo.InvariantCulture).AddDays(-30);
            using var created = await Send(Client.AsTeamAdmin(team), HttpMethod.Post, ReportsOf(team), AReportEndingOn(thenEnd.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)));
            var reportId = JsonElement.Parse(await created.Content.ReadAsStringAsync()).GetProperty("id").GetInt32();

            using var read = await Client.AsTeamViewer(team).GetAsync($"{ReportsOf(team)}/{reportId}?nowLengthDays=7");
            var body = await read.Content.ReadAsStringAsync();
            Assert.That(read.StatusCode, Is.EqualTo(HttpStatusCode.OK), $"WHAT: the report was answered {(int)read.StatusCode}: {body}. WHY: a reader of the Team reads its reports. HOW: answer 200.");
            var thenAndNow = JsonElement.Parse(body).GetProperty("thenAndNow");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(thenAndNow.GetProperty("nowWindow").GetProperty("lengthDays").GetInt32(), Is.EqualTo(90), $"WHAT: Now is not as long as Then: {body}. WHY: nothing in the address changes Now. HOW: bind no Now length on the read route.");
                Assert.That(thenAndNow.GetProperty("daysSinceThenEnded").GetInt32(), Is.EqualTo(30), $"WHAT: the report does not say Then ended 30 days ago: {body}. WHY: the page words how far back Then lies from it. HOW: answer daysSinceThenEnded.");
            }
        }

        // The operator learns why a report will not open; the name a coach gave it never reaches the log.
        [Test]
        public async Task A_stored_report_of_a_type_this_version_does_not_know_is_answered_422_and_the_operator_is_warned_without_its_name()
        {
            var team = await ATeam();
            var reportId = await AReportOf(team);
            using (var scope = NewScope())
            {
                await scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Database
                    .ExecuteSqlRawAsync("UPDATE \"Reports\" SET \"TemplateKey\" = {0} WHERE \"Id\" = {1}", LaterTemplate, reportId);
            }

            using var opened = await Client.AsTeamAdmin(team).GetAsync($"{ReportsOf(team)}/{reportId}");
            var openedBody = await opened.Content.ReadAsStringAsync();
            var problems = (await TheProblemsRaisedHere())
                .Where(problem => problem.GetProperty("level").GetString() == "Warning" && (problem.GetProperty("message").GetString() ?? string.Empty).Contains(LaterTemplate))
                .Select(problem => problem.GetProperty("message").GetString())
                .ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(opened.StatusCode, Is.EqualTo(HttpStatusCode.UnprocessableEntity), $"WHAT: a report this version cannot read was answered {(int)opened.StatusCode}: {openedBody}. WHY: it is refused, not crashed on. HOW: answer 422 for an unsupported type.");
                Assert.That(JsonElement.Parse(openedBody).GetProperty("code").GetString(), Is.EqualTo("template-not-supported"), "WHAT: the refusal does not name why. WHY: the client matches on the code. HOW: answer the problem code.");
                Assert.That(problems, Is.Not.Empty, "WHAT: nothing tells the operator why the report will not open. WHY: the operator must learn of a row this version cannot read. HOW: log a warning naming the type.");
                Assert.That(problems, Has.None.Contains(EngagementStart), "WHAT: the warning names the report. WHY: the name a coach gave it never reaches the log. HOW: log the id and type only.");
            }
        }

        // A create that cannot even name its Then window is a 400 that stores nothing, never a 500.
        [TestCase("thenEndDate", null)]
        [TestCase("thenLengthDays", null)]
        [TestCase("thenEndDate", "2026-02-30")]
        [TestCase("thenLengthDays", "ninety")]
        public async Task A_create_without_a_readable_Then_window_is_answered_400_and_stores_nothing(string member, string? sent)
        {
            var team = await ATeam();
            var request = AReportEndingOn(await TodayOf(team));
            var thenAndNow = request["thenAndNow"]!.AsObject();
            thenAndNow.Remove(member);
            if (sent is not null)
            {
                thenAndNow[member] = sent;
            }

            using var refused = await Send(Client.AsTeamAdmin(team), HttpMethod.Post, ReportsOf(team), request);
            var answer = await refused.Content.ReadAsStringAsync();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refused.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), $"WHAT: a create whose {member} reads {sent ?? "nothing"} was answered {(int)refused.StatusCode}: {answer}. WHY: a Then window the route cannot read is the caller's mistake. HOW: answer 400.");
                Assert.That(await StoredReports(), Is.Zero, "WHAT: a refused create stored a report. WHY: a refused request changes nothing. HOW: refuse before writing.");
            }
        }

        // The wizard offers the earliest start again with the refusal, so the coach can pick a day that is kept.
        [Test]
        public async Task A_Then_reaching_past_the_kept_history_is_answered_400_naming_the_earliest_start()
        {
            var team = await ATeam();
            using var templatesResponse = await Client.AsTeamAdmin(team).GetAsync($"{ReportsOf(team)}/templates");
            var templates = JsonElement.Parse(await templatesResponse.Content.ReadAsStringAsync());
            var today = DateOnly.Parse(templates.GetProperty("today").GetString()!, System.Globalization.CultureInfo.InvariantCulture);
            var request = AReportEndingOn(today.AddDays(-400).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture));

            using var refused = await Send(Client.AsTeamAdmin(team), HttpMethod.Post, ReportsOf(team), request);
            var problem = JsonElement.Parse(await refused.Content.ReadAsStringAsync());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refused.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), $"WHAT: a Then before the kept history was answered {(int)refused.StatusCode}: {problem}. WHY: the window is the caller's mistake. HOW: answer 400.");
                Assert.That(problem.GetProperty("code").GetString(), Is.EqualTo("then-before-cutoff"), "WHAT: the refusal does not name why. WHY: the client matches on the code. HOW: answer the problem code.");
                Assert.That(problem.GetProperty("earliestStart").GetString(), Is.EqualTo(templates.GetProperty("earliestStart").GetString()), "WHAT: the refusal names no earliest start, or another one than the types of report offer. WHY: the coach is told the first day Then may start. HOW: add the owner's earliest start to the problem.");
            }
        }

        // Deleting takes write access on the owner named in the route; the service only says done or no such report.
        [Test]
        public async Task A_reader_of_the_Team_is_forbidden_to_delete_its_report_and_an_admins_delete_is_204_then_404()
        {
            var team = await ATeam();
            var reportId = await AReportOf(team);
            var address = $"{ReportsOf(team)}/{reportId}";

            using var refused = await Client.AsTeamViewer(team).DeleteAsync(address);
            using var kept = await Client.AsTeamViewer(team).GetAsync(address);
            using var deleted = await Client.AsTeamAdmin(team).DeleteAsync(address);
            using var again = await Client.AsTeamAdmin(team).DeleteAsync(address);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refused.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden), $"WHAT: a reader's delete was answered {(int)refused.StatusCode}. WHY: deleting a report takes write access on the Team. HOW: guard the DELETE with write access on the Team named in the route.");
                Assert.That(kept.StatusCode, Is.EqualTo(HttpStatusCode.OK), "WHAT: the report is gone after a refused delete. WHY: a refused request changes nothing. HOW: refuse before deleting.");
                Assert.That(deleted.StatusCode, Is.EqualTo(HttpStatusCode.NoContent), $"WHAT: the admin's delete was answered {(int)deleted.StatusCode}. WHY: a delete answers nothing back. HOW: answer 204 when the service deleted it.");
                Assert.That(again.StatusCode, Is.EqualTo(HttpStatusCode.NotFound), $"WHAT: a second delete was answered {(int)again.StatusCode}. WHY: the report is no longer there. HOW: answer 404 when the service finds no such report.");
            }
        }

        // Editing takes write access on the owner named in the route; the edit carries the version it was made on.
        [Test]
        public async Task A_reader_of_the_Team_is_forbidden_to_edit_its_report_and_an_admins_edit_is_200()
        {
            var team = await ATeam();
            var address = $"{ReportsOf(team)}/{await AReportOf(team)}";
            using var read = await Client.AsTeamAdmin(team).GetAsync(address);
            var edit = new JsonObject
            {
                ["name"] = "Lightspeed engagement — since August",
                ["shownMetricKeys"] = new JsonArray("cycle-time"),
                ["concurrencyToken"] = JsonElement.Parse(await read.Content.ReadAsStringAsync()).GetProperty("concurrencyToken").GetString(),
            };

            using var refused = await Send(Client.AsTeamViewer(team), HttpMethod.Put, address, edit);
            using var saved = await Send(Client.AsTeamAdmin(team), HttpMethod.Put, address, edit);
            var body = await saved.Content.ReadAsStringAsync();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refused.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden), $"WHAT: a reader's edit was answered {(int)refused.StatusCode}. WHY: editing a report takes write access on the Team. HOW: guard the PUT with write access on the Team named in the route.");
                Assert.That(saved.StatusCode, Is.EqualTo(HttpStatusCode.OK), $"WHAT: the admin's edit was answered {(int)saved.StatusCode}: {body}. WHY: an admin of the Team edits its reports, and the edit names the version it was made on. HOW: bind name, shownMetricKeys and concurrencyToken and answer 200.");
                Assert.That(saved.StatusCode == HttpStatusCode.OK ? JsonElement.Parse(body).GetProperty("name").GetString() : null, Is.EqualTo("Lightspeed engagement — since August"), "WHAT: the saved report does not carry the new name. WHY: the answer is the edited report. HOW: answer the report the service saved.");
            }
        }

        [Test]
        public async Task A_reader_of_the_Portfolio_reads_its_report_but_is_forbidden_to_create_or_delete_one()
        {
            var portfolio = await APortfolio();

            // Asked before the Portfolio holds a report, so the Community cap of one report cannot be what refuses it.
            var today = await PortfolioTodayOf(portfolio);
            using var refusedCreate = await Send(Client.AsPortfolioViewer(portfolio), HttpMethod.Post, ReportsOfPortfolio(portfolio), AReportEndingOn(today));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusedCreate.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden), $"WHAT: a reader's create was answered {(int)refusedCreate.StatusCode}. WHY: creating a report takes write access on the Portfolio. HOW: guard the POST with write access on the Portfolio named in the route.");
                Assert.That(await StoredReports(), Is.Zero, "WHAT: a refused create stored a report. WHY: a refused request changes nothing. HOW: refuse before creating.");
            }

            var address = $"{ReportsOfPortfolio(portfolio)}/{await AReportOfPortfolio(portfolio)}";
            using var refused = await Client.AsPortfolioViewer(portfolio).DeleteAsync(address);
            using var kept = await Client.AsPortfolioViewer(portfolio).GetAsync(address);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refused.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden), $"WHAT: a reader's delete was answered {(int)refused.StatusCode}. WHY: deleting a report takes write access on the Portfolio. HOW: guard the DELETE with write access on the Portfolio named in the route.");
                Assert.That(kept.StatusCode, Is.EqualTo(HttpStatusCode.OK), "WHAT: the report is gone after a refused delete. WHY: a refused request changes nothing. HOW: refuse before deleting.");
            }
        }

        // Creating for several owners at once is a Premium feature: a Community instance is refused the whole run before any owner is reached.
        [Test]
        public async Task A_bulk_run_on_a_Community_instance_is_answered_403_and_stores_nothing()
        {
            var team = await ATeam();
            var run = AReportEndingOn(await TodayOf(team));
            run["owners"] = new JsonArray(new JsonObject { ["ownerKind"] = "Team", ["ownerId"] = team });

            using var refused = await Send(Client.AsTeamAdmin(team), HttpMethod.Post, BulkCreation, run);
            var answer = await refused.Content.ReadAsStringAsync();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refused.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden), $"WHAT: a bulk run without a Premium licence was answered {(int)refused.StatusCode}: {answer}. WHY: creating for several owners at once is a Premium feature. HOW: guard the bulk route with the Premium licence.");
                Assert.That(await StoredReports(), Is.Zero, "WHAT: a refused run stored a report. WHY: a refused request changes nothing. HOW: refuse before the run starts.");
            }
        }

        // The browser's result dialog is tested against a copy of this answer, so the copy has to stay what the server really sends.
        [Test]
        public async Task A_bulk_run_answers_what_the_browsers_result_dialog_is_tested_against()
        {
            premium = true;
            var today = await TodayOnTheInstance();
            var zenith = await ATeam("Zenith", keepsFinishedItemsForDays: 3650);
            var apollo = await APortfolio("Apollo", keepsFinishedItemsForDays: today.DayNumber - new DateOnly(2026, 7, 30).DayNumber);
            var run = AReportEndingOn("2026-07-29");
            run["owners"] = new JsonArray(
                new JsonObject { ["ownerKind"] = "Team", ["ownerId"] = zenith },
                new JsonObject { ["ownerKind"] = "Portfolio", ["ownerId"] = apollo });

            using var response = await Send(Client.AsSystemAdmin(), HttpMethod.Post, BulkCreation, run);
            var answer = await response.Content.ReadAsStringAsync();
            var copy = await File.ReadAllTextAsync(Path.Combine(RepositoryRoot(), TheAnswerTheBrowserIsCheckedAgainst.Replace('/', Path.DirectorySeparatorChar)));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), $"WHAT: the bulk run was answered {(int)response.StatusCode}: {answer}. WHY: a Premium instance runs it for every owner named. HOW: answer 200 with one outcome per owner.");
                Assert.That(WithTheIdsBlanked(answer), Is.EqualTo(WithTheIdsBlanked(copy)), $"WHAT: the answer differs from {TheAnswerTheBrowserIsCheckedAgainst}. WHY: the browser's result dialog is tested against that copy. HOW: change the copy together with the answer, or keep the answer's names and formats.");
            }
        }

        // Removing several reports at once stays open without a Premium licence, and the caller's right is checked per report's owner.
        [Test]
        public async Task A_bulk_removal_on_a_Community_instance_answers_each_report_and_keeps_the_one_the_caller_only_reads()
        {
            var lightspeed = await ATeam();
            var zenith = await ATeam("Zenith");
            var onLightspeed = await AReportOf(lightspeed);
            var onZenith = await AReportOf(zenith);
            var removal = new JsonObject { ["reportIds"] = new JsonArray(onLightspeed, onZenith) };

            using var response = await Send(Client.AsTeamAdmin(lightspeed), HttpMethod.Post, BulkRemoval, removal);
            var answer = await response.Content.ReadAsStringAsync();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), $"WHAT: a bulk removal on a Community instance was answered {(int)response.StatusCode}: {answer}. WHY: removing reports needs no Premium licence. HOW: leave the bulk-removal route without the Premium guard and answer 200 with one outcome per report.");
                Assert.That(JsonNode.Parse(answer)!.ToJsonString(), Is.EqualTo($$"""{"outcomes":[{"reportId":{{onLightspeed}},"status":"removed","code":null},{"reportId":{{onZenith}},"status":"notRemoved","code":"not-admin"}]}"""), "WHAT: the removal answer has other names, values or order. WHY: the browser's result dialog reads reportId, status and code per report, in the order asked. HOW: answer each report with the caller's write access on its own owner.");
                Assert.That(await StoredReports(), Is.EqualTo(1), "WHAT: the report on the Team the caller does not administer was removed, or the other was kept. WHY: each report is removed only with write access on its own owner. HOW: check write access on the owner the server finds for each report.");
            }
        }

        private async Task<DateOnly> TodayOnTheInstance()
        {
            using var response = await Client.AsSystemAdmin().GetAsync("/api/latest/reports/creation-options");
            return DateOnly.Parse(JsonElement.Parse(await response.Content.ReadAsStringAsync()).GetProperty("today").GetString()!, CultureInfo.InvariantCulture);
        }

        private static string WithTheIdsBlanked(string answer)
        {
            var blanked = JsonNode.Parse(answer)!;
            foreach (var outcome in blanked["outcomes"]!.AsArray().OfType<JsonObject>())
            {
                foreach (var id in IdsThatDifferPerDatabase.Where(id => outcome[id] is not null))
                {
                    outcome[id] = 0;
                }
            }

            return blanked.ToJsonString();
        }

        /// <summary>The checkout's root, where the answers shared with the browser's tests live.</summary>
        private static string RepositoryRoot()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Lighthouse.sln")))
            {
                directory = directory.Parent;
            }

            return Directory.GetParent(directory?.FullName ?? throw new InvalidOperationException("Lighthouse.sln could not be found to anchor the answers shared with the browser."))!.FullName;
        }

        // Which owners a caller may read is decided in the route; the creation options must not offer the others.
        [Test]
        public async Task The_creation_options_leave_out_an_owner_the_caller_cannot_read()
        {
            var oceanExplorer = await APortfolio("Ocean Explorer");
            await APortfolio("Apollo");

            using var response = await Client.AsPortfolioViewer(oceanExplorer).GetAsync("/api/latest/reports/creation-options");
            var body = await response.Content.ReadAsStringAsync();
            var offered = JsonElement.Parse(body).GetProperty("owners").EnumerateArray()
                .Select(owner => owner.GetProperty("ownerName").GetString()).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), $"WHAT: the creation options were answered {(int)response.StatusCode}: {body}. WHY: every signed-in reader may start the bulk wizard. HOW: answer 200.");
                Assert.That(offered, Is.EqualTo(OnlyOceanExplorer), "WHAT: the options offer an owner the caller cannot read, or miss one it can. WHY: a reader only sees owners it may read. HOW: offer only the owners the caller's read access allows.");
            }
        }

        // Which owners a caller may read is decided in the route; the list of every report must not show the others.
        [Test]
        public async Task The_list_of_every_report_holds_only_the_owners_the_caller_can_read()
        {
            var lightspeed = await ATeam();
            var oceanExplorer = await APortfolio("Ocean Explorer");
            var apollo = await APortfolio("Apollo");
            await AReportOf(lightspeed);
            await AReportOfPortfolio(oceanExplorer);
            await AReportOfPortfolio(apollo);

            var portfolioReader = await OwnersInTheListOfEveryReport(Client.AsPortfolioViewer(oceanExplorer));
            var teamReader = await OwnersInTheListOfEveryReport(Client.AsTeamViewer(lightspeed));
            var noRole = await OwnersInTheListOfEveryReport(Client.AsViewer());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(portfolioReader, Is.EqualTo(OnlyOceanExplorer), "WHAT: a reader of one Portfolio sees reports of another Portfolio or a Team, or misses its own. WHY: a reader only sees owners it may read. HOW: list only the upper units and Teams the caller's read access allows.");
                Assert.That(teamReader, Is.EqualTo(OnlyLightspeed), "WHAT: a reader of one Team sees reports of a Portfolio, or misses its own. WHY: a reader only sees owners it may read. HOW: list only the Teams and upper units the caller's read access allows.");
                Assert.That(noRole, Is.Empty, "WHAT: somebody with no role sees reports. WHY: they may read no owner, and that is an empty list, not a failure. HOW: pass no owner on and answer 200 with no reports.");
            }
        }


        [TestCase("v1")]
        [TestCase("latest")]
        public async Task A_report_of_a_unit_two_levels_above_the_Teams_is_read_on_its_own_level_and_not_found_on_the_level_below(string version)
        {
            var (unit, report) = await AUnitTwoLevelsAboveTheTeamsWithAReport();
            var onItsLevel = $"/api/{version}/levels/3/units/{unit}/reports";
            var onTheLevelBelow = $"/api/{version}/levels/2/units/{unit}/reports";

            using var read = await Client.AsSystemAdmin().GetAsync($"{onItsLevel}/{report}");
            var readBody = await read.Content.ReadAsStringAsync();
            using var listed = await Client.AsSystemAdmin().GetAsync(onItsLevel);
            var listedBody = await listed.Content.ReadAsStringAsync();
            using var elsewhere = await Client.AsSystemAdmin().GetAsync($"{onTheLevelBelow}/{report}");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(read.StatusCode, Is.EqualTo(HttpStatusCode.OK), $"WHAT: GET {onItsLevel}/{report} was answered {(int)read.StatusCode}: {readBody}. WHY: a unit's report opens by the unit's level and number. HOW: serve the reports of a unit on any level under /levels/{{level}}/units/{{n}}/reports.");
                Assert.That(read.IsSuccessStatusCode && JsonElement.Parse(readBody).GetProperty("id").GetInt32() == report, Is.True, $"WHAT: the report read was {readBody}, not report {report}. WHY: the link opens that report. HOW: answer the report the route names.");
                Assert.That(listed.StatusCode, Is.EqualTo(HttpStatusCode.OK), $"WHAT: GET {onItsLevel} was answered {(int)listed.StatusCode}: {listedBody}. WHY: the unit's reports tab lists its reports by its level and number. HOW: serve the list under the level route.");
                Assert.That(listed.IsSuccessStatusCode ? JsonElement.Parse(listedBody).GetProperty("reports").EnumerateArray().Select(row => row.GetProperty("id").GetInt32()) : [], Is.EqualTo(new[] { report }), $"WHAT: the unit's reports were listed as {listedBody}. WHY: the tab shows the unit's own report. HOW: list the reports of the owner found on the level.");
                Assert.That(elsewhere.StatusCode, Is.EqualTo(HttpStatusCode.NotFound), $"WHAT: GET {onTheLevelBelow}/{report} was answered {(int)elsewhere.StatusCode}. WHY: no unit with number {unit} sits on that level, so the route must not answer for a unit on another level. HOW: resolve the owner on the level the route names and answer 404 when it is not there.");
            }
        }

        /// <summary>A unit two levels above the Teams is stored and a report is made for it at the port; its number and the report's id are returned.</summary>
        private async Task<(int Unit, int Report)> AUnitTwoLevelsAboveTheTeamsWithAReport()
        {
            using var scope = NewScope();
            foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
            {
                await seeder.Seed();
            }

            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var level = LevelId.FromNumber(3);
            var unit = new Portfolio
            {
                Name = "Digital",
                StoredOn = new WorkTrackingSystemConnection { Name = "Connection", WorkTrackingSystem = WorkTrackingSystems.Jira },
                DataRetrievalValue = "project = DIGITAL",
            };
            unit.PlaceOnUpperLevel(level);
            context.Portfolios.Add(unit);
            await context.SaveChangesAsync();

            var created = await scope.ServiceProvider.GetRequiredService<IReportCommands>().Create(new ReportOwner(new UnitId(level, unit.Id)), new NewReport(
                "then-and-now", "Started against finished", ["arrivals"], new NewThenAndNow(new DateOnly(2026, 7, 31), 30, 30)));
            Assert.That(created.Status, Is.EqualTo(ReportOutcomeStatus.Done), $"the report was not created: {created.Code}");
            return (unit.Id, created.Value!.Id);
        }

        private static async Task<List<string?>> OwnersInTheListOfEveryReport(HttpClient caller)
        {
            using var response = await caller.GetAsync("/api/latest/reports");
            var body = await response.Content.ReadAsStringAsync();
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), $"WHAT: the list of every report was answered {(int)response.StatusCode}: {body}. WHY: every signed-in caller may list what it can read. HOW: answer 200.");
            return [.. JsonElement.Parse(body).GetProperty("reports").EnumerateArray().Select(report => report.GetProperty("ownerName").GetString())];
        }

        private static string ReportsOf(int team) => $"/api/latest/teams/{team}/reports";

        private static string ReportsOfPortfolio(int portfolio) => $"/api/latest/portfolios/{portfolio}/reports";

        private async Task<int> APortfolio(string name = "Apollo", int keepsFinishedItemsForDays = 365)
        {
            using var scope = NewScope();
            foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
            {
                await seeder.Seed();
            }

            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var portfolio = new Portfolio
            {
                Name = name,
                StoredOn = new WorkTrackingSystemConnection { Name = "Connection", WorkTrackingSystem = WorkTrackingSystems.Jira },
                DataRetrievalValue = "project = APOLLO",
                DoneItemsCutoffDays = keepsFinishedItemsForDays,
            };
            context.Portfolios.Add(portfolio);
            await context.SaveChangesAsync();
            return portfolio.Id;
        }

        private async Task<string> PortfolioTodayOf(int portfolio)
        {
            using var templates = await Client.AsPortfolioAdmin(portfolio).GetAsync($"{ReportsOfPortfolio(portfolio)}/templates");
            return JsonElement.Parse(await templates.Content.ReadAsStringAsync()).GetProperty("today").GetString()!;
        }

        private async Task<int> AReportOfPortfolio(int portfolio)
        {
            using var created = await Send(Client.AsPortfolioAdmin(portfolio), HttpMethod.Post, ReportsOfPortfolio(portfolio), AReportEndingOn(await PortfolioTodayOf(portfolio)));
            var body = await created.Content.ReadAsStringAsync();
            Assert.That(created.StatusCode, Is.EqualTo(HttpStatusCode.Created), $"the report was not created: {body}");
            return JsonElement.Parse(body).GetProperty("id").GetInt32();
        }

        private async Task<int> ATeam(string name = "Lightspeed", int keepsFinishedItemsForDays = 365)
        {
            using var scope = NewScope();
            foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
            {
                await seeder.Seed();
            }

            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var team = new Team
            {
                Name = name,
                StoredOn = new WorkTrackingSystemConnection { Name = "Connection", WorkTrackingSystem = WorkTrackingSystems.Jira },
                DataRetrievalValue = "project = LIGHTSPEED",
                DoneItemsCutoffDays = keepsFinishedItemsForDays,
            };
            context.Teams.Add(team);
            await context.SaveChangesAsync();
            return team.Id;
        }

        private async Task<string> TodayOf(int team)
        {
            using var templates = await Client.AsTeamAdmin(team).GetAsync($"{ReportsOf(team)}/templates");
            return JsonElement.Parse(await templates.Content.ReadAsStringAsync()).GetProperty("today").GetString()!;
        }

        private static JsonObject AReportEndingOn(string thenEndDate) => new()
        {
            ["templateKey"] = "then-and-now",
            ["name"] = EngagementStart,
            ["shownMetricKeys"] = new JsonArray("cycle-time"),
            ["thenAndNow"] = new JsonObject { ["thenEndDate"] = thenEndDate, ["thenLengthDays"] = 90 },
        };

        private async Task<int> AReportOf(int team)
        {
            using var created = await Send(Client.AsTeamAdmin(team), HttpMethod.Post, ReportsOf(team), AReportEndingOn(await TodayOf(team)));
            var body = await created.Content.ReadAsStringAsync();
            Assert.That(created.StatusCode, Is.EqualTo(HttpStatusCode.Created), $"the report was not created: {body}");
            return JsonElement.Parse(body).GetProperty("id").GetInt32();
        }

        private async Task<int> StoredReports()
        {
            using var scope = NewScope();
            return await scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Reports.CountAsync();
        }

        /// <summary>
        /// The problems the operator reads, as far as this scenario raised them: the host keeps every problem any
        /// scenario of the fixture raised, and report ids start from one again in every scenario.
        /// </summary>
        private async Task<List<JsonElement>> TheProblemsRaisedHere()
        {
            using var response = await Client.AsSystemAdmin().GetAsync("/api/latest/logs/problems");
            return [.. JsonElement.Parse(await response.Content.ReadAsStringAsync()).EnumerateArray()
                .Where(problem => problem.GetProperty("recordedAt").GetDateTimeOffset() >= scenarioStartedAt)];
        }

        private static async Task<HttpResponseMessage> Send(HttpClient client, HttpMethod method, string address, JsonObject body)
        {
            using var request = new HttpRequestMessage(method, address)
            {
                Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json"),
            };
            return await client.SendAsync(request);
        }
    }
}
