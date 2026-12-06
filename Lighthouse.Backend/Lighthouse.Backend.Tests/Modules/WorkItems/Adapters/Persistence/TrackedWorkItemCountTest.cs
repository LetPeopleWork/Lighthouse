using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.WorkItems.Adapters.Persistence;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Modules.WorkItems.Adapters.Persistence
{
    /// <summary>
    /// The count is what the scope holds of one Team, not what is stored: held Work Items count whatever their state,
    /// including a removal not saved yet, while a stored Work Item the scope never loaded, a removal already saved and
    /// the Work Items of another Team do not.
    /// </summary>
    [TestFixture]
    public class TrackedWorkItemCountTest
    {
        private ServicePortHarness harness = null!;

        [SetUp]
        public void GiveTheTestItsOwnDatabase() => harness = new ServicePortHarness();

        [TearDown]
        public void RemoveTheTestsDatabase() => harness.Dispose();

        [Test]
        public void CountsTheTeamsWorkItemsTheScopeHoldsInEveryStateAndNothingElse()
        {
            var team = AStoredTeamWithWorkItems("Payments", 6);
            var otherTeam = AStoredTeamWithWorkItems("Platform", 2);

            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var held = context.WorkItems.Where(item => item.TeamId == team).OrderBy(item => item.Id).Take(5).ToList();
            _ = context.WorkItems.Where(item => item.TeamId == otherTeam).ToList();

            context.WorkItems.Remove(held[0]);
            context.SaveChanges();
            held[2].Name = "Renamed but not saved";
            context.WorkItems.Remove(held[3]);
            context.WorkItems.Add(AWorkItemOf(team, "NEW-1"));

            var counted = new TrackedWorkItemCount(context).OfTeam(team);

            Assert.That(counted, Is.EqualTo(5),
                "Held of the Team: one added, two unchanged, one modified and one removed but not saved. Not counted: the one removed and saved, " +
                "the one stored but never loaded, and the two of the other Team.");
        }

        private int AStoredTeamWithWorkItems(string name, int workItems)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var team = new Team
            {
                Name = name,
                WorkTrackingSystemConnection = new WorkTrackingSystemConnection { Name = $"{name} tracker", WorkTrackingSystem = WorkTrackingSystems.Csv },
            };
            context.Teams.Add(team);
            context.SaveChanges();

            for (var number = 1; number <= workItems; number++)
            {
                context.WorkItems.Add(AWorkItemOf(team.Id, $"{name}-{number}"));
            }

            context.SaveChanges();
            return team.Id;
        }

        private static WorkItem AWorkItemOf(int teamId, string referenceId) => new()
        {
            ReferenceId = referenceId,
            Name = $"Story {referenceId}",
            Order = referenceId,
            Type = "User Story",
            State = "In Progress",
            StateCategory = StateCategories.Doing,
            CreatedDate = TestToday.FrozenNow.UtcDateTime.AddDays(-5),
            StartedDate = TestToday.FrozenNow.UtcDateTime.AddDays(-5),
            TeamId = teamId,
        };
    }
}
