using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Security.Claims;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.Filters;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Promises.Adapters.Persistence;
using Lighthouse.Backend.Modules.Promises.Application;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestDoubles;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.API
{
    [TestFixture]
    public class DeliveryNoteTextRefusalTest
    {
        private const int DeliveryId = 42;
        private const int PortfolioId = 7;
        private const int AuthorId = 5;
        private const int SomebodyElseId = 6;
        private const string NeedsSomeText = "A note needs some text.";
        private const string NoteAsItWas = "as it was";
        private static readonly string[] BlankNoteText = ["   "];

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
            GivenSignedInAs(AuthorId);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        [TestCase("\t\r\n  ")]
        public void ANoteTextThatIsNullOrOnlyBlankSpace_IsRefusedWithTheTextANoteNeedsSomeText(string? blank)
        {
            var of = NoteTextFactory();

            var refusal = Assert.Throws<InvalidValueException>(() => of(blank));

            Assert.That(refusal.Message, Is.EqualTo(NeedsSomeText));
        }

        [TestCase("  a b  ", "a b")]
        public void ANoteTextWithSomethingInIt_IsKeptWithoutItsLeadingAndTrailingBlankSpace(string typed, string kept)
        {
            var text = NoteTextFactory()(typed);

            Assert.That(NoteTextTypeOrFail().GetProperty("Text")?.GetValue(text), Is.EqualTo(kept),
                "The value must expose the trimmed text as Text (expected '" + kept + "'), because the note stores what the value holds.");
        }

        [Test]
        public void ANoteTextCanOnlyBeMadeThroughItsRefusingFactory_ItHasNoPublicConstructorAndNoSecondPublicWay()
        {
            var type = NoteTextTypeOrFail();
            var publicConstructors = type.GetConstructors(BindingFlags.Public | BindingFlags.Instance);
            var otherWays = type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
                .Where(method => method.ReturnType == type && method.Name != "Of")
                .Select(method => method.Name)
                .ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(publicConstructors, Is.Empty,
                    "DeliveryNoteText has public constructors, so a blank text could be built without the refusal; make them private and build only through Of.");
                Assert.That(otherWays, Is.Empty,
                    "DeliveryNoteText has a public way besides Of that returns a value (" + string.Join(", ", otherWays) + "); only Of may make one, because only Of refuses a blank text.");
            }
        }

        [Test]
        public void ANoteCanOnlyBeMadeThroughWrite_ItHasNoPublicConstructorAndNoOtherPublicWayThatReturnsOne()
        {
            var publicConstructors = typeof(DeliveryNote).GetConstructors(BindingFlags.Public | BindingFlags.Instance);
            var otherWays = typeof(DeliveryNote)
                .GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
                .Where(method => method.ReturnType == typeof(DeliveryNote) && method.Name != "Write")
                .Select(method => method.Name)
                .ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(publicConstructors, Is.Empty,
                    "DeliveryNote has a public constructor, so new DeliveryNote() makes a note with blank text that skips the refusal; make it non-public (EF still builds it) and make notes only through Write.");
                Assert.That(otherWays, Is.Empty,
                    "DeliveryNote has a public way besides Write that returns a note (" + string.Join(", ", otherWays) + "); only Write takes the checked text.");
            }
        }

        [Test]
        public void ANoteTakesItsTextOnlyAsTheValue_ItsTextHasNoPublicSetter()
        {
            var setter = typeof(DeliveryNote).GetProperty(nameof(DeliveryNote.Text))!.SetMethod;

            Assert.That(setter is null || !setter.IsPublic, Is.True,
                "DeliveryNote.Text can be set to any string from outside, so a blank note can be made in code; make the setter private and change the text only through Write and Edit.");
        }

        [TestCase("Write")]
        [TestCase("Edit")]
        public void ANoteIsWrittenAndEditedOnlyWithTheValue_NoWayInTakesAPlainTextInstead(string way)
        {
            var textType = NoteTextTypeOrFail();
            var overloads = typeof(DeliveryNote)
                .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
                .Where(method => method.Name == way)
                .ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(overloads, Is.Not.Empty, "DeliveryNote." + way + " is missing; the note must be written and edited through it.");
                Assert.That(overloads.All(method => method.GetParameters().Any(p => p.ParameterType == textType)), Is.True,
                    "A DeliveryNote." + way + " overload does not take DeliveryNoteText, so it is a way in without the refusal; every overload must take the value.");
            }
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        [TestCase("\t\r\n  ")]
        public async Task AddingANoteWithNullOrBlankText_AnswersBadRequestWithTheTextANoteNeedsSomeText_AndLeavesNoNoteAndNoProfile(string? blank)
        {
            var answer = await Answer(subject => subject.AddNote(DeliveryId, Text(blank)));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer, Is.InstanceOf<BadRequestObjectResult>().With.Property(nameof(BadRequestObjectResult.Value)).EqualTo(NeedsSomeText));
                Assert.That(StoredNotes(), Is.Empty, "A refused note must not be stored.");
                currentUserProfileService.Verify(
                    x => x.GetOrCreateFromPrincipalAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<CancellationToken>()),
                    Times.Never,
                    "A refused note must not look up the author, because that creates a user profile for nothing.");
            }
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        [TestCase("\t\r\n  ")]
        public async Task EditingAOwnNoteToNullOrBlankText_AnswersBadRequestWithTheTextANoteNeedsSomeText_AndLeavesTheNoteAsItWas(string? blank)
        {
            var noteId = await GivenNoteWrittenBy(AuthorId);

            var answer = await Answer(subject => subject.UpdateNote(DeliveryId, noteId, Text(blank)));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer, Is.InstanceOf<BadRequestObjectResult>().With.Property(nameof(BadRequestObjectResult.Value)).EqualTo(NeedsSomeText));
                AssertNoteAsItWas();
            }
        }

        [Test]
        public async Task EditingAOwnNoteToTextWithBlankSpaceAround_StoresTheTextWithoutThatSpace()
        {
            var noteId = await GivenNoteWrittenBy(AuthorId);

            await Answer(subject => subject.UpdateNote(DeliveryId, noteId, Text("  a b  ")));

            Assert.That(StoredNotes().Single().Text, Is.EqualTo("a b"));
        }

        [Test]
        public async Task AddingABlankNoteToAnArchivedDelivery_AnswersConflictAndNotBadRequest()
        {
            deliveryRepository.Setup(x => x.IsArchived(DeliveryId)).Returns(true);

            var answer = await Answer(subject => subject.AddNote(DeliveryId, Text(" ")));

            Assert.That(answer, Is.InstanceOf<ConflictObjectResult>());
        }

        [Test]
        public async Task EditingANoteOfAnArchivedDeliveryToBlankText_AnswersConflictAndNotBadRequest_AndLeavesTheNoteAsItWas()
        {
            var noteId = await GivenNoteWrittenBy(AuthorId);
            deliveryRepository.Setup(x => x.IsArchived(DeliveryId)).Returns(true);

            var answer = await Answer(subject => subject.UpdateNote(DeliveryId, noteId, Text(" ")));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer, Is.InstanceOf<ConflictObjectResult>());
                AssertNoteAsItWas();
            }
        }

        [Test]
        public async Task EditingSomebodyElsesNoteToBlankText_AnswersForbiddenAndNotBadRequest_AndLeavesTheNoteAsItWas()
        {
            var noteId = await GivenNoteWrittenBy(AuthorId);
            GivenSignedInAs(SomebodyElseId);

            var answer = await Answer(subject => subject.UpdateNote(DeliveryId, noteId, Text(" ")));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer, Is.InstanceOf<ForbidResult>());
                AssertNoteAsItWas();
            }
        }

        [Test]
        public async Task EditingANoteThatDoesNotExistToBlankText_AnswersNotFoundAndNotBadRequest()
        {
            const int missingNoteId = 999;

            var answer = await Answer(subject => subject.UpdateNote(DeliveryId, missingNoteId, Text(" ")));

            Assert.That(answer, Is.InstanceOf<NotFoundResult>());
        }

        [Test]
        public async Task ANoteStoredWithBlankText_IsStillListedWithItsBlankText()
        {
            var noteId = await GivenNoteWrittenBy(AuthorId);
            GivenStoredTextOf(noteId, "   ");

            var response = await CreateSubject().GetNotes(DeliveryId);

            var listed = (List<DeliveryNoteDto>)((OkObjectResult)response.Result!).Value!;
            Assert.That(listed.Select(note => note.Text), Is.EqualTo(BlankNoteText));
        }

        private static DeliveryNoteRequest Text(string? text) => new() { Text = text! };

        private void GivenSignedInAs(int profileId)
        {
            currentUserProfileService
                .Setup(x => x.GetOrCreateFromPrincipalAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new UserProfile { Id = profileId, DisplayName = $"User {profileId}" });
        }

        private async Task<int> GivenNoteWrittenBy(int profileId)
        {
            GivenSignedInAs(profileId);
            var response = await CreateSubject().AddNote(DeliveryId, Text(NoteAsItWas));
            return ((DeliveryNoteDto)((OkObjectResult)response.Result!).Value!).Id;
        }

        private void GivenStoredTextOf(int noteId, string text)
        {
            using var context = CreateContext();
            var stored = context.DeliveryNotes.Single(note => note.Id == noteId);
            context.Entry(stored).Property(note => note.Text).CurrentValue = text;
            context.SaveChanges();
        }

        private List<DeliveryNote> StoredNotes()
        {
            using var context = CreateContext();
            return context.DeliveryNotes.ToList();
        }

        private void AssertNoteAsItWas()
        {
            var stored = StoredNotes().Single();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(stored.Text, Is.EqualTo(NoteAsItWas));
                Assert.That(stored.LastEditedAt, Is.Null);
            }
        }

        /// <summary>
        /// What the caller of the action is answered: the returned result, or the result the registered
        /// filters make of a refusal the action throws.
        /// </summary>
        private async Task<IActionResult> Answer(Func<DeliveryNotesController, Task<ActionResult<DeliveryNoteDto>>> call)
        {
            try
            {
                return (await call(CreateSubject())).Result!;
            }
            catch (Exception thrown)
            {
                var context = new ExceptionContext(
                    new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor()),
                    [])
                {
                    Exception = thrown,
                };
                new InvalidValueExceptionFilter().OnException(context);
                new DeliveryArchivedExceptionFilter(Mock.Of<ILogger<DeliveryArchivedExceptionFilter>>()).OnException(context);

                if (context.Result is null)
                {
                    ExceptionDispatchInfo.Capture(thrown).Throw();
                }

                return context.Result;
            }
        }

        private LighthouseAppContext CreateContext()
        {
            return new LighthouseAppContext(options, cryptoService.Object, contextLogger.Object);
        }

        private DeliveryNotesController CreateSubject()
        {
            var store = new DeliveryNoteStore(CreateContext());

            return new DeliveryNotesController(
                new DeliveryNoteQueries(store),
                new DeliveryNoteCommands(store),
                deliveryRepository.Object,
                rbacAdministrationService.Object,
                currentUserProfileService.Object,
                TestToday.Clock);
        }

        // The value does not exist yet, so it is reached by name: a missing type or member fails as an
        // assertion that says what is missing, not as a build error.
        private static Type NoteTextTypeOrFail()
        {
            var type = typeof(DeliveryNote).Assembly.GetType("Lighthouse.Backend.Models.DeliveryNoteText");
            if (type is null)
            {
                Assert.Fail("Lighthouse.Backend.Models.DeliveryNoteText does not exist; the note text rule must live in this value.");
            }

            return type!;
        }

        private static Func<string?, object> NoteTextFactory()
        {
            var of = NoteTextTypeOrFail().GetMethod("Of", BindingFlags.Public | BindingFlags.Static, [typeof(string)]);
            if (of is null)
            {
                Assert.Fail("DeliveryNoteText.Of(string) does not exist; it must trim the text and refuse a blank one with an InvalidValueException.");
            }

            return raw =>
            {
                try
                {
                    return of.Invoke(null, [raw])!;
                }
                catch (TargetInvocationException wrapped) when (wrapped.InnerException is not null)
                {
                    ExceptionDispatchInfo.Capture(wrapped.InnerException).Throw();
                    throw;
                }
            };
        }
    }
}
