using Lighthouse.Backend.Models;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO.Reports;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Reports.Application;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using System.Security.Claims;

namespace Lighthouse.Backend.Tests.API
{
    [TestFixture]
    public class ReportsControllerTest
    {
        private Mock<IReportBulkCommands> bulkCommands = null!;
        private Mock<IReportBulkRemover> bulkRemover = null!;
        private IReadOnlyList<ReportOwner>? askedFor;

        [SetUp]
        public void SetUp()
        {
            askedFor = null;
            bulkRemover = new Mock<IReportBulkRemover>();
            bulkCommands = new Mock<IReportBulkCommands>();
            bulkCommands
                .Setup(commands => commands.CreateForEach(It.IsAny<IReadOnlyList<ReportOwner>>(), It.IsAny<NewReport>(), It.IsAny<IReportOwnerWriteAccess>()))
                .Callback<IReadOnlyList<ReportOwner>, NewReport, IReportOwnerWriteAccess>((owners, _, _) => askedFor = owners)
                .ReturnsAsync((IReadOnlyList<ReportOwner> owners, NewReport _, IReportOwnerWriteAccess _) => [.. owners.Select(owner => ReportOwnerOutcome.Created(owner, 1))]);
        }

        [Test]
        public async Task A_run_naming_one_Team_twice_counts_it_once_against_the_ceiling_and_keeps_its_first_place()
        {
            var distinct = Enumerable.Range(1, ReportBulkRun.MostPerRun).Select((id => new ReportOwner(UnitId.ForTeam(id)))).ToList();
            var named = new List<ReportOwner>([.. distinct, distinct[0]]);

            var answer = await Subject().CreateForEach(ARunFor(named.Select(owner => (ReportOwnerKind?)StoredUnitKind.ReportOwnerKindOf(owner.Unit)), named.Select(owner => owner.Id)));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer.Result, Is.InstanceOf<OkObjectResult>());
                Assert.That(askedFor, Is.EqualTo(distinct));
            }
        }

        [Test]
        public async Task An_owner_kind_sent_as_an_undefined_number_refuses_the_whole_run()
        {
            var answer = await Subject().CreateForEach(ARunFor([ReportOwnerKind.Team, (ReportOwnerKind)99], [1, 2]));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer.Result, Is.InstanceOf<ObjectResult>().With.Property(nameof(ObjectResult.StatusCode)).EqualTo(StatusCodes.Status400BadRequest));
                bulkCommands.VerifyNoOtherCalls();
            }
        }

        [Test]
        public async Task A_run_naming_no_owners_at_all_is_refused_saying_a_run_needs_one()
        {
            var noOwners = ARunFor([], []);
            noOwners.Owners = null;

            var answer = await Subject().CreateForEach(noOwners);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(DetailOf(answer), Does.StartWith("A run names at least one owner"));
                bulkCommands.VerifyNoOtherCalls();
            }
        }

        [Test]
        public async Task A_run_over_the_ceiling_is_refused_naming_the_ceiling()
        {
            var tooMany = Enumerable.Range(1, ReportBulkRun.MostPerRun + 1).ToList();

            var answer = await Subject().CreateForEach(ARunFor(tooMany.Select(_ => (ReportOwnerKind?)ReportOwnerKind.Team), tooMany));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(DetailOf(answer), Is.EqualTo($"A run holds at most {ReportBulkRun.MostPerRun} Teams and Portfolios."));
                bulkCommands.VerifyNoOtherCalls();
            }
        }

        [Test]
        public async Task A_Then_and_Now_run_without_its_Then_is_refused_saying_what_a_report_needs()
        {
            var run = ARunFor([ReportOwnerKind.Team], [1]);
            run.ThenAndNow = new NewThenAndNowRequest { NowLengthDays = 90 };

            var answer = await Subject().CreateForEach(run);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(DetailOf(answer), Is.EqualTo(NewReportRequest.ThenAndNowIncomplete));
                bulkCommands.VerifyNoOtherCalls();
            }
        }

        [Test]
        public async Task A_removal_naming_no_report_is_refused_saying_a_removal_needs_one()
        {
            var answer = await Subject().RemoveEach(new ReportRemovalRequest { ReportIds = [] });

            using (Assert.EnterMultipleScope())
            {
                Assert.That(DetailOf(answer), Is.EqualTo("A removal names at least one report."));
                bulkRemover.VerifyNoOtherCalls();
            }
        }

        [Test]
        public async Task A_removal_over_the_ceiling_is_refused_naming_the_ceiling()
        {
            var tooMany = Enumerable.Range(1, ReportBulkRun.MostPerRun + 1).ToList();

            var answer = await Subject().RemoveEach(new ReportRemovalRequest { ReportIds = tooMany });

            using (Assert.EnterMultipleScope())
            {
                Assert.That(DetailOf(answer), Is.EqualTo($"A removal holds at most {ReportBulkRun.MostPerRun} reports."));
                bulkRemover.VerifyNoOtherCalls();
            }
        }

        [Test]
        public async Task A_removal_of_exactly_the_ceiling_is_passed_on_whole()
        {
            var atTheCeiling = Enumerable.Range(1, ReportBulkRun.MostPerRun).ToList();
            bulkRemover
                .Setup(remover => remover.RemoveEach(It.IsAny<IReadOnlyList<int>>(), It.IsAny<IReportOwnerWriteAccess>()))
                .ReturnsAsync((IReadOnlyList<int> ids, IReportOwnerWriteAccess _) => [.. ids.Select(id => ReportRemovalOutcome.Removed(id))]);

            var answer = await Subject().RemoveEach(new ReportRemovalRequest { ReportIds = atTheCeiling });

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer.Result, Is.InstanceOf<OkObjectResult>());
                bulkRemover.Verify(remover => remover.RemoveEach(It.Is<IReadOnlyList<int>>(ids => ids.SequenceEqual(atTheCeiling)), It.IsAny<IReportOwnerWriteAccess>()), Times.Once);
            }
        }

        [Test]
        public async Task The_reports_list_asks_each_owner_by_its_own_level_so_a_Team_and_a_Portfolio_sharing_a_number_stay_apart()
        {
            var lookup = new Mock<IReportOwnerLookup>();
            lookup.Setup(owners => owners.All()).Returns(
            [
                new ReportOwnerRow(new ReportOwner(UnitId.ForTeam(1)), "Team 1", 90),
                new ReportOwnerRow(new ReportOwner(UnitId.ForTeam(2)), "Team 2", 90),
                new ReportOwnerRow(new ReportOwner(UnitId.ForPortfolio(1)), "Portfolio 1", 90),
                new ReportOwnerRow(new ReportOwner(UnitId.ForPortfolio(3)), "Portfolio 3", 90),
            ]);
            var access = new Mock<IRbacAdministrationService>();
            access.Setup(rbac => rbac.GetReadableTeamIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IEnumerable<int> asked, CancellationToken _) => [.. asked.Intersect([2])]);
            access.Setup(rbac => rbac.GetReadableUpperUnitIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IEnumerable<int> asked, CancellationToken _) => [.. asked.Intersect([1])]);
            IReadOnlyCollection<ReportOwner>? listedFor = null;
            var queries = new Mock<IReportQueries>();
            queries.Setup(query => query.ListAcross(It.IsAny<IReadOnlyCollection<ReportOwner>>()))
                .Callback<IReadOnlyCollection<ReportOwner>>(readable => listedFor = readable)
                .Returns(ReportOutcome<ReportsAcrossOwners>.Done(new ReportsAcrossOwners([])));

            await Subject(queries.Object, lookup.Object, access.Object).GetReports();

            Assert.That(listedFor, Is.EqualTo(new[] { new ReportOwner(UnitId.ForTeam(2)), new ReportOwner(UnitId.ForPortfolio(1)) }));
        }

        private static string? DetailOf<T>(ActionResult<T> answer)
            => ((answer.Result as ObjectResult)?.Value as ProblemDetails)?.Detail;

        private static NewReportsForOwnersRequest ARunFor(IEnumerable<ReportOwnerKind?> kinds, IEnumerable<int> ids)
            => new()
            {
                TemplateKey = "then-and-now",
                Name = "The quarter",
                ShownMetricKeys = ["cycle-time"],
                ThenAndNow = new NewThenAndNowRequest { ThenEndDate = new DateOnly(2026, 6, 30), ThenLengthDays = 90 },
#pragma warning disable CS0618 // These runs come from older clients, which name each owner by its kind.
                Owners = [.. kinds.Zip(ids, (kind, id) => new ReportOwnerRequest { OwnerKind = kind, OwnerId = id })],
#pragma warning restore CS0618
            };

        private ReportsController Subject(IReportQueries? queries = null, IReportOwnerLookup? owners = null, IRbacAdministrationService? access = null)
            => new(queries ?? Mock.Of<IReportQueries>(), owners ?? Mock.Of<IReportOwnerLookup>(), bulkCommands.Object, bulkRemover.Object, access ?? Mock.Of<IRbacAdministrationService>())
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = new DefaultHttpContext { RequestServices = new ServiceCollection().AddMvcCore().Services.BuildServiceProvider() },
                },
            };
    }
}
