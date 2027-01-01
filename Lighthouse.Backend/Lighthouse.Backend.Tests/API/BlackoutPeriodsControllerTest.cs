using System.Reflection;
using Lighthouse.Backend.API;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.Modules.Licensing.Adapters.Http;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Lighthouse.Backend.Tests.API
{
    [TestFixture]
    public class BlackoutPeriodsControllerTest
    {
        private Mock<IBlackoutPeriodService> serviceMock;
        private BlackoutPeriodsController subject;

        [SetUp]
        public void SetUp()
        {
            serviceMock = new Mock<IBlackoutPeriodService>();
            subject = new BlackoutPeriodsController(serviceMock.Object);
        }

        [Test]
        public void GetAll_ServiceReturnsData_ReturnsOkWithData()
        {
            var periods = new List<BlackoutPeriod>
            {
                new BlackoutPeriod(new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 5), "New Year") { Id = 1 },
                new BlackoutPeriod(new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 3), "Summer") { Id = 2 }
            };
            serviceMock.Setup(s => s.GetAll()).Returns(periods);

            var result = subject.GetAll();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
                var okResult = result.Result as OkObjectResult;
                Assert.That(okResult!.StatusCode, Is.EqualTo(200));
                Assert.That(okResult.Value, Is.EqualTo(periods));
            }
        }

        [Test]
        public void GetAll_ServiceReturnsEmpty_ReturnsOkWithEmptyList()
        {
            serviceMock.Setup(s => s.GetAll()).Returns([]);

            var result = subject.GetAll();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
                var okResult = result.Result as OkObjectResult;
                Assert.That(okResult!.StatusCode, Is.EqualTo(200));
            }
        }

        [Test]
        public async Task Create_ValidDto_ReturnsCreatedWithPeriod()
        {
            var dto = new BlackoutPeriodDto
            {
                Start = new DateOnly(2026, 4, 10),
                End = new DateOnly(2026, 4, 15),
                Description = "Spring break"
            };

            var created = new BlackoutPeriod(dto.Start, dto.End, dto.Description) { Id = 1 };

            serviceMock.Setup(s => s.Create(dto)).ReturnsAsync(new CalendarWriteOutcome<BlackoutPeriod>.Written(created));

            var result = await subject.Create(dto);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Is.InstanceOf<CreatedAtActionResult>());
                var createdResult = result as CreatedAtActionResult;
                Assert.That(createdResult!.StatusCode, Is.EqualTo(201));
                Assert.That(createdResult.Value, Is.EqualTo(created));
            }
        }

        [Test]
        public async Task Create_InvalidDates_ReturnsBadRequest()
        {
            var dto = new BlackoutPeriodDto
            {
                Start = new DateOnly(2026, 4, 15),
                End = new DateOnly(2026, 4, 10)
            };

            serviceMock.Setup(s => s.Create(dto)).ReturnsAsync(new CalendarWriteOutcome<BlackoutPeriod>.NotAccepted("Start date must be on or before end date."));

            var result = await subject.Create(dto);

            Assert.That((result as BadRequestObjectResult)?.Value, Is.EqualTo("Start date must be on or before end date."));
        }

        [Test]
        public async Task Update_ValidDto_ReturnsOkWithUpdatedPeriod()
        {
            var dto = new BlackoutPeriodDto
            {
                Start = new DateOnly(2026, 5, 1),
                End = new DateOnly(2026, 5, 10),
                Description = "Updated"
            };

            var updated = new BlackoutPeriod(dto.Start, dto.End, dto.Description) { Id = 1 };

            serviceMock.Setup(s => s.Update(1, dto)).ReturnsAsync(new CalendarWriteOutcome<BlackoutPeriod>.Written(updated));

            var result = await subject.Update(1, dto);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Is.InstanceOf<OkObjectResult>());
                var okResult = result as OkObjectResult;
                Assert.That(okResult!.Value, Is.EqualTo(updated));
            }
        }

        [Test]
        public async Task Update_NonExistingId_ReturnsNotFound()
        {
            var dto = new BlackoutPeriodDto
            {
                Start = new DateOnly(2026, 5, 1),
                End = new DateOnly(2026, 5, 10)
            };

            serviceMock.Setup(s => s.Update(999, dto)).ReturnsAsync(new CalendarWriteOutcome<BlackoutPeriod>.NotFound("Blackout period with id 999 not found."));

            var result = await subject.Update(999, dto);

            Assert.That((result as NotFoundObjectResult)?.Value, Is.EqualTo("Blackout period with id 999 not found."));
        }

        [Test]
        public async Task Update_InvalidDates_ReturnsBadRequest()
        {
            var dto = new BlackoutPeriodDto
            {
                Start = new DateOnly(2026, 5, 10),
                End = new DateOnly(2026, 5, 1)
            };

            serviceMock.Setup(s => s.Update(1, dto)).ReturnsAsync(new CalendarWriteOutcome<BlackoutPeriod>.NotAccepted("Start date must be on or before end date."));

            var result = await subject.Update(1, dto);

            Assert.That((result as BadRequestObjectResult)?.Value, Is.EqualTo("Start date must be on or before end date."));
        }

        [Test]
        public async Task Delete_ExistingId_ReturnsNoContent()
        {
            serviceMock.Setup(s => s.Delete(1)).ReturnsAsync(new CalendarWriteOutcome<int>.Written(1));

            var result = await subject.Delete(1);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Is.InstanceOf<NoContentResult>());
                serviceMock.Verify(s => s.Delete(1), Times.Once);
            }
        }

        [Test]
        public async Task Delete_NonExistingId_ReturnsNotFound()
        {
            serviceMock.Setup(s => s.Delete(999)).ReturnsAsync(new CalendarWriteOutcome<int>.NotFound("Blackout period with id 999 not found."));

            var result = await subject.Delete(999);

            Assert.That((result as NotFoundObjectResult)?.Value, Is.EqualTo("Blackout period with id 999 not found."));
        }

        [Test]
        public async Task A_change_refused_for_want_of_Premium_answers_as_the_licence_guard_does()
        {
            serviceMock.Setup(s => s.Delete(1)).ReturnsAsync(new CalendarWriteOutcome<int>.NotPremium());

            var result = await subject.Delete(1) as ObjectResult;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result?.StatusCode, Is.EqualTo(StatusCodes.Status403Forbidden));
                Assert.That(result?.Value, Is.EqualTo(ILicenseService.PremiumRequired));
            }
        }

        [TestCase(nameof(BlackoutPeriodsController.Create))]
        [TestCase(nameof(BlackoutPeriodsController.Update))]
        [TestCase(nameof(BlackoutPeriodsController.Delete))]
        public void A_change_is_for_a_System_Admin_with_a_Premium_license(string name)
        {
            var action = typeof(BlackoutPeriodsController).GetMethod(name)!;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(action.GetCustomAttribute<RbacGuardAttribute>()?.Requirement, Is.EqualTo(RbacGuardRequirement.SystemAdmin));
                Assert.That(action.GetCustomAttribute<LicenseGuardAttribute>()?.RequirePremium, Is.True);
            }
        }

        [Test]
        public void Reading_the_calendar_is_open_without_a_right_or_Premium()
        {
            var action = typeof(BlackoutPeriodsController).GetMethod(nameof(BlackoutPeriodsController.GetAll))!;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(action.GetCustomAttribute<RbacGuardAttribute>(), Is.Null);
                Assert.That(action.GetCustomAttribute<LicenseGuardAttribute>(), Is.Null);
            }
        }
    }
}
