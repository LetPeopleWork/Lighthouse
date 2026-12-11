using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Forecasting.Adapters.Persistence;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Lighthouse.Backend.Tests.Modules.Forecasting.Adapters.Persistence
{
    /// <summary>
    /// The store refuses a Feature WIP below 1 before it stages anything, stages any other capacity whole, and reads a
    /// Team with no record of its own from the Team's columns.
    /// </summary>
    [TestFixture]
    public class LeafCapacityStoreTest
    {
        private const string AFilter = "{\"rules\":[]}";

        private static readonly DateTime TheStart = new(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc);

        private static readonly DateTime TheEnd = new(2026, 4, 1, 0, 0, 0, DateTimeKind.Utc);

        private ServicePortHarness harness = null!;

        [SetUp]
        public void GiveTheTestItsOwnDatabase() => harness = new ServicePortHarness();

        [TearDown]
        public void RemoveTheTestsDatabase() => harness.Dispose();

        private static LeafCapacityValues ACapacityWith(int featureWip) => new(featureWip, true, 30, TheStart, TheEnd, AFilter);

        private async Task<int> AStoredTeam(string name, int featureWipInItsColumn)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = new WorkTrackingSystemFactory(NullLogger<WorkTrackingSystemFactory>.Instance)
                .CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.Jira);
            context.WorkTrackingSystemConnections.Add(connection);
            await context.SaveChangesAsync();

            var team = new Team
            {
                Name = name,
                WorkTrackingSystemConnectionId = connection.Id,
                FeatureWIP = featureWipInItsColumn,
                UseFixedDatesForThroughput = false,
                ThroughputHistory = 45,
                ForecastFilterRuleSetJson = null,
            };
            context.Teams.Add(team);
            await context.SaveChangesAsync();
            return team.Id;
        }

        private async Task<CapacityStaging> Staged(int team, int featureWip)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var outcome = await new LeafCapacityStore(context).Stage(UnitId.ForTeam(team), ACapacityWith(featureWip), CancellationToken.None);
            await context.SaveChangesAsync();
            return outcome;
        }

        private async Task<LeafCapacityView> TheCapacityOf(int team)
        {
            using var scope = harness.NewScope();
            return await new LeafCapacityStore(scope.ServiceProvider.GetRequiredService<LighthouseAppContext>()).ForTeam(UnitId.ForTeam(team), CancellationToken.None);
        }

        [TestCase(0)]
        [TestCase(-1)]
        public async Task Staging_a_Feature_WIP_below_1_is_refused_with_the_reason_and_the_least_and_stages_nothing(int asked)
        {
            var team = await AStoredTeam("Payments", 2);

            var outcome = await Staged(team, asked);

            using var scope = harness.NewScope();
            var held = await scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().LeafCapacities.CountAsync();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.EqualTo(new CapacityStaging.FeatureWipRefused($"must be a whole number of at least 1, and {asked} was asked for", 1)));
                Assert.That(held, Is.Zero);
            }
        }

        [Test]
        public async Task Staging_a_capacity_for_a_Team_without_one_records_every_value()
        {
            var team = await AStoredTeam("Payments", 2);

            var outcome = await Staged(team, 3);

            var capacity = await TheCapacityOf(team);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.InstanceOf<CapacityStaging.Staged>());
                Assert.That(capacity, Is.EqualTo(new LeafCapacityView(UnitId.ForTeam(team), 3, true, 30, TheStart, TheEnd, AFilter)));
            }
        }

        [Test]
        public async Task Staging_a_capacity_for_a_Team_with_one_replaces_it()
        {
            var team = await AStoredTeam("Payments", 2);
            await Staged(team, 3);

            using (var scope = harness.NewScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                var outcome = await new LeafCapacityStore(context).Stage(UnitId.ForTeam(team), new LeafCapacityValues(5, false, 60, null, null, null), CancellationToken.None);
                await context.SaveChangesAsync();
                Assert.That(outcome, Is.InstanceOf<CapacityStaging.Staged>());
            }

            Assert.That(await TheCapacityOf(team), Is.EqualTo(new LeafCapacityView(UnitId.ForTeam(team), 5, false, 60, null, null, null)));
        }

        [TestCase(0)]
        [TestCase(-3)]
        public async Task Staging_a_Feature_WIP_below_1_for_a_new_Team_is_refused_and_stages_nothing(int asked)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

            var outcome = await new LeafCapacityStore(context).StageForNewTeam(new Team { Name = "Onboarding" }, ACapacityWith(asked), CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.EqualTo(new CapacityStaging.FeatureWipRefused($"must be a whole number of at least 1, and {asked} was asked for", 1)));
                Assert.That(context.ChangeTracker.Entries().Count(), Is.Zero);
            }
        }

        [Test]
        public async Task A_new_Team_staged_from_its_columns_gets_a_capacity_bound_to_it_holding_them()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var team = new Team { Name = "Onboarding", FeatureWIP = 6, UseFixedDatesForThroughput = true, ThroughputHistory = 20, ThroughputHistoryStartDate = TheStart, ThroughputHistoryEndDate = TheEnd, ForecastFilterRuleSetJson = AFilter };

            await new LeafCapacityStore(context).StageForNewTeamFromItsColumns(team, CancellationToken.None);

            var staged = context.LeafCapacities.Local.Single();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(staged.Team, Is.SameAs(team));
                Assert.That(staged.FeatureWip, Is.EqualTo(6));
                Assert.That(staged.UseFixedDatesForThroughput, Is.True);
                Assert.That(staged.ThroughputHistoryDays, Is.EqualTo(20));
                Assert.That(staged.ThroughputHistoryStartDate, Is.EqualTo(TheStart));
                Assert.That(staged.ThroughputHistoryEndDate, Is.EqualTo(TheEnd));
                Assert.That(staged.ForecastFilterRuleSetJson, Is.EqualTo(AFilter));
            }
        }

        [Test]
        public async Task Staging_a_capacity_for_a_new_Team_binds_it_to_that_Team_with_every_value()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var team = new Team { Name = "Onboarding" };

            var outcome = await new LeafCapacityStore(context).StageForNewTeam(team, ACapacityWith(4), CancellationToken.None);

            var staged = context.LeafCapacities.Local.Single();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.InstanceOf<CapacityStaging.Staged>());
                Assert.That(staged.Team, Is.SameAs(team));
                Assert.That(staged.FeatureWip, Is.EqualTo(4));
                Assert.That(staged.UseFixedDatesForThroughput, Is.True);
                Assert.That(staged.ThroughputHistoryDays, Is.EqualTo(30));
                Assert.That(staged.ThroughputHistoryStartDate, Is.EqualTo(TheStart));
                Assert.That(staged.ThroughputHistoryEndDate, Is.EqualTo(TheEnd));
                Assert.That(staged.ForecastFilterRuleSetJson, Is.EqualTo(AFilter));
            }
        }

        [TestCase(0, 1)]
        [TestCase(4, 4)]
        public async Task A_Team_without_a_record_reads_its_own_columns_with_a_Feature_WIP_of_at_least_1(int inTheColumn, int expected)
        {
            var team = await AStoredTeam("Payments", inTheColumn);

            Assert.That(await TheCapacityOf(team), Is.EqualTo(new LeafCapacityView(UnitId.ForTeam(team), expected, false, 45, null, null, null)));
        }

        [TestCase(true)]
        [TestCase(false)]
        public async Task A_caller_that_cannot_wait_reads_the_same_capacity(bool held)
        {
            var team = await AStoredTeam("Payments", 2);
            if (held)
            {
                await Staged(team, 6);
            }

            using var scope = harness.NewScope();
            var capacity = new LeafCapacityStore(scope.ServiceProvider.GetRequiredService<LighthouseAppContext>()).ForTeam(UnitId.ForTeam(team));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(capacity, Is.EqualTo(await TheCapacityOf(team)));
                Assert.That(capacity.FeatureWip, Is.EqualTo(held ? 6 : 2));
            }
        }

        [Test]
        public async Task Reading_the_capacity_of_a_Team_that_is_not_stored_fails_and_names_it()
        {
            var failure = await Assert.ThrowsAsync<InvalidOperationException>(() => TheCapacityOf(4711));

            Assert.That(failure?.Message, Does.Contain("no Team 4711 is stored"));
        }

        [Test]
        public void A_caller_that_cannot_wait_is_told_the_same_when_the_Team_is_not_stored()
        {
            using var scope = harness.NewScope();
            var store = new LeafCapacityStore(scope.ServiceProvider.GetRequiredService<LighthouseAppContext>());

            var failure = Assert.Throws<InvalidOperationException>(() => store.ForTeam(UnitId.ForTeam(4711)));

            Assert.That(failure?.Message, Does.Contain("no Team 4711 is stored"));
        }

        [Test]
        public async Task All_capacities_are_read_in_the_order_of_their_Team()
        {
            var first = await AStoredTeam("Payments", 1);
            var second = await AStoredTeam("Onboarding", 1);
            await Staged(second, 2);
            await Staged(first, 3);

            using var scope = harness.NewScope();
            var all = await new LeafCapacityStore(scope.ServiceProvider.GetRequiredService<LighthouseAppContext>()).All(CancellationToken.None);

            Assert.That(all.Select(capacity => (capacity.Team, capacity.FeatureWip)), Is.EqualTo(new[] { (UnitId.ForTeam(first), 3), (UnitId.ForTeam(second), 2) }));
        }
    }
}
