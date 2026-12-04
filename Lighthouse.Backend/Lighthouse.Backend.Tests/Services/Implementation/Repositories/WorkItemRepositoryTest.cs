using Lighthouse.Backend.Models;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.Services.Implementation.Repositories
{
    public class WorkItemRepositoryTest : RepositoryAdapterFixture
    {

        [Test]
        public async Task GetAll_IncludesTeams()
        {
            var subject = CreateSubject();

            var workTrackingSystemConnection = new WorkTrackingSystemConnection { Name = "Connection", WorkTrackingSystem = WorkTrackingSystems.AzureDevOps };
            workTrackingSystemConnection.Options.Add(new WorkTrackingSystemConnectionOption { Key = "key", Value = "value" });
            var team = new Team { Name = "Name", WorkTrackingSystemConnection = workTrackingSystemConnection };

            var workItemBase = new WorkItemBase { ClosedDate = DateTime.UtcNow, StartedDate = DateTime.UtcNow, Name = "Item", Order = "12", ReferenceId = "1337", State = "Done", StateCategory = StateCategories.Done, Type = "Bug", Url = "https://letpeople.work/1886" };
            var workItem = new WorkItem(workItemBase, team);

            subject.Add(workItem);
            await subject.Save();

            var savedWorkItems = subject.GetAll();
            var savedWorkItem = savedWorkItems.FirstOrDefault();

            Assert.That(savedWorkItem.Team, Is.EqualTo(team));
        }

        [Test]
        public async Task ItemsWithParent_ReadsEveryItemUnderThatParentWhateverItsTeam_WithItsTeam_Tracked()
        {
            var random = new Random(6375);
            string[] parents = ["F-1", "F-2", string.Empty];
            var teams = new[] { ATeam("Platform"), ATeam("Checkout") };
            var seeded = Enumerable.Range(1, 12)
                .Select(number => new WorkItem(AnItem($"WI-{number}", parents[random.Next(parents.Length)]), teams[number % teams.Length]))
                .ToList();
            var expected = seeded.Where(item => item.ParentReferenceId == "F-1").Select(item => (item.ReferenceId, item.Team.Name)).ToList();
            var writer = CreateSubject();
            seeded.ForEach(writer.Add);
            await writer.Save();

            var reading = AFreshContext();
            var read = new WorkItemRepository(reading, Mock.Of<ILogger<WorkItemRepository>>()).ItemsWithParent("F-1");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(expected, Is.Not.Empty, "The seed must put some items under the parent asked for.");
                Assert.That(read.Select(item => (item.ReferenceId, item.Team.Name)), Is.EquivalentTo(expected));
                Assert.That(read.Select(item => reading.Entry(item).State), Has.All.EqualTo(EntityState.Unchanged));
            }
        }

        private static Team ATeam(string name)
        {
            var connection = new WorkTrackingSystemConnection { Name = name, WorkTrackingSystem = WorkTrackingSystems.AzureDevOps };
            connection.Options.Add(new WorkTrackingSystemConnectionOption { Key = "key", Value = "value" });
            return new Team { Name = name, WorkTrackingSystemConnection = connection };
        }

        private static WorkItemBase AnItem(string referenceId, string parentReferenceId)
            => new() { ClosedDate = DateTime.UtcNow, StartedDate = DateTime.UtcNow, Name = referenceId, Order = "12", ReferenceId = referenceId, ParentReferenceId = parentReferenceId, State = "Done", StateCategory = StateCategories.Done, Type = "Bug", Url = "https://letpeople.work/1886" };

        private WorkItemRepository CreateSubject()
        {
            return new WorkItemRepository(DatabaseContext, Mock.Of<ILogger<WorkItemRepository>>());
        }
    }
}
