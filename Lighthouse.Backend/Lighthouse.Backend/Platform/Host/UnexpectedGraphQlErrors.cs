using System.Text.RegularExpressions;
using HotChocolate;
using HotChocolate.Execution;
using HotChocolate.Execution.Instrumentation;
using HotChocolate.Resolvers;

namespace Lighthouse.Backend.Platform.Host
{
    /// <summary>
    /// Keeps the cause of an unexpected failure in the log, because the caller is only told that something failed. It names the
    /// operation, because every screen asks the same address.
    /// </summary>
    public partial class UnexpectedGraphQlErrors(ILoggerFactory loggers) : ExecutionDiagnosticEventListener
    {
        // Hot Chocolate puts this on an error about a value the caller sent, such as a number that is too large.
        private const string InputTheCallerSent = "inputPath";

        private readonly ILogger logger = loggers.CreateLogger<UnexpectedGraphQlErrors>();

        public override void ResolverError(IMiddlewareContext context, IError error) => Keep(context.Operation.Name, error);

        public override void RequestError(RequestContext context, IError error) => Keep(context.Request.OperationName, error);

        public override void RequestError(RequestContext context, Exception error)
        {
            if (error is not GraphQLException refusal)
            {
                logger.LogError(error, "GraphQL operation {Operation} failed unexpectedly", SafeToLog(context.Request.OperationName));
                return;
            }

            foreach (var told in refusal.Errors)
            {
                Keep(context.Request.OperationName, told);
            }
        }

        private void Keep(string? operation, IError error)
        {
            if (error.Exception is null)
            {
                return;
            }

            if (error.Extensions?.ContainsKey(InputTheCallerSent) == true)
            {
                logger.LogInformation(error.Exception, "GraphQL operation {Operation} was sent a value that cannot be read", SafeToLog(operation));
                return;
            }

            logger.LogError(error.Exception, "GraphQL operation {Operation} failed unexpectedly at {Path}", SafeToLog(operation), error.Path);
        }

        // A caller could forge log entries with a line break in the name, so only a real GraphQL name is kept.
        internal static string SafeToLog(string? name) => name is not null && AName().IsMatch(name) ? name : "unnamed";

        [GeneratedRegex(@"\A[_A-Za-z][_0-9A-Za-z]{0,99}\z")]
        private static partial Regex AName();
    }
}
