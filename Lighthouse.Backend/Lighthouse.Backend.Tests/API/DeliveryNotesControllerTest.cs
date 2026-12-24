using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Promises.Adapters.Persistence;
using Lighthouse.Backend.Modules.Promises.Application;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestDoubles;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApplicationModels;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using System.Reflection;
using System.Security.Claims;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Tests.API
{
    [TestFixture]
    public class DeliveryNotesControllerTest
    {
        private const int DeliveryId = 42;
        private const int PortfolioId = 7;

        private static readonly string[] NewestFirst = ["third", "second", "first"];
        private static readonly string[] OnlyThisDeliverysNote = ["belongs here"];

        private DbContextOptions<LighthouseAppContext> options;
        private Mock<ICryptoService> cryptoService;
        private Mock<ILogger<LighthouseAppContext>> contextLogger;
        private Mock<IDeliveryRepository> deliveryRepository;
        private Mock<IRbacAdministrationService> rbacAdministrationService;
        private Mock<ICurrentUserProfileService> currentUserProfileService;

        [SetUp]
        public void Setup()
        {
            cryptoService = new Mock<ICryptoService>();
            contextLogger = new Mock<ILogger<LighthouseAppContext>>();

            options = new DbContextOptionsBuilder<LighthouseAppContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            using var context = CreateContext();
            context.Database.EnsureCreated();

            deliveryRepository = new Mock<IDeliveryRepository>();
            deliveryRepository.Setup(x => x.GetUpperUnitId(DeliveryId)).Returns(PortfolioId);

            rbacAdministrationService = new Mock<IRbacAdministrationService>();
            rbacAdministrationService
                .Setup(x => x.CanSatisfyRequirementAsync(
                    It.IsAny<ClaimsPrincipal>(),
                    It.IsAny<RbacGuardRequirement>(),
                    It.IsAny<int?>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            currentUserProfileService = new Mock<ICurrentUserProfileService>();
            currentUserProfileService
                .Setup(x => x.GetOrCreateFromPrincipalAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((UserProfile?)null);
        }

        [Test]
        public async Task AddingAndEditingANote_StampsBothWithTheClockInstant()
        {
            var created = new DateTimeOffset(2026, 3, 14, 9, 30, 0, TimeSpan.Zero);
            var edited = created.AddHours(2);

            var noteId = ResultOf(await CreateSubject(new FakeLighthouseClock(created)).AddNote(DeliveryId, new DeliveryNoteRequest { Text = "first" })).Id;
            await CreateSubject(new FakeLighthouseClock(edited)).UpdateNote(DeliveryId, noteId, new DeliveryNoteRequest { Text = "second" });

            using var context = CreateContext();
            var stored = context.DeliveryNotes.Single();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(stored.CreatedAt, Is.EqualTo(created.UtcDateTime));
                Assert.That(stored.LastEditedAt, Is.EqualTo(edited.UtcDateTime));
            }
        }

        [Test]
        public async Task AddNote_StoresTheTextAndReturnsIt()
        {
            var subject = CreateSubject();

            var response = await subject.AddNote(DeliveryId, new DeliveryNoteRequest { Text = "Two Features added after the steering review" });

            var note = ResultOf(response);
            Assert.That(note.Text, Is.EqualTo("Two Features added after the steering review"));

            using var context = CreateContext();
            Assert.That(context.DeliveryNotes.Count(), Is.EqualTo(1));
        }

        [Test]
        public async Task AddNote_AttributesTheNoteToTheCallersDisplayName()
        {
            GivenSignedInAs("Anoop Kumar");
            var subject = CreateSubject();

            var response = await subject.AddNote(DeliveryId, new DeliveryNoteRequest { Text = "Vendor slipped a week" });

            Assert.That(ResultOf(response).AuthorDisplayName, Is.EqualTo("Anoop Kumar"));
        }

        [Test]
        public async Task AddNote_WithNobodyToName_StoresTheNoteUnattributed()
        {
            var subject = CreateSubject();

            var response = await subject.AddNote(DeliveryId, new DeliveryNoteRequest { Text = "Scope cut agreed" });

            var note = ResultOf(response);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(note.AuthorDisplayName, Is.Null);
                Assert.That(note.Text, Is.EqualTo("Scope cut agreed"));
            }
        }

        [Test]
        public async Task AddNote_TrimsTheBlankSpaceAroundWhatSomebodyTyped()
        {
            var subject = CreateSubject();

            var response = await subject.AddNote(DeliveryId, new DeliveryNoteRequest { Text = "  Vendor slipped\n" });

            Assert.That(ResultOf(response).Text, Is.EqualTo("Vendor slipped"));
        }

        [Test]
        public async Task GetNotes_ReturnsTheNewestFirst()
        {
            var subject = CreateSubject();
            await subject.AddNote(DeliveryId, new DeliveryNoteRequest { Text = "first" });
            await subject.AddNote(DeliveryId, new DeliveryNoteRequest { Text = "second" });
            await subject.AddNote(DeliveryId, new DeliveryNoteRequest { Text = "third" });

            var notes = ResultOf(await subject.GetNotes(DeliveryId));

            Assert.That(notes.Select(n => n.Text), Is.EqualTo(NewestFirst));
        }

        [Test]
        public async Task GetNotes_ReturnsOnlyTheNotesOfTheDeliveryAskedFor()
        {
            const int otherDeliveryId = 99;
            deliveryRepository.Setup(x => x.GetUpperUnitId(otherDeliveryId)).Returns(PortfolioId);

            var subject = CreateSubject();
            await subject.AddNote(DeliveryId, new DeliveryNoteRequest { Text = "belongs here" });
            await subject.AddNote(otherDeliveryId, new DeliveryNoteRequest { Text = "belongs elsewhere" });

            var notes = ResultOf(await subject.GetNotes(DeliveryId));

            Assert.That(notes.Select(n => n.Text), Is.EqualTo(OnlyThisDeliverysNote));
        }

        [Test]
        public async Task AddNote_WithoutWriteAccess_IsRefusedAndStoresNothing()
        {
            RefuseScope();
            var subject = CreateSubject();

            var response = await subject.AddNote(DeliveryId, new DeliveryNoteRequest { Text = "should not land" });

            Assert.That(response.Result, Is.InstanceOf<ForbidResult>());

            using var context = CreateContext();
            Assert.That(context.DeliveryNotes.Count(), Is.Zero);
        }

        [Test]
        public async Task GetNotes_WithoutReadAccess_IsRefused()
        {
            RefuseScope();
            var subject = CreateSubject();

            var response = await subject.GetNotes(DeliveryId);

            Assert.That(response.Result, Is.InstanceOf<ForbidResult>());
        }

        [Test]
        public async Task AddNote_ChecksTheScopeOfTheDeliveryItIsAskedAbout()
        {
            var subject = CreateSubject();

            await subject.AddNote(DeliveryId, new DeliveryNoteRequest { Text = "anything" });

            rbacAdministrationService.Verify(x => x.CanSatisfyRequirementAsync(
                It.IsAny<ClaimsPrincipal>(),
                RbacGuardRequirement.PortfolioWrite,
                PortfolioId,
                It.IsAny<CancellationToken>()));
        }

        [Test]
        public async Task GetNotes_ForADeliveryThatDoesNotExist_IsNotFound()
        {
            deliveryRepository.Setup(x => x.GetUpperUnitId(It.IsAny<int>())).Returns((int?)null);
            var subject = CreateSubject();

            var response = await subject.GetNotes(DeliveryId);

            Assert.That(response.Result, Is.InstanceOf<NotFoundResult>());
        }

        [Test]
        public async Task AddNote_KeepsWhatLooksLikeMarkupExactlyAsItWasTyped()
        {
            var subject = CreateSubject();
            const string markup = "<b>not bold</b> & <script>alert(1)</script>";

            var response = await subject.AddNote(DeliveryId, new DeliveryNoteRequest { Text = markup });

            Assert.That(ResultOf(response).Text, Is.EqualTo(markup));
        }

        [Test]
        public async Task GetNotes_OrdersByWhenANoteWasWritten_NotByWhenItWasStored()
        {
            var morning = new DateTimeOffset(2026, 3, 14, 9, 30, 0, TimeSpan.Zero);
            await CreateSubject(new FakeLighthouseClock(morning.AddHours(2))).AddNote(DeliveryId, new DeliveryNoteRequest { Text = "written later" });
            await CreateSubject(new FakeLighthouseClock(morning)).AddNote(DeliveryId, new DeliveryNoteRequest { Text = "written earlier" });

            var notes = ResultOf(await CreateSubject().GetNotes(DeliveryId));

            Assert.That(notes.Select(n => n.Text), Is.EqualTo(LaterNoteFirst));
        }

        [Test]
        public async Task NotesOfAnArchivedDelivery_CannotBeAddedCorrectedOrWithdrawn()
        {
            var noteId = ResultOf(await CreateSubject().AddNote(DeliveryId, new DeliveryNoteRequest { Text = "before archiving" })).Id;
            deliveryRepository.Setup(x => x.IsArchived(DeliveryId)).Returns(true);
            currentUserProfileService.Invocations.Clear();
            var subject = CreateSubject();

            using (Assert.EnterMultipleScope())
            {
                await Assert.ThatAsync(() => subject.AddNote(DeliveryId, new DeliveryNoteRequest { Text = "after" }), Throws.TypeOf<DeliveryArchivedException>());
                await Assert.ThatAsync(() => subject.UpdateNote(DeliveryId, noteId, new DeliveryNoteRequest { Text = "after" }), Throws.TypeOf<DeliveryArchivedException>());
                await Assert.ThatAsync(() => subject.DeleteNote(DeliveryId, noteId), Throws.TypeOf<DeliveryArchivedException>());

                using var context = CreateContext();
                Assert.That(context.DeliveryNotes.Select(n => n.Text), Is.EqualTo(OnlyTheNoteFromBeforeArchiving),
                    "A refused change must leave the stored notes as they were.");
                currentUserProfileService.Verify(
                    x => x.GetOrCreateFromPrincipalAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<CancellationToken>()),
                    Times.Never,
                    "A refused change must not look up who the caller is, because that stores a user profile for nothing.");
            }
        }

        [Test]
        public async Task NotesOfAnArchivedDelivery_AreStillListed()
        {
            await CreateSubject().AddNote(DeliveryId, new DeliveryNoteRequest { Text = "before archiving" });
            deliveryRepository.Setup(x => x.IsArchived(DeliveryId)).Returns(true);

            var notes = ResultOf(await CreateSubject().GetNotes(DeliveryId));

            Assert.That(notes.Select(n => n.Text), Is.EqualTo(OnlyTheNoteFromBeforeArchiving),
                "Archiving closes a Delivery for changes, not for reading, so its notes must still be listed.");
        }

        [TestCase(nameof(DeliveryNotesController.GetNotes), "GET", "")]
        [TestCase(nameof(DeliveryNotesController.AddNote), "POST", "")]
        [TestCase(nameof(DeliveryNotesController.UpdateNote), "PUT", "/{noteId:int}")]
        [TestCase(nameof(DeliveryNotesController.DeleteNote), "DELETE", "/{noteId:int}")]
        public void EachNoteAction_AnswersAtTheMethodAndAddressClientsCall(string action, string method, string belowTheNotes)
        {
            var onTheAction = typeof(DeliveryNotesController).GetMethod(action)!.GetCustomAttributes<HttpMethodAttribute>().Single();
            var addresses = typeof(DeliveryNotesController).GetCustomAttributes<RouteAttribute>()
                .Select(route => AttributeRouteModel.CombineTemplates(route.Template, onTheAction.Template));

            string[] expected =
            [
                $"api/latest/deliveries/{{deliveryId:int}}/notes{belowTheNotes}",
                $"api/v1/deliveries/{{deliveryId:int}}/notes{belowTheNotes}",
            ];

            using (Assert.EnterMultipleScope())
            {
                Assert.That(onTheAction.HttpMethods.Single(), Is.EqualTo(method));
                Assert.That(addresses, Is.EquivalentTo(expected),
                    "Clients call a note action at both addresses, so neither may change or go away.");
            }
        }

        private static readonly string[] LaterNoteFirst = ["written later", "written earlier"];

        private static readonly string[] OnlyTheNoteFromBeforeArchiving = ["before archiving"];

        private void GivenSignedInAs(string displayName)
        {
            currentUserProfileService
                .Setup(x => x.GetOrCreateFromPrincipalAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new UserProfile { Id = 5, DisplayName = displayName });
        }

        private void RefuseScope()
        {
            rbacAdministrationService
                .Setup(x => x.CanSatisfyRequirementAsync(
                    It.IsAny<ClaimsPrincipal>(),
                    It.IsAny<RbacGuardRequirement>(),
                    It.IsAny<int?>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);
        }

        private static DeliveryNoteDto ResultOf(ActionResult<DeliveryNoteDto> response)
        {
            return (DeliveryNoteDto)((OkObjectResult)response.Result!).Value!;
        }

        private static List<DeliveryNoteDto> ResultOf(ActionResult<IEnumerable<DeliveryNoteDto>> response)
        {
            return (List<DeliveryNoteDto>)((OkObjectResult)response.Result!).Value!;
        }

        private LighthouseAppContext CreateContext()
        {
            return new LighthouseAppContext(options, cryptoService.Object, contextLogger.Object);
        }

        private DeliveryNotesController CreateSubject()
        {
            return CreateSubject(TestToday.Clock);
        }

        private DeliveryNotesController CreateSubject(ILighthouseClock clock)
        {
            var store = new DeliveryNoteStore(CreateContext());

            return new DeliveryNotesController(
                new DeliveryNoteQueries(store),
                new DeliveryNoteCommands(store),
                deliveryRepository.Object,
                rbacAdministrationService.Object,
                currentUserProfileService.Object,
                clock);
        }
    }
}
