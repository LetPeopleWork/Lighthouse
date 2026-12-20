using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.Models;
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
        public void A_unit_on_a_level_its_connection_cannot_fill_is_refused_naming_the_connection_the_tracker_and_the_highest_level_it_fills()
        {
            var refusal = new AController().LevelNotFilledByConnection(new UnitSaveOutcome.LevelNotFilledByConnection(WorkTrackingSystems.Linear, "Our Linear", "Portfolio", "Team"));
            var problem = (ProblemDetails)refusal.Value!;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusal.StatusCode, Is.EqualTo(StatusCodes.Status409Conflict));
                Assert.That(problem.Extensions["code"], Is.EqualTo("level-not-filled-by-connection"));
                Assert.That(problem.Title, Is.EqualTo("Level not filled by the connection"));
                Assert.That(problem.Detail, Is.EqualTo(
                    "Our Linear is a Linear connection, which fills the levels up to the Team level only, so it cannot hold a Portfolio. "
                    + "Pick a connection to a tracker that fills the Portfolio level, or add a unit on the Team level or below; nothing was saved."));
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

        [Test]
        public void A_create_on_a_removed_level_is_refused_naming_the_level_in_the_organisations_word_and_who_adds_it_back()
        {
            var refusal = new AController().LevelRemoved("Initiative");
            var problem = (ProblemDetails)refusal.Value!;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusal.StatusCode, Is.EqualTo(StatusCodes.Status409Conflict));
                Assert.That(problem.Extensions["code"], Is.EqualTo("level-removed"));
                Assert.That(problem.Title, Is.EqualTo("Level removed"));
                Assert.That(problem.Detail, Is.EqualTo("There is no Initiative level. A System Admin adds it back in Organization, Structure & terms."));
            }
        }

        [Test]
        public void A_create_that_kept_losing_to_other_level_changes_is_refused_and_says_to_load_the_levels_again()
        {
            var refusal = new AController().LevelsChangedMeanwhile();
            var problem = (ProblemDetails)refusal.Value!;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusal.StatusCode, Is.EqualTo(StatusCodes.Status409Conflict));
                Assert.That(problem.Extensions["code"], Is.EqualTo("level-changed-meanwhile"));
                Assert.That(problem.Title, Is.EqualTo("Levels changed meanwhile"));
                Assert.That(problem.Detail, Is.EqualTo("Someone changed the levels meanwhile. Load them again and retry."));
            }
        }

        [Test]
        public void A_save_that_another_change_overtook_is_refused_as_a_concurrency_conflict()
        {
            var refusal = new AController().SavedByAnotherMeanwhile();
            var problem = (ProblemDetails)refusal.Value!;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusal.StatusCode, Is.EqualTo(StatusCodes.Status409Conflict));
                Assert.That(problem.Extensions["code"], Is.EqualTo("concurrency-conflict"));
                Assert.That(problem.Title, Is.EqualTo("Concurrency conflict"));
                Assert.That(problem.Detail, Is.EqualTo("This item was changed by someone else since you loaded it. Reload and re-apply your change."));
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
