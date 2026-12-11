using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.DemoData;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Refinement;
using Lighthouse.Backend.Modules.Refinement;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.Forecasting.Adapters.Startup;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Domain;
using Lighthouse.Backend.Platform.DemoData;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.OneStructure
{
    /// <summary>
    /// A Team's forecasting inputs belong to Forecasting and a Portfolio's default size and whether it is guessed to Work
    /// Items, one record each per unit. The columns of the Team and the Portfolio are kept for the previous release. Every
    /// scenario writes the record and the columns apart on purpose, so an answer that follows the column is told from one
    /// that follows the record. The scenarios call the controllers as the product builds them over the real services, with
    /// no web host.
    /// </summary>
    [TestFixture]
    public class SettingsAreReadFromTheirOwnerTest
    {
        private const int Payments = 1;

        private const int Platform = 2;

        private const int Roadmap = 2;

        private const string OnlyBugs = """{"version":1,"mode":"and","conditions":[{"fieldKey":"workitem.type","operator":"equals","value":"Bug"}]}""";

        private static readonly DateOnly Today = new(2026, 11, 28);

        private static readonly DateTime RecordedStart = new(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc);

        private static readonly DateTime RecordedEnd = new(2026, 10, 15, 0, 0, 0, DateTimeKind.Utc);

        private static readonly LeafCapacityValues WhatPaymentsRecordHolds = new(3, true, 30, RecordedStart, RecordedEnd, OnlyBugs);

        private static readonly LeafCapacityValues WhatPlatformRecordHolds = new(1, false, 45, null, null, null);

        private static readonly int[] PlatformWindowsSampled = [14, 30, 45, 60, 90];

        private ServicePortHarness harness = null!;

        [SetUp]
        public void GiveTheScenarioItsOwnDatabase() => harness = NewInstallation();

        [TearDown]
        public void RemoveTheScenariosDatabase() => harness.Dispose();

        [Test]
        public async Task The_Team_overview_and_the_Team_list_show_the_forecasting_inputs_the_Teams_record_holds()
        {
            await GivenAnUpgradedInstallationWhereTheRecordOfTeamPaymentsDiffersFromItsColumns();

            var list = await TheTeamAsTheListShowsIt(Payments);
            var overview = await TheTeamAsItsOverviewShowsIt(Payments);

            ThenTheTeamShowsThePaymentsRecord("list", list);
            ThenTheTeamShowsThePaymentsRecord("overview", overview);
        }

        [Test]
        public async Task The_Team_settings_show_the_forecasting_inputs_the_Teams_record_holds()
        {
            await GivenAnUpgradedInstallationWhereTheRecordOfTeamPaymentsDiffersFromItsColumns();

            var settings = await TheSettingsOfTeam(Payments);

            Assert.That(settings, Is.EqualTo(
                    $"Feature WIP {WhatPaymentsRecordHolds.FeatureWip}, fixed dates True, from {Day(RecordedStart)} to {Day(RecordedEnd)}, filter on Bug"),
                $"The settings of Team Payments read {settings}. The settings screen and the clients read a Team's Feature WIP, throughput window and forecast filter from the Team's record in Forecasting, not from the columns kept for the previous release.");
        }

        [Test]
        public async Task The_Team_flags_a_blackout_in_the_window_of_the_Teams_record_and_not_in_the_window_of_its_columns()
        {
            await GivenAnUpgradedInstallationWhereTheRecordOfTeamPaymentsDiffersFromItsColumns();
            await GivenABlackoutOn(new DateOnly(2026, 9, 10), new DateOnly(2026, 9, 12));

            var list = await TheTeamAsTheListShowsIt(Payments);
            var overview = await TheTeamAsItsOverviewShowsIt(Payments);

            using var scope = Assert.EnterMultipleScope();
            Assert.That(list.BlackoutOverlap, Is.True,
                "The Team list shows no blackout overlap for Team Payments, whose recorded window runs from September 1 to October 15 and holds a blackout on September 10 to 12. Overlap is judged on the window the Team's record holds.");
            Assert.That(overview.BlackoutOverlap, Is.True,
                "The Team overview shows no blackout overlap for Team Payments, whose recorded window holds a blackout. Overlap is judged on the window the Team's record holds.");
        }

        [Test]
        public async Task The_reality_check_applies_the_forecast_filter_the_Teams_record_holds()
        {
            await GivenAnUpgradedInstallationWhereTheRecordOfTeamPaymentsDiffersFromItsColumns();

            var check = await TheRealityCheckOfTeam(Payments);

            Assert.That(check.FilterApplied, Is.True,
                $"The reality check of Team Payments reports its filter as {check.FilterApplied}, though the Team's record filters Bugs in and its column holds no filter. The check filters the throughput by the rules the Team's record holds.");
        }

        [Test]
        public async Task The_reality_check_samples_the_throughput_window_the_Teams_record_holds()
        {
            await GivenAnUpgradedInstallationWhereTheRecordOfTeamPlatformLooksBack(45);

            var check = await TheRealityCheckOfTeam(Platform);

            Assert.That(check.SampledWindowDays, Is.EqualTo(PlatformWindowsSampled),
                $"The reality check of Team Platform samples the windows [{string.Join(", ", check.SampledWindowDays)}] days. The Team's own window is always among those checked, and it is the 45 days the Team's record holds, not the 30 its column holds.");
        }

        [Test]
        public async Task The_refinement_yardstick_falls_back_to_the_cycle_time_over_the_throughput_window_the_Teams_record_holds()
        {
            using var lookingBack5Days = NewInstallation();
            await GivenTeamPaymentsRefinesAndHoldsItsWorkItems(lookingBack5Days, columnDays: 5);
            var expected = await TheYardstickOfTeamPayments(lookingBack5Days);
            await GivenTeamPaymentsRefinesAndHoldsItsWorkItems(harness, columnDays: null);
            var lookingBack30Days = await TheYardstickOfTeamPayments(harness);

            await TheRecordOfTeamIsSetTo(Payments, new LeafCapacityValues(1, false, 5, null, null, null));
            var shown = await TheYardstickOfTeamPayments(harness);

            using var scope = Assert.EnterMultipleScope();
            Assert.That(lookingBack30Days, Is.Not.EqualTo(expected),
                $"Team Payments' yardstick reads {lookingBack30Days} over 30 days and the same over 5 days, so this scenario cannot tell which window it read. Pick a window whose cycle time differs.");
            Assert.That(shown, Is.EqualTo(expected),
                $"After the Team's record was changed to look back 5 days, its refinement yardstick reads {shown}, expected {expected}, as a Team that looked back 5 days before the upgrade. The cycle time fallback is read over the window the Team's record holds, not the one its column holds.");
        }

        [Test]
        public async Task The_Portfolio_overview_and_the_Portfolio_list_show_the_feature_size_target_the_Portfolios_default_size_holds()
        {
            await GivenAnUpgradedInstallationWhereTheDefaultSizeOfRoadmapDiffersFromItsColumns(WhatRoadmapGuessHolds);

            var list = await ThePortfolioAsTheListShowsIt(Roadmap);
            var overview = await ThePortfolioAsItsOverviewShowsIt(Roadmap);

            using var scope = Assert.EnterMultipleScope();
            Assert.That(list, Is.EqualTo("target 60% over 50 days"),
                $"The Portfolio list shows Roadmap's feature size target as {list}. The target is read from the Portfolio's default size in Work Items, which sizes by the 60th percentile of 50 days, not from the columns kept for the previous release.");
            Assert.That(overview, Is.EqualTo("target 60% over 50 days"),
                $"The Portfolio overview shows Roadmap's feature size target as {overview}. The target is read from the Portfolio's default size in Work Items, which sizes by the 60th percentile of 50 days, not from the columns kept for the previous release.");
        }

        [Test]
        public async Task A_Feature_without_children_is_sized_by_the_default_size_when_the_Portfolios_record_says_the_size_is_guessed_and_its_column_says_it_is_not()
        {
            await GivenAnUpgradedInstallationWhereTheDefaultSizeOfRoadmapDiffersFromItsColumns(WhatRoadmapGuessHolds);
            await GivenTheRecordOfRoadmapSaysTheSizeIsGuessed();

            var sized = await TheFeaturesOfRoadmapSizedByTheDefaultAfterARefresh();

            using var scope = Assert.EnterMultipleScope();
            Assert.That(sized, Is.Not.Empty,
                "No Feature of Roadmap was sized by the default size, though the Portfolio's record says the size of a Feature is guessed. Whether the size is guessed is read from the Portfolio's default size, not from the column kept for the previous release.");
            Assert.That(sized, Is.All.EqualTo(7),
                $"Roadmap's Features without children are sized [{string.Join(", ", sized)}] Work Items, expected 7 each, the default size the record holds.");
        }

        [Test]
        public async Task The_Portfolio_settings_show_whether_the_Portfolio_guesses_the_size_of_a_Feature_as_its_default_size_holds_it()
        {
            await GivenAnUpgradedInstallationWhereTheDefaultSizeOfRoadmapDiffersFromItsColumns(WhatRoadmapGuessHolds);
            await GivenTheRecordOfRoadmapSaysTheSizeIsGuessed();

            var settings = await TheSettingsOfPortfolio(Roadmap);

            using var scope = Assert.EnterMultipleScope();
            Assert.That(settings, Is.EqualTo("guessed True, 7 Work Items per Feature, percentile on at 60 over 50 days, real child count overridden in [In Progress]"),
                $"The settings of Roadmap read {settings}. The settings screen and the clients read a Portfolio's default size, and whether it guesses the size of a Feature, from the Portfolio's default size in Work Items, not from the columns kept for the previous release.");
        }

        [Test]
        public async Task Demo_data_gives_every_Team_and_every_Portfolio_the_record_that_holds_the_values_of_its_columns()
        {
            var loaded = await WhenTheFirstFreeDemoScenarioIsLoaded();

            var held = await TheRecordsOfTheDemoUnits();

            using var scope = Assert.EnterMultipleScope();
            Assert.That(loaded, Is.EqualTo("loaded"), $"The demo scenario did not load: {loaded}.");
            Assert.That(held.TeamsWithoutARecord, Is.Empty,
                $"The demo Teams [{string.Join(", ", held.TeamsWithoutARecord)}] hold no forecasting inputs of their own. Demo data stores each Team with its record, in the save that stores the Team.");
            Assert.That(held.PortfoliosWithoutARecord, Is.Empty,
                $"The demo Portfolios [{string.Join(", ", held.PortfoliosWithoutARecord)}] hold no default size of their own. Demo data stores each Portfolio with its default size, in the save that stores the Portfolio.");
            Assert.That(held.RecordsThatDifferFromTheirColumns, Is.Empty,
                $"These demo records differ from the columns of their unit: [{string.Join("; ", held.RecordsThatDifferFromTheirColumns)}]. Demo data gives each record the values of the unit's columns.");
            Assert.That(held.TeamCount + held.PortfolioCount, Is.GreaterThan(0),
                "The demo scenario stored no Team and no Portfolio, so it cannot tell whether each has its record.");
        }

        // --- Given ---

        private static readonly DefaultSizeGuessValues WhatRoadmapGuessHolds = new(7, true, 50, 60, ["In Progress"]);

        private async Task GivenAnUpgradedInstallationWhereTheRecordOfTeamPaymentsDiffersFromItsColumns()
        {
            await GivenAnUpgradedInstallation();
            await TheRecordOfTeamIsSetTo(Payments, WhatPaymentsRecordHolds);
        }

        private async Task GivenAnUpgradedInstallationWhereTheRecordOfTeamPlatformLooksBack(int days)
        {
            await GivenAnUpgradedInstallation();
            await TheRecordOfTeamIsSetTo(Platform, WhatPlatformRecordHolds with { ThroughputHistoryDays = days });
        }

        private async Task GivenAnUpgradedInstallationWhereTheDefaultSizeOfRoadmapDiffersFromItsColumns(DefaultSizeGuessValues size)
        {
            await GivenAnUpgradedInstallation();
            using var scope = harness.NewScope();
            var guesses = scope.ServiceProvider.GetRequiredService<IDefaultSizeGuessStore>();
            await guesses.Stage(UnitId.ForPortfolio(Roadmap), size, CancellationToken.None);
            await scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().SaveChangesAsync();
        }

        private async Task GivenAnUpgradedInstallation()
        {
            using var scope = harness.NewScope();
            UpgradeFixture.WriteTheInstallation(scope.ServiceProvider, Today);
            foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
            {
                await seeder.Seed();
            }
        }

        private async Task TheRecordOfTeamIsSetTo(int team, LeafCapacityValues capacity)
        {
            using var scope = harness.NewScope();
            await scope.ServiceProvider.GetRequiredService<ILeafCapacityStore>().Stage(UnitId.ForTeam(team), capacity, CancellationToken.None);
            await scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().SaveChangesAsync();
        }

        private static async Task GivenTeamPaymentsRefinesAndHoldsItsWorkItems(ServicePortHarness installation, int? columnDays)
        {
            using (var scope = installation.NewScope())
            {
                UpgradeFixture.WriteTheInstallation(scope.ServiceProvider, Today);
                var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                var payments = context.Teams.Single(team => team.Id == Payments);
                payments.RefinementSettings = new RefinementSettings { States = [new RefinementStateSetting { State = "To Do" }] };
                if (columnDays is { } days)
                {
                    payments.ThroughputHistory = days;
                }

                context.SaveChanges();
                foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
                {
                    await seeder.Seed();
                }
            }

            using var fetching = installation.NewScope();
            var team = fetching.ServiceProvider.GetRequiredService<IRepository<Team>>().GetById(Payments)!;
            await fetching.ServiceProvider.GetRequiredService<ITeamDataService>().UpdateTeamData(team.OnItsConnection());
        }

        private async Task<IReadOnlyList<int>> TheFeaturesOfRoadmapSizedByTheDefaultAfterARefresh()
        {
            using (var scope = harness.NewScope())
            {
                var team = scope.ServiceProvider.GetRequiredService<IRepository<Team>>().GetById(Platform)!;
                await scope.ServiceProvider.GetRequiredService<ITeamDataService>().UpdateTeamData(team.OnItsConnection());
            }

            using (var fetching = harness.NewScope())
            {
                var portfolios = fetching.ServiceProvider.GetRequiredService<IRepository<Portfolio>>();
                await fetching.ServiceProvider.GetRequiredService<IWorkItemService>().UpdateFeaturesForPortfolio(portfolios.GetById(Roadmap)!.OnItsConnection());
                await portfolios.Save();
            }

            using var reading = harness.NewScope();
            return [.. reading.ServiceProvider.GetRequiredService<IFeatureRepository>().EveryFeatureOfPortfolio(Roadmap)
                .Where(feature => feature.IsUsingDefaultFeatureSize)
                .Select(feature => feature.FeatureWork.Sum(work => work.TotalWorkItems))];
        }

        private static async Task<string> TheYardstickOfTeamPayments(ServicePortHarness installation)
        {
            using var scope = installation.NewScope();
            return await Attempt(() =>
            {
                var view = Body(Controller<RefinementController>(scope).GetRefinement(Payments, null));
                return Task.FromResult($"{view.Yardstick.Source}, {view.Yardstick.Days} days at {view.Yardstick.Probability}%");
            });
        }

        private async Task GivenABlackoutOn(DateOnly start, DateOnly end)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            context.Set<BlackoutPeriod>().Add(new BlackoutPeriod(start, end, "Company holiday"));
            await context.SaveChangesAsync();
        }

        /// <summary>The record of Roadmap is told the size of a Feature is guessed; the Portfolio's own column keeps saying it is not.</summary>
        private async Task GivenTheRecordOfRoadmapSaysTheSizeIsGuessed()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            if (context.Model.FindEntityType(typeof(DefaultSizeGuess))!.FindProperty("InfersDefaultFeatureSize") is null)
            {
                Assert.Fail("The default size of a Portfolio cannot hold whether the size of a Feature is guessed. It is a setting of the default size and is kept with the rest of it, so the record must hold it for the Portfolio to read it from there.");
            }

            context.Portfolios.Single(candidate => candidate.Id == Roadmap).InfersDefaultFeatureSize = false;
            var guess = await context.Set<DefaultSizeGuess>().SingleAsync(candidate => candidate.PortfolioId == Roadmap);
            context.Entry(guess).Property("InfersDefaultFeatureSize").CurrentValue = true;
            await context.SaveChangesAsync();
        }

        private async Task<string> WhenTheFirstFreeDemoScenarioIsLoaded()
        {
            using var scope = harness.NewScope();
            var demo = scope.ServiceProvider.GetRequiredService<IDemoDataService>();
            await demo.LoadScenarios(demo.GetAllScenarios().First(scenario => !scenario.IsPremium));
            return "loaded";
        }

        // --- Reading ---

        private sealed record TeamShown(string Inputs, bool BlackoutOverlap);

        private async Task<TeamShown> TheTeamAsTheListShowsIt(int team)
        {
            using var scope = harness.NewScope();
            return await Shown(async () =>
            {
                var teams = await Controller<TeamsController>(scope).GetTeams();
                return teams.Single(candidate => candidate.Id == team);
            });
        }

        private async Task<TeamShown> TheTeamAsItsOverviewShowsIt(int team)
        {
            using var scope = harness.NewScope();
            return await Shown(async () => Body(await Controller<TeamController>(scope).GetTeam(team)));
        }

        private static async Task<TeamShown> Shown(Func<Task<TeamDto>> read)
        {
                var dto = await read();
                return new TeamShown(
                    $"Feature WIP {dto.FeatureWip}, fixed dates {dto.UseFixedDatesForThroughput}, from {Day(dto.ThroughputStartDate)} to {Day(dto.ThroughputEndDate)}, filter {(dto.HasForecastFilter ? "on" : "off")}",
                    dto.HasThroughputBlackoutOverlap);
                    }

        private async Task<string> TheSettingsOfTeam(int team)
        {
            using var scope = harness.NewScope();
            return await Attempt(async () =>
            {
                var settings = Body(await Controller<TeamController>(scope).GetTeamSettings(team));
                var filter = settings.ForecastFilterRuleSetJson;
                return $"Feature WIP {settings.FeatureWIP}, fixed dates {settings.UseFixedDatesForThroughput}, from {Day(settings.ThroughputHistoryStartDate)} to {Day(settings.ThroughputHistoryEndDate)}, filter {(filter is null ? "none" : filter.Contains("Bug", StringComparison.Ordinal) ? "on Bug" : "on something else")}";
            });
        }

        private async Task<RealityCheckResultDto> TheRealityCheckOfTeam(int team)
        {
            using var scope = harness.NewScope();
            var answer = Controller<ForecastRealityCheckController>(scope).RunRealityCheck(team, new RealityCheckInputDto());
            return await Task.FromResult(Body(answer));
        }

        private async Task<string> ThePortfolioAsTheListShowsIt(int portfolio)
        {
            using var scope = harness.NewScope();
            return await Attempt(async () =>
            {
                var portfolios = await Controller<PortfoliosController>(scope).GetPortfolios();
                return Target(portfolios.Single(candidate => candidate.Id == portfolio));
            });
        }

        private async Task<string> ThePortfolioAsItsOverviewShowsIt(int portfolio)
        {
            using var scope = harness.NewScope();
            return await Attempt(async () => Target(Body(await Controller<PortfolioController>(scope).Get(portfolio))));
        }

        private async Task<string> TheSettingsOfPortfolio(int portfolio)
        {
            using var scope = harness.NewScope();
            return await Attempt(async () =>
            {
                var settings = Body(await Controller<PortfolioController>(scope).GetPortfolioSettings(portfolio));
                return $"guessed {settings.InfersDefaultFeatureSize}, {settings.DefaultAmountOfWorkItemsPerFeature} Work Items per Feature, percentile {(settings.UsePercentileToCalculateDefaultAmountOfWorkItems ? "on" : "off")} at {settings.DefaultWorkItemPercentile} over {settings.PercentileHistoryInDays} days, real child count overridden in [{string.Join(", ", settings.OverrideRealChildCountStates)}]";
            });
        }

        private sealed record DemoUnitsHeld(int TeamCount, int PortfolioCount, List<string> TeamsWithoutARecord, List<string> PortfoliosWithoutARecord, List<string> RecordsThatDifferFromTheirColumns);

        private async Task<DemoUnitsHeld> TheRecordsOfTheDemoUnits()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var teams = context.Teams.AsNoTracking().ToList();
            var portfolios = context.Portfolios.AsNoTracking().ToList();
            var capacities = (await scope.ServiceProvider.GetRequiredService<ILeafCapacityStore>().All(CancellationToken.None)).ToDictionary(capacity => capacity.Team.Number);
            var guesses = context.Set<DefaultSizeGuess>().AsNoTracking().ToDictionary(guess => guess.PortfolioId);
            var differing = new List<string>();

            foreach (var team in teams.Where(candidate => capacities.ContainsKey(candidate.Id)))
            {
                var capacity = capacities[team.Id];
                var columns = $"{team.FeatureWIP}/{team.UseFixedDatesForThroughput}/{team.ThroughputHistory}/{Day(team.ThroughputHistoryStartDate)}/{Day(team.ThroughputHistoryEndDate)}/{team.ForecastFilterRuleSetJson}";
                var record = $"{capacity.FeatureWip}/{capacity.UseFixedDatesForThroughput}/{capacity.ThroughputHistoryDays}/{Day(capacity.ThroughputHistoryStartDate)}/{Day(capacity.ThroughputHistoryEndDate)}/{capacity.ForecastFilterRuleSetJson}";
                if (columns != record)
                {
                    differing.Add($"Team {team.Name}: record {record}, columns {columns}");
                }
            }

            foreach (var portfolio in portfolios.Where(candidate => guesses.ContainsKey(candidate.Id)))
            {
                var guess = guesses[portfolio.Id].Settings();
                var columns = $"{portfolio.DefaultAmountOfWorkItemsPerFeature}/{portfolio.UsePercentileToCalculateDefaultAmountOfWorkItems}/{portfolio.PercentileHistoryInDays}/{portfolio.DefaultWorkItemPercentile}/{string.Join(",", portfolio.OverrideRealChildCountStates)}";
                var record = $"{guess.DefaultAmountOfWorkItemsPerFeature}/{guess.UsePercentileToCalculateDefaultAmountOfWorkItems}/{guess.PercentileHistoryInDays}/{guess.DefaultWorkItemPercentile}/{string.Join(",", guess.OverrideRealChildCountStates)}";
                if (columns != record)
                {
                    differing.Add($"Portfolio {portfolio.Name}: record {record}, columns {columns}");
                }
            }

            return new DemoUnitsHeld(
                teams.Count,
                portfolios.Count,
                [.. teams.Where(team => !capacities.ContainsKey(team.Id)).Select(team => team.Name)],
                [.. portfolios.Where(portfolio => !guesses.ContainsKey(portfolio.Id)).Select(portfolio => portfolio.Name)],
                differing);
        }

        // --- Then ---

        private static void ThenTheTeamShowsThePaymentsRecord(string where, TeamShown shown)
            => Assert.That(shown.Inputs, Is.EqualTo(
                    $"Feature WIP {WhatPaymentsRecordHolds.FeatureWip}, fixed dates True, from {Day(RecordedStart)} to {Day(RecordedEnd)}, filter on"),
                $"The Team {where} shows Team Payments with {shown.Inputs}. A Team's Feature WIP, throughput window and whether it filters its forecast are read from the Team's record in Forecasting, not from the columns kept for the previous release.");

        // --- Building ---

        private static string Target(PortfolioDto portfolio)
            => portfolio.FeatureSizeTargetProbability == 0 && portfolio.FeatureSizeTargetRange == 0
                ? "no target"
                : $"target {portfolio.FeatureSizeTargetProbability}% over {portfolio.FeatureSizeTargetRange} days";

        private static T Controller<T>(IServiceScope scope) where T : ControllerBase
            => ActivatorUtilities.CreateInstance<T>(scope.ServiceProvider);

        private static T Body<T>(ActionResult<T> answer)
            => answer.Value ?? (T)((ObjectResult)answer.Result!).Value!;

        private static string Day(DateTime? day) => day is { } value ? DateOnly.FromDateTime(value).ToString("yyyy-MM-dd") : "none";

        private static Task<string> Attempt(Func<Task<string>> step) => step();

        private static ServicePortHarness NewInstallation()
        {
            var queue = new QueueThatRunsAtOnce();
            var installation = new ServicePortHarness(services =>
            {
                UnitServicesAsTheProductBuildsThem.Register(services, [], queue, new UnitEventsSeen(), new ForecastsAskedFor());
                services.AddLeafCapacity();
                services.AddDefaultSizeGuess();
                services.AddForecastFingerprint();
                UpgradeFixture.RegisterTheForecastingInstallation(services, Today);
                services.AddLogging();
                services.AddRefinement();
                services.AddHttpContextAccessor();
                services.TryAddScoped(_ => Mock.Of<Lighthouse.Backend.Platform.Host.IPlatformService>());
                services.TryAddScoped<Lighthouse.Backend.API.Helpers.OwnerSettingRefusals>();
                services.TryAddScoped(_ => Mock.Of<IRbacAdministrationService>());
                services.TryAddScoped<IForecastRealityCheckService, ForecastRealityCheckService>();
            });
            queue.RunIn(installation.NewScope);
            return installation;
        }
    }
}
