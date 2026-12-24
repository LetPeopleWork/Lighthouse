using System.Security.Claims;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Promises;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Lighthouse.Backend.Tests.API
{
    /// <summary>
    /// Asking who the caller is stores a user profile for somebody who has none yet. A call about a note that is
    /// refused anyway must therefore be refused before that question is asked. The refusals come in a fixed order, so
    /// that nobody without the right to write learns whether a Delivery is archived or a note exists. Each test
    /// therefore meets every later reason to refuse as well, and expects the first one.
    /// </summary>
    [TestFixture]
    [FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
    public class DeliveryNoteRefusalsCreateNoProfileTest
    {
        private const int DeliveryId = 42;
        private const int UpperUnitId = 7;
        private const int MissingNoteId = 999;
        private const string NoteAsItWas = "Vendor slipped a week";

        private static readonly TestCaseData[] ChangesToANoteThatDoesNotExist =
        [
            AChange("editing a note that does not exist", EditAMissingNote),
            AChange("deleting a note that does not exist", DeleteAMissingNote),
        ];

        private static readonly TestCaseData[] EveryChange =
        [
            AChange("adding a note", Add),
            .. ChangesToANoteThatDoesNotExist,
        ];

        private readonly string databaseName = Guid.NewGuid().ToString();
        private readonly Mock<IDeliveryRepository> deliveries = new();
        private readonly Mock<IRbacAdministrationService> rights = new();
        private readonly Mock<ICurrentUserProfileService> profiles = new();

        [TestCaseSource(nameof(EveryChange))]
        public async Task ACallerWhoMayOnlyRead_IsForbidden_BeforeAnArchivedDeliveryOrAMissingNoteIsMentioned_AndGetsNoProfile(Func<DeliveryNotesController, Task<IActionResult>> change)
        {
            await GivenADeliveryWithOneNote();
            GivenTheCallerMayOnlyRead();
            GivenTheDeliveryIsArchived();

            using (Assert.EnterMultipleScope())
            {
                await Assert.ThatAsync(
                    () => WhenTheNotesAreChanged(change),
                    Is.InstanceOf<ForbidResult>(),
                    "A caller without the right to write must be told only that, because the other reasons say something about the Delivery and its notes.");
                await ThenTheNoteIsAsItWas();
                ThenNoProfileWasAskedFor();
            }
        }

        [TestCaseSource(nameof(EveryChange))]
        public async Task ChangingTheNotesOfAnArchivedDelivery_IsRefusedAsArchived_BeforeAMissingNoteIsMentioned_AndCreatesNoProfile(Func<DeliveryNotesController, Task<IActionResult>> change)
        {
            await GivenADeliveryWithOneNote();
            GivenTheCallerMayWrite();
            GivenTheDeliveryIsArchived();

            using (Assert.EnterMultipleScope())
            {
                await Assert.ThatAsync(
                    () => WhenTheNotesAreChanged(change),
                    Throws.TypeOf<DeliveryArchivedException>().With.Property(nameof(DeliveryArchivedException.Code)).EqualTo("delivery-archived"),
                    "The notes of an archived Delivery are closed, so the change must be refused with the reason that it is archived.");
                await ThenTheNoteIsAsItWas();
                ThenNoProfileWasAskedFor();
            }
        }

        [TestCaseSource(nameof(ChangesToANoteThatDoesNotExist))]
        public async Task ChangingANoteThatDoesNotExist_IsNotFound_AndCreatesNoProfile(Func<DeliveryNotesController, Task<IActionResult>> change)
        {
            await GivenADeliveryWithOneNote();
            GivenTheCallerMayWrite();

            var answer = await WhenTheNotesAreChanged(change);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer, Is.InstanceOf<NotFoundResult>(),
                    "A note that does not exist must be answered with Not Found, because there is nothing to change.");
                await ThenTheNoteIsAsItWas();
                ThenNoProfileWasAskedFor();
            }
        }

        private static TestCaseData AChange(string name, Func<DeliveryNotesController, Task<IActionResult>> change)
            => new TestCaseData(change).SetArgDisplayNames(name);

        private static async Task<IActionResult> Add(DeliveryNotesController notes)
            => (await notes.AddNote(DeliveryId, new DeliveryNoteRequest { Text = "written too late" })).Result!;

        private static async Task<IActionResult> EditAMissingNote(DeliveryNotesController notes)
            => (await notes.UpdateNote(DeliveryId, MissingNoteId, new DeliveryNoteRequest { Text = "corrected too late" })).Result!;

        private static Task<IActionResult> DeleteAMissingNote(DeliveryNotesController notes)
            => notes.DeleteNote(DeliveryId, MissingNoteId);

        private async Task GivenADeliveryWithOneNote()
        {
            deliveries.Setup(repository => repository.GetUpperUnitId(DeliveryId)).Returns(UpperUnitId);

            await using var context = CreateContext();
            var note = DeliveryNote.Write(DeliveryId, DeliveryNoteText.Of(NoteAsItWas), TestToday.FrozenNow.UtcDateTime, null, null);
            context.DeliveryNotes.Add(note);
            await context.SaveChangesAsync();
        }

        private void GivenTheCallerMayOnlyRead() => GivenTheCallerHas(RbacGuardRequirement.PortfolioRead);

        private void GivenTheCallerMayWrite() => GivenTheCallerHas(RbacGuardRequirement.PortfolioWrite);

        private void GivenTheCallerHas(RbacGuardRequirement right)
            => rights
                .Setup(service => service.CanSatisfyRequirementAsync(It.IsAny<ClaimsPrincipal>(), right, UpperUnitId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

        private void GivenTheDeliveryIsArchived()
            => deliveries.Setup(repository => repository.IsArchived(DeliveryId)).Returns(true);

        // The controller comes from what the module registers, so a service it starts to need is found there.
        private async Task<IActionResult> WhenTheNotesAreChanged(Func<DeliveryNotesController, Task<IActionResult>> change)
        {
            var services = new ServiceCollection();
            services.AddPromises();
            services.AddScoped(_ => CreateContext());
            services.AddScoped(_ => deliveries.Object);
            services.AddScoped(_ => rights.Object);
            services.AddScoped(_ => profiles.Object);
            services.AddSingleton<ILighthouseClock>(TestToday.Clock);

            await using var provider = services.BuildServiceProvider(validateScopes: true);
            await using var scope = provider.CreateAsyncScope();

            return await change(ActivatorUtilities.CreateInstance<DeliveryNotesController>(scope.ServiceProvider));
        }

        private void ThenNoProfileWasAskedFor()
            => profiles.Verify(
                service => service.GetOrCreateFromPrincipalAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<CancellationToken>()),
                Times.Never,
                "A refused change must not look up who the caller is, because that stores a user profile for nothing.");

        private async Task ThenTheNoteIsAsItWas()
        {
            await using var context = CreateContext();
            var stored = await context.DeliveryNotes.Select(note => new { note.Text, note.LastEditedAt }).ToListAsync();

            Assert.That(stored, Is.EqualTo(new[] { new { Text = NoteAsItWas, LastEditedAt = (DateTime?)null } }),
                "A refused change must leave the stored notes as they were: the same one note, with its text and no edit mark.");
        }

        private LighthouseAppContext CreateContext()
            => new(
                new DbContextOptionsBuilder<LighthouseAppContext>().UseInMemoryDatabase(databaseName).Options,
                Mock.Of<ICryptoService>(),
                NullLogger<LighthouseAppContext>.Instance);
    }
}
