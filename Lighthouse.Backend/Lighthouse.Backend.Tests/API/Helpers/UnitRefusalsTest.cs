using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Lighthouse.Backend.Tests.API.Helpers
{
    /// <summary>How a Team or Portfolio route answers a save or a refresh that Organisation set-up refused.</summary>
    [TestFixture]
    public class UnitRefusalsTest
    {
        [Test]
        public void An_item_type_not_on_the_level_is_refused_naming_the_type_the_level_and_the_connection()
        {
            var refusal = new AController().ItemTypeNotOnLevel(UnitRefusals.TeamItemTypeNotOnLevel, new UnitSaveOutcome.ItemTypeNotMapped("Bug", "Squad", "Our Jira"));
            var problem = (ProblemDetails)refusal.Value!;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusal.StatusCode, Is.EqualTo(StatusCodes.Status400BadRequest));
                Assert.That(problem.Extensions["code"], Is.EqualTo("team-item-type-not-on-level"));
                Assert.That(problem.Title, Is.EqualTo("Item type not on the level"));
                Assert.That(problem.Detail, Is.EqualTo(
                    "Bug is not on the Squad level of Our Jira. Pick item types from the ones that connection lists for the Squad level, and save again; nothing was saved."));
            }
        }

        [Test]
        public void A_refresh_of_a_unit_with_no_item_types_is_refused_and_says_its_data_is_kept()
        {
            var refusal = new AController().NeedsItemTypes();
            var problem = (ProblemDetails)refusal.Value!;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusal.StatusCode, Is.EqualTo(StatusCodes.Status409Conflict));
                Assert.That(problem.Extensions["code"], Is.EqualTo("unit-needs-item-types"));
                Assert.That(problem.Title, Is.EqualTo("Item types needed"));
                Assert.That(problem.Detail, Is.EqualTo(
                    "This unit reads no item types, so a refresh would find nothing; its data is kept. Tick at least one item type in its settings, save, and refresh again."));
            }
        }

        private sealed class AController : ControllerBase
        {
            public AController()
            {
                ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
                ProblemDetailsFactory = new PlainProblemDetailsFactory();
            }
        }

        private sealed class PlainProblemDetailsFactory : ProblemDetailsFactory
        {
            public override ProblemDetails CreateProblemDetails(HttpContext httpContext, int? statusCode = null, string? title = null, string? type = null, string? detail = null, string? instance = null)
                => new() { Status = statusCode, Title = title, Type = type, Detail = detail, Instance = instance };

            public override ValidationProblemDetails CreateValidationProblemDetails(HttpContext httpContext, ModelStateDictionary modelStateDictionary, int? statusCode = null, string? title = null, string? type = null, string? detail = null, string? instance = null)
                => new(modelStateDictionary) { Status = statusCode, Title = title, Type = type, Detail = detail, Instance = instance };
        }
    }
}
