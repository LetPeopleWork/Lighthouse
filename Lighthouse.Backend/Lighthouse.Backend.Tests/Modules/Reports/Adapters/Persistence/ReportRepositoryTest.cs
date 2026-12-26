using Lighthouse.Backend.Models;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Reports.Adapters.Persistence;
using Lighthouse.Backend.Modules.Reports.Application;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.Reports.Adapters.Persistence
{
    [TestFixture]
    public class ReportRepositoryTest
    {
        private const int SharedId = 7;

        private static readonly DateTime CreatedAt = new(2026, 10, 2, 7, 0, 0, DateTimeKind.Utc);

        private LighthouseAppContext context = null!;
        private ReportRepository subject = null!;

        [SetUp]
        public void SetUp()
        {
            var options = new DbContextOptionsBuilder<LighthouseAppContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;
            context = new LighthouseAppContext(options, Mock.Of<ICryptoService>(), Mock.Of<ILogger<LighthouseAppContext>>());
            subject = new ReportRepository(context);
        }

        [TearDown]
        public void TearDown()
        {
            context.Dispose();
        }

        [Test]
        public async Task An_owner_lists_its_reports_oldest_first()
        {
            var first = await Stored(new ReportOwner(UnitId.ForTeam(SharedId)), "First");
            var second = await Stored(new ReportOwner(UnitId.ForTeam(SharedId)), "Second");
            var third = await Stored(new ReportOwner(UnitId.ForTeam(SharedId)), "Third");

            int[] oldestFirst = [first.Id, second.Id, third.Id];

            var listed = subject.ListForOwner(new ReportOwner(UnitId.ForTeam(SharedId))).Select(report => report.Id);

            Assert.That(listed, Is.EqualTo(oldestFirst));
        }

        [Test]
        public async Task A_note_on_one_of_several_reports_of_a_Team_is_listed_and_found_on_that_report_alone()
        {
            var first = await Stored(new ReportOwner(UnitId.ForTeam(SharedId)), "First");
            var second = await Stored(new ReportOwner(UnitId.ForTeam(SharedId)), "Second");
            context.ReportNotes.AddRange(
                new ReportNote { ReportId = first.Id, Text = "Training took place", CreatedAt = CreatedAt },
                new ReportNote { ReportId = second.Id, Text = "Team grew to 9", CreatedAt = CreatedAt });
            await context.SaveChangesAsync();
            IReportNoteStore notes = subject;

            var onTheSecond = notes.NotesNewestFirst(new ReportOwner(UnitId.ForTeam(SharedId)), second.Id);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(onTheSecond.Select(note => note.Text), Is.EqualTo((string[])["Team grew to 9"]));
                Assert.That(notes.FindForEdit(new ReportOwner(UnitId.ForTeam(SharedId)), second.Id, onTheSecond[0].Id)?.Text, Is.EqualTo("Team grew to 9"));
                Assert.That(notes.FindForEdit(new ReportOwner(UnitId.ForTeam(SharedId)), first.Id, onTheSecond[0].Id), Is.Null, "a note is found only on its own report");
            }
        }

        [Test]
        public async Task A_Portfolio_lists_and_opens_its_own_reports_never_those_of_the_Team_sharing_its_id()
        {
            var teamReport = await Stored(new ReportOwner(UnitId.ForTeam(SharedId)), "The Team's");
            var portfolioReport = await Stored(new ReportOwner(UnitId.ForPortfolio(SharedId)), "The Portfolio's");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(subject.ListForOwner(new ReportOwner(UnitId.ForPortfolio(SharedId))).Select(report => report.Id), Is.EqualTo((int[])[portfolioReport.Id]));
                Assert.That(subject.ListForOwner(new ReportOwner(UnitId.ForTeam(SharedId))).Select(report => report.Id), Is.EqualTo((int[])[teamReport.Id]));
                Assert.That(subject.GetForOwner(new ReportOwner(UnitId.ForPortfolio(SharedId)), portfolioReport.Id)?.Name, Is.EqualTo("The Portfolio's"));
                Assert.That(subject.GetForOwner(new ReportOwner(UnitId.ForPortfolio(SharedId)), teamReport.Id), Is.Null);
            }
        }

        [Test]
        public async Task Several_owners_of_both_kinds_list_their_reports_in_one_read_leaving_other_owners_out()
        {
            var team = await Stored(new ReportOwner(UnitId.ForTeam(SharedId)), "The Team's");
            var portfolio = await Stored(new ReportOwner(UnitId.ForPortfolio(SharedId + 1)), "The Portfolio's");
            await Stored(new ReportOwner(UnitId.ForTeam(SharedId + 1)), "Another Team's");
            await Stored(new ReportOwner(UnitId.ForPortfolio(SharedId)), "Another Portfolio's");

            var listed = subject.ListForOwners([new ReportOwner(UnitId.ForTeam(SharedId)), new ReportOwner(UnitId.ForPortfolio(SharedId + 1))]);

            Assert.That(listed.Select(report => report.Id), Is.EqualTo((int[])[team.Id, portfolio.Id]));
        }

        [Test]
        public async Task No_owners_list_no_reports()
        {
            await Stored(new ReportOwner(UnitId.ForTeam(SharedId)), "The Team's");

            Assert.That(subject.ListForOwners([]), Is.Empty);
        }

        [Test]
        public async Task A_report_names_its_own_owner_and_an_unknown_report_names_none()
        {
            var teamReport = await Stored(new ReportOwner(UnitId.ForTeam(SharedId)), "The Team's");
            var portfolioReport = await Stored(new ReportOwner(UnitId.ForPortfolio(SharedId)), "The Portfolio's");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(subject.OwnerOf(teamReport.Id), Is.EqualTo(new ReportOwner(UnitId.ForTeam(SharedId))));
                Assert.That(subject.OwnerOf(portfolioReport.Id), Is.EqualTo(new ReportOwner(UnitId.ForPortfolio(SharedId))));
                Assert.That(subject.OwnerOf(portfolioReport.Id + 1), Is.Null);
            }
        }

        [Test]
        public async Task Discarding_pending_changes_forgets_what_was_not_saved_and_keeps_what_was()
        {
            var stored = await Stored(new ReportOwner(UnitId.ForTeam(SharedId)), "Stored");
            stored.Name = "Renamed but never saved";
            subject.Add(Report.For(new ReportOwner(UnitId.ForTeam(SharedId)), "then-and-now", "Never saved", CreatedAt));

            subject.DiscardPendingChanges();
            await subject.Save();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(subject.ListForOwner(new ReportOwner(UnitId.ForTeam(SharedId))).Select(report => report.Name), Is.EqualTo((string[])["Stored"]));
                Assert.That(context.ChangeTracker.Entries<Report>(), Is.Empty);
            }
        }

        [Test]
        public async Task Discarding_pending_changes_leaves_a_report_marked_for_removal_in_place()
        {
            var stored = await Stored(new ReportOwner(UnitId.ForTeam(SharedId)), "Stored");
            subject.Remove(new ReportOwner(UnitId.ForTeam(SharedId)), stored.Id);

            subject.DiscardPendingChanges();
            await subject.Save();

            Assert.That(subject.ListForOwner(new ReportOwner(UnitId.ForTeam(SharedId))).Select(report => report.Id), Is.EqualTo(new[] { stored.Id }));
        }

        [Test]
        public async Task A_change_that_lost_against_somebody_elses_is_forgotten_so_the_next_save_does_not_write_it_again()
        {
            var owner = new ReportOwner(UnitId.ForTeam(SharedId));
            var stored = await Stored(owner, "Theirs");
            subject.ExpectUnchangedSince(stored, Guid.Parse("33333333-3333-3333-3333-333333333333"));
            stored.Name = "Mine";

            Assert.That(async () => await subject.Save(), Throws.InstanceOf<DbUpdateConcurrencyException>());
            subject.Remove(owner, stored.Id);
            await subject.Save();

            Assert.That(subject.ListForOwner(owner), Is.Empty);
        }

        private async Task<Report> Stored(ReportOwner owner, string name)
        {
            var report = Report.For(owner, "then-and-now", name, CreatedAt);
            subject.Add(report);
            await subject.Save();
            return report;
        }
    }
}
