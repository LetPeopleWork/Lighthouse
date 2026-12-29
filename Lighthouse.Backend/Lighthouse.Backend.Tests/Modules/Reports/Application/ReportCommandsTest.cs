using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Reports.Application;
using Lighthouse.Backend.Modules.Reports.Domain;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Tests.TestDoubles;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.Reports.Application
{
    [TestFixture]
    public class ReportCommandsTest
    {
        private const string TemplateKey = "then-and-now";

        private const string StoredName = "Engagement start";

        private const string StoredPayload = "{\"stored\":true}";

        private static readonly ReportOwner Lightspeed = new ReportOwner(UnitId.ForTeam(42));

        private static readonly ReportOutcome<StoredReportContent> DoneWithoutAPayload = new(ReportOutcomeStatus.Done, null, null);

        private Mock<IReportWriter> writer = null!;
        private Mock<IReportTemplate> template = null!;

        [SetUp]
        public void SetUp()
        {
            writer = new Mock<IReportWriter>();
            template = new Mock<IReportTemplate>();
            template.Setup(t => t.Key).Returns(TemplateKey);
        }

        [Test]
        public async Task A_template_that_freezes_no_payload_is_refused_and_nothing_is_stored()
        {
            template.Setup(t => t.Freeze(Lightspeed, It.IsAny<NewReport>(), It.IsAny<ReportLayoutChoice>(), It.IsAny<ReportCalendar>())).Returns(DoneWithoutAPayload);

            var outcome = await Subject().Create(Lightspeed, new NewReport(TemplateKey, StoredName, ["cycle-time"], null), ReportLayoutChoice.NotNamed);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome.Status, Is.EqualTo(ReportOutcomeStatus.Refused));
                Assert.That(outcome.Code, Is.EqualTo(ReportRefusalCodes.TemplateNotSupported));
                writer.Verify(w => w.Add(It.IsAny<Report>()), Times.Never);
                writer.Verify(w => w.Save(), Times.Never);
            }
        }

        [Test]
        public async Task A_template_that_edits_to_no_payload_is_refused_and_the_report_is_left_as_it_was()
        {
            var report = Report.For(Lightspeed, TemplateKey, StoredName, new DateTime(2026, 10, 2, 7, 0, 0, DateTimeKind.Utc));
            report.TemplatePayloadJson = StoredPayload;
            writer.Setup(w => w.FindForEdit(Lightspeed, 17)).Returns(report);
            template.Setup(t => t.Edit(report, It.IsAny<ReportEdit>(), It.IsAny<ReportCalendar>())).Returns(new ReportOutcome<StoredReportContent>(ReportOutcomeStatus.Done, null, null));

            var outcome = await Subject().Edit(Lightspeed, 17, new ReportEdit("Renamed", ["cycle-time"], report.ConcurrencyToken, 30));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome.Status, Is.EqualTo(ReportOutcomeStatus.Refused));
                Assert.That(outcome.Code, Is.EqualTo(ReportRefusalCodes.TemplateNotSupported));
                Assert.That(report.Name, Is.EqualTo(StoredName));
                Assert.That(report.TemplatePayloadJson, Is.EqualTo(StoredPayload));
                writer.Verify(w => w.Save(), Times.Never);
            }
        }

        [Test]
        public async Task A_name_as_long_as_a_name_may_be_is_kept_without_the_blanks_around_it()
        {
            var longest = new string('x', Report.LongestName);
            var report = Report.For(Lightspeed, TemplateKey, StoredName, new DateTime(2026, 10, 2, 7, 0, 0, DateTimeKind.Utc));
            writer.Setup(w => w.FindForEdit(Lightspeed, 17)).Returns(report);
            template.Setup(t => t.Edit(report, It.IsAny<ReportEdit>(), It.IsAny<ReportCalendar>())).Returns(ReportOutcome<StoredReportContent>.Done(new StoredReportContent(StoredPayload, ["cycle-time"])));

            var outcome = await Subject().Edit(Lightspeed, 17, new ReportEdit($" {longest} ", ["cycle-time"], report.ConcurrencyToken, 30));

            Assert.That((outcome.Code, report.Name), Is.EqualTo(((string?)null, longest)));
        }

        [Test]
        public async Task A_new_report_stores_what_its_type_shows_not_what_was_asked()
        {
            Report? added = null;
            writer.Setup(w => w.Add(It.IsAny<Report>())).Callback((Report report) => added = report);
            template.Setup(t => t.Freeze(Lightspeed, It.IsAny<NewReport>(), It.IsAny<ReportLayoutChoice>(), It.IsAny<ReportCalendar>()))
                .Returns(ReportOutcome<StoredReportContent>.Done(new StoredReportContent(StoredPayload, ["s1", "s2"])));

            await Subject().Create(Lightspeed, new NewReport(TemplateKey, StoredName, [], null), ReportLayoutChoice.NotNamed);

            Assert.That((added?.ShownMetricKeysJson, added?.TemplatePayloadJson), Is.EqualTo(("""["s1","s2"]""", StoredPayload)));
        }

        // The template here is made up and answers the same payload whatever is asked, so it knows nothing of notes.
        [Test]
        public async Task The_choice_about_notes_is_stored_for_a_type_of_report_that_knows_nothing_of_it()
        {
            Report? added = null;
            writer.Setup(w => w.Add(It.IsAny<Report>())).Callback((Report report) => added = report);
            writer.Setup(w => w.FindForEdit(Lightspeed, 17)).Returns(() => added);
            var content = ReportOutcome<StoredReportContent>.Done(new StoredReportContent(StoredPayload, ["s1"]));
            template.Setup(t => t.Freeze(Lightspeed, It.IsAny<NewReport>(), It.IsAny<ReportLayoutChoice>(), It.IsAny<ReportCalendar>())).Returns(content);
            template.Setup(t => t.Edit(It.IsAny<Report>(), It.IsAny<ReportEdit>(), It.IsAny<ReportCalendar>())).Returns(content);

            await Subject().Create(Lightspeed, new NewReport(TemplateKey, StoredName, [], null), new ReportLayoutChoice(Sections: null, ReportNotesChoice.WithNames));
            var created = added?.TemplatePayloadJson;
            await Subject().Edit(Lightspeed, 17, new ReportEdit(StoredName, [], Guid.NewGuid(), null) { Layout = new ReportLayoutChoice(Sections: null, ReportNotesChoice.WithoutNames) });

            Assert.That((created, added?.TemplatePayloadJson), Is.EqualTo((
                """{"stored":true,"notesInPdf":"with-names"}""",
                """{"stored":true,"notesInPdf":"without-names"}""")));
        }

        private ReportCommands Subject()
        {
            var owners = new Mock<IReportOwnerLookup>();
            owners.Setup(o => o.Find(Lightspeed)).Returns(new ReportOwnerFacts("Lightspeed", 365));
            var timeProvider = new FakeTimeProvider(new DateTimeOffset(2026, 10, 2, 7, 0, 0, TimeSpan.Zero));
            var clock = new FakeLighthouseClock(timeProvider.GetUtcNow());

            return new ReportCommands(writer.Object, owners.Object, [template.Object], Mock.Of<ILicenseService>(), clock, timeProvider, NullLogger<ReportCommands>.Instance);
        }
    }
}
