using HotChocolate;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Reports.Adapters.GraphQl;
using Lighthouse.Backend.Modules.Reports.Application;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.Reports.Adapters.GraphQl
{
    [TestFixture]
    public class ReportChangeFieldsTest
    {
        [Test]
        public async Task Changing_the_windows_of_a_metrics_report_is_a_mistake_of_the_caller_and_changes_nothing()
        {
            var owner = new ReportOwner(new UnitId(LevelId.FromNumber(1), 7));
            var owners = Mock.Of<IReportOwnerLookup>(lookup => lookup.Find(owner) == new ReportOwnerFacts("Checkout", 365));
            var queries = Mock.Of<IReportQueries>(reports => reports.TemplateKeyOf(owner, 5) == MetricsReportTemplate.TemplateKey);
            var commands = new Mock<IReportCommands>();
            var edit = new ReportEditInput("Renamed", [], Guid.NewGuid(), new ReportEditThenAndNowInput(NowLengthDays: null), Sections: null, NotesInPdf: null, Metrics: null);

            var mistake = await Assert.ThrowsAsync<GraphQLException>(() => new ReportChangeFields().EditReport(new UnitKey(1, 7), 5, edit, owners, commands.Object, queries));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(mistake?.Errors.Single().Code, Is.EqualTo("invalid-request"));
                commands.VerifyNoOtherCalls();
            }
        }
    }
}
