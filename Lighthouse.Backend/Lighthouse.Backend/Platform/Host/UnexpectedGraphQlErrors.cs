using HotChocolate;
using HotChocolate.Execution;

namespace Lighthouse.Backend.Platform.Host
{
    /// <summary>Keeps the cause of an unexpected failure in the log, because the caller is only told that something failed.</summary>
    public class UnexpectedGraphQlErrors(ILoggerFactory loggers) : IErrorFilter
    {
        // Hot Chocolate puts this on an error about a value the caller sent, such as a number that is too large.
        private const string InputTheCallerSent = "inputPath";

        private readonly ILogger logger = loggers.CreateLogger<UnexpectedGraphQlErrors>();

        public IError OnError(IError error)
        {
            if (error.Exception is null)
            {
                return error;
            }

            if (error.Extensions?.ContainsKey(InputTheCallerSent) == true)
            {
                logger.LogInformation(error.Exception, "A GraphQL request sent a value that cannot be read");
            }
            else
            {
                logger.LogError(error.Exception, "A GraphQL request failed unexpectedly at {Path}", error.Path);
            }

            return error;
        }
    }
}
