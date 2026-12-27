using Lighthouse.Backend.Modules.FlowMetrics.Application;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.Reports.Application;
using Lighthouse.Backend.Modules.WorkItems.Adapters.Persistence;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.API.Integration.Reports;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.BaselineReportCreation
{
    /// <summary>
    /// Makes and reads a Team's Then &amp; Now reports by calling the Reports services, with no web host: each
    /// scenario gets a database of its own and a clock that believes it is nine in the morning of Friday 2 Oct 2026
    /// in Europe/Zurich, which a scenario may move. The instance has no Premium licence until a scenario gives it one,
    /// and the licence may lapse while the scenario runs. Who may make or read a report is the route's rule and is
    /// pinned on the wire, not here.
    /// </summary>
    public abstract class ThenAndNowReportsAtThePortTest
    {
        protected const string ThenAndNow = "then-and-now";
        protected const string CycleTime = "cycle-time";
        protected const string P85 = "p85";
        protected const string P70 = "p70";
        protected const string P50 = "p50";
        protected const string Lightspeed = "Team Lightspeed";
        protected const string Zenith = "Team Zenith";
        protected const string Apollo = "Portfolio Apollo";
        protected const string EngagementStart = "Then & Now — engagement start";

        protected static readonly TimeZoneInfo InstanceZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Zurich");

        protected static readonly DateOnly TodayOnTheInstance = new(2026, 10, 2);

        protected static readonly ReportWindow NinetyDaysToToday = new(new DateOnly(2026, 7, 5), TodayOnTheInstance, 90);

        private ServicePortHarness harness = null!;

        private bool premium;

        protected FakeLighthouseClock Clock { get; private set; } = null!;

        [SetUp]
        public void GiveTheScenarioItsOwnDatabaseAndClock()
        {
            using var _ = FixtureSetupTimer.Measure(GetType().Name, FixtureSetupTimer.MeasurementKind.SetUp);

            var clock = new FakeLighthouseClock(MorningOf(TodayOnTheInstance), InstanceZone);
            Clock = clock;
            premium = false;
            var licence = new Mock<ILicenseService>();
            licence.Setup(service => service.CanUsePremiumFeatures()).Returns(() => premium);
            harness = new ServicePortHarness(services =>
            {
                foreach (var registration in ReportsAtThePortTest.WhatItRegisters)
                {
                    services.Add(registration);
                }

                services.AddSingleton<ILighthouseClock>(clock);
                services.AddScoped(_ => licence.Object);
                WithTheScenariosStandIns(services);
            });
        }

        /// <summary>Registered last, so a scenario can stand in for one service, such as to change something while a run is under way.</summary>
        protected virtual void WithTheScenariosStandIns(IServiceCollection services)
        {
        }

        [TearDown]
        public void RemoveTheScenariosDatabase()
        {
            using var _ = FixtureSetupTimer.Measure(GetType().Name, FixtureSetupTimer.MeasurementKind.TearDown);

            harness.Dispose();
        }

        protected static DateTimeOffset MorningOf(DateOnly day)
            => new(day.ToDateTime(new TimeOnly(9, 0)), InstanceZone.GetUtcOffset(day.ToDateTime(new TimeOnly(9, 0))));

        /// <summary>Mid-morning UTC, which is the same calendar day in the instance's zone all year round.</summary>
        protected static DateTime During(DateOnly day) => day.ToDateTime(new TimeOnly(10, 0), DateTimeKind.Utc);

        protected void TodayIs(DateOnly day) => Clock.SetInstant(MorningOf(day));

        protected void TheInstanceHasAPremiumLicence() => premium = true;

        protected void TheInstanceHasNoPremiumLicence() => premium = false;

        protected void ThePremiumLicenceLapses() => premium = false;

        // --- Owners and what the tracker holds ---

        protected ReportOwner ATeam(string name, int keepsFinishedItemsForDays = 365)
        {
            using var scope = harness.NewScope();

            var team = new Team
            {
                Name = name,
                StoredOn = new WorkTrackingSystemConnection { Name = $"Connection {Guid.NewGuid():N}", WorkTrackingSystem = WorkTrackingSystems.Jira },
                DataRetrievalValue = "project = LIGHTSPEED",
                WorkItemTypes = ["User Story", "Bug"],
                ToDoStates = ["Backlog"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
                DoneItemsCutoffDays = keepsFinishedItemsForDays,
            };

            var teams = scope.ServiceProvider.GetRequiredService<IRepository<Team>>();
            teams.Add(team);
            teams.Save().GetAwaiter().GetResult();

            return new ReportOwner(UnitId.ForTeam(team.Id));
        }

        /// <summary>A Portfolio is stored that keeps its finished Features for a year.</summary>
        protected ReportOwner APortfolio(string name)
        {
            using var scope = harness.NewScope();

            var portfolio = new Portfolio
            {
                Name = name,
                StoredOn = new WorkTrackingSystemConnection { Name = $"Connection {Guid.NewGuid():N}", WorkTrackingSystem = WorkTrackingSystems.Jira },
                DataRetrievalValue = "project = APOLLO",
                ToDoStates = ["Funnel"],
                DoingStates = ["Implementing"],
                DoneStates = ["Done"],
                DoneItemsCutoffDays = 365,
            };

            var portfolios = scope.ServiceProvider.GetRequiredService<IRepository<Portfolio>>();
            portfolios.Add(portfolio);
            portfolios.Save().GetAwaiter().GetResult();

            return new ReportOwner(UnitId.ForPortfolio(portfolio.Id));
        }

        /// <summary>
        /// Finished Work Items, one per entry: it finished on <c>FinishedOn</c> and its Cycle Time is <c>TookDays</c>,
        /// started that many calendar days before, counting both ends.
        /// </summary>
        protected void TheTeamFinished(ReportOwner team, params Finished[] items)
        {
            using var scope = harness.NewScope();
            var owner = TheTeam(scope, team);
            var workItems = scope.ServiceProvider.GetRequiredService<IWorkItemRepository>();

            foreach (var item in items)
            {
                var started = item.FinishedOn.AddDays(-(item.TookDays - 1));
                workItems.Add(new WorkItem
                {
                    Team = owner,
                    TeamId = owner.Id,
                    ReferenceId = item.ReferenceId ?? $"WI-{Guid.NewGuid():N}",
                    Name = "Finished Work Item",
                    Type = "User Story",
                    State = "Done",
                    StateCategory = StateCategories.Done,
                    CreatedDate = During(started.AddDays(-1)),
                    StartedDate = During(started),
                    ClosedDate = During(item.FinishedOn),
                    Order = "1",
                });
            }

            workItems.Save().GetAwaiter().GetResult();
            scope.ServiceProvider.GetRequiredService<IUnitMetrics>().DropRemembered(owner);
        }

        /// <summary>
        /// One day after another from <paramref name="firstDay"/>, the Team finished as many Work Items as the
        /// entry for that day says, each started and finished on that day.
        /// </summary>
        protected void TheTeamFinishedPerDay(ReportOwner team, DateOnly firstDay, params int[] finishedPerDay)
            => TheTeamFinished(team, [.. finishedPerDay.SelectMany((count, offset) => Enumerable.Repeat(new Finished(firstDay.AddDays(offset), 1), count))]);

        /// <summary>
        /// <paramref name="count"/> Work Items started on <paramref name="startedOn"/>; they finish on
        /// <paramref name="finishedOn"/>, or are still in progress today when it is not given.
        /// </summary>
        protected void TheTeamWorksOn(ReportOwner team, int count, DateOnly startedOn, DateOnly? finishedOn = null)
        {
            using var scope = harness.NewScope();
            var owner = TheTeam(scope, team);
            var workItems = scope.ServiceProvider.GetRequiredService<IWorkItemRepository>();

            for (var i = 0; i < count; i++)
            {
                workItems.Add(new WorkItem
                {
                    Team = owner,
                    TeamId = owner.Id,
                    ReferenceId = $"WIP-{Guid.NewGuid():N}",
                    Name = "Work Item in progress",
                    Type = "User Story",
                    State = finishedOn is null ? "In Progress" : "Done",
                    StateCategory = finishedOn is null ? StateCategories.Doing : StateCategories.Done,
                    CreatedDate = During(startedOn.AddDays(-1)),
                    StartedDate = During(startedOn),
                    ClosedDate = finishedOn is null ? null : During(finishedOn.Value),
                    Order = "1",
                });
            }

            workItems.Save().GetAwaiter().GetResult();
            scope.ServiceProvider.GetRequiredService<IUnitMetrics>().DropRemembered(owner);
        }

        /// <summary>Finished Features of a Portfolio, one per entry, as <see cref="TheTeamFinished"/> does for Work Items.</summary>
        protected void ThePortfolioFinished(ReportOwner portfolio, params Finished[] features)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var owner = scope.ServiceProvider.GetRequiredService<IRepository<Portfolio>>().GetById(portfolio.Id)
                ?? throw new InvalidOperationException($"Portfolio {portfolio.Id} was not seeded");

            var seeded = new List<Feature>();
            foreach (var item in features)
            {
                var started = item.FinishedOn.AddDays(-(item.TookDays - 1));
                var feature = new Feature
                {
                    ReferenceId = item.ReferenceId ?? $"FT-{Guid.NewGuid():N}",
                    Name = "Finished Feature",
                    Type = "Epic",
                    State = "Done",
                    StateCategory = StateCategories.Done,
                    CreatedDate = During(started.AddDays(-1)),
                    StartedDate = During(started),
                    ClosedDate = During(item.FinishedOn),
                    Order = "1",
                };
                feature.UpperUnits.Add(owner);
                context.Features.Add(feature);
                seeded.Add(feature);
            }

            context.SaveChanges();

            // A Portfolio lists only the Features it holds, and a refresh takes each one through the holder store.
            var holders = new ItemHolderStore(context);
            foreach (var feature in seeded)
            {
                holders.TakeIfUnheld(feature.Id, portfolio.Id, CancellationToken.None).GetAwaiter().GetResult();
            }
        }

        /// <summary>The tracker stops returning a Work Item, the way a changed query or a deleted item does.</summary>
        protected void TheTrackerNoLongerHolds(string referenceId)
        {
            using var scope = harness.NewScope();
            var workItems = scope.ServiceProvider.GetRequiredService<IWorkItemRepository>();
            var item = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().WorkItems.SingleOrDefault(candidate => candidate.ReferenceId == referenceId)
                ?? throw new InvalidOperationException($"{referenceId} was not seeded");

            workItems.Remove(item.Id);
            workItems.Save().GetAwaiter().GetResult();
        }

        /// <summary>The owner's settings are changed so that it keeps finished items only for the last <paramref name="days"/> days.</summary>
        protected void TheOwnerNowKeepsFinishedWorkFor(ReportOwner owner, int days)
        {
            using var scope = harness.NewScope();
            _ = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Database
                .ExecuteSql($"UPDATE \"Units\" SET \"DoneItemsCutoffDays\" = {days} WHERE \"LevelId\" = {owner.Level} AND \"Id\" = {owner.Id}");
        }

        /// <summary>The Team is deleted, as the Teams page deletes one.</summary>
        protected void DeleteTheTeam(ReportOwner team)
        {
            using var scope = harness.NewScope();
            var teams = scope.ServiceProvider.GetRequiredService<IRepository<Team>>();
            teams.Remove(team.Id);
            teams.Save().GetAwaiter().GetResult();
        }

        /// <summary>The Portfolio is deleted, as the Portfolios page deletes one.</summary>
        protected void DeleteThePortfolio(ReportOwner portfolio)
        {
            using var scope = harness.NewScope();
            var portfolios = scope.ServiceProvider.GetRequiredService<IRepository<Portfolio>>();
            portfolios.Remove(portfolio.Id);
            portfolios.Save().GetAwaiter().GetResult();
        }

        /// <summary>The Metrics tab's own view of the Team for the same inclusive days, read from the service it calls: one Cycle Time percentile and the finished Work Items it rests on.</summary>
        protected (double Percentile, int FinishedItems) TheMetricsTabCycleTime(ReportOwner team, DateOnly start, DateOnly end, int percentile = 85)
        {
            using var scope = harness.NewScope();
            var owner = TheTeam(scope, team);
            var metrics = scope.ServiceProvider.GetRequiredService<IUnitMetrics>();
            var items = scope.ServiceProvider.GetRequiredService<ILeafUnitItems>();
            var from = start.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            var to = end.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

            var shown = metrics.CycleTimePercentiles(owner, from, to).Single(entry => entry.Percentile == percentile).Value;
            return (shown, items.CycleTimeData(owner, from, to).Count);
        }

        /// <summary>The Metrics tab's total age of the Team's work in progress on a day, read from the service it calls with the day the route binds.</summary>
        protected int TheMetricsTabTotalWorkItemAge(ReportOwner team, DateOnly asOf)
        {
            using var scope = harness.NewScope();
            var owner = TheTeam(scope, team);
            return scope.ServiceProvider.GetRequiredService<IUnitMetrics>().TotalWorkItemAge(owner, asOf.ToDateTime(TimeOnly.MinValue));
        }

        private static Team TheTeam(IServiceScope scope, ReportOwner team)
            => scope.ServiceProvider.GetRequiredService<IRepository<Team>>().GetById(team.Id)
                ?? throw new InvalidOperationException($"Team {team.Id} was not seeded");

        // --- Rows another version of Lighthouse wrote ---

        protected int StoredReports()
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Reports.Count();
        }

        /// <summary>The stored report becomes one of a type a later version adds, the way a rollback leaves it.</summary>
        protected void TheStoredReportBecomesOfType(int reportId, string templateKey)
        {
            using var scope = harness.NewScope();
            scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Database
                .ExecuteSqlRaw("UPDATE \"Reports\" SET \"TemplateKey\" = {0} WHERE \"Id\" = {1}", templateKey, reportId);
        }

        /// <summary>The stored report's frozen values are reshaped, the way an older or a later version left them.</summary>
        protected void TheStoredPayloadIsReshaped(int reportId, Action<JsonObject> reshape)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var stored = context.Database
                .SqlQueryRaw<string>("SELECT \"TemplatePayloadJson\" AS \"Value\" FROM \"Reports\" WHERE \"Id\" = {0}", reportId)
                .AsEnumerable()
                .Single();

            var payload = JsonNode.Parse(stored)?.AsObject()
                ?? throw new InvalidOperationException($"Report {reportId}'s payload is not an object");
            reshape(payload);

            context.Database.ExecuteSqlRaw(
                "UPDATE \"Reports\" SET \"TemplatePayloadJson\" = {0} WHERE \"Id\" = {1}", payload.ToJsonString(), reportId);
        }

        /// <summary>The stored report's list of shown metrics is replaced, the way a later version, which knows more metrics, left it.</summary>
        protected void TheStoredShownListIsReshaped(int reportId, params string[] shownMetricKeys)
        {
            using var scope = harness.NewScope();
            scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Database
                .ExecuteSqlRaw("UPDATE \"Reports\" SET \"ShownMetricKeysJson\" = {0} WHERE \"Id\" = {1}", JsonSerializer.Serialize(shownMetricKeys), reportId);
        }

        /// <summary>Removes what the report captured for a metric, as if the report was created before that metric was in the catalog.</summary>
        protected static void WithoutTheCaptureOf(JsonObject payload, string metric)
        {
            var captures = payload.FirstOrDefault(entry => entry.Key.Equals("captures", StringComparison.OrdinalIgnoreCase)).Value?.AsObject()
                ?? throw new InvalidOperationException($"The stored payload holds no captures: {payload}");
            Assert.That(captures.Remove(metric), Is.True, $"The stored payload holds no capture of {metric}: {payload}");
        }

        /// <summary>
        /// Removes what the report captured for one member of a metric, as if the report was created before that
        /// member was captured. The captures sit under <c>captures</c>, keyed by metric, whatever their casing.
        /// </summary>
        protected static void WithoutTheCaptureOf(JsonObject payload, string metric, string member)
        {
            var captures = payload.FirstOrDefault(entry => entry.Key.Equals("captures", StringComparison.OrdinalIgnoreCase)).Value?.AsObject()
                ?? throw new InvalidOperationException($"The stored payload holds no captures: {payload}");
            var capture = captures[metric]?.AsObject()
                ?? throw new InvalidOperationException($"The stored payload holds no capture of {metric}: {payload}");
            var key = capture.FirstOrDefault(entry => entry.Key.Equals(member, StringComparison.OrdinalIgnoreCase)).Key
                ?? throw new InvalidOperationException($"The capture of {metric} holds no {member}: {capture}");
            capture.Remove(key);
        }

        // --- The Reports ports, as the routes call them ---

        protected ReportOutcome<ReportTemplatesRead> TheTypesOfReportFor(ReportOwner owner)
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<IReportQueries>().Templates(owner);
        }

        /// <summary>What the bulk wizard offers a caller who may read <paramref name="readable"/>; who may read what is the route's rule.</summary>
        protected ReportCreationOptions TheCreationOptionsFor(params ReportOwner[] readable)
        {
            using var scope = harness.NewScope();
            var options = scope.ServiceProvider.GetRequiredService<IReportQueries>().CreationOptions(readable);
            Assert.That(options.Status, Is.EqualTo(ReportOutcomeStatus.Done), $"The creation options could not be read: {options.Status} {options.Code}");
            return options.Value!;
        }

        /// <summary>The reports of every owner in <paramref name="readable"/>, in one list; who may read what is the route's rule.</summary>
        protected ReportsAcrossOwners TheListOfEveryReport(params ReportOwner[] readable)
        {
            using var scope = harness.NewScope();
            var every = scope.ServiceProvider.GetRequiredService<IReportQueries>().ListAcross(readable);
            Assert.That(every.Status, Is.EqualTo(ReportOutcomeStatus.Done), $"The list of every report could not be read: {every.Status} {every.Code}");
            return every.Value!;
        }

        /// <summary>One report made for each owner in one run, asking <paramref name="writeAccess"/> when the run reaches each.</summary>
        protected async Task<IReadOnlyList<ReportOwnerOutcome>> CreateForEach(NewReport request, IReportOwnerWriteAccess writeAccess, params ReportOwner[] owners)
        {
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<IReportBulkCommands>().CreateForEach(owners, request, writeAccess);
        }

        /// <summary>The reports removed in one run, asking <paramref name="writeAccess"/> when the run reaches each report's owner.</summary>
        protected async Task<IReadOnlyList<ReportRemovalOutcome>> RemoveEach(IReadOnlyList<int> reportIds, IReportOwnerWriteAccess writeAccess)
        {
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<IReportBulkRemover>().RemoveEach(reportIds, writeAccess);
        }

        protected ReportOutcome<ReportList> TheReportsListOf(ReportOwner owner)
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<IReportQueries>().List(owner);
        }

        protected async Task<ReportOutcome<ReportRead>> CreateAReport(ReportOwner owner, NewReport request)
        {
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<IReportCommands>().Create(owner, request);
        }

        /// <summary>The list of the owner's reports, which must be readable.</summary>
        protected ReportList TheListOf(ReportOwner owner)
        {
            var list = TheReportsListOf(owner);
            Assert.That(list.Status, Is.EqualTo(ReportOutcomeStatus.Done), $"The reports of {owner.Id} could not be listed: {list.Status} {list.Code}");
            return list.Value!;
        }

        protected static IReadOnlyList<string> ReportNamesIn(ReportList list) => [.. list.Reports.Select(report => report.Name)];

        protected async Task<ReportOutcomeStatus> DeleteTheReport(ReportOwner owner, int reportId)
        {
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<IReportCommands>().Delete(owner, reportId);
        }

        protected async Task<ReportOutcome<ReportRead>> EditTheReport(ReportOwner owner, int reportId, ReportEdit edit)
        {
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<IReportCommands>().Edit(owner, reportId, edit);
        }

        /// <summary>The report's row as stored, every column as text, so a scenario can tell which columns a write touched.</summary>
        protected Dictionary<string, string?> TheStoredRowOf(int reportId)
        {
            using var scope = harness.NewScope();
            var connection = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Database.GetDbConnection();
            connection.Open();
            try
            {
                using var command = connection.CreateCommand();
                command.CommandText = "SELECT * FROM \"Reports\" WHERE \"Id\" = @id";
                var id = command.CreateParameter();
                id.ParameterName = "@id";
                id.Value = reportId;
                command.Parameters.Add(id);

                using var reader = command.ExecuteReader();
                Assert.That(reader.Read(), Is.True, $"Report {reportId} is not stored");
                return Enumerable.Range(0, reader.FieldCount).ToDictionary(
                    reader.GetName,
                    column => reader.IsDBNull(column) ? null : Convert.ToString(reader.GetValue(column), CultureInfo.InvariantCulture));
            }
            finally
            {
                connection.Close();
            }
        }

        protected ReportOutcome<ReportRead> AskForTheReport(ReportOwner owner, int reportId)
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<IReportQueries>().Get(owner, reportId);
        }

        protected ReportRead TheReport(ReportOwner owner, int reportId)
        {
            var read = AskForTheReport(owner, reportId);
            Assert.That(read.Status, Is.EqualTo(ReportOutcomeStatus.Done), $"Report {reportId} could not be read: {read.Status} {read.Code}");
            return read.Value!;
        }

        /// <summary>A report the owner's admin created; the scenario starts from it existing.</summary>
        protected async Task<int> GivenTheAdminCreated(ReportOwner owner, NewReport request)
            => ThenItWasCreated(await CreateAReport(owner, request));

        protected static int ThenItWasCreated(ReportOutcome<ReportRead> created)
        {
            Assert.That(created.Status, Is.EqualTo(ReportOutcomeStatus.Done), $"The report was not created: {created.Status} {created.Code}");
            return created.Value!.Id;
        }

        protected static void ThenItIsRefusedFor<T>(ReportOutcome<T> outcome, string reason)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome.Status, Is.EqualTo(ReportOutcomeStatus.Refused), $"WHAT: the request was answered {outcome.Status}. WHY: it breaks a rule of what a report may be. HOW: refuse it with {reason}.");
                Assert.That(outcome.Code, Is.EqualTo(reason), "the refusal must name its reason from the closed list");
            }
        }

        protected void ThenTheOwnerHoldsNoReport(ReportOwner owner)
            => Assert.That(TheReportsListOf(owner).Value!.Reports, Is.Empty, "a refused report must leave nothing behind");

        // --- Reading the answers ---

        /// <summary>A value Then froze, or null when the report holds none for that member.</summary>
        protected static CapturedValue? ThenValueIn(ReportRead report, string metric, string member)
            => TheThenAndNowOf(report).Metrics[metric].AtThen.GetValueOrDefault(member);

        /// <summary>A value Now shows, computed over the Now window on the day of reading.</summary>
        protected static CapturedValue? NowValueIn(ReportRead report, string metric, string member)
            => TheThenAndNowOf(report).Metrics[metric].AtNow.GetValueOrDefault(member);

        /// <summary>A metric the report captured, or null when the report never captured it.</summary>
        protected static MetricRead? MetricIn(ReportRead report, string metric)
            => TheThenAndNowOf(report).Metrics.GetValueOrDefault(metric);

        protected static ReportWindow ThenWindowIn(ReportRead report) => TheThenAndNowOf(report).ThenWindow;

        protected static ReportWindow NowWindowIn(ReportRead report) => TheThenAndNowOf(report).NowWindow;

        protected static CapturedValue Shown(double value, int sampleSize) => CapturedValue.Shown(value, sampleSize);

        /// <summary>A value with nothing to compute is stated as absent with its reason, never a number, least of all 0.</summary>
        protected static CapturedValue Dash(string reason) => CapturedValue.Absent(reason);

        protected static IReadOnlyList<string> MetricKeysOfThenAndNowIn(ReportTemplatesRead templates)
            => [.. templates.Templates.Single(template => template.TemplateKey == ThenAndNow).Metrics.Select(metric => metric.Key)];

        private static ThenAndNowRead TheThenAndNowOf(ReportRead report)
        {
            Assert.That(report.ThenAndNow, Is.Not.Null, $"Report {report.Id} carries no Then & Now part");
            return report.ThenAndNow!;
        }

        /// <summary>What the create step of the wizard sends: by default a Then of 90 days ending today, Now as long as Then, Cycle Time shown.</summary>
        protected static NewReport AReport(string name = EngagementStart, DateOnly? thenEnd = null, int thenLengthDays = 90, int? nowLengthDays = null, string templateKey = ThenAndNow)
            => new(templateKey, name, [CycleTime], new NewThenAndNow(thenEnd ?? TodayOnTheInstance, thenLengthDays, nowLengthDays));

        protected static string Day(DateOnly day) => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        protected sealed record Finished(DateOnly FinishedOn, int TookDays, string? ReferenceId = null);
    }
}
