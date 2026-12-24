using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Promises.Application;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Microsoft.AspNetCore.Mvc;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.API
{
    [Route("api/v1/deliveries/{deliveryId:int}/notes")]
    [Route("api/latest/deliveries/{deliveryId:int}/notes")]
    [ApiController]
    public class DeliveryNotesController(
        DeliveryNoteQueries noteQueries,
        DeliveryNoteCommands noteCommands,
        IDeliveryRepository deliveryRepository,
        IRbacAdministrationService rbacAdministrationService,
        ICurrentUserProfileService currentUserProfileService,
        ILighthouseClock clock)
        : ControllerBase
    {
        [CheckedInHandler("Looks up the Portfolio of the Delivery and requires read access to it.")]
        [HttpGet]
        public async Task<ActionResult<IEnumerable<DeliveryNoteDto>>> GetNotes(int deliveryId)
        {
            var scopeCheck = await CheckScopeAsync(deliveryId, RbacGuardRequirement.PortfolioRead);
            if (scopeCheck is not null)
            {
                return scopeCheck;
            }

            var notes = await noteQueries.NotesOf(deliveryId, HttpContext?.RequestAborted ?? default);

            var currentAuthor = await CurrentAuthorAsync();

            return Ok(notes.Select(note => ToDto(note, currentAuthor)).ToList());
        }

        [CheckedInHandler("Looks up the Portfolio of the Delivery and requires write access to it.")]
        [HttpPost]
        public async Task<ActionResult<DeliveryNoteDto>> AddNote(int deliveryId, [FromBody] DeliveryNoteRequest request)
        {
            var scopeCheck = await CheckScopeAsync(deliveryId, RbacGuardRequirement.PortfolioWrite);
            if (scopeCheck is not null)
            {
                return scopeCheck;
            }

            RefuseWhenArchived(deliveryId);

            var text = DeliveryNoteText.Of(request?.Text);

            var author = await CurrentAuthorAsync();

            var note = await noteCommands.Add(
                deliveryId, text, clock.Now.UtcDateTime, author?.Id, author?.DisplayName, HttpContext?.RequestAborted ?? default);

            return Ok(ToDto(note, author));
        }

        [CheckedInHandler("Requires write access to the Portfolio of the Delivery, and only its author may edit a signed note.")]
        [HttpPut("{noteId:int}")]
        public async Task<ActionResult<DeliveryNoteDto>> UpdateNote(int deliveryId, int noteId, [FromBody] DeliveryNoteRequest request)
        {
            var scopeCheck = await CheckScopeAsync(deliveryId, RbacGuardRequirement.PortfolioWrite);
            if (scopeCheck is not null)
            {
                return scopeCheck;
            }

            RefuseWhenArchived(deliveryId);

            var note = await noteCommands.Find(deliveryId, noteId, HttpContext?.RequestAborted ?? default);
            if (note is null)
            {
                return NotFound();
            }

            var author = await CurrentAuthorAsync();
            if (!MayModify(note, author))
            {
                return Forbid();
            }

            await noteCommands.Edit(
                note, DeliveryNoteText.Of(request?.Text), clock.Now.UtcDateTime, HttpContext?.RequestAborted ?? default);

            return Ok(ToDto(note, author));
        }

        [CheckedInHandler("Requires write access to the Portfolio of the Delivery, and only its author may delete a signed note.")]
        [HttpDelete("{noteId:int}")]
        public async Task<IActionResult> DeleteNote(int deliveryId, int noteId)
        {
            var scopeCheck = await CheckScopeAsync(deliveryId, RbacGuardRequirement.PortfolioWrite);
            if (scopeCheck is not null)
            {
                return scopeCheck;
            }

            RefuseWhenArchived(deliveryId);

            var note = await noteCommands.Find(deliveryId, noteId, HttpContext?.RequestAborted ?? default);
            if (note is null)
            {
                return NotFound();
            }

            if (!MayModify(note, await CurrentAuthorAsync()))
            {
                return Forbid();
            }

            await noteCommands.Remove(note, HttpContext?.RequestAborted ?? default);

            return NoContent();
        }

        /// <summary>
        /// Notes are what a Delivery's story is written in, and archiving one is the moment that story
        /// stops. Reading stays open; writing does not, and the refusal says the Delivery is closed
        /// rather than that the caller lacks rights, because those send the reader to two very
        /// different places.
        /// </summary>
        private void RefuseWhenArchived(int deliveryId)
        {
            if (deliveryRepository.IsArchived(deliveryId))
            {
                throw DeliveryArchivedException.CannotBeChanged(deliveryId);
            }
        }

        private static bool MayModify(DeliveryNote note, UserProfile? currentAuthor)
        {
            return note.MayBeChangedBy(currentAuthor?.Id);
        }

        private Task<UserProfile?> CurrentAuthorAsync()
        {
            return currentUserProfileService.GetOrCreateFromPrincipalAsync(
                User, HttpContext?.RequestAborted ?? default);
        }

        private DeliveryNoteDto ToDto(DeliveryNote note, UserProfile? currentAuthor)
        {
            return new DeliveryNoteDto(
                note,
                clock.ToInstanceDay(note.CreatedAt),
                note.LastEditedAt.HasValue ? clock.ToInstanceDay(note.LastEditedAt.Value) : null,
                MayModify(note, currentAuthor));
        }

        private async Task<ActionResult?> CheckScopeAsync(int deliveryId, RbacGuardRequirement requirement)
        {
            var portfolioId = deliveryRepository.GetUpperUnitId(deliveryId);
            if (!portfolioId.HasValue)
            {
                return NotFound();
            }

            if (!await rbacAdministrationService.CanSatisfyRequirementAsync(
                    User,
                    requirement,
                    portfolioId.Value,
                    HttpContext?.RequestAborted ?? default))
            {
                return Forbid();
            }

            return null;
        }
    }
}
