using Lighthouse.Backend.Configuration;
using Lighthouse.Backend.Modules.Access.Application;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace Lighthouse.Backend.Tests.Modules.Access.Application
{
    /// <summary>
    /// How many slow key checks may start: a fixed window that opens with the first take after the last one ended.
    /// The limit is reached by name and built from what it declares it needs.
    /// </summary>
    [TestFixture]
    public class SlowKeyCheckLimitTest
    {
        private const int Seed = 6757;

        private static readonly TimeSpan AMinute = TimeSpan.FromSeconds(60);

        private delegate bool Take(out TimeSpan wait);

        private FakeTimeProvider clock = null!;

        private ChangeableSettings settings = null!;

        [SetUp]
        public void StartTheClock()
        {
            clock = new FakeTimeProvider(new DateTimeOffset(2026, 3, 1, 12, 0, 0, TimeSpan.Zero));
            settings = new ChangeableSettings { CurrentValue = new RateLimitingConfiguration() };
        }

        [Test]
        public void No_window_lets_more_slow_checks_start_than_configured_and_the_next_window_lets_them_start_again()
        {
            var random = new Random(Seed);
            var steppedToTheLastTick = 0;
            var steppedExactlyToTheEnd = 0;
            var refused = 0;

            for (var sequence = 0; sequence < 200; sequence++)
            {
                var limit = random.Next(1, 21);
                var window = TimeSpan.FromSeconds(random.Next(1, 121));
                Configure(limit, (int)window.TotalSeconds);
                var take = TheLimit();
                DateTimeOffset? windowEnd = null;
                var taken = 0;
                var history = new List<string> { $"limit {limit}, window {window.TotalSeconds}s" };

                for (var step = 0; step < 60; step++)
                {
                    var kind = random.Next(8);
                    var left = windowEnd - clock.GetUtcNow() ?? TimeSpan.Zero;
                    var pause = kind switch
                    {
                        0 => left - TimeSpan.FromTicks(1),
                        1 => left,
                        2 => TimeSpan.FromTicks(random.NextInt64(2 * window.Ticks)),
                        _ => TimeSpan.Zero,
                    };
                    if (pause > TimeSpan.Zero)
                    {
                        clock.Advance(pause);
                        steppedToTheLastTick += kind == 0 ? 1 : 0;
                        steppedExactlyToTheEnd += kind == 1 ? 1 : 0;
                    }

                    if (windowEnd is null || clock.GetUtcNow() >= windowEnd)
                    {
                        windowEnd = clock.GetUtcNow() + window;
                        taken = 0;
                    }

                    var expected = taken < limit;
                    taken += expected ? 1 : 0;
                    refused += expected ? 0 : 1;
                    history.Add($"+{Math.Max(pause.Ticks, 0)} ticks, take");

                    var succeeded = take(out var wait);

                    Assert.That(succeeded, Is.EqualTo(expected), $"WHAT: the take was {(succeeded ? "allowed" : "refused")} and should not have been. WHY: a window allows exactly the configured number, and the first take after it succeeds again. HOW: count takes from the first one of a window and start anew once the window has passed. Seed {Seed}, sequence {sequence}: {string.Join("; ", history)}");
                    if (!expected)
                    {
                        Assert.That(wait, Is.EqualTo(windowEnd - clock.GetUtcNow()), $"WHAT: a refused take gave the wrong wait. WHY: a caller is told to come back when the window ends. HOW: give the time left of the window. Seed {Seed}, sequence {sequence}: {string.Join("; ", history)}");
                    }
                }
            }

            Assert.That(new[] { steppedToTheLastTick, steppedExactlyToTheEnd, refused }, Is.All.GreaterThan(0), "WHAT: the sequences missed a boundary or never reached the limit. WHY: the law is then unproven where it matters. HOW: keep steps to one tick before and exactly to the end of a window.");
        }

        [TestCase(null, null)]
        [TestCase(0, 60)]
        [TestCase(-3, 60)]
        [TestCase(10, 0)]
        [TestCase(10, -60)]
        public void A_missing_or_impossible_number_means_ten_slow_checks_a_minute_never_no_limit(int? permitLimit, int? windowSeconds)
        {
            if (permitLimit is { } permits && windowSeconds is { } seconds)
            {
                Configure(permits, seconds);
            }

            var take = TheLimit();
            var first = Enumerable.Range(0, 11).Select(_ => take(out var _)).ToList();
            var allowedAgain = take(out var wait);
            clock.Advance(AMinute);
            var afterTheMinute = take(out _);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(first, Is.EqualTo(Enumerable.Repeat(true, 10).Append(false)), "WHAT: not exactly ten slow checks were allowed. WHY: a broken setting must neither refuse everything nor switch the limit off. HOW: use 10 when the number is missing or not positive.");
                Assert.That((allowedAgain, wait), Is.EqualTo((false, AMinute)), "WHAT: the window is not a minute. WHY: a window of no length is no limit. HOW: use 60 seconds when the number is missing or not positive.");
                Assert.That(afterTheMinute, Is.True, "WHAT: no slow check was allowed after a minute. WHY: the window must end. HOW: use 60 seconds when the number is missing or not positive.");
            }
        }

        [Test]
        public void Switching_rate_limits_off_switches_this_limit_off_too()
        {
            Configure(1, 60);
            var take = TheLimit();
            take(out _);
            var whileOn = take(out _);
            settings.CurrentValue.Enabled = false;

            var takes = Enumerable.Range(0, 25).Select(_ => take(out var _)).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(whileOn, Is.False, "WHAT: the limit was not used up before rate limits were switched off. WHY: without that this test proves nothing. HOW: apply the configured limit while rate limits are on.");
                Assert.That(takes, Is.All.True, "WHAT: a slow check was refused although rate limits are switched off. WHY: one switch turns all limits off. HOW: read RateLimits:Enabled at each take.");
            }
        }

        [Test]
        public void A_raised_limit_is_followed_without_a_restart()
        {
            Configure(1, 60);
            var take = TheLimit();
            take(out _);
            var beforeItWasRaised = take(out _);
            Configure(2, 60);

            var afterItWasRaised = take(out _);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(beforeItWasRaised, Is.False, "WHAT: the configured limit of one was not applied. WHY: an administrator sets the number. HOW: read RateLimits:Policies:SlowApiKeyChecks.");
                Assert.That(afterItWasRaised, Is.True, "WHAT: a raised limit had no effect. WHY: an administrator raises it for a busy day without restarting. HOW: read the settings at each take, not once.");
            }
        }

        private void Configure(int permitLimit, int windowSeconds)
            => settings.CurrentValue.Policies["SlowApiKeyChecks"] = new FixedWindowPolicyConfiguration { PermitLimit = permitLimit, WindowSeconds = windowSeconds };

        private Take TheLimit()
        {
            var type = typeof(ApiKeyService).Assembly.GetType("Lighthouse.Backend.Modules.Access.Application.SlowKeyCheckLimit");
            Assert.That(type, Is.Not.Null, "WHAT: there is no SlowKeyCheckLimit in Access.Application. WHY: slow key checks are not limited, so anyone can keep the server busy. HOW: add it, with bool TryTake(out TimeSpan wait).");

            using var services = new ServiceCollection()
                .AddSingleton<TimeProvider>(clock)
                .AddSingleton<IOptionsMonitor<RateLimitingConfiguration>>(settings)
                .BuildServiceProvider();
            var limit = ActivatorUtilities.CreateInstance(services, type!);
            return type!.GetMethod("TryTake")!.CreateDelegate<Take>(limit);
        }

        private sealed class ChangeableSettings : IOptionsMonitor<RateLimitingConfiguration>
        {
            public required RateLimitingConfiguration CurrentValue { get; init; }

            public RateLimitingConfiguration Get(string? name) => CurrentValue;

            public IDisposable? OnChange(Action<RateLimitingConfiguration, string?> listener) => null;
        }
    }
}
