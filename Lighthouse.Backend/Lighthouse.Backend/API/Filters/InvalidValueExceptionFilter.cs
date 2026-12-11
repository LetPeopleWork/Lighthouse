using Lighthouse.Backend.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Lighthouse.Backend.API.Filters
{
    /// <summary>
    /// Answers a value that refused itself when it was built with a 400: the plain text, or the list of texts,
    /// so the caller of a save reads why it was refused.
    /// </summary>
    public sealed class InvalidValueExceptionFilter : IExceptionFilter
    {
        public void OnException(ExceptionContext context)
        {
            switch (context.Exception)
            {
                case InvalidValueException single:
                    context.Result = new BadRequestObjectResult(single.Message);
                    context.ExceptionHandled = true;
                    break;
                case InvalidValuesException several:
                    context.Result = new BadRequestObjectResult(several.Texts);
                    context.ExceptionHandled = true;
                    break;
            }
        }
    }
}
