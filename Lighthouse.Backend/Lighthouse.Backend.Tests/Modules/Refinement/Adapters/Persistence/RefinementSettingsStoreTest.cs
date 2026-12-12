using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Refinement;
using Lighthouse.Backend.Modules.Refinement.Adapters.Persistence;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Lighthouse.Backend.Tests.Modules.Refinement.Adapters.Persistence
{
    /// <summary>
    /// The store keeps a Team's refinement settings in their own record: what is staged is read back in the same unit of
    /// work and after the save, a Team created in the same save gets its settings, a second save replaces the first, and a
    /// Team that never had any reads none.
    /// </summary>
    [TestFixture]
    public class RefinementSettingsStoreTest
    {
        private static readonly string[] Analysis = ["Analysis"];

        private static readonly string[] AnalysisAndReady = ["Analysis", "Ready"];

        private static readonly string[] Discovery = ["Discovery"];

        private static readonly string[] ReadyAndSizing = ["Ready", "Sizing"];

        private ServicePortHarness harness = null!;

        [SetUp]
        public void GiveTheTestItsOwnDatabase() => harness = new ServicePortHarness();

        [TearDown]
        public void RemoveTheTestsDatabase() => harness.Dispose();

        private static RefinementSettings Refining(string[] states)
            => new() { States = [.. states.Select(state => new RefinementStateSetting { State = state })] };

        private static Team ATeamOn(LighthouseAppContext context, string name)
        {
            var connection = new WorkTrackingSystemFactory(NullLogger<WorkTrackingSystemFactory>.Instance)
                .CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.Jira);
            context.WorkTrackingSystemConnections.Add(connection);
            context.SaveChanges();
            return new Team { Name = name, WorkTrackingSystemConnectionId = connection.Id };
        }

        private async Task<int> AStoredTeam(string name)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var team = ATeamOn(context, name);
            context.Teams.Add(team);
            await context.SaveChangesAsync();
            return team.Id;
        }

        private async Task Staged(int teamId, RefinementSettings settings)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var team = await context.Teams.SingleOrDefaultAsync(stored => stored.Id == teamId) ?? throw new AssertionException($"Team {teamId} is not stored.");
            new RefinementSettingsStore(context).Stage(team, settings);
            await context.SaveChangesAsync();
        }

        private List<string>? TheStatesOf(int teamId)
        {
            using var scope = harness.NewScope();
            return new RefinementSettingsStore(scope.ServiceProvider.GetRequiredService<LighthouseAppContext>()).Of(teamId)?.States.Select(setting => setting.State).ToList();
        }

        [Test]
        public async Task Settings_staged_for_a_Team_are_read_back_after_the_save()
        {
            var team = await AStoredTeam("Platform");

            await Staged(team, Refining(AnalysisAndReady));

            Assert.That(TheStatesOf(team), Is.EqualTo(AnalysisAndReady));
        }

        [Test]
        public async Task Settings_staged_for_a_Team_without_any_are_read_back_in_the_same_unit_of_work()
        {
            var teamId = await AStoredTeam("Platform");
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var store = new RefinementSettingsStore(context);
            var team = await context.Teams.SingleOrDefaultAsync(stored => stored.Id == teamId) ?? throw new AssertionException($"Team {teamId} is not stored.");

            var before = store.Of(teamId);
            store.Stage(team, Refining(Analysis));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(before, Is.Null);
                Assert.That(store.Of(teamId)?.States.Select(setting => setting.State), Is.EqualTo(Analysis),
                    "A save checks and answers with the settings it just staged, before anything is written.");
            }
        }

        [Test]
        public async Task A_Team_created_in_the_same_save_gets_its_settings()
        {
            int teamId;
            using (var scope = harness.NewScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                var team = ATeamOn(context, "Platform");
                context.Teams.Add(team);
                new RefinementSettingsStore(context).Stage(team, Refining(Discovery));
                await context.SaveChangesAsync();
                teamId = team.Id;
            }

            Assert.That(TheStatesOf(teamId), Is.EqualTo(Discovery));
        }

        [Test]
        public async Task A_second_save_replaces_the_settings_of_the_first()
        {
            var team = await AStoredTeam("Platform");
            await Staged(team, Refining(Analysis));

            await Staged(team, Refining(ReadyAndSizing));

            Assert.That(TheStatesOf(team), Is.EqualTo(ReadyAndSizing));
        }

        [Test]
        public async Task A_Team_read_without_settings_is_not_read_again_in_the_same_unit_of_work()
        {
            var teamId = await AStoredTeam("Platform");
            using var scope = harness.NewScope();
            var store = new RefinementSettingsStore(scope.ServiceProvider.GetRequiredService<LighthouseAppContext>());
            var before = store.Of(teamId);

            await Staged(teamId, Refining(Analysis));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(before, Is.Null);
                Assert.That(store.Of(teamId), Is.Null,
                    "A save reads a Team's settings once, so a check and the answer of the same save judge the same settings.");
            }
        }

        [Test]
        public async Task Only_a_Team_whose_settings_choose_a_state_refines()
        {
            var refining = await AStoredTeam("Platform");
            var choosingNothing = await AStoredTeam("Mobile");
            await Staged(refining, Refining(Analysis));
            await Staged(choosingNothing, Refining([]));
            using var scope = harness.NewScope();
            var store = new RefinementSettingsStore(scope.ServiceProvider.GetRequiredService<LighthouseAppContext>());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(store.HasRefinementStates(refining), Is.True);
                Assert.That(store.HasRefinementStates(choosingNothing), Is.False);
                Assert.That(store.TeamsWithRefinementStates(), Is.EquivalentTo(new[] { refining }));
            }
        }

        [Test]
        public async Task A_Team_that_never_had_settings_reads_none()
        {
            var team = await AStoredTeam("Platform");

            Assert.That(TheStatesOf(team), Is.Null);
        }
    }
}
