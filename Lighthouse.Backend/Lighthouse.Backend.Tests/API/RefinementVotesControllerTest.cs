using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Refinement;
using Lighthouse.Backend.Modules.Refinement.Application;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.API
{
    /// <summary>
    /// Casting a vote over HTTP: which answer each refusal gets, which of them name a code the browser can act
    /// on, and that a recorded vote is answered with the row as it now stands.
    /// </summary>
    [TestFixture]
    [Category("epic-5510-5881-refinement")]
    public class RefinementVotesControllerTest
    {
        private const int TeamId = 12;

        private const string InRefinement = "GR-1";

        private const string Jonas = "Jonas";

        private const string BrowserKey = "jonas-browser-keeps-this-voter-key";

        private Mock<ISizingLogCommands> sizingLogCommandsMock;
        private Mock<IRefinementViewQuery> refinementViewQueryMock;
        private Mock<ILogger<RefinementVotesController>> loggerMock;
        private Mock<ICurrentUserProfileService> currentUserProfileServiceMock;
        private AuthMode authMode;

        [SetUp]
        public void SetUp()
        {
            sizingLogCommandsMock = new Mock<ISizingLogCommands>();
            refinementViewQueryMock = new Mock<IRefinementViewQuery>();
            loggerMock = new Mock<ILogger<RefinementVotesController>>();
            currentUserProfileServiceMock = new Mock<ICurrentUserProfileService>();
            authMode = AuthMode.Disabled;
        }

        [TestCase(null, SizingChannel.Web)]
        [TestCase(SizingAnswer.Yes, null)]
        public async Task AVoteWithoutAnAnswerOrAChannelIsABadRequest(SizingAnswer? answer, SizingChannel? channel)
        {
            var result = await CastVote(InRefinement, new SizingVoteDto { Answer = answer, Channel = channel, VoterName = Jonas });

            using (Assert.EnterMultipleScope())
            {
                Assert.That(StatusOf(result), Is.EqualTo(StatusCodes.Status400BadRequest));
                Assert.That(ProblemOf(result).Title, Is.EqualTo("A vote needs an answer and the channel it was cast from."));
                sizingLogCommandsMock.VerifyNoOtherCalls();
            }
        }

        [TestCase(null, BrowserKey, AuthMode.Disabled, "voter-name-required", "A vote or comment needs the name of whoever sends it.", LogLevel.Information, true, StatusCodes.Status400BadRequest, TestName = "No name")]
        [TestCase(Jonas, null, AuthMode.Disabled, "voter-key-required", "A vote, comment or take-back needs the key the sender's browser keeps.", LogLevel.Information, true, StatusCodes.Status400BadRequest, TestName = "No key")]
        [TestCase(NameOf101Characters, BrowserKey, AuthMode.Disabled, "voter-name-too-long", "A name is at most 100 characters.", LogLevel.Information, false, StatusCodes.Status400BadRequest, TestName = "A name too long")]
        [TestCase(Jonas, BrowserKey, AuthMode.Enabled, "vote-needs-a-person", "A vote, comment or take-back needs a person to send it.", LogLevel.Warning, true, StatusCodes.Status403Forbidden, TestName = "Nobody behind the credential")]
        public async Task AVoteWithoutAVoterIsRefusedSayingWhyAndLogsTheReason(
            string? name, string? key, AuthMode mode, string reason, string title, LogLevel level, bool namesTheReason, int status)
        {
            authMode = mode;

            var result = await CastVote(InRefinement, new SizingVoteDto { Answer = SizingAnswer.Yes, Channel = SizingChannel.Cli, VoterName = name }, key);

            var problem = ProblemOf(result);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(StatusOf(result), Is.EqualTo(status));
                Assert.That(problem.Title, Is.EqualTo(title));
                Assert.That(problem.Extensions.TryGetValue("code", out var code) ? code : null, Is.EqualTo(namesTheReason ? reason : null),
                    "every refusal of the voter but a name too long names its reason in a code a client can act on");
                Assert.That(LoggedLines(), Is.EqualTo(new[] { (level, reason, TeamId.ToString(System.Globalization.CultureInfo.InvariantCulture), "Cli") }));
                sizingLogCommandsMock.VerifyNoOtherCalls();
            }
        }

        [TestCase(InRefinement, InRefinement)]
        [TestCase("ABC%2F7", "ABC/7")]
        [TestCase("abc%2f7", "abc/7")]
        [TestCase("A%25B", "A%25B")]
        public async Task ARecordedVoteIsAnsweredWithItsRowAsItNowStands(string routeValue, string reference)
        {
            sizingLogCommandsMock
                .Setup(commands => commands.Vote(TeamId, reference, new SizingVote(SizingAnswer.YesBut, SizingChannel.Web, "if it stays small"), It.IsAny<Voter>()))
                .Returns(SizingOutcome.Recorded);
            GivenTheRows(Row("GR-0", 3), Row(reference, 2, SizingAnswer.YesBut));

            var result = await CastVote(routeValue, new SizingVoteDto { Answer = SizingAnswer.YesBut, Channel = SizingChannel.Web, Comment = "if it stays small", VoterName = Jonas });

            var row = (result.Result as OkObjectResult)?.Value as RefinementRowDto;
            using (Assert.EnterMultipleScope())
            {
                Assert.That(row?.ReferenceId, Is.EqualTo(reference));
                Assert.That(row?.VoteCount, Is.EqualTo(2));
                Assert.That(row?.MyVote, Is.EqualTo(SizingAnswer.YesBut));
                refinementViewQueryMock.Verify(query => query.ForTeam(It.Is<Team>(team => team.Id == TeamId), It.IsAny<WorkTrackingSystemConnection?>(), BrowserKey));
            }
        }

        [TestCase(SizingOutcome.Recorded, false)]
        [TestCase(SizingOutcome.RecordedAndMadeReady, true)]
        public async Task ARecordedVoteSaysWhetherItIsTheVoteThatMadeItsRowReady(SizingOutcome outcome, bool madeReady)
        {
            sizingLogCommandsMock
                .Setup(commands => commands.Vote(TeamId, InRefinement, It.IsAny<SizingVote>(), It.IsAny<Voter>()))
                .Returns(outcome);
            GivenTheRows(Row(InRefinement, 3));

            var result = await CastVote(InRefinement, new SizingVoteDto { Answer = SizingAnswer.Yes, Channel = SizingChannel.Web, VoterName = Jonas });

            var row = (result.Result as OkObjectResult)?.Value as VotedRowDto;
            using (Assert.EnterMultipleScope())
            {
                Assert.That(row?.ReferenceId, Is.EqualTo(InRefinement));
                Assert.That(row?.Readiness, Is.EqualTo(RowReadiness.Ready));
                Assert.That(row?.MadeReady, Is.EqualTo(madeReady));
            }
        }

        [Test]
        public async Task ARecordedVoteIsCastAsTheVoterTheBrowserNamed()
        {
            sizingLogCommandsMock
                .Setup(commands => commands.Vote(TeamId, InRefinement, It.IsAny<SizingVote>(), It.IsAny<Voter>()))
                .Returns(SizingOutcome.Recorded);
            GivenTheRows(Row(InRefinement, 1));

            await CastVote(InRefinement, new SizingVoteDto { Answer = SizingAnswer.No, Channel = SizingChannel.Web, VoterName = "  Jonas  " });

            sizingLogCommandsMock.Verify(commands => commands.Vote(
                TeamId,
                InRefinement,
                new SizingVote(SizingAnswer.No, SizingChannel.Web, null),
                new Voter(SizingLogEntry.SelfDeclaredVoterKeyOf(BrowserKey), Jonas, null)));
        }

        [Test]
        public async Task ARecordedVoteOnARowThatIsGoneByTheTimeItIsReadIsNotFound()
        {
            sizingLogCommandsMock
                .Setup(commands => commands.Vote(TeamId, InRefinement, It.IsAny<SizingVote>(), It.IsAny<Voter>()))
                .Returns(SizingOutcome.Recorded);
            GivenTheRows(Row("GR-0", 1));

            var result = await CastVote(InRefinement, new SizingVoteDto { Answer = SizingAnswer.Yes, Channel = SizingChannel.Web, VoterName = Jonas });

            Assert.That(result.Result, Is.InstanceOf<NotFoundResult>());
        }

        [Test]
        public async Task AVoteForATeamThatDoesNotExistIsNotFound()
        {
            sizingLogCommandsMock
                .Setup(commands => commands.Vote(TeamId, InRefinement, It.IsAny<SizingVote>(), It.IsAny<Voter>()))
                .Returns(SizingOutcome.TeamNotFound);

            var result = await CastVote(InRefinement, new SizingVoteDto { Answer = SizingAnswer.Yes, Channel = SizingChannel.Web, VoterName = Jonas });

            Assert.That(result.Result, Is.InstanceOf<NotFoundResult>());
        }

        [Test]
        public async Task AVoteOnAWorkItemOutOfRefinementIsAConflictThatNamesWhy()
        {
            sizingLogCommandsMock
                .Setup(commands => commands.Vote(TeamId, InRefinement, It.IsAny<SizingVote>(), It.IsAny<Voter>()))
                .Returns(SizingOutcome.WorkItemNotInRefinement);

            var result = await CastVote(InRefinement, new SizingVoteDto { Answer = SizingAnswer.Yes, Channel = SizingChannel.Web, VoterName = Jonas });

            var problem = ProblemOf(result);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(StatusOf(result), Is.EqualTo(StatusCodes.Status409Conflict));
                Assert.That(problem.Title, Is.EqualTo("That Work Item is not in refinement."));
                Assert.That(problem.Extensions["code"], Is.EqualTo("work-item-not-in-refinement"));
            }
        }

        [TestCase(null, SizingChannel.Web)]
        [TestCase("too vague to size", null)]
        public async Task ACommentWithoutItsTextOrAChannelIsABadRequest(string? text, SizingChannel? channel)
        {
            var result = await AddComment(new SizingCommentDto { Comment = text, Channel = channel, VoterName = Jonas });

            using (Assert.EnterMultipleScope())
            {
                Assert.That(StatusOf(result), Is.EqualTo(StatusCodes.Status400BadRequest));
                Assert.That(ProblemOf(result).Title, Is.EqualTo("A comment needs its text and the channel it was sent from."));
                sizingLogCommandsMock.VerifyNoOtherCalls();
            }
        }

        [TestCase(SizingOutcome.CommentMissing, "A comment needs some text.", "comment-required")]
        [TestCase(SizingOutcome.CommentTooLong, "A comment is at most 2000 characters.", "comment-too-long")]
        public async Task ACommentTheLogRefusesIsABadRequestThatNamesWhy(SizingOutcome outcome, string title, string code)
        {
            sizingLogCommandsMock
                .Setup(commands => commands.Comment(TeamId, InRefinement, It.IsAny<SizingComment>(), It.IsAny<Voter>()))
                .Returns(outcome);

            var result = await AddComment(new SizingCommentDto { Comment = "is the export in scope?", Channel = SizingChannel.Web, VoterName = Jonas });

            var problem = ProblemOf(result);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(StatusOf(result), Is.EqualTo(StatusCodes.Status400BadRequest));
                Assert.That(problem.Title, Is.EqualTo(title));
                Assert.That(problem.Extensions["code"], Is.EqualTo(code));
            }
        }

        [TestCase("Yes", SizingAnswer.Yes)]
        [TestCase("YesBut", SizingAnswer.YesBut)]
        [TestCase("No", SizingAnswer.No)]
        [TestCase(null, null)]
        public async Task ATakeBackTakesBackOnlyTheAnswerItNames(string? named, SizingAnswer? answer)
        {
            sizingLogCommandsMock
                .Setup(commands => commands.TakeBack(TeamId, InRefinement, SizingChannel.Web, It.IsAny<string>(), It.IsAny<SizingAnswer?>()))
                .Returns(SizingOutcome.NothingTakenBack);
            GivenTheRows(Row(InRefinement, 1, SizingAnswer.No));

            var result = await TakeBack(named);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(StatusOf(result), Is.EqualTo(StatusCodes.Status200OK));
                sizingLogCommandsMock.Verify(commands => commands.TakeBack(
                    TeamId, InRefinement, SizingChannel.Web, SizingLogEntry.SelfDeclaredVoterKeyOf(BrowserKey), answer));
            }
        }

        [TestCase("Maybe")]
        [TestCase("yes")]
        [TestCase("0")]
        [TestCase("Yes, No")]
        [TestCase("99")]
        [TestCase("-1")]
        public async Task ATakeBackNamingNoAnswerThereIsIsABadRequest(string named)
        {
            var result = await TakeBack(named);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(StatusOf(result), Is.EqualTo(StatusCodes.Status400BadRequest));
                Assert.That(ProblemOf(result).Title, Is.EqualTo("A vote is taken back as Yes, YesBut or No, or without naming its answer."));
                sizingLogCommandsMock.VerifyNoOtherCalls();
            }
        }

        [TestCase("Web", SizingChannel.Web)]
        [TestCase("LiveSession", SizingChannel.LiveSession)]
        [TestCase("Cli", SizingChannel.Cli)]
        [TestCase("Assistant", SizingChannel.Assistant)]
        public async Task ATakeBackIsRecordedFromTheChannelItNames(string named, SizingChannel channel)
        {
            GivenATakeBackIsHeard();

            var result = await TakeBack(null, channel: named);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(StatusOf(result), Is.EqualTo(StatusCodes.Status200OK));
                sizingLogCommandsMock.Verify(commands => commands.TakeBack(
                    TeamId, InRefinement, channel, SizingLogEntry.SelfDeclaredVoterKeyOf(BrowserKey), null));
            }
        }

        [Test]
        public async Task ASignedInTakeBackTakesBackTheAccountsVoteWhateverKeyTheRequestCarries()
        {
            authMode = AuthMode.Enabled;
            currentUserProfileServiceMock
                .Setup(service => service.GetOrCreateFromPrincipalAsync(It.IsAny<System.Security.Claims.ClaimsPrincipal>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new UserProfile { Id = 7, Subject = "jonas-subject", DisplayName = Jonas });
            GivenATakeBackIsHeard();

            var result = await TakeBack(SizingAnswer.Yes.ToString(), channel: "Cli");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(StatusOf(result), Is.EqualTo(StatusCodes.Status200OK));
                sizingLogCommandsMock.Verify(commands => commands.TakeBack(
                    TeamId, InRefinement, SizingChannel.Cli, SizingLogEntry.AccountVoterKeyOf("jonas-subject"), SizingAnswer.Yes));
            }
        }

        [TestCase("Phone")]
        [TestCase("cli")]
        [TestCase("1")]
        [TestCase("99")]
        [TestCase("-1")]
        public async Task ATakeBackNamingNoChannelThereIsIsABadRequest(string named)
        {
            var result = await TakeBack(null, channel: named);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(StatusOf(result), Is.EqualTo(StatusCodes.Status400BadRequest));
                Assert.That(ProblemOf(result).Title, Is.EqualTo("A vote is taken back from Web, LiveSession, Cli or Assistant, or without naming its channel."));
                sizingLogCommandsMock.VerifyNoOtherCalls();
            }
        }

        [TestCase(AuthMode.Disabled, "voter-key-required", "A vote, comment or take-back needs the key the sender's browser keeps.", LogLevel.Information, true, StatusCodes.Status400BadRequest, TestName = "Take-back without a browser key")]
        [TestCase(AuthMode.Enabled, "vote-needs-a-person", "A vote, comment or take-back needs a person to send it.", LogLevel.Warning, true, StatusCodes.Status403Forbidden, TestName = "Take-back with nobody signed in")]
        public async Task ATakeBackWithoutAReaderIsRefusedSayingWhyAndLogsTheReason(
            AuthMode mode, string reason, string title, LogLevel level, bool namesTheReason, int status)
        {
            authMode = mode;

            var result = await TakeBack(null, voterKey: null);

            var problem = ProblemOf(result);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(StatusOf(result), Is.EqualTo(status));
                Assert.That(problem.Title, Is.EqualTo(title));
                Assert.That(problem.Extensions.TryGetValue("code", out var code) ? code : null, Is.EqualTo(namesTheReason ? reason : null),
                    "every refusal of the voter but a name too long names its reason in a code a client can act on");
                Assert.That(LoggedLines(), Is.EqualTo(new[] { (level, reason, TeamId.ToString(System.Globalization.CultureInfo.InvariantCulture), "Web") }));
                sizingLogCommandsMock.VerifyNoOtherCalls();
            }
        }

        private const string NameOf101Characters =
            "Jonas Weber Jonas Weber Jonas Weber Jonas Weber Jonas Weber Jonas Weber Jonas Weber Jonas Weber Jonas";

        private Task<ActionResult<RefinementRowDto>> CastVote(string routeValue, SizingVoteDto vote, string? voterKey = BrowserKey)
            => Controller().CastVote(TeamId, routeValue, vote, voterKey, CancellationToken.None);

        private Task<ActionResult<RefinementRowDto>> AddComment(SizingCommentDto comment)
            => Controller().AddComment(TeamId, InRefinement, comment, BrowserKey, CancellationToken.None);

        private Task<ActionResult<RefinementRowDto>> TakeBack(string? answer, string? voterKey = BrowserKey, string? channel = null)
            => Controller().TakeBackVote(TeamId, InRefinement, answer, channel, voterKey, CancellationToken.None);

        private RefinementVotesController Controller()
        {
            var authModeResolver = Mock.Of<IAuthModeResolver>(resolver => resolver.Resolve() == new RuntimeAuthStatus { Mode = authMode });
            return new RefinementVotesController(
                sizingLogCommandsMock.Object,
                TestDoubles.UnitsOfTheTeams.Of([new Team { Id = TeamId }]),
                TestDoubles.ConnectionsOfTheUnitsRead.Of(),
                refinementViewQueryMock.Object,
                new VoterIdentityResolver(authModeResolver, Mock.Of<IHttpContextAccessor>()),
                currentUserProfileServiceMock.Object,
                loggerMock.Object)
            {
                ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() },
                ProblemDetailsFactory = new PlainProblemDetailsFactory(),
            };
        }

        private void GivenATakeBackIsHeard()
        {
            sizingLogCommandsMock
                .Setup(commands => commands.TakeBack(TeamId, InRefinement, It.IsAny<SizingChannel>(), It.IsAny<string>(), It.IsAny<SizingAnswer?>()))
                .Returns(SizingOutcome.NothingTakenBack);
            GivenTheRows(Row(InRefinement, 1));
        }

        private static readonly RefinementNeed NoNeed = RefinementNeed.Unavailable(NeedUnavailableReason.NoCadence);

        private void GivenTheRows(params RefinementRow[] rows)
            => refinementViewQueryMock
                .Setup(query => query.ForTeam(It.Is<Team>(team => team.Id == TeamId), It.IsAny<WorkTrackingSystemConnection?>(), It.IsAny<string?>()))
                .Returns(new RefinementView(true, [.. rows], Yardstick.None, VoterIdentityKind.SelfDeclared, NoNeed));

        private static RefinementRow Row(string reference, int voteCount, SizingAnswer? myVote = null)
            => new(
                new WorkItem { TeamId = TeamId, ReferenceId = reference, Name = reference, State = "Backlog", Order = "1" },
                new RowVotes(voteCount, myVote, new VoteSplit(voteCount, 0, 0)),
                RowStanding.Ready);

        private static int? StatusOf(ActionResult<RefinementRowDto> result) => (result.Result as ObjectResult)?.StatusCode;

        private static ProblemDetails ProblemOf(ActionResult<RefinementRowDto> result)
            => (result.Result as ObjectResult)?.Value as ProblemDetails ?? throw new AssertionException($"expected problem details, got {result.Result}");

        private List<(LogLevel Level, string? Reason, string? TeamId, string? Channel)> LoggedLines()
            => [.. loggerMock.Invocations
                .Where(invocation => invocation.Method.Name == nameof(ILogger.Log))
                .Select(invocation => invocation.Arguments is [LogLevel level, _, IEnumerable<KeyValuePair<string, object?>> state, ..]
                    ? (level, FieldOf(state, "Reason"), FieldOf(state, "TeamId"), FieldOf(state, "Channel"))
                    : default)];

        private static string? FieldOf(IEnumerable<KeyValuePair<string, object?>> state, string name)
            => Convert.ToString(state.FirstOrDefault(field => field.Key == name).Value, System.Globalization.CultureInfo.InvariantCulture);

        private sealed class PlainProblemDetailsFactory : ProblemDetailsFactory
        {
            public override ProblemDetails CreateProblemDetails(
                HttpContext httpContext, int? statusCode = null, string? title = null, string? type = null, string? detail = null, string? instance = null)
                => new() { Status = statusCode, Title = title, Type = type, Detail = detail, Instance = instance };

            public override ValidationProblemDetails CreateValidationProblemDetails(
                HttpContext httpContext, ModelStateDictionary modelStateDictionary, int? statusCode = null, string? title = null, string? type = null, string? detail = null, string? instance = null)
                => new(modelStateDictionary) { Status = statusCode, Title = title };
        }
    }
}
