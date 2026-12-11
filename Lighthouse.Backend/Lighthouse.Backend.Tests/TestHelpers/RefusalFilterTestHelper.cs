using Lighthouse.Backend.API.Filters;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;

namespace Lighthouse.Backend.Tests.TestHelpers
{
    public static class RefusalFilterTestHelper
    {
        /// <summary>
        /// The answer of an action called outside the web host, as the host gives it: a value that refuses itself throws,
        /// and the refusal filter turns that into the answer. Any failure the filter does not answer is thrown again.
        /// </summary>
        public static async Task<ActionResult<T>> AnsweredThroughTheRefusalFilter<T>(Func<Task<ActionResult<T>>> action)
        {
            try
            {
                return await action();
            }
            catch (Exception refusal)
            {
                var actionContext = new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor());
                var context = new ExceptionContext(actionContext, []) { Exception = refusal };
                new InvalidValueExceptionFilter().OnException(context);

                if (context.Result is not IActionResult answer)
                {
                    throw;
                }

                return new ActionResult<T>(answer is ObjectResult objectResult ? objectResult : throw new InvalidOperationException("The refusal filter answered with something other than an object."));
            }
        }
    }
}
