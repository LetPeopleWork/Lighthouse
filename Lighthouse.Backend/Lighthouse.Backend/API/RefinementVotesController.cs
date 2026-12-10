using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.Configuration;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models.Refinement;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.Refinement.Application;
using Lighthouse.Backend.Modules.Access.Application;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;

namespace Lighthouse.Backend.API
{
    /// <summary>
    /// What a reader adds to the Refinement tab. Anyone who may read the Team may vote, so these writes are
    /// guarded by their own named requirement rather than by Team write, which would shut readers out.
    /// </summary>
    [Route("api/v1/teams/{teamId:int}/refinement/work-items/{workItemId}")]
    [Route("api/latest/teams/{teamId:int}/refinement/work-items/{workItemId}")]
    [ApiController]
    [RbacGuard(RbacGuardRequirement.TeamContribute, ScopeIdRouteKey = "teamId")]
    [EnableRateLimiting(RateLimitingConfiguration.RefinementContributionPolicy)]
    public class RefinementVotesController(
        ISizingLogCommands sizingLogCommands,
        IUnitReader units,
        IConnectionReader connections,
        IRefinementViewQuery refinementViewQuery,
        VoterIdentityResolver voterIdentityResolver,
        ICurrentUserProfileService currentUserProfileService,
        ILogger<RefinementVotesController> logger) : ControllerBase
    {
        [HttpPost("votes")]
        public async Task<ActionResult<RefinementRowDto>> CastVote(
            int teamId,
            string workItemId,
            [FromBody] SizingVoteDto vote,
            [FromHeader(Name = RefinementController.VoterKeyHeader)] string? voterKey,
            CancellationToken cancellationToken)
        {
            if (vote.Answer is not { } answer || vote.Channel is not { } channel)
            {
                return Problem(statusCode: StatusCodes.Status400BadRequest, title: "A vote needs an answer and the channel it was cast from.");
            }

            var resolution = await VoterOf(vote.VoterName, voterKey, cancellationToken);
            if (resolution.Voter is not { } voter)
            {
                return RefusedWithoutAVoter(resolution.Refusal, teamId, channel);
            }

            var workItemReference = WorkItemRouteReference.From(workItemId);
            var outcome = sizingLogCommands.Vote(teamId, workItemReference, new SizingVote(answer, channel, vote.Comment), voter);

            return Answered(outcome, teamId, workItemReference, voterKey);
        }

        [HttpPost("comments")]
        public async Task<ActionResult<RefinementRowDto>> AddComment(
            int teamId,
            string workItemId,
            [FromBody] SizingCommentDto comment,
            [FromHeader(Name = RefinementController.VoterKeyHeader)] string? voterKey,
            CancellationToken cancellationToken)
        {
            if (comment.Comment is not { } text || comment.Channel is not { } channel)
            {
                return Problem(statusCode: StatusCodes.Status400BadRequest, title: "A comment needs its text and the channel it was sent from.");
            }

            var resolution = await VoterOf(comment.VoterName, voterKey, cancellationToken);
            if (resolution.Voter is not { } voter)
            {
                return RefusedWithoutAVoter(resolution.Refusal, teamId, channel);
            }

            var workItemReference = WorkItemRouteReference.From(workItemId);
            var outcome = sizingLogCommands.Comment(teamId, workItemReference, new SizingComment(text, channel), voter);

            return Answered(outcome, teamId, workItemReference, voterKey);
        }

        /// <summary>
        /// Taking back needs only the voter's key, never a name: the take-back is recorded under the name the vote
        /// was cast with. A client names the channel it takes back from, as it does when it votes; the web page
        /// names none and is recorded as the web.
        /// The answer the reader saw pressed may be named, so a vote changed since in another session stays.
        /// </summary>
        [HttpDelete("votes/mine")]
        public async Task<ActionResult<RefinementRowDto>> TakeBackVote(
            int teamId,
            string workItemId,
            [FromQuery] string? answer,
            [FromQuery] string? channel,
            [FromHeader(Name = RefinementController.VoterKeyHeader)] string? voterKey,
            CancellationToken cancellationToken)
        {
            if (!TryReadTheName<SizingAnswer>(answer, out var takenBackAnswer))
            {
                return Problem(statusCode: StatusCodes.Status400BadRequest, title: "A vote is taken back as Yes, YesBut or No, or without naming its answer.");
            }

            if (!TryReadTheName<SizingChannel>(channel, out var namedChannel))
            {
                return Problem(statusCode: StatusCodes.Status400BadRequest, title: "A vote is taken back from Web, LiveSession, Cli or Assistant, or without naming its channel.");
            }

            var takenBackFrom = namedChannel ?? SizingChannel.Web;
            var resolution = await TakingBackVoterOf(voterKey, cancellationToken);
            if (resolution.VoterKey is not { } takingBackVoterKey)
            {
                return RefusedWithoutAVoter(resolution.Refusal, teamId, takenBackFrom);
            }

            var workItemReference = WorkItemRouteReference.From(workItemId);
            var outcome = sizingLogCommands.TakeBack(teamId, workItemReference, takenBackFrom, takingBackVoterKey, takenBackAnswer);

            return Answered(outcome, teamId, workItemReference, voterKey);
        }

        // Read by the same names-only rule as a vote's body, so "0", "yes" or "cli" is refused here as it is there.
        private static bool TryReadTheName<TEnum>(string? name, out TEnum? named)
            where TEnum : struct, Enum
        {
            named = null;
            if (name is null)
            {
                return true;
            }

            if (!SizingVoteDto.NamesOnly<TEnum>.TryRead(name, out var value))
            {
                return false;
            }

            named = value;
            return true;
        }

        private Task<VoterResolution> VoterOf(string? declaredName, string? voterKey, CancellationToken cancellationToken)
            => voterIdentityResolver.ForWriteAsync(declaredName, voterKey, () => SignedInPersonAsync(cancellationToken));

        private Task<VoterKeyResolution> TakingBackVoterOf(string? voterKey, CancellationToken cancellationToken)
            => voterIdentityResolver.ForTakeBackAsync(voterKey, () => SignedInPersonAsync(cancellationToken));

        private Task<UserProfile?> SignedInPersonAsync(CancellationToken cancellationToken)
            => currentUserProfileService.GetOrCreateFromPrincipalAsync(User, cancellationToken);

        private ActionResult<RefinementRowDto> Answered(SizingOutcome outcome, int teamId, string workItemReference, string? voterKey)
            => outcome switch
            {
                SizingOutcome.Recorded or SizingOutcome.NothingTakenBack => RowAsItNowStands(teamId, workItemReference, voterKey, madeReady: false),
                SizingOutcome.RecordedAndMadeReady => RowAsItNowStands(teamId, workItemReference, voterKey, madeReady: true),
                SizingOutcome.TeamNotFound => NotFound(),
                SizingOutcome.WorkItemNotInRefinement => Refused(StatusCodes.Status409Conflict, "That Work Item is not in refinement.", SizingRefusal.WorkItemNotInRefinement),
                SizingOutcome.CommentMissing => Refused(StatusCodes.Status400BadRequest, "A comment needs some text.", SizingRefusal.CommentRequired),
                SizingOutcome.CommentTooLong => Refused(StatusCodes.Status400BadRequest, $"A comment is at most {SizingLogEntry.LongestComment} characters.", SizingRefusal.CommentTooLong),
                _ => throw new System.Diagnostics.UnreachableException($"No such sizing outcome: {outcome}"),
            };

        // A missing name or key is routine (a browser that lost its key, a blank name) and the caller can put it
        // right, so the answer names it. A credential no person stands behind is forbidden rather than malformed:
        // only an administrator can link it to someone, and the code lets a client tell its user so.
        private ObjectResult RefusedWithoutAVoter(VoterRefusal? refusal, int teamId, SizingChannel channel)
        {
            var (level, status, reason, title, namesTheReason) = refusal switch
            {
                VoterRefusal.NameRequired => (LogLevel.Information, StatusCodes.Status400BadRequest, SizingRefusal.VoterNameRequired, "A vote or comment needs the name of whoever sends it.", true),
                VoterRefusal.KeyRequired => (LogLevel.Information, StatusCodes.Status400BadRequest, SizingRefusal.VoterKeyRequired, "A vote, comment or take-back needs the key the sender's browser keeps.", true),
                VoterRefusal.NameTooLong => (LogLevel.Information, StatusCodes.Status400BadRequest, SizingRefusal.VoterNameTooLong, $"A name is at most {VoterIdentityResolver.LongestVoterName} characters.", false),
                VoterRefusal.NeedsAPerson => (LogLevel.Warning, StatusCodes.Status403Forbidden, SizingRefusal.VoteNeedsAPerson, "A vote, comment or take-back needs a person to send it.", true),
                _ => throw new System.Diagnostics.UnreachableException($"No such voter refusal: {refusal}"),
            };
            SizingRefusal.Log(logger, level, reason, teamId, channel);

            return Refused(status, title, namesTheReason ? reason : null);
        }

        private ObjectResult Refused(int statusCode, string title, string? code)
        {
            var problem = ProblemDetailsFactory.CreateProblemDetails(HttpContext, statusCode: statusCode, title: title);
            if (code is not null)
            {
                problem.Extensions["code"] = code;
            }

            return new ObjectResult(problem) { StatusCode = statusCode };
        }

        private ActionResult<RefinementRowDto> RowAsItNowStands(int teamId, string workItemId, string? voterKey, bool madeReady)
        {
            var row = refinementViewQuery.ForStoredTeam(units, connections, teamId, voterKey)?.WorkItems
                .FirstOrDefault(candidate => string.Equals(candidate.WorkItem.ReferenceId, workItemId, StringComparison.Ordinal));

            return row is null ? NotFound() : Ok(new VotedRowDto(row, madeReady));
        }
    }
}
