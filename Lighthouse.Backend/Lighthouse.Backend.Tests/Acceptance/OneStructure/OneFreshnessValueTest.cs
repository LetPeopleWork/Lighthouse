using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Startup;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using System.Collections.Concurrent;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.AppSettings;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Modules.WorkItems.Adapters.Background;
using Lighthouse.Backend.Modules.WorkItems.Application.Policies;
using Lighthouse.Backend.Modules.WorkItems.Application.Refresh;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Services.Interfaces.Update;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.OneStructure
{
    /// <summary>
    /// Each level holds one value: the oldest the data of any of its units may get, in minutes. An upgraded
    /// installation takes each level's value from that level's own Interval plus Refresh After, a new one gets 240
    /// minutes, and a unit is requested for a refresh before its data gets older than its level's value.
    /// </summary>
    [TestFixture]
    public class OneFreshnessValueTest
    {
        private static readonly LevelId Teams = LevelId.Team;

        private static readonly LevelId Portfolios = LevelId.Portfolio;

        private static readonly LevelId Programs = LevelId.FromNumber(3);

        private const int Payments = 1;

        private const int Checkout = 2;

        private const int StartDelayInTheServerConfiguration = 3;

        private const int GeneratedCases = 200;

        private const int Seed = 6627;

        private static readonly RefreshSettings TeamsAsShipped = new() { Interval = 60, RefreshAfter = 180, StartDelay = 10 };

        private static readonly RefreshSettings FeaturesChangedByTheAdmin = new() { Interval = 30, RefreshAfter = 120, StartDelay = 15 };

        [TestCase(60, 180, 60, 180, 240, 240)]
        [TestCase(60, 180, 30, 120, 240, 150)]
        public async Task Each_level_keeps_its_own_interval_plus_refresh_after_when_the_installation_is_upgraded(
            int teamInterval, int teamRefreshAfter, int featureInterval, int featureRefreshAfter, int teamsMinutes, int portfoliosMinutes)
        {
            using var installation = new Installation();
            installation.GivenThePreviousReleaseStoredTheRefreshSettings(
                new RefreshSettings { Interval = teamInterval, RefreshAfter = teamRefreshAfter, StartDelay = 10 },
                new RefreshSettings { Interval = featureInterval, RefreshAfter = featureRefreshAfter, StartDelay = 15 });

            await installation.WhenTheApplicationStarts();

            await installation.ThenTheFreshnessValuesAre(teamsMinutes, portfoliosMinutes);
        }

        [Test]
        public async Task Every_level_holds_240_minutes_when_the_installation_is_new()
        {
            using var installation = new Installation();

            await installation.WhenTheApplicationStarts();

            await installation.ThenTheFreshnessValuesAre(240, 240);
        }

        /// <summary>
        /// The migrations of a new SQLite database write refresh settings that add up to 240 minutes, those of a new
        /// Postgres database write none. Only without them does the value come from the default itself.
        /// </summary>
        [Test]
        public async Task Every_level_holds_240_minutes_when_a_new_installation_has_no_earlier_refresh_settings()
        {
            using var installation = new Installation();
            installation.GivenNoEarlierRefreshSettings();

            await installation.WhenTheApplicationStarts();

            await installation.ThenTheFreshnessValuesAre(240, 240);
        }

        [Test]
        public async Task A_level_added_later_starts_at_240_minutes()
        {
            using var installation = new Installation();
            await installation.WhenTheApplicationStarts();

            await installation.WhenTheAdminAddsALevelOnTop();

            await installation.ThenTheAddedLevelHolds(Programs, 240);
        }

        [Test]
        public async Task A_level_that_is_removed_and_added_back_starts_at_240_minutes_again()
        {
            using var installation = new Installation();
            await installation.WhenTheApplicationStarts();
            await installation.WhenTheAdminSaves(Portfolios, 90);

            await installation.WhenTheAdminRemovesTheTopLevelAndAddsItBack();

            await installation.ThenTheAddedLevelHolds(Portfolios, 240);
        }

        /// <summary>A level value below 1 is refused with At least 1 minute and every stored value is unchanged.</summary>
        [TestCase(0)]
        [TestCase(-5)]
        public async Task A_value_below_one_minute_is_refused_and_every_stored_value_is_kept(int minutes)
        {
            using var installation = await TheUpgradedInstallation();

            var refusal = await installation.WhenTheAdminSaves(Teams, minutes);

            Installation.ThenTheSaveIsRefusedWith(refusal, "At least 1 minute");
            await installation.ThenTheFreshnessValuesAre(240, 150);
        }

        /// <summary>A value of at least 1 minute is stored for its level, and the other level keeps its value.</summary>
        [TestCase(1)]
        [TestCase(90)]
        public async Task A_value_of_at_least_one_minute_is_stored_for_its_level_only(int minutes)
        {
            using var installation = await TheUpgradedInstallation();

            var refusal = await installation.WhenTheAdminSaves(Teams, minutes);

            Installation.ThenTheSaveIsStored(refusal);
            await installation.ThenTheFreshnessValuesAre(minutes, 150);
        }

        [Test]
        public async Task A_Portfolio_is_requested_at_the_first_check_after_the_configured_start_delay_before_its_data_reaches_its_level_value()
        {
            using var installation = await TheUpgradedInstallation();
            installation.GivenTheDataIsThisOldAtTheFirstCheck(teamMinutes: 68, portfolioMinutes: 120);
            await installation.GivenTheRefreshLoopRuns();

            await installation.WhenTheConfiguredStartDelayPasses();

            installation.ThenNothingIsRequestedBeforeTheStartDelayPasses();
            installation.ThenThePortfolioIsRequestedAndTheTeamIsNot(Checkout, Payments);
        }

        [Test]
        public async Task A_Team_is_requested_at_the_check_that_saving_a_lower_value_wakes_without_waiting_for_the_next_check()
        {
            using var installation = await TheUpgradedInstallation();
            installation.GivenTheDataIsThisOldAtTheFirstCheck(teamMinutes: 68, portfolioMinutes: 120);
            await installation.GivenTheRefreshLoopRuns();
            await installation.GivenTheFirstCheckRan();

            await installation.WhenTheAdminSaves(Teams, 90);

            await installation.ThenTheTeamIsRequestedOnlyAfterTheSave(Payments);
        }

        /// <summary>
        /// An upgraded level value is exactly that level's own Interval plus Refresh After, so no level
        /// refreshes less often than before. Intervals and Refresh Afters from 1 to 100000 minutes.
        /// </summary>
        [Test]
        public void A_level_value_taken_from_the_previous_release_is_its_interval_plus_its_refresh_after()
        {
            var random = new Random(Seed);
            var cases = Enumerable.Range(0, GeneratedCases)
                .Select(_ => (Interval: random.Next(1, 100_001), RefreshAfter: random.Next(1, 100_001)))
                .Prepend((Interval: 60, RefreshAfter: 180))
                .Prepend((Interval: 30, RefreshAfter: 120))
                .Prepend((Interval: 1, RefreshAfter: 1));

            foreach (var (interval, refreshAfter) in cases)
            {
                var freshness = DataFreshness.FromRefreshSettings(new RefreshSettings { Interval = interval, RefreshAfter = refreshAfter, StartDelay = 10 });

                Assert.That(freshness.MaxAgeMinutes, Is.EqualTo(interval + refreshAfter),
                    $"An Interval of {interval} and a Refresh After of {refreshAfter} minutes became {freshness.MaxAgeMinutes} minutes (seed {Seed}). "
                    + "The upgraded value must be their sum, so the level refreshes no less often than it did. Take the level's own Interval plus Refresh After.");
            }
        }

        /// <summary>
        /// A unit that is not due at a check is no older than its level value at the next check, and a unit
        /// whose data has reached the value minus one check period is due. Values from 1 to 100000 minutes, ages
        /// up to three times the value.
        /// </summary>
        [Test]
        public void A_unit_that_is_not_due_stays_younger_than_its_level_value_until_the_next_check()
        {
            var random = new Random(Seed);
            var cases = Enumerable.Range(0, GeneratedCases)
                .Select(_ => random.Next(1, 100_001))
                .Concat([1, 3, 4, 90, 240, 300])
                .Select(minutes => (Minutes: minutes, Age: random.Next(0, (3 * minutes) + 1)));

            foreach (var (minutes, age) in cases)
            {
                var freshness = AValueOf(minutes);
                var checkPeriod = freshness.CheckPeriod;

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(checkPeriod, Is.InRange(1, minutes),
                        $"A value of {minutes} minutes checks every {checkPeriod} minutes (seed {Seed}). A check period outside 1 to the value lets data grow older than the value. Check every value / 4 minutes, at least every minute.");
                    Assert.That(freshness.IsDue(minutes - checkPeriod), Is.True,
                        $"Data aged {minutes - checkPeriod} minutes under a value of {minutes} is not due (seed {Seed}). Waiting one more check period lets it reach the value. A unit is due once its age reaches the value minus the check period.");
                    Assert.That(freshness.IsDue(age) || age + checkPeriod <= minutes, Is.True,
                        $"Data aged {age} minutes under a value of {minutes} is not due, but is {age + checkPeriod} minutes old at the next check (seed {Seed}). "
                        + "A unit must be requested before its data gets older than its level value. Make it due at the value minus the check period.");
                }
            }
        }

        private static DataFreshness AValueOf(int minutes)
            => DataFreshness.FromRefreshSettings(new RefreshSettings { Interval = 1, RefreshAfter = minutes - 1, StartDelay = 10 });

        private static async Task<Installation> TheUpgradedInstallation()
        {
            var installation = new Installation();
            installation.GivenThePreviousReleaseStoredTheRefreshSettings(TeamsAsShipped, FeaturesChangedByTheAdmin);
            await installation.WhenTheApplicationStarts();
            return installation;
        }

        private sealed class Installation : IDisposable
        {
            private static readonly DateTimeOffset Now = new(2026, 11, 30, 9, 0, 0, TimeSpan.Zero);

            private static readonly TimeSpan LongestWaitForTheLoop = TimeSpan.FromSeconds(5);

            private readonly FakeTimeProvider time = new(Now);

            private readonly SleepsOfTheLoop sleeps;

            private IReadOnlyCollection<int> askedBeforeTheFirstSleep = [];

            private IReadOnlyCollection<int> teamsAskedBeforeTheLastSave = [];

            private TimeSpan firstSleep;

            private readonly RefreshesAskedFor teams = new(LevelRole.Leaf);

            private readonly RefreshesAskedFor portfolios = new(LevelRole.FeatureLevel);

            private readonly ServicePortHarness harness;

            private UnitUpdater? loop;

            public Installation()
            {
                sleeps = new SleepsOfTheLoop(time);
                harness = new ServicePortHarness(Register);
            }

            public void GivenThePreviousReleaseStoredTheRefreshSettings(RefreshSettings teamSettings, RefreshSettings featureSettings)
            {
                using var scope = harness.NewScope();
                PreviousReleaseRefreshSettings.WriteTheRefreshSettingsOfThePreviousRelease(scope.ServiceProvider, teamSettings, featureSettings);
                PreviousReleaseRefreshSettings.WriteOneTeamAndOnePortfolio(scope.ServiceProvider);
            }

            public void GivenNoEarlierRefreshSettings()
            {
                using var scope = harness.NewScope();
                PreviousReleaseRefreshSettings.RemoveTheRefreshSettingsOfThePreviousRelease(scope.ServiceProvider);
            }

            public async Task WhenTheApplicationStarts()
            {
                using var scope = harness.NewScope();
                foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
                {
                    await seeder.Seed();
                }
            }

            public async Task<string?> WhenTheAdminSaves(LevelId level, int minutes)
            {
                teamsAskedBeforeTheLastSave = teams.Asked;
                using var scope = harness.NewScope();
                var outcome = await scope.ServiceProvider.GetRequiredService<ILevelFreshnessSettings>().Save(level, minutes, CancellationToken.None);
                return outcome switch
                {
                    FreshnessSaveOutcome.Saved => null,
                    FreshnessSaveOutcome.ValueRefused refused => refused.Sentence,
                    _ => outcome.ToString(),
                };
            }

            public async Task WhenTheAdminAddsALevelOnTop()
            {
                using var scope = harness.NewScope();
                var outcome = await scope.ServiceProvider.GetRequiredService<ILevelAdministration>()
                    .AddLevelOnTop(new LevelNames("Program", "Programs", "Release", "Releases"));
                Assert.That(outcome, Is.InstanceOf<LevelWriteOutcome.Done>(), $"The level must be added before its value can be read; the add answered {outcome}.");
            }

            public async Task WhenTheAdminRemovesTheTopLevelAndAddsItBack()
            {
                using var scope = harness.NewScope();
                var levels = scope.ServiceProvider.GetRequiredService<ILevelAdministration>();
                var removed = await levels.RemoveLevelAbove();
                var added = await levels.AddLevelAbove();

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(removed, Is.InstanceOf<LevelWriteOutcome.Done>(), $"The level must be removed before it can come back; the removal answered {removed}.");
                    Assert.That(added, Is.InstanceOf<LevelWriteOutcome.Done>(), $"The level must be added back before its value can be read; the add answered {added}.");
                }
            }

            public void GivenTheDataIsThisOldAtTheFirstCheck(int teamMinutes, int portfolioMinutes)
            {
                using var scope = harness.NewScope();
                var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                var firstCheck = Now.UtcDateTime.AddMinutes(StartDelayInTheServerConfiguration);
                context.Teams.Single(team => team.Id == Payments).UpdateTime = firstCheck.AddMinutes(-teamMinutes);
                context.Portfolios.Single(portfolio => portfolio.Id == Checkout).UpdateTime = firstCheck.AddMinutes(-portfolioMinutes);
                context.SaveChanges();
            }

            public async Task GivenTheRefreshLoopRuns()
            {
                var sleepsSoFar = sleeps.Count;
                loop = harness.NewScope().ServiceProvider.GetRequiredService<UnitUpdater>();
                await loop.StartAsync(CancellationToken.None);
                await sleeps.WaitForTheSleepAfter(sleepsSoFar, LongestWaitForTheLoop,
                    "The refresh loop never went to sleep on the clock after it started. It must wait the Start Delay on the clock it is given, so a scenario can move time.");
                askedBeforeTheFirstSleep = [.. teams.Asked, .. portfolios.Asked];
                firstSleep = sleeps.All.ElementAt(sleepsSoFar);
            }

            public async Task WhenTheConfiguredStartDelayPasses()
            {
                var sleepsSoFar = sleeps.Count;
                time.Advance(TimeSpan.FromMinutes(StartDelayInTheServerConfiguration));
                await sleeps.WaitForTheSleepAfter(sleepsSoFar, LongestWaitForTheLoop,
                    $"The refresh loop did not run its first check and sleep again once the Start Delay of {StartDelayInTheServerConfiguration} minutes from the server configuration had passed. "
                    + "Wait that delay, check every unit once, then sleep the smallest check period of the levels.");
            }

            public Task GivenTheFirstCheckRan() => WhenTheConfiguredStartDelayPasses();

            public async Task ThenTheFreshnessValuesAre(int teamsMinutes, int portfoliosMinutes)
            {
                using var scope = harness.NewScope();
                var values = await scope.ServiceProvider.GetRequiredService<ILevelFreshnessSettings>().All(CancellationToken.None);

                Assert.That(values, Is.EquivalentTo(new Dictionary<LevelId, int> { [Teams] = teamsMinutes, [Portfolios] = portfoliosMinutes }),
                    $"The levels hold [{string.Join(", ", values.Select(value => $"{value.Key}: {value.Value}"))}] minutes, expected Team: {teamsMinutes}, Portfolio: {portfoliosMinutes}. "
                    + "Each level holds its own freshness value. Seed it from that level's own Interval plus Refresh After on an upgrade, 240 minutes on a new install, and store a saved value on its level only.");
            }

            public async Task ThenTheAddedLevelHolds(LevelId level, int minutes)
            {
                using var scope = harness.NewScope();
                var values = await scope.ServiceProvider.GetRequiredService<ILevelFreshnessSettings>().All(CancellationToken.None);

                Assert.That(values, Does.ContainKey(level).WithValue(minutes),
                    $"The levels hold [{string.Join(", ", values.Select(value => $"{value.Key}: {value.Value}"))}] minutes, expected {minutes} for the added level {level}. "
                    + "A level added later starts with the same value as the levels of a new installation. Give it the default of a new installation.");
            }

            public static void ThenTheSaveIsRefusedWith(string? refusal, string reason)
                => Assert.That(refusal, Is.EqualTo(reason),
                    $"Saving the value answered '{refusal ?? "stored"}', expected the refusal '{reason}'. A level value below 1 minute would request a refresh at every check. Refuse it and keep the stored value.");

            public static void ThenTheSaveIsStored(string? refusal)
                => Assert.That(refusal, Is.Null,
                    $"Saving the value was refused with '{refusal}'. A value of at least 1 minute is valid. Store it on its level.");

            public void ThenNothingIsRequestedBeforeTheStartDelayPasses()
            {
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(askedBeforeTheFirstSleep, Is.Empty,
                        $"Units [{string.Join(", ", askedBeforeTheFirstSleep)}] were requested as soon as the server started. "
                        + "The trackers would be asked for every unit while the server is still starting. Wait the Start Delay of the server configuration before the first check.");
                    Assert.That(firstSleep, Is.GreaterThanOrEqualTo(TimeSpan.FromMinutes(StartDelayInTheServerConfiguration)),
                        $"The refresh loop first slept {firstSleep} after it started, expected the Start Delay of {StartDelayInTheServerConfiguration} minutes from the server configuration. "
                        + "A shorter first sleep checks the units before the delay has passed. Read PeriodicRefresh:StartDelayMinutes and wait that long once.");
                }
            }

            public void ThenThePortfolioIsRequestedAndTheTeamIsNot(int portfolio, int team)
            {
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(portfolios.Asked, Does.Contain(portfolio),
                        $"Portfolio {portfolio}, its data 120 minutes old under its level value of 150 minutes, was not requested at the first check {StartDelayInTheServerConfiguration} minutes after start. "
                        + "Its data would get older than its value before the next check. Request every unit whose age reaches its level value minus the check period.");
                    Assert.That(teams.Asked, Does.Not.Contain(team),
                        $"Team {team}, its data 68 minutes old under its level value of 240 minutes, was requested at the first check. A unit far from its level value has no refresh due. Request a unit only once its age reaches its level value minus the check period.");
                }
            }

            public async Task ThenTheTeamIsRequestedOnlyAfterTheSave(int team)
            {
                Assert.That(teamsAskedBeforeTheLastSave, Does.Not.Contain(team),
                    $"Team {team}, its data 68 minutes old under its level value of 240 minutes, was already requested at the first check, before the lower value was saved. "
                    + "A request before the save says nothing about the save waking the loop. Request a unit only once its age reaches its level value minus the check period.");
                await teams.WasAskedFor(team, LongestWaitForTheLoop,
                    $"Team {team}, its data 68 minutes old, was not requested after its level value was lowered to 90 minutes, while the clock stood still. "
                    + "Waiting for the next check would let its data get older than 90 minutes. Saving a level value wakes the loop, which checks every unit at once against the new value.");
            }

            public void Dispose()
            {
                loop?.StopAsync(CancellationToken.None).GetAwaiter().GetResult();
                harness.Dispose();
            }

            private void Register(IServiceCollection services)
            {
                services.AddOptions();
                services.AddSingleton<TimeProvider>(sleeps);
                services.AddSingleton<ILighthouseClock>(new LighthouseClock(TimeZoneInfo.Utc, sleeps));
                services.AddSingleton<IConfiguration>(new ConfigurationBuilder()
                    .AddInMemoryCollection(new Dictionary<string, string?> { ["PeriodicRefresh:StartDelayMinutes"] = $"{StartDelayInTheServerConfiguration}" })
                    .Build());
                services.AddScoped<TeamRepository>();
                services.AddScoped<IRepository<Team>>(provider => provider.GetRequiredService<TeamRepository>());
                services.AddScoped<PortfolioRepository>();
                services.AddScoped<IPortfolioRepository>(provider => provider.GetRequiredService<PortfolioRepository>());
                services.AddScoped<IRepository<Portfolio>>(provider => provider.GetRequiredService<PortfolioRepository>());
                services.AddScoped<ITerminologyStore, TerminologyStore>();
                services.AddScoped<ISeeder, AppSettingSeeder>();
                services.AddScoped<TerminologySeeder>();
                services.AddScoped<ISeeder>(provider => provider.GetRequiredService<TerminologySeeder>());
                // The free tier allows two levels, so adding a third one needs Premium.
                services.AddSingleton(Mock.Of<ILicenseService>(licence => licence.CanUsePremiumFeatures()));
                services.AddOrganisationSetup();
                services.AddOrganisationStructure();
                services.AddSingleton<IDomainEventDispatcher, DomainEventDispatcher>();
                services.AddWorkItems();

                // The loop is the product's; only the steps it reaches are replaced by ones that record the request.
                services.RemoveAll<IUnitRefreshSteps>();
                services.AddSingleton<IUnitRefreshSteps>(teams);
                services.AddSingleton<IUnitRefreshSteps>(portfolios);

                // The server registers its event handlers in one ordered block of its own, not in the module, so the
                // harness registers the wake-up handler the same way.
                services.AddScoped<IDomainEventHandler<LevelFreshnessChanged>, LevelFreshnessChangedWakeUpHandler>();
            }
        }

        /// <summary>
        /// The fake clock as the loop sees it, noting every sleep the loop starts on it. A new sleep after the clock
        /// moved means the check that move woke has ended, so a scenario can read what it requested without racing it.
        /// </summary>
        private sealed class SleepsOfTheLoop(FakeTimeProvider time) : TimeProvider
        {
            private readonly ConcurrentQueue<TimeSpan> started = new();

            private readonly ConcurrentDictionary<int, TaskCompletionSource> nth = new();

            private int count;

            public int Count => Volatile.Read(ref count);

            public IReadOnlyCollection<TimeSpan> All => [.. started];

            public override DateTimeOffset GetUtcNow() => time.GetUtcNow();

            public override TimeZoneInfo LocalTimeZone => time.LocalTimeZone;

            public override long TimestampFrequency => time.TimestampFrequency;

            public override long GetTimestamp() => time.GetTimestamp();

            public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
            {
                var timer = time.CreateTimer(callback, state, dueTime, period);
                started.Enqueue(dueTime);
                Nth(Interlocked.Increment(ref count)).TrySetResult();
                return timer;
            }

            public async Task WaitForTheSleepAfter(int sleepsSoFar, TimeSpan longestWait, string failure)
            {
                try
                {
                    await Nth(sleepsSoFar + 1).Task.WaitAsync(longestWait);
                }
                catch (TimeoutException)
                {
                    Assert.Fail(failure);
                }
            }

            private TaskCompletionSource Nth(int number)
                => nth.GetOrAdd(number, _ => new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously));
        }

        /// <summary>The refreshes the loop asks one level's steps for; the refresh itself never runs, as a slow tracker would leave it.</summary>
        private sealed class RefreshesAskedFor(LevelRole role) : IUnitRefreshSteps
        {
            private readonly ConcurrentQueue<int> asked = new();

            private readonly ConcurrentDictionary<int, TaskCompletionSource> firstAsk = new();

            public LevelRole Role => role;

            public IReadOnlyCollection<int> Asked => [.. asked];

            public void TriggerUpdate(int id)
            {
                asked.Enqueue(id);
                FirstAskOf(id).TrySetResult();
            }

            public async Task WasAskedFor(int id, TimeSpan longestWait, string failure)
            {
                try
                {
                    await FirstAskOf(id).Task.WaitAsync(longestWait);
                }
                catch (TimeoutException)
                {
                    Assert.Fail(failure);
                }
            }

            private TaskCompletionSource FirstAskOf(int id)
                => firstAsk.GetOrAdd(id, _ => new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously));
        }
    }
}
