using Lighthouse.Backend.Configuration;
using Microsoft.Extensions.Options;

namespace Lighthouse.Backend.Modules.Access.Application
{
    /// <summary>
    /// How many slow key checks may start in a window, for all callers together. Anyone can cause one without signing in,
    /// so it is the processor of this server process that is protected, not one address.
    /// </summary>
    public sealed class SlowKeyCheckLimit(IOptionsMonitor<RateLimitingConfiguration> options, TimeProvider timeProvider)
    {
        private const int DefaultPermitLimit = 10;

        private const int DefaultWindowSeconds = 60;

        private readonly Lock gate = new();

        private long? windowStart;

        private int taken;

        /// <summary>Takes one slow check from the current window; when none is left, says how long until the window ends.</summary>
        public bool TryTake(out TimeSpan wait)
        {
            wait = TimeSpan.Zero;
            var limits = options.CurrentValue;
            if (!limits.Enabled)
            {
                return true;
            }

            // A missing or impossible number must neither refuse every check nor switch the limit off.
            var policy = limits.Policies.GetValueOrDefault(RateLimitingConfiguration.SlowApiKeyChecksPolicy);
            var permitLimit = policy is { PermitLimit: > 0 } ? policy.PermitLimit : DefaultPermitLimit;
            var window = TimeSpan.FromSeconds(policy is { WindowSeconds: > 0 } ? policy.WindowSeconds : DefaultWindowSeconds);

            lock (gate)
            {
                // A timestamp rather than the time of day, so a corrected server clock cannot stretch the window.
                var age = windowStart is { } start ? timeProvider.GetElapsedTime(start) : window;
                if (age >= window)
                {
                    windowStart = timeProvider.GetTimestamp();
                    taken = 0;
                    age = TimeSpan.Zero;
                }

                if (taken < permitLimit)
                {
                    taken++;
                    return true;
                }

                wait = window - age;
                return false;
            }
        }
    }
}
