using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Application.ConnectionHealth
{
    public sealed class StaleConnectionHealthPass(
        IConnectionReader connections,
        ConnectionHealthCadence cadence,
        ILighthouseClock clock,
        IServiceScopeFactory serviceScopeFactory,
        ILogger<StaleConnectionHealthPass> logger)
        : IStaleConnectionHealthPass
    {
        public async Task RefreshStaleVerdictsAsync(CancellationToken cancellationToken)
        {
            var now = clock.Now.UtcDateTime;
            var cutoff = now - cadence.HowFreshAnAnswerMustBe;

            // One at a time. Every connection asked at once is a burst of outbound calls the moment a
            // process starts, which is the picture the decision against a probe loop had in mind; asked in
            // turn it is a handful of requests spread over a few seconds that nobody is waiting on.
            foreach (var connection in connections.All())
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    return;
                }

                await AskHowItIs(connection, cutoff, now, cancellationToken);
            }
        }

        /// <summary>
        /// One connection that cannot be checked must not cost every other connection its health. The
        /// connection keeps the verdict the claim left it - the moment advanced, so it is not asked again
        /// until it goes stale again, which is what stops a broken connector being retried on every tick.
        ///
        /// Two things make that true rather than merely intended. The claim is taken inside the same guard
        /// as the asking, because a claim can fail too. And the whole of it runs over a database context of
        /// its own: a save that fails leaves its context refusing every later save through it, so one
        /// shared across the pass carries the first connection's failure into every connection behind it -
        /// which is how a single connection ended an entire pass and left the rest reading as though
        /// nobody had asked.
        /// </summary>
        private async Task AskHowItIs(WorkTrackingSystemConnection connection, DateTime cutoff, DateTime now, CancellationToken cancellationToken)
        {
            try
            {
                using var scope = serviceScopeFactory.CreateScope();

                await scope.ServiceProvider.GetRequiredService<IConnectionHealthCheck>()
                    .ClaimAndCheckAsync(connection.Id, cutoff, now, cancellationToken);
            }
#pragma warning disable CA1031 // one connection's failure must not decide whether the others get asked
            catch (Exception exception)
#pragma warning restore CA1031
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    // The host is stopping, and a shutdown is not a connection that failed. The loop's own
                    // check ends the pass on its next turn; saying anything here would put a warning naming
                    // a perfectly healthy connection into the log of every clean restart.
                    return;
                }

                logger.LogWarning(exception, "Checking the health of '{ConnectionName}' failed", connection.Name);
            }
        }
    }
}
