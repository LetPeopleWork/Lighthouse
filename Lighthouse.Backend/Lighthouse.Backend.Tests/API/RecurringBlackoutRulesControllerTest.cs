using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Licensing.Adapters.Http;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using System.Reflection;
using Lighthouse.Backend.API;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;

namespace Lighthouse.Backend.Tests.API
{
    [TestFixture]
    public class RecurringBlackoutRulesControllerTest
    {
        private Mock<IRecurringBlackoutRuleService> serviceMock;
        private RecurringBlackoutRulesController subject;

        [SetUp]
        public void SetUp()
        {
            serviceMock = new Mock<IRecurringBlackoutRuleService>();
            subject = new RecurringBlackoutRulesController(serviceMock.Object);
        }

        [Test]
        public void Constructor_NullService_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new RecurringBlackoutRulesController(null!));
        }

        [Test]
        public void GetAll_ServiceReturnsRules_ReturnsOkWithRules()
        {
            var rules = new[] { ValidDto() };
            serviceMock.Setup(s => s.GetAll()).Returns(rules);

            var result = subject.GetAll();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
                var okResult = result.Result as OkObjectResult;
                Assert.That(okResult!.Value, Is.EqualTo(rules));
            }
        }

        [Test]
        public async Task Create_ServiceThrowsArgumentException_ReturnsBadRequestWithMessage()
        {
            var dto = ValidDto();
            serviceMock.Setup(s => s.Create(dto)).ReturnsAsync(new CalendarWriteOutcome<RecurringBlackoutRuleDto>.NotAccepted("Repeat interval must be at least 1 week."));

            var result = await subject.Create(dto);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Is.InstanceOf<BadRequestObjectResult>());
                var badRequest = result as BadRequestObjectResult;
                Assert.That(badRequest!.Value, Is.EqualTo("Repeat interval must be at least 1 week."));
            }
        }

        [Test]
        public async Task Update_ServiceThrowsKeyNotFound_ReturnsNotFoundWithMessage()
        {
            var dto = ValidDto();
            serviceMock.Setup(s => s.Update(99, dto)).ReturnsAsync(new CalendarWriteOutcome<RecurringBlackoutRuleDto>.NotFound("Recurring blackout rule with id 99 not found."));

            var result = await subject.Update(99, dto);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Is.InstanceOf<NotFoundObjectResult>());
                var notFound = result as NotFoundObjectResult;
                Assert.That(notFound!.Value, Is.EqualTo("Recurring blackout rule with id 99 not found."));
            }
        }

        [Test]
        public async Task Update_ServiceThrowsArgumentException_ReturnsBadRequest()
        {
            var dto = ValidDto();
            serviceMock.Setup(s => s.Update(1, dto)).ReturnsAsync(new CalendarWriteOutcome<RecurringBlackoutRuleDto>.NotAccepted("Select at least one weekday for the rule to repeat on."));

            var result = await subject.Update(1, dto);

            Assert.That((result as BadRequestObjectResult)?.Value, Is.EqualTo("Select at least one weekday for the rule to repeat on."));
        }

        [Test]
        public async Task Delete_ServiceThrowsKeyNotFound_ReturnsNotFound()
        {
            serviceMock.Setup(s => s.Delete(99)).ReturnsAsync(new CalendarWriteOutcome<int>.NotFound("Recurring blackout rule with id 99 not found."));

            var result = await subject.Delete(99);

            Assert.That((result as NotFoundObjectResult)?.Value, Is.EqualTo("Recurring blackout rule with id 99 not found."));
        }

        [Test]
        public async Task A_change_that_was_made_answers_as_it_did()
        {
            var sent = ValidDto();
            var stored = ValidDto();
            stored.Id = 7;
            serviceMock.Setup(s => s.Create(sent)).ReturnsAsync(new CalendarWriteOutcome<RecurringBlackoutRuleDto>.Written(stored));
            serviceMock.Setup(s => s.Update(7, sent)).ReturnsAsync(new CalendarWriteOutcome<RecurringBlackoutRuleDto>.Written(stored));
            serviceMock.Setup(s => s.Delete(7)).ReturnsAsync(new CalendarWriteOutcome<int>.Written(7));

            var created = await subject.Create(sent);
            var updated = await subject.Update(7, sent);
            var deleted = await subject.Delete(7);

            using (Assert.EnterMultipleScope())
            {
                Assert.That((created as CreatedAtActionResult)?.Value, Is.SameAs(stored));
                Assert.That((updated as OkObjectResult)?.Value, Is.SameAs(stored));
                Assert.That(deleted, Is.InstanceOf<NoContentResult>());
            }
        }

        [TestCase(nameof(RecurringBlackoutRulesController.Create))]
        [TestCase(nameof(RecurringBlackoutRulesController.Update))]
        [TestCase(nameof(RecurringBlackoutRulesController.Delete))]
        public void A_change_is_for_a_System_Admin_with_a_Premium_license(string name)
        {
            var action = typeof(RecurringBlackoutRulesController).GetMethod(name)!;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(action.GetCustomAttribute<RbacGuardAttribute>()?.Requirement, Is.EqualTo(RbacGuardRequirement.SystemAdmin));
                Assert.That(action.GetCustomAttribute<LicenseGuardAttribute>()?.RequirePremium, Is.True);
            }
        }

        [Test]
        public void Reading_the_calendar_is_open_without_a_right_or_Premium()
        {
            var action = typeof(RecurringBlackoutRulesController).GetMethod(nameof(RecurringBlackoutRulesController.GetAll))!;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(action.GetCustomAttribute<RbacGuardAttribute>(), Is.Null);
                Assert.That(action.GetCustomAttribute<LicenseGuardAttribute>(), Is.Null);
            }
        }

        private static RecurringBlackoutRuleDto ValidDto()
        {
            return new RecurringBlackoutRuleDto
            {
                Weekdays = [DayOfWeek.Monday],
                IntervalWeeks = 2,
                Start = new DateOnly(2026, 6, 1),
                End = null,
                Description = "Rule",
            };
        }
    }
}
