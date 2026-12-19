using Lighthouse.Backend.API;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Reports.Application;
using Lighthouse.Backend.Platform.Host;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Lighthouse.Backend.Tests.API
{
    /// <summary>
    /// A report route names a unit by its level and number. When no unit of that level has the number, the route answers
    /// 404 and reads or writes no report or note, so it never answers for a unit with the same number on another level.
    /// </summary>
    public class UnitReportRoutesNotFoundTest
    {
        private const int LevelThree = 3;
        private const int Number = 7;
        private const int ReportId = 11;

        private Mock<IReportOwnerLookup> owners = null!;

        [SetUp]
        public void NoUnitOfTheLevelHasTheNumber()
        {
            owners = new Mock<IReportOwnerLookup>();
            owners.Setup(lookup => lookup.OnLevel(It.IsAny<LevelId>(), It.IsAny<int>())).Returns((ReportOwner?)null);
        }

        [Test]
        public async Task The_reports_of_a_unit_not_on_the_named_level_are_not_found()
        {
            var controller = new UnitReportsController(
                new Mock<IReportQueries>(MockBehavior.Strict).Object,
                new Mock<IReportCommands>(MockBehavior.Strict).Object,
                owners.Object);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(controller.GetReports(LevelThree, Number).Result, Is.InstanceOf<NotFoundResult>());
                Assert.That(controller.GetReport(LevelThree, Number, ReportId).Result, Is.InstanceOf<NotFoundResult>());
                Assert.That(await controller.DeleteReport(LevelThree, Number, ReportId), Is.InstanceOf<NotFoundResult>());
            }

            owners.Verify(lookup => lookup.OnLevel(LevelId.FromNumber(LevelThree), Number), Times.Exactly(3));
        }

        [Test]
        public async Task The_notes_of_a_report_of_a_unit_not_on_the_named_level_are_not_found()
        {
            var controller = new UnitReportNotesController(
                new Mock<IReportNoteQueries>(MockBehavior.Strict).Object,
                new Mock<IReportNoteCommands>(MockBehavior.Strict).Object,
                Mock.Of<ICurrentUserProfileService>(),
                Mock.Of<IAuthModeResolver>(),
                Mock.Of<ILighthouseClock>(),
                owners.Object);

            using (Assert.EnterMultipleScope())
            {
                Assert.That((await controller.GetNotes(LevelThree, Number, ReportId)).Result, Is.InstanceOf<NotFoundResult>());
                Assert.That(await controller.DeleteReportNote(LevelThree, Number, ReportId, 1), Is.InstanceOf<NotFoundResult>());
            }

            owners.Verify(lookup => lookup.OnLevel(LevelId.FromNumber(LevelThree), Number), Times.Exactly(2));
        }
    }
}
