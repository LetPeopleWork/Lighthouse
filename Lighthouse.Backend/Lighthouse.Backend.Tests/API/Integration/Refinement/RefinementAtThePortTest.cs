using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.Cache;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Models.OptionalFeatures;
using Lighthouse.Backend.Models.Refinement;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Services.Implementation;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Refinement.Application;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Lighthouse.Backend.Modules.Forecasting.Domain;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.OptionalFeatures;
using Lighthouse.Backend.Modules.WorkItems.Domain.Dependencies;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Modules.WorkItems.Application.Dependencies;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;

namespace Lighthouse.Backend.Tests.API.Integration.Refinement
{
    /// <summary>
    /// Opens a Team's Refinement tab by calling its query, with no web host: each scenario gets a database of its
    /// own, the real repositories, calendar and need calculator the tab reads through, and the shipped forecast
    /// engine under a script a scenario may fill in per number of working days. Sign-in is off and no request is
    /// served, as on an instance without accounts. A Team is set up only through <see cref="RefinementPortGivens"/>.
    /// </summary>
    public abstract class RefinementAtThePortTest
    {
        protected const string Backlog = RefinementPortGivens.Backlog;

        protected const string Implementation = RefinementPortGivens.Implementation;

        protected const string Done = RefinementPortGivens.Done;

        protected const int ThroughputHistoryDays = RefinementPortGivens.ThroughputHistoryDays;

        protected const string UserActivityTracking = RefinementPortGivens.UserActivityTracking;

        protected const string AdvancedSearch = RefinementPortGivens.AdvancedSearch;

        /// <summary>
        /// Gravity refines every Thursday. From any day up to Thursday 8 October its cycle runs from Thursday 8 October
        /// to Thursday 15 October: the seven days after the 8th, none of them blacked out.
        /// </summary>
        protected const int GravitysCycleWorkingDays = 7;

        protected const string Below = "Below";

        protected const string InRange = "In";

        protected const string Above = "Above";

        protected const string NoCadence = "NoCadence";

        protected const string InsufficientData = "InsufficientData";

        protected const string NoRefinementStates = "NoRefinementStates";

        private ServicePortHarness harness = null!;

        private FakeLighthouseClock clock = null!;

        private ScriptedForecasts forecasts = null!;

        protected RefinementPortGivens Givens { get; private set; } = null!;

        [SetUp]
        public void GiveTheScenarioItsOwnDatabase()
        {
            using var _ = FixtureSetupTimer.Measure(GetType().Name, FixtureSetupTimer.MeasurementKind.SetUp);

            clock = new FakeLighthouseClock(TestToday.FrozenNow);
            forecasts = new ScriptedForecasts(clock);
            harness = new ServicePortHarness(services => Register(services, clock, forecasts));
            Givens = new RefinementPortGivens(harness.NewScope().ServiceProvider);
        }

        [TearDown]
        public void RemoveTheScenariosDatabase()
        {
            using var _ = FixtureSetupTimer.Measure(GetType().Name, FixtureSetupTimer.MeasurementKind.TearDown);

            harness.Dispose();
        }

        /// <summary>The instance believes it is this day, nine in the morning, in a time zone that is UTC.</summary>
        protected void TodayIs(int year, int month, int day)
            => clock.SetInstant(new DateTimeOffset(year, month, day, 9, 0, 0, TimeSpan.Zero));

        /// <summary>
        /// Over this many working days the Team is likely to pull the given number of Work Items at each given
        /// likelihood, read the way the band reads them. Between two given likelihoods the higher one's count holds.
        /// </summary>
        protected void TheTeamIsLikelyToPull(int overWorkingDays, params (int Percentile, int Count)[] likelihoods)
            => forecasts.Script(overWorkingDays, likelihoods);

        /// <summary>
        /// Over the working days of Gravity's cycle the Team is likely to pull a different number at every
        /// likelihood: 3 at 30%, 5 at the median, 6 at 70%, 8 at 85% and 10 at 95%.
        /// </summary>
        protected void GivenTheTeamIsLikelyToPullFiveToEightOverItsCycle()
            => TheTeamIsLikelyToPull(GravitysCycleWorkingDays, (30, 3), (50, 5), (70, 6), (85, 8), (95, 10));

        /// <summary>
        /// Gravity's GR-058 and GR-059 are tagged ready under a Ready rule, it refines on Thursdays every week,
        /// and today is Friday 2 October 2026 - six days before Thursday 8 October. It finished one Work Item a
        /// day over its Throughput window, which is enough history for a forecast.
        /// </summary>
        protected int GivenGravityHasTwoReadyAndRefinesOnThursdayTheEighth()
        {
            var gravity = Givens.GravityWithItsReadyRule((UserActivityTracking, RefinementPortGivens.ReadyTag), (AdvancedSearch, RefinementPortGivens.ReadyTag));
            TheTeamFinishedWorkEveryDay(gravity, 1);
            Givens.TheTeamRefines(gravity, RefinementPortGivens.RefinesOnThursdays);
            TodayIs(2026, 10, 2);
            return gravity;
        }

        /// <summary>The tab as an anonymous reader opens it, or null when no such Team is stored.</summary>
        protected RefinementView? TheRefinementTabOf(int teamId)
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<IRefinementViewQuery>().ForStoredTeam(scope.ServiceProvider.GetRequiredService<IUnitReader>(), scope.ServiceProvider.GetRequiredService<IConnectionReader>(), teamId, null);
        }

        /// <summary>The tab as the coach's browser receives it, before it is written out as JSON.</summary>
        protected RefinementViewDto WhenTheCoachOpensTheRefinementTab(int team)
        {
            var view = TheRefinementTabOf(team) ?? throw new InvalidOperationException($"no Team {team} is stored, so it has no Refinement tab");
            return new RefinementViewDto(view);
        }

        /// <summary>What the votes on this tab are cast against: the source as the browser reads its text, and both numbers.</summary>
        protected static YardstickReading YardstickIn(RefinementViewDto tab)
            => new(tab.Yardstick.Source.ToString(), tab.Yardstick.Days, tab.Yardstick.Probability);

        protected sealed record YardstickReading(string? Source, int? Days, int? Probability);

        /// <summary>The need on this tab as the browser reads its text: the verdict or why there is none, the range, its likelihoods and its working days.</summary>
        protected static NeedFacts TheNeedOn(RefinementViewDto tab)
            => new(
                tab.Need.Verdict?.ToString(),
                tab.Need.UnavailableReason?.ToString(),
                tab.Need.Low,
                tab.Need.High,
                tab.Need.LowPercentile,
                tab.Need.HighPercentile,
                tab.Need.HorizonWorkingDays);

        protected sealed record NeedFacts(
            string? Verdict,
            string? UnavailableReason,
            int? Low,
            int? High,
            int? LowPercentile,
            int? HighPercentile,
            int? HorizonWorkingDays);

        /// <summary>A reader on an instance without sign-in: the name they typed, and the key their browser made up and sends with every vote.</summary>
        protected sealed record PortVoter(string Name, string BrowserKey);

        /// <summary>A browser that has not voted before, so it has a key no other browser has.</summary>
        protected static PortVoter ABrowserOf(string name) => new(name, Guid.NewGuid().ToString("N"));

        /// <summary>
        /// The reader has cast this vote from their browser, with the comment if one is given. The voter is
        /// established as the votes route establishes one, so the tab later recognises the vote as theirs.
        /// </summary>
        protected void HasVoted(PortVoter voter, int teamId, string workItem, SizingAnswer answer, string? comment = null)
            => AssertRecorded(TriesToVote(voter, teamId, workItem, answer, comment), $"{voter.Name}'s {answer} on {workItem}");

        /// <summary>The reader has asked or said this on the Work Item, from their browser, as the comments route records it.</summary>
        protected void HasCommented(PortVoter voter, int teamId, string workItem, string comment)
            => AssertRecorded(TriesToComment(voter, teamId, workItem, comment), $"{voter.Name}'s comment on {workItem}");

        /// <summary>The reader casts this vote, and the outcome is returned as it is, recorded or refused.</summary>
        protected SizingOutcome TriesToVote(PortVoter voter, int teamId, string workItem, SizingAnswer answer, string? comment = null)
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<ISizingLogCommands>()
                .Vote(teamId, WorkItemRouteReference.From(workItem), new SizingVote(answer, SizingChannel.Web, comment), EstablishedVoter(scope, voter));
        }

        /// <summary>The reader sends this comment, and the outcome is returned as it is, recorded or refused.</summary>
        protected SizingOutcome TriesToComment(PortVoter voter, int teamId, string workItem, string comment)
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<ISizingLogCommands>()
                .Comment(teamId, WorkItemRouteReference.From(workItem), new SizingComment(comment, SizingChannel.Web), EstablishedVoter(scope, voter));
        }

        /// <summary>The tab as the reader's browser reads it: the view the controller wraps for the wire, with the reader's own votes marked.</summary>
        protected RefinementViewDto TheTabAsSeenBy(PortVoter reader, int teamId) => TheTabAsSeenBy(reader.BrowserKey, teamId);

        /// <summary>The tab as the browser that keeps this key reads it, with the votes cast from that browser marked as its own.</summary>
        protected RefinementViewDto TheTabAsSeenBy(string browserKey, int teamId)
        {
            using var scope = harness.NewScope();
            var view = scope.ServiceProvider.GetRequiredService<IRefinementViewQuery>().ForStoredTeam(scope.ServiceProvider.GetRequiredService<IUnitReader>(), scope.ServiceProvider.GetRequiredService<IConnectionReader>(), teamId, browserKey)
                ?? throw new InvalidOperationException($"no Team {teamId} is stored to open the tab of");
            return new RefinementViewDto(view);
        }

        /// <summary>The log of the Work Item as the reader's browser reads it, built as the log route builds it.</summary>
        protected SizingLogDto TheLogAsSeenBy(PortVoter reader, int teamId, string workItem)
        {
            using var scope = harness.NewScope();
            var log = scope.ServiceProvider.GetRequiredService<IRefinementViewQuery>().LogOf(teamId, WorkItemRouteReference.From(workItem), reader.BrowserKey)
                ?? throw new InvalidOperationException($"{workItem} has no log on Team {teamId}: no such Team, or it is not in refinement");
            return new SizingLogDto(log);
        }

        private static Voter EstablishedVoter(IServiceScope scope, PortVoter voter)
        {
            var resolution = scope.ServiceProvider.GetRequiredService<VoterIdentityResolver>()
                .ForWriteAsync(voter.Name, voter.BrowserKey, () => Task.FromResult<UserProfile?>(null))
                .GetAwaiter().GetResult();
            return resolution.Voter
                ?? throw new InvalidOperationException($"{voter.Name} could not vote: {resolution.Refusal}");
        }

        private static void AssertRecorded(SizingOutcome outcome, string what)
            => Assert.That(outcome, Is.EqualTo(SizingOutcome.Recorded).Or.EqualTo(SizingOutcome.RecordedAndMadeReady), $"{what} was not recorded");

        /// <summary>One step of a scenario, for a Given that goes through a real service.</summary>
        protected IServiceScope NewScope() => harness.NewScope();

        /// <inheritdoc cref="RefinementPortGivens.GravityRefinesSixWorkItems"/>
        protected int GravityRefinesSixWorkItems(params (string WorkItem, string Tag)[] tags) => Givens.GravityRefinesSixWorkItems(tags);

        /// <inheritdoc cref="RefinementPortGivens.TheTeamFinishedWorkEveryDay"/>
        protected void TheTeamFinishedWorkEveryDay(int teamId, int perDay, int days = ThroughputHistoryDays)
            => Givens.TheTeamFinishedWorkEveryDay(teamId, perDay, days);

        /// <summary>A system admin has declared every day from the first to the last a blackout day for the whole instance.</summary>
        protected void BlackoutDaysFrom(DateOnly first, DateOnly last)
        {
            using var scope = harness.NewScope();
            scope.ServiceProvider.GetRequiredService<IBlackoutPeriodService>()
                .Create(new BlackoutPeriodDto { Start = first, End = last, Description = "Company offsite" })
                .GetAwaiter().GetResult();
        }

        /// <summary>A system admin has blacked out these weekdays every week from the first day on, up to the last when there is one.</summary>
        protected void AWeeklyBlackout(DayOfWeek[] weekdays, DateOnly first, DateOnly? last, string description)
        {
            using var scope = harness.NewScope();
            scope.ServiceProvider.GetRequiredService<IRecurringBlackoutRuleService>()
                .Create(new RecurringBlackoutRuleDto { Weekdays = [.. weekdays], IntervalWeeks = 1, Start = first, End = last, Description = description })
                .GetAwaiter().GetResult();
        }

        /// <summary>What every scenario of this base adds to the harness, read without building or resolving any of it.</summary>
        internal static IServiceCollection WhatItRegisters
        {
            get
            {
                var services = new ServiceCollection();
                var clock = new FakeLighthouseClock(TestToday.FrozenNow);
                Register(services, clock, new ScriptedForecasts(clock));
                return services;
            }
        }

        private static void Register(IServiceCollection services, FakeLighthouseClock clock, ScriptedForecasts forecasts)
        {
            services.AddSingleton<ILighthouseClock>(clock);
            services.AddLeafCapacity();
            services.AddDefaultSizeGuess();
            services.AddForecastFingerprint();
            services.AddScoped(_ => PortDoubles.PremiumLicence());
            services.AddScoped(_ => PortDoubles.SettingsAsSeeded());
            services.AddScoped(_ => PortDoubles.SignInOff());
            services.AddSingleton(PortDoubles.NoRequest());
            services.AddSingleton<Cache<string, object>>();
            services.AddSingleton<IDomainEventDispatcher, DomainEventDispatcher>();

            services.AddScoped<TeamRepository>();

            services.AddScoped<IRepository<Team>>(provider => provider.GetRequiredService<TeamRepository>());
            services.AddScoped<IRepository<Portfolio>>(provider => provider.GetRequiredService<PortfolioRepository>());
            services.AddScoped<IWorkItemRepository, WorkItemRepository>();
            services.AddScoped<IWorkItemStateTransitionRepository, WorkItemStateTransitionRepository>();
            services.AddScoped<FeatureRepository>();
            services.AddScoped<IFeatureRepository>(provider => provider.GetRequiredService<FeatureRepository>());
            services.AddScoped<IFeatureOrdering, FeatureOrdering>();
            services.AddScoped<IFeatureOrderingPolicyProvider, FeatureOrderingPolicyProvider>();
            services.AddScoped<IOptionalFeatureReader, OptionalFeatureReader>();
            services.AddScoped<IOptionalFeatureStore, OptionalFeatureStore>();
            services.AddScoped<ISizingLogRepository, SizingLogRepository>();
            services.AddScoped<IBlackoutPeriodStore, BlackoutPeriodStore>();
            services.AddScoped<IRecurringBlackoutRuleStore, RecurringBlackoutRuleStore>();
            services.AddScoped<IBlackoutPeriodService, BlackoutPeriodService>();
            services.AddScoped<IRecurringBlackoutRuleService, RecurringBlackoutRuleService>();
            services.AddScoped<IRuleEvaluator<WorkItem>, RuleEvaluator<WorkItem>>();
            services.AddScoped<IRuleFieldProvider<WorkItem>, WorkItemFieldProvider>();
            services.AddScoped<ForecastFilterRuleService>();
            services.AddScoped<IForecastFilterRuleService>(provider => provider.GetRequiredService<ForecastFilterRuleService>());
            services.AddScoped<IThroughputFilter>(provider => provider.GetRequiredService<ForecastFilterRuleService>());
            services.AddScoped<ForecastingAnswersToFlowMetrics>();
            services.AddScoped<ITeamForecastWindow>(provider => provider.GetRequiredService<ForecastingAnswersToFlowMetrics>());
            services.AddScoped<IForecastThroughput, ForecastThroughput>();
            services.AddScoped<IHowManyForecaster>(provider => provider.GetRequiredService<ForecastingAnswersToFlowMetrics>());
            services.AddScoped<ITeamMetricsService, TeamMetricsService>();

            services.AddScoped<RefinementList>();
            services.AddScoped<Lighthouse.Backend.Modules.Refinement.Application.IRefinementSettingsStore, Lighthouse.Backend.Modules.Refinement.Adapters.Persistence.RefinementSettingsStore>();
            services.AddScoped<SleYardstickResolver>();
            services.AddScoped<VoterIdentityResolver>();
            services.AddScoped<StageRuleMatcher>();
            services.AddScoped<IRefinementCalendar, RefinementCalendar>();
            services.AddScoped<RefinementNeedCalculator>();
            services.AddScoped<IRefinementViewQuery, RefinementViewQuery>();
            Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions.TryAddScoped(services, _ => (Lighthouse.Backend.Modules.OrganisationSetup.Contracts.IOrganisationStructureQuery)new Lighthouse.Backend.Tests.TestDoubles.StructureNotBuilt());
            services.AddScoped<IUnitReader, UnitReader>();
            services.AddScoped<ISizingLogCommands, SizingLogCommands>();

            RegisterTheShippedEngine(services);
            services.AddScoped<IForecastService>(provider => new ForecastWithScriptedHorizons(ActivatorUtilities.CreateInstance<ForecastService>(provider), forecasts));
            services.AddScoped<Lighthouse.Backend.Modules.Forecasting.Adapters.Persistence.ItemForecastStore>();
            services.AddScoped<Lighthouse.Backend.Modules.Forecasting.Application.IItemForecastStore>(provider => provider.GetRequiredService<Lighthouse.Backend.Modules.Forecasting.Adapters.Persistence.ItemForecastStore>());
        }

        /// <summary>The engine as the product builds it. A horizon no scenario scripted runs it over the Team's finished Work Items.</summary>
        private static void RegisterTheShippedEngine(IServiceCollection services)
        {
            services.AddSingleton(TimeProvider.System);
            services.AddSingleton<IRandomNumberService, RandomNumberService>();
            services.AddSingleton<IDrawStreamFactory, DrawStreamFactory>();
            services.AddSingleton(ForecastSimulationLimits.Default);
            services.AddSingleton<ForecastSimulation>();
            services.AddScoped<PortfolioRepository>();
            services.AddScoped<IPortfolioRepository>(provider => provider.GetRequiredService<PortfolioRepository>());
            services.AddScoped<IDependencyHonourPolicy, DependencyHonourPolicy>();
            services.AddScoped<IDependencyDecision, DependencyDecision>();
            services.AddScoped<IWhatTheForecastWaitsFor, WhatTheForecastWaitsFor>();
        }

        /// <summary>
        /// The forecasts a scenario chose, by the number of working days they cover. A simulation of one hundred runs
        /// is built so that reading it at (100 - p) gives exactly the count chosen for likelihood p.
        /// </summary>
        private sealed class ScriptedForecasts(ILighthouseClock clock)
        {
            private const int Runs = 100;

            private readonly Dictionary<int, List<(int Percentile, int Count)>> byHorizon = [];

            public void Script(int workingDays, (int Percentile, int Count)[] likelihoods)
                => byHorizon[workingDays] = [.. likelihoods.OrderBy(likelihood => likelihood.Percentile)];

            public HowManyForecast? ForecastFor(int days)
            {
                if (!byHorizon.TryGetValue(days, out var likelihoods))
                {
                    return null;
                }

                var runs = new Dictionary<int, int>();
                for (var position = 1; position <= Runs; position++)
                {
                    var count = CountAt(likelihoods, Runs - position);
                    runs[count] = runs.GetValueOrDefault(count) + 1;
                }

                return new HowManyForecast(runs, days, clock.Now.UtcDateTime);
            }

            private static int CountAt(List<(int Percentile, int Count)> likelihoods, int percentile)
                => likelihoods.Where(likelihood => likelihood.Percentile >= percentile).Select(likelihood => likelihood.Count).DefaultIfEmpty(likelihoods[^1].Count).First();
        }

        /// <summary>The shipped forecast engine, except that a horizon the scenario scripted gets the scripted forecast.</summary>
        private sealed class ForecastWithScriptedHorizons(ForecastService shipped, ScriptedForecasts script) : IForecastService
        {
            public Task<ForecastRunOutcome> UpdateForecastsForPortfolio(Portfolio portfolio, DateOnly instanceDay, CancellationToken cancellationToken = default)
                => shipped.UpdateForecastsForPortfolio(portfolio, instanceDay, cancellationToken);

            public HowManyForecast HowMany(Throughput throughput, int days)
                => script.ForecastFor(days) ?? shipped.HowMany(throughput, days);

            public HowManyForecast PredictWorkItemCreation(Team team, string[] workItemTypes, DateTime startDate, DateTime endDate, int daysToForecast)
                => shipped.PredictWorkItemCreation(team, workItemTypes, startDate, endDate, daysToForecast);

            public Task<WhenForecast> When(Team team, int remainingItems, ThroughputFilterMode mode = ThroughputFilterMode.RespectTeamSetting)
                => shipped.When(team, remainingItems, mode);
        }
    }
}
