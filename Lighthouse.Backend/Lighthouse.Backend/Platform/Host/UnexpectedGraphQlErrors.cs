using HotChocolate;
using HotChocolate.Execution;

namespace Lighthouse.Backend.Platform.Host
{
    /// <summary>Keeps the cause of an unexpected failure in the log, because the caller is only told that something failed.</summary>
    public class UnexpectedGraphQlErrors(ILoggerFactory loggers) : IErrorFilter
    {
        private readonly ILogger logger = loggers.CreateLogger<UnexpectedGraphQlErrors>();

        public IError OnError(IError error)
        {
            if (error.Exception is not null)
            {
                logger.LogError(error.Exception, "A GraphQL request failed unexpectedly at {Path}", error.Path);
            }

            return error;
        }
    }
}
