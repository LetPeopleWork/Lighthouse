using HotChocolate;
using HotChocolate.Execution;
using HotChocolate.Execution.Configuration;

namespace Lighthouse.Backend.Platform.Host
{
    /// <summary>
    /// Ends a GraphQL request that takes too long, unless it waits for a tracker. The library's own limit is one value for the
    /// whole schema and cannot be lifted for a single request, so it is set out of the way and this one takes its place.
    /// </summary>
    internal static class RequestTimeLimit
    {
        // The code the library gives a request that ran out of time, which callers already know.
        private const string TimedOut = "HC0045";

        private static readonly TimeSpan Limit = TimeSpan.FromSeconds(30);

        // The library's timer takes no longer time, and reads an infinite one as a tenth of a second.
        private static readonly TimeSpan OutOfTheWay = TimeSpan.FromMilliseconds(int.MaxValue);

        public static IRequestExecutorBuilder LimitTheTimeOfRequestsThatAskNoTracker(this IRequestExecutorBuilder schema)
            => schema
                .ModifyRequestOptions(options => options.ExecutionTimeout = OutOfTheWay)
                .UseRequest(
                    next => context => TrackerQuestions.AreAskedBy(context.Request, context.Schema) ? next(context) : RunWithinTheLimit(context, () => next(context)),
                    key: nameof(RequestTimeLimit),
                    before: WellKnownRequestMiddleware.DocumentCacheMiddleware);

        private static async ValueTask RunWithinTheLimit(RequestContext context, Func<ValueTask> run)
        {
            var caller = context.RequestAborted;
            using var limit = new CancellationTokenSource(Limit, context.RequestServices.GetRequiredService<TimeProvider>());
            using var either = CancellationTokenSource.CreateLinkedTokenSource(caller, limit.Token);
            context.RequestAborted = either.Token;

            try
            {
                await run();
            }
            catch (OperationCanceledException) when (WasEndedByTheLimit())
            {
                // Answered below, together with the request whose cancelled fields the library already turned into errors.
                context.Result = null;
            }
            finally
            {
                context.RequestAborted = caller;
            }

            if (WasEndedByTheLimit() && context.Result is not OperationResult { Errors.Count: 0 })
            {
                await SayThatItTookTooLong(context);
            }

            bool WasEndedByTheLimit() => limit.IsCancellationRequested && !caller.IsCancellationRequested;
        }

        // Without this the caller reads that the request was cancelled, as if somebody had meant to.
        private static async ValueTask SayThatItTookTooLong(RequestContext context)
        {
            if (context.Result is { } cutOff)
            {
                await cutOff.DisposeAsync();
            }

            context.Result = OperationResult.FromError(ErrorBuilder.New()
                .SetMessage($"The request exceeded the configured timeout of `{Limit}`.")
                .SetCode(TimedOut)
                .Build());
        }
    }
}
