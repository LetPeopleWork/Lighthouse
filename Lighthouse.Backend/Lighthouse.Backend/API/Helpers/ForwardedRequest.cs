using Microsoft.AspNetCore.Mvc;

namespace Lighthouse.Backend.API.Helpers
{
    public static class ForwardedRequest
    {
        /// <summary>Lets a controller that is handed a request on behalf of another read that request: its user, its cancellation and its model state.</summary>
        public static T Serving<T>(this T handler, ControllerBase caller)
            where T : ControllerBase
        {
            handler.ControllerContext = caller.ControllerContext;
            if (caller.ProblemDetailsFactory is { } problemDetails)
            {
                handler.ProblemDetailsFactory = problemDetails;
            }

            return handler;
        }

        public static IActionResult AsAnswer<T>(this ActionResult<T> answer) => answer.Result ?? new OkObjectResult(answer.Value);
    }
}
