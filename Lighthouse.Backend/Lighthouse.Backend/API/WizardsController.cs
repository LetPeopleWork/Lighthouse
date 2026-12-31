using Lighthouse.Backend.API.Swagger;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Microsoft.AspNetCore.Mvc;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;

namespace Lighthouse.Backend.API
{
    [Route("api/v1/[controller]")]
    [Route("api/latest/[controller]")]
    [ApiController]
    [RbacGuard(RbacGuardRequirement.SystemAdmin)]
    [ReplacedByGraphQl]
    public class WizardsController(ConnectionBoards boards, IConnectionReader connections)
    : ControllerBase
    {
        [HttpGet("{workTrackingSystemConnectionId:int}/boards")]
        public Task<ActionResult<IEnumerable<Board>>> GetBoards(int workTrackingSystemConnectionId)
        {
            return Answering(workTrackingSystemConnectionId, boards.BoardsOf);
        }

        [HttpGet("{workTrackingSystemConnectionId:int}/boards/{boardId}")]
        public Task<ActionResult<BoardInformation>> GetBoardInformation(int workTrackingSystemConnectionId,
            string boardId)
        {
            return Answering(workTrackingSystemConnectionId, connection => boards.BoardOf(connection, boardId));
        }

        // A tracker that refused a read already said why, so its reason travels to the administrator.
        private async Task<ActionResult<TResult>> Answering<TResult>(
            int workTrackingSystemConnectionId,
            Func<WorkTrackingSystemConnection, Task<ConnectionBoardsOutcome<TResult>>> read)
        {
            var connection = connections.Find(workTrackingSystemConnectionId);
            if (connection == null)
            {
                return NotFound();
            }

            return await read(connection) switch
            {
                ConnectionBoardsOutcome<TResult>.Answered answered => Ok(answered.Read),
                ConnectionBoardsOutcome<TResult>.Refused refused => BadRequest(refused.Verdict),
                _ => throw new NotImplementedException(
                    "Work Tracking System Type {Type} does not support Board Information!")
            };
        }
    }
}