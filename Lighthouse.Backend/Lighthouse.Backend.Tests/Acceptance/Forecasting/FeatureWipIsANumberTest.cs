using Lighthouse.Backend.Cache;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.AppSettings;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.Forecasting.Adapters.Startup;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.Forecasting
{
    /// <summary>
    /// A Team's Feature WIP is one whole number of at least 1. Forecasting's capacity refuses a Feature WIP below 1
    /// before anything is staged, so neither the Team nor its forecasting inputs change and no Team is created; a
    /// Feature WIP of 1 or more is kept as given. A refresh of the Team's metrics no longer changes it, whatever the
    /// Team's old auto-adjust setting says. The scenarios drive Forecasting's capacity and the Team metrics service
    /// directly, over a database of their own, with no web host.
    /// </summary>
    [TestFixture]
    public class FeatureWipIsANumberTest
    {
        private const int TwoFeaturesAtOnce = 2;

        private ServicePortHarness harness = null!;

        private int payments;

        [SetUp]
        public void GiveTheScenarioItsOwnDatabase() => harness = new ServicePortHarness(RegisterWhatTheScenariosDrive);

        [TearDown]
        public void RemoveTheScenariosDatabase() => harness.Dispose();

        [TestCase(0)]
        [TestCase(-1)]
        public async Task A_save_asking_for_a_Feature_WIP_below_1_is_refused_and_changes_nothing(int asked)
        {
            await GivenTeamPaymentsTakesOnFeaturesAtOnce(TwoFeaturesAtOnce);

            var outcome = await WhenTeamPaymentsIsSavedWithAFeatureWipOf(asked);

            ThenTheStagingWasRefusedForItsFeatureWip(outcome, asked);
            await ThenTeamPaymentsTakesOnFeaturesAtOnce(TwoFeaturesAtOnce);
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(int.MaxValue)]
        public async Task A_save_asking_for_a_Feature_WIP_of_at_least_1_keeps_it(int asked)
        {
            await GivenTeamPaymentsTakesOnFeaturesAtOnce(TwoFeaturesAtOnce);

            var outcome = await WhenTeamPaymentsIsSavedWithAFeatureWipOf(asked);

            ThenTheStagingWasAccepted(outcome, asked);
            await ThenTeamPaymentsForecastsWithAFeatureWipOf(asked);
        }

        [Test]
        public async Task Creating_a_Team_with_a_Feature_WIP_of_0_is_refused_and_creates_no_Team()
        {
            await GivenTeamPaymentsTakesOnFeaturesAtOnce(TwoFeaturesAtOnce);

            var outcome = await WhenTeamOnboardingIsCreatedWithAFeatureWipOf(0);

            ThenTheStagingWasRefusedForItsFeatureWip(outcome, 0);
            await ThenTheOnlyTeamsAre("Payments");
        }

        [TestCase(1, true, 3)]
        [TestCase(2, true, 0)]
        [TestCase(2, false, 3)]
        public async Task A_refresh_keeps_the_Feature_WIP_whatever_the_old_auto_adjust_setting_and_the_Features_in_progress(int featureWip, bool adjustedItself, int featuresInProgress)
        {
            await GivenTeamPaymentsTakesOnFeaturesAtOnce(featureWip);
            await GivenThePreviousReleaseSetTeamPaymentsToAdjustItsFeatureWip(adjustedItself);
            await GivenTeamPaymentsWorksOnFeatures(featuresInProgress);

            await WhenTheMetricsOfTeamPaymentsAreRefreshed();

            await ThenTeamPaymentsTakesOnFeaturesAtOnce(featureWip);
        }

        [TestCase(-1, 1)]
        [TestCase(0, 1)]
        [TestCase(1, 1)]
        [TestCase(3, 3)]
        public async Task A_Team_whose_own_column_holds_a_Feature_WIP_below_1_forecasts_with_1_after_the_next_start(int storedInTheColumn, int expected)
        {
            await GivenThePreviousReleaseStoredTeamPaymentsWithAFeatureWipOf(storedInTheColumn);

            await WhenThisReleaseStarts();

            await ThenTeamPaymentsForecastsWithAFeatureWipOf(expected);
        }

        [Test]
        public async Task A_Feature_WIP_of_0_written_by_a_rolled_back_release_reads_1_after_the_next_start()
        {
            await GivenTeamPaymentsTakesOnFeaturesAtOnce(TwoFeaturesAtOnce);
            await GivenARolledBackReleaseWroteTeamPaymentsFeatureWipAs(0);

            await WhenThisReleaseStarts();

            await ThenTeamPaymentsForecastsWithAFeatureWipOf(1);
        }

        // --- Given ---

        private async Task GivenTeamPaymentsTakesOnFeaturesAtOnce(int featureWip)
        {
            using var scope = harness.NewScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = new WorkTrackingSystemFactory(NullLogger<WorkTrackingSystemFactory>.Instance)
                .CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.Jira);
            dbContext.WorkTrackingSystemConnections.Add(connection);
            await dbContext.SaveChangesAsync();

            var team = ATeamOnJira("Payments", connection.Id, featureWip);
            dbContext.Teams.Add(team);
            await dbContext.SaveChangesAsync();
            payments = team.Id;

            await scope.ServiceProvider.GetRequiredService<ILeafCapacityStore>().Stage(UnitId.ForTeam(payments), ACapacityWith(featureWip), CancellationToken.None);
            await dbContext.SaveChangesAsync();
        }

        /// <summary>Written as the previous release stored the setting, in the Team's own column.</summary>
        private async Task GivenThePreviousReleaseSetTeamPaymentsToAdjustItsFeatureWip(bool adjustsItself)
        {
            using var scope = harness.NewScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            await dbContext.Database.ExecuteSqlAsync($"""UPDATE "Units" SET "AutomaticallyAdjustFeatureWIP" = {adjustsItself} WHERE "LevelId" = 1 AND "Id" = {payments}""");
        }

        /// <summary>A Team the previous release stored with no forecasting inputs of its own, which the next start copies from its columns.</summary>
        private async Task GivenThePreviousReleaseStoredTeamPaymentsWithAFeatureWipOf(int featureWip)
        {
            using var scope = harness.NewScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = new WorkTrackingSystemFactory(NullLogger<WorkTrackingSystemFactory>.Instance)
                .CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.Jira);
            dbContext.WorkTrackingSystemConnections.Add(connection);
            await dbContext.SaveChangesAsync();

            var team = ATeamOnJira("Payments", connection.Id, 1);
            dbContext.Teams.Add(team);
            await dbContext.SaveChangesAsync();
            payments = team.Id;
            await dbContext.Database.ExecuteSqlAsync($"""UPDATE "Units" SET "FeatureWIP" = {featureWip} WHERE "LevelId" = 1 AND "Id" = {payments}""");
        }

        /// <summary>A rolled-back release writes only the Team's own column.</summary>
        private async Task GivenARolledBackReleaseWroteTeamPaymentsFeatureWipAs(int featureWip)
        {
            using var scope = harness.NewScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            await dbContext.Database.ExecuteSqlAsync($"""UPDATE "Units" SET "FeatureWIP" = {featureWip} WHERE "LevelId" = 1 AND "Id" = {payments}""");
        }

        private async Task GivenTeamPaymentsWorksOnFeatures(int count)
        {
            var features = Enumerable.Range(1, count).Select(number => $"PAY-{number}").ToArray();
            using var scope = harness.NewScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var started = TestToday.FrozenNow.UtcDateTime.AddDays(-5);
            var itemNumber = 0;
            foreach (var feature in features)
            {
                itemNumber++;
                dbContext.WorkItems.Add(new WorkItem
                {
                    ReferenceId = $"PAY-10{itemNumber}",
                    Name = $"Story {itemNumber} of {feature}",
                    Order = $"{itemNumber}",
                    Type = "User Story",
                    State = "In Progress",
                    StateCategory = StateCategories.Doing,
                    ParentReferenceId = feature,
                    CreatedDate = started,
                    StartedDate = started,
                    TeamId = payments,
                });
            }

            await dbContext.SaveChangesAsync();
        }

        // --- When ---

        /// <summary>As the Team controller stages a save, with the request's unit of work committed afterwards.</summary>
        private async Task<CapacityStaging> WhenTeamPaymentsIsSavedWithAFeatureWipOf(int featureWip)
        {
            using var scope = harness.NewScope();
            var outcome = await scope.ServiceProvider.GetRequiredService<ILeafCapacityStore>().Stage(UnitId.ForTeam(payments), ACapacityWith(featureWip), CancellationToken.None);
            await scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().SaveChangesAsync();
            return outcome;
        }

        /// <summary>As the Teams controller stages a create on the new Team, with the request's unit of work committed afterwards.</summary>
        private async Task<CapacityStaging> WhenTeamOnboardingIsCreatedWithAFeatureWipOf(int featureWip)
        {
            using var scope = harness.NewScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = await dbContext.WorkTrackingSystemConnections.FirstAsync();
            var team = ATeamOnJira("Onboarding", connection.Id, featureWip);
            var outcome = await scope.ServiceProvider.GetRequiredService<ILeafCapacityStore>().StageForNewTeam(team, ACapacityWith(featureWip), CancellationToken.None);
            await dbContext.SaveChangesAsync();
            return outcome;
        }

        private async Task WhenThisReleaseStarts()
        {
            using var scope = harness.NewScope();
            await new LeafCapacitySeeder(scope.ServiceProvider.GetRequiredService<LighthouseAppContext>()).Seed();
        }

        private async Task WhenTheMetricsOfTeamPaymentsAreRefreshed()
        {
            using var scope = harness.NewScope();
            var team = await scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Teams.SingleAsync(candidate => candidate.Id == payments);
            await scope.ServiceProvider.GetRequiredService<ITeamMetricsService>().UpdateTeamMetrics(team);
        }

        // --- Then ---

        private static void ThenTheStagingWasRefusedForItsFeatureWip(CapacityStaging outcome, int asked)
            => Assert.That(outcome, Is.InstanceOf<CapacityStaging.FeatureWipRefused>(),
                $"WHAT: asking for a Feature WIP of {asked} answered {outcome}. WHY: a Feature WIP is a whole number of at least 1, so the request is refused before anything is staged. HOW: answer FeatureWipRefused with the reason.");

        private static void ThenTheStagingWasAccepted(CapacityStaging outcome, int asked)
            => Assert.That(outcome, Is.InstanceOf<CapacityStaging.Staged>(),
                $"WHAT: asking for a Feature WIP of {asked} answered {outcome}. WHY: any whole number of at least 1 is a valid Feature WIP. HOW: stage it and answer Staged.");

        private async Task ThenTeamPaymentsTakesOnFeaturesAtOnce(int expected)
        {
            var (inTheTeam, inItsCapacity) = await TheFeatureWipOfTeamPayments();
            using (Assert.EnterMultipleScope())
            {
                AssertTheForecastingInputsHold(inItsCapacity, expected);
                Assert.That(inTheTeam, Is.EqualTo(expected),
                    $"WHAT: Team Payments' own column holds a Feature WIP of {inTheTeam}, expected {expected}. WHY: the previous release reads it there, and neither a refused save nor a refresh changes it. HOW: refuse below 1 before staging and never write it on a refresh.");
            }
        }

        private async Task ThenTeamPaymentsForecastsWithAFeatureWipOf(int expected)
            => AssertTheForecastingInputsHold((await TheFeatureWipOfTeamPayments()).InItsCapacity, expected);

        private static void AssertTheForecastingInputsHold(int inItsCapacity, int expected)
            => Assert.That(inItsCapacity, Is.EqualTo(expected),
                $"WHAT: Team Payments' forecasting inputs hold a Feature WIP of {inItsCapacity}, expected {expected}. WHY: a Feature WIP is at least 1: a save below 1 is refused, a refresh leaves it as stored, and a stored value below 1 is carried over as 1. HOW: refuse below 1 before staging, never write it on a refresh, and carry a stored value below 1 over as 1.");

        private async Task ThenTheOnlyTeamsAre(params string[] expected)
        {
            using var scope = harness.NewScope();
            var names = await scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Teams.OrderBy(team => team.Id).Select(team => team.Name).ToListAsync();
            Assert.That(names, Is.EqualTo(expected),
                $"WHAT: the Teams stored are [{string.Join(", ", names)}], expected [{string.Join(", ", expected)}]. WHY: a create asking for a Feature WIP below 1 is refused, so no Team is created. HOW: refuse before staging the new Team's capacity.");
        }

        // --- Reading ---

        private async Task<(int InTheTeam, int InItsCapacity)> TheFeatureWipOfTeamPayments()
        {
            using var scope = harness.NewScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var inTheTeam = await dbContext.Database.SqlQuery<int>($"""SELECT team."FeatureWIP" AS "Value" FROM "Units" AS team WHERE team."LevelId" = 1 AND team."Id" = {payments}""").SingleAsync();
            var capacity = await scope.ServiceProvider.GetRequiredService<ILeafCapacityStore>().ForTeam(UnitId.ForTeam(payments), CancellationToken.None);
            return (inTheTeam, capacity.FeatureWip);
        }

        // --- Building ---

        private static LeafCapacityValues ACapacityWith(int featureWip) => new(featureWip, false, 30, null, null, null);

        private static Team ATeamOnJira(string name, int connectionId, int featureWip) => new()
        {
            Name = name,
            WorkTrackingSystemConnectionId = connectionId,
            DataRetrievalValue = $"project = {name.ToUpperInvariant()}",
            WorkItemTypes = ["User Story", "Bug"],
            ToDoStates = ["To Do"],
            DoingStates = ["In Progress"],
            DoneStates = ["Done"],
            ThroughputHistory = 30,
            FeatureWIP = featureWip,
        };

        private static void RegisterWhatTheScenariosDrive(IServiceCollection services)
        {
            services.AddLeafCapacity();
            services.AddDefaultSizeGuess();
            services.AddForecastFingerprint();

            var refreshSettings = new Mock<IAppSettingService>();
            refreshSettings.Setup(service => service.GetTeamDataRefreshSettings()).Returns(new RefreshSettings { Interval = 60, RefreshAfter = 180, StartDelay = 10 });
            services.AddScoped(_ => refreshSettings.Object);
            services.AddSingleton<Cache<string, object>>();
            services.AddScoped<IWorkItemRepository, WorkItemRepository>();
            services.AddScoped<IWorkItemStateTransitionRepository, WorkItemStateTransitionRepository>();
            services.AddScoped(_ => new Mock<IFeatureRepository>().Object);
            services.AddScoped(_ => new Mock<IBlackoutPeriodService>().Object);
            services.AddScoped(_ => new Mock<IThroughputFilter>().Object);
            services.AddScoped(_ => new Mock<ITeamForecastWindow>().Object);
            services.AddScoped<ITeamMetricsService, TeamMetricsService>();
        }
    }
}
