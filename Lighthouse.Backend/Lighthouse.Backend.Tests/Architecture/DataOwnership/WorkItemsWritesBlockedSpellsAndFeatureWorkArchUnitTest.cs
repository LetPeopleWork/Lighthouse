using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Mono.Cecil;

namespace Lighthouse.Backend.Tests.Architecture.DataOwnership
{
    /// <summary>
    /// Work Items alone writes the blocked spells of Work Items and Features, and a Team's Feature work goes with the Team through the
    /// database's cascade, not through a delete the Team repository writes itself. The rule rows read the compiled code with the same
    /// scanner the owner-only-write rule uses. The delete row drives the Team repository on the in-process database with no host, in a
    /// scope that has not loaded the Feature work, so only the database can remove it.
    /// </summary>
    [TestFixture]
    public class WorkItemsWritesBlockedSpellsAndFeatureWorkArchUnitTest
    {
        private const string FlowMetricsNamespace = "Lighthouse.Backend.Modules.FlowMetrics.";

        private static readonly Lazy<ModuleDefinition> ProductionModule = new(() => IlDependencies.ReadModule(typeof(LighthouseAppContext).Assembly));

        private ServicePortHarness harness = null!;

        [TearDown]
        public void DisposeTheDatabase() => harness?.Dispose();

        [Test]
        public void FlowMetricsWritesNoBlockedSpell()
        {
            string[] blockedSpellTables = [nameof(WorkItemBlockedTransition), nameof(FeatureBlockedTransition)];

            var writes = WritesOfAnotherContextsTables()
                .Where(write => write.Writer.StartsWith(FlowMetricsNamespace, StringComparison.Ordinal) && blockedSpellTables.Contains(write.Table))
                .Select(write => write.Label)
                .ToList();

            Assert.That(
                writes,
                Is.Empty,
                $"WHAT: Flow metrics still writes blocked spells itself: {string.Join(", ", writes)}. WHY: the blocked spells are Work Items' tables, and a second writer splits the one place that decides how a spell opens, moves and closes. HOW: ask the Work Items port to backdate the spells and keep only the demo gate, the spread of dates and the order in Flow metrics.");
        }

        [Test]
        public void TheTeamRepositoryWritesNoFeatureWork()
        {
            var writes = WritesOfAnotherContextsTables()
                .Where(write => write.Writer == typeof(TeamRepository).FullName && write.Table == nameof(FeatureWork))
                .Select(write => write.Label)
                .ToList();

            Assert.That(
                writes,
                Is.Empty,
                $"WHAT: the Team repository still deletes Feature work itself: {string.Join(", ", writes)}. WHY: Feature work is Work Items' table, and the database already removes a Team's Feature work by its cascade, so the explicit delete is a second writer for nothing. HOW: delete the Team repository's own delete and let the base delete the Team.");
        }

        [Test]
        public async Task DeletingATeamLeavesNoFeatureWorkOfThatTeamAndKeepsAnotherTeamsWorkOnTheSameFeature()
        {
            harness = new ServicePortHarness();
            var (deletedTeamId, keptTeamId, featureId) = await GivenTwoTeamsWithFeatureWorkOnOneFeature();

            await WhenTheFirstTeamIsDeletedInAScopeThatHasNotLoadedItsFeatureWork(deletedTeamId);

            var after = await WhatIsStoredNow();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(after.TeamIds, Is.EqualTo(new[] { keptTeamId }).AsCollection, "WHAT: the deleted Team is still stored, or the other Team went too. WHY: deleting a Team removes that Team only. HOW: remove the Team row and nothing else of the other Team.");
                Assert.That(after.FeatureWorkTeamIds, Is.EqualTo(new[] { keptTeamId }).AsCollection, "WHAT: Feature work of the deleted Team is left behind, or the other Team's work on the same Feature was removed. WHY: Feature work with no Team shows a forecast nobody owns, and the other Team's work must survive. HOW: keep the cascade from Team to Feature work in the database mapping.");
                Assert.That(after.FeatureIds, Is.EqualTo(new[] { featureId }).AsCollection, "WHAT: the Feature itself changed when a Team was deleted. WHY: the Feature belongs to its Portfolio, not to the Team. HOW: remove only the Team's work on it.");
            }
        }

        private static IReadOnlyList<TableWrite> WritesOfAnotherContextsTables()
            => OwnerOnlyWriteRule.WritesOfAnotherContextsTables(ProductionModule.Value, TheOwnersOfTheRealTables.ByEntity(), WriterRoots.OfTheProduct);

        private async Task<(int DeletedTeamId, int KeptTeamId, int FeatureId)> GivenTwoTeamsWithFeatureWorkOnOneFeature()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = new WorkTrackingSystemConnection { Name = "Connection", WorkTrackingSystem = WorkTrackingSystems.AzureDevOps };
            context.WorkTrackingSystemConnections.Add(connection);
            await context.SaveChangesAsync();

            var deleted = new Team { Name = "Team To Delete", WorkTrackingSystemConnectionId = connection.Id };
            var kept = new Team { Name = "Team To Keep", WorkTrackingSystemConnectionId = connection.Id };
            context.Teams.AddRange(deleted, kept);
            await context.SaveChangesAsync();

            var feature = new Feature { ReferenceId = "F1", Name = "Feature 1", Order = "1" };
            feature.AddOrUpdateWorkForTeam(deleted, 3, 5);
            feature.AddOrUpdateWorkForTeam(kept, 2, 4);
            context.Features.Add(feature);
            await context.SaveChangesAsync();

            return (deleted.Id, kept.Id, feature.Id);
        }

        private async Task WhenTheFirstTeamIsDeletedInAScopeThatHasNotLoadedItsFeatureWork(int teamId)
        {
            using var scope = harness.NewScope();
            var teams = scope.ServiceProvider.GetRequiredService<TeamRepository>();
            teams.Remove(teamId);
            await teams.Save();
        }

        private async Task<(List<int> TeamIds, List<int> FeatureWorkTeamIds, List<int> FeatureIds)> WhatIsStoredNow()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

            return (
                await context.Teams.AsNoTracking().Select(team => team.Id).OrderBy(id => id).ToListAsync(),
                await context.Set<FeatureWork>().AsNoTracking().Select(work => work.TeamId).OrderBy(id => id).ToListAsync(),
                await context.Features.AsNoTracking().Select(feature => feature.Id).OrderBy(id => id).ToListAsync());
        }
    }
}
