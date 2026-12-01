using Lighthouse.Backend.API;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Lighthouse.Backend.Tests.API.Helpers
{
    [TestFixture]
    public class ApiHelpersTest
    {
        private Mock<IUnitReader> unitReaderMock;

        [SetUp]
        public void Setup()
        {
            unitReaderMock = new Mock<IUnitReader>();
        }

        [Test]
        public async Task GetPortfolioByIdAnExecuteAction_AsyncAction_UnknownPortfolio_AnswersNotFoundAndRunsNothing()
        {
            var ran = false;

            var result = await new AController().GetPortfolioByIdAnExecuteAction(unitReaderMock.Object, 7, async portfolio =>
            {
                ran = true;
                await Task.Yield();
                return portfolio.Name;
            });

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<NotFoundResult>());
                Assert.That(ran, Is.False);
            }
        }

        [Test]
        public async Task GetPortfolioByIdAnExecuteAction_AsyncAction_KnownPortfolio_AnswersOkWithTheActionsResult()
        {
            unitReaderMock.Setup(x => x.FindPortfolio(7)).Returns(new Portfolio { Id = 7, Name = "Seven" });

            var result = await new AController().GetPortfolioByIdAnExecuteAction(unitReaderMock.Object, 7, async portfolio =>
            {
                await Task.Yield();
                return portfolio.Name;
            });

            Assert.That((result.Result as OkObjectResult)?.Value, Is.EqualTo("Seven"));
        }

        private sealed class AController : ControllerBase
        {
        }
    }
}
