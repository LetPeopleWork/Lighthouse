using System.Security.Claims;
using Lighthouse.Backend.API;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Reports.Application;
using Lighthouse.Backend.Tests.API.Integration.Reports;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.AccessRules
{
    /// <summary>
    /// An instance whose access rules are off treats everybody as Admin of every unit, so every report is listed, every
    /// unit may be created on and every report may be removed in one run. The real access service decides each answer,
    /// at the Reports services with no web host. With the rules off the service ignores who asks, so each row runs for
    /// somebody who never signed in and for a signed-in person who holds no role.
    /// </summary>
    [TestFixture]
    public class EveryoneMayWhereAccessRulesAreOffTest
    {
        private const string TheAnonymousCaller = "nobody signed in";

        private const string ASignedInPersonWithoutARole = "signed in without a role";

        private static readonly NewReport TheQuartersComparison = new(
            "then-and-now", "Quarter against quarter", ["arrivals"], new NewThenAndNow(new DateOnly(2026, 7, 31), 30, 30));

        private ServicePortHarness harness = null!;

        [SetUp]
        public void GiveTheScenarioItsOwnDatabase()
        {
            harness = new ServicePortHarness(services =>
            {
                foreach (var registration in ReportsAtThePortTest.WhatItRegisters)
                {
                    services.Add(registration);
                }

                services.AddSingleton(Options.Create(new AuthorizationConfiguration { Enabled = false }));
                services.AddScoped(_ => Mock.Of<ICurrentUserProfileService>());
                services.AddScoped<IRbacAdministrationService, RbacAdministrationService>();
            });
        }

        [TearDown]
        public void RemoveTheScenariosDatabase() => harness.Dispose();

        [TestCase(TheAnonymousCaller)]
        [TestCase(ASignedInPersonWithoutARole)]
        public async Task Every_report_on_every_owner_is_listed(string whoAsks)
        {
            var gravity = ATeam("Gravity");
            var apollo = AnUpperUnit("Apollo");
            await ThePortHolds(gravity, TheQuartersComparison);
            await ThePortHolds(apollo, TheQuartersComparison);

            var listed = await TheReportsListedFor(Caller(whoAsks));

            Assert.That(listed.Select(report => (report.OwnerLevel, report.OwnerId)), Is.EquivalentTo(new[] { (gravity.Level, gravity.Id), (apollo.Level, apollo.Id) }));
        }

        [TestCase(TheAnonymousCaller)]
        [TestCase(ASignedInPersonWithoutARole)]
        public async Task Every_Team_and_an_upper_unit_may_be_created_on_in_one_run(string whoAsks)
        {
            var owners = new[] { ATeam("Gravity"), ATeam("Pulsar"), AnUpperUnit("Apollo") };

            IReadOnlyList<ReportOwnerOutcome> outcomes;
            using (var scope = harness.NewScope())
            {
                var access = new ReportOwnerWriteAccess(scope.ServiceProvider.GetRequiredService<IRbacAdministrationService>(), Caller(whoAsks));
                outcomes = await scope.ServiceProvider.GetRequiredService<IReportBulkCommands>().CreateForEach(owners, TheQuartersComparison, access);
            }

            Assert.That(outcomes.Select(outcome => outcome.Status), Is.EqualTo(new[] { ReportCreationStatus.Created, ReportCreationStatus.Created, ReportCreationStatus.Created }));
        }

        [TestCase(TheAnonymousCaller)]
        [TestCase(ASignedInPersonWithoutARole)]
        public async Task Every_report_may_be_removed_in_one_run(string whoAsks)
        {
            var onGravity = await ThePortHolds(ATeam("Gravity"), TheQuartersComparison);
            var onApollo = await ThePortHolds(AnUpperUnit("Apollo"), TheQuartersComparison);

            IReadOnlyList<ReportRemovalOutcome> outcomes;
            using (var scope = harness.NewScope())
            {
                var access = new ReportOwnerWriteAccess(scope.ServiceProvider.GetRequiredService<IRbacAdministrationService>(), Caller(whoAsks));
                outcomes = await scope.ServiceProvider.GetRequiredService<IReportBulkRemover>().RemoveEach([onGravity, onApollo], access);
            }

            Assert.That(outcomes, Is.EqualTo(new[] { ReportRemovalOutcome.Removed(onGravity), ReportRemovalOutcome.Removed(onApollo) }));
        }

        [TestCase(TheAnonymousCaller)]
        [TestCase(ASignedInPersonWithoutARole)]
        public async Task Anybody_reads_and_writes_the_reports_of_a_Team_and_writes_those_of_an_upper_unit(string whoAsks)
        {
            var team = ATeam("Gravity");
            var upperUnit = AnUpperUnit("Apollo");
            var caller = Caller(whoAsks);

            using var scope = harness.NewScope();
            var access = scope.ServiceProvider.GetRequiredService<IRbacAdministrationService>();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(await access.CanSatisfyRequirementAsync(caller, RbacGuardRequirement.TeamRead, team.Id), Is.True, "WHAT: somebody was refused reading a Team's reports. WHY: with the access rules off everybody is Admin of every unit. HOW: answer yes before looking at who asks.");
                Assert.That(await access.CanSatisfyRequirementAsync(caller, RbacGuardRequirement.TeamWrite, team.Id), Is.True, "WHAT: somebody was refused writing a Team's reports. WHY: with the access rules off everybody is Admin of every unit. HOW: answer yes before looking at who asks.");
                Assert.That(await access.CanSatisfyRequirementAsync(caller, RbacGuardRequirement.PortfolioWrite, upperUnit.Id), Is.True, "WHAT: somebody was refused writing an upper unit's reports. WHY: with the access rules off everybody is Admin of every unit. HOW: answer yes before looking at who asks.");
            }
        }

        private static ClaimsPrincipal Caller(string whoAsks)
            => whoAsks == TheAnonymousCaller
                ? new ClaimsPrincipal(new ClaimsIdentity())
                : new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", "someone-without-a-role")], "test"));

        private async Task<IReadOnlyList<ReportSummary>> TheReportsListedFor(ClaimsPrincipal caller)
        {
            using var scope = harness.NewScope();
            var controller = new ReportsController(
                scope.ServiceProvider.GetRequiredService<IReportQueries>(),
                scope.ServiceProvider.GetRequiredService<IReportOwnerLookup>(),
                scope.ServiceProvider.GetRequiredService<IReportBulkCommands>(),
                scope.ServiceProvider.GetRequiredService<IReportBulkRemover>(),
                scope.ServiceProvider.GetRequiredService<IRbacAdministrationService>())
            {
                ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = caller } },
            };

            var answer = await controller.GetReports();

            return ((ReportsAcrossOwners)((OkObjectResult)answer.Result!).Value!).Reports;
        }

        private async Task<int> ThePortHolds(ReportOwner owner, NewReport report)
        {
            using var scope = harness.NewScope();
            var created = await scope.ServiceProvider.GetRequiredService<IReportCommands>().Create(owner, report);
            Assert.That(created.Status, Is.EqualTo(ReportOutcomeStatus.Done), $"WHAT: the starting report was not created ({created.Code}). WHY: the scenario starts from a unit that holds a report. HOW: make the report valid for the unit.");
            return created.Value!.Id;
        }

        private ReportOwner ATeam(string name)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var team = new Team
            {
                Name = name,
                StoredOn = AConnection(name),
                DataRetrievalValue = $"team = {name}",
                WorkItemTypes = ["User Story", "Bug"],
                ToDoStates = ["To Do"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
                DoneItemsCutoffDays = 365,
            };
            context.Teams.Add(team);
            context.SaveChanges();
            return new ReportOwner(UnitId.ForTeam(team.Id));
        }

        private ReportOwner AnUpperUnit(string name)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var unit = new Portfolio
            {
                Name = name,
                StoredOn = AConnection(name),
                DataRetrievalValue = $"project = {name}",
                WorkItemTypes = ["Epic"],
                ToDoStates = ["To Do"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
                DoneItemsCutoffDays = 365,
            };
            context.Portfolios.Add(unit);
            context.SaveChanges();
            return new ReportOwner(new UnitId(LevelId.Portfolio, unit.Id));
        }

        private static WorkTrackingSystemConnection AConnection(string name)
            => new() { Name = $"{name} connection {Guid.NewGuid():N}", WorkTrackingSystem = WorkTrackingSystems.Jira };
    }
}
