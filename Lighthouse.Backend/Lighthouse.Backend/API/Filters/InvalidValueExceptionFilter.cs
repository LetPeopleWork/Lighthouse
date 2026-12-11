using Lighthouse.Backend.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Lighthouse.Backend.API.Filters
{
    /// <summary>
    /// A value that refuses itself when it is built reaches the caller of a save as a 400 with the plain text, or the list of texts,
    /// which is what the controllers answered before the values refused themselves.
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
