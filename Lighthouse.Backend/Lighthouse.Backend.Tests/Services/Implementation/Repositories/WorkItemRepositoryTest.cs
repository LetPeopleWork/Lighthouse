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
            var team = new Team { Name = "Name", StoredOn = workTrackingSystemConnection };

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

        [Test]
        public async Task ItemsOfTeam_ReadsEveryItemOfThatTeamWhateverItsState_WithItsTeam_Tracked()
        {
            var random = new Random(6376);
            string[] states = ["To Do", "Doing", "Done"];
            var teams = new[] { ATeam("Platform"), ATeam("Checkout") };
            var seeded = Enumerable.Range(1, 12)
                .Select(number => new WorkItem(AnItem($"WI-{number}", string.Empty, states[random.Next(states.Length)]), teams[number % teams.Length]))
                .ToList();
            var expected = seeded.Where(item => item.Team == teams[0]).Select(item => (item.ReferenceId, item.State)).ToList();
            var writer = CreateSubject();
            seeded.ForEach(writer.Add);
            await writer.Save();
            var platformId = DatabaseContext.Teams.Single(team => team.Name == "Platform").Id;

            var reading = AFreshContext();
            var read = new WorkItemRepository(reading, Mock.Of<ILogger<WorkItemRepository>>()).ItemsOfTeam(platformId);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(expected.Select(item => item.State).Distinct().Count(), Is.GreaterThan(1), "The seed must hold items in several states.");
                Assert.That(read.Select(item => (item.ReferenceId, item.State)), Is.EquivalentTo(expected));
                Assert.That(read.Select(item => item.Team.Name), Has.All.EqualTo("Platform"));
                Assert.That(read.Select(item => reading.Entry(item).State), Has.All.EqualTo(EntityState.Unchanged));
            }
        }

        [Test]
        public async Task ItemsOfTeam_NoWorkItemIsStoredAtAll_ReadsNothing()
        {
            DatabaseContext.Teams.Add(ATeam("Platform"));
            await DatabaseContext.SaveChangesAsync();
            var platformId = DatabaseContext.Teams.Single(team => team.Name == "Platform").Id;

            var reading = AFreshContext();
            var read = new WorkItemRepository(reading, Mock.Of<ILogger<WorkItemRepository>>()).ItemsOfTeam(platformId);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(reading.WorkItems.Count(), Is.Zero, "The work item table must be empty for this case.");
                Assert.That(read, Is.Empty);
            }
        }

        [Test]
        public async Task EarliestClosedDateOfTeam_IsTheEarliestCloseOfThatTeamsItems_AndNullWhenNoneIsClosed()
        {
            var random = new Random(6377);
            var teams = new[] { ATeam("Platform"), ATeam("Checkout"), ATeam("Quiet") };
            var seeded = Enumerable.Range(1, 16)
                .Select(number =>
                {
                    var item = AnItem($"WI-{number}", string.Empty);
                    item.ClosedDate = random.Next(3) == 0 ? null : new DateTime(2026, 3, 1, 8, 0, 0, DateTimeKind.Utc).AddDays(random.Next(0, 90));
                    return new WorkItem(item, teams[number % 2]);
                })
                .ToList();
            var quietItem = AnItem("WI-quiet", string.Empty);
            quietItem.ClosedDate = null;
            seeded.Add(new WorkItem(quietItem, teams[2]));
            var writer = CreateSubject();
            seeded.ForEach(writer.Add);
            await writer.Save();
            var idOf = (string name) => DatabaseContext.Teams.Single(team => team.Name == name).Id;
            var expectedPlatform = seeded.Where(item => item.Team == teams[0] && item.ClosedDate != null).Min(item => item.ClosedDate);
            var expectedCheckout = seeded.Where(item => item.Team == teams[1] && item.ClosedDate != null).Min(item => item.ClosedDate);

            var subject = new WorkItemRepository(AFreshContext(), Mock.Of<ILogger<WorkItemRepository>>());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(expectedPlatform, Is.Not.EqualTo(expectedCheckout), "The seed must give the two teams different earliest closes.");
                Assert.That(subject.EarliestClosedDateOfTeam(idOf("Platform")), Is.EqualTo(expectedPlatform));
                Assert.That(subject.EarliestClosedDateOfTeam(idOf("Checkout")), Is.EqualTo(expectedCheckout));
                Assert.That(subject.EarliestClosedDateOfTeam(idOf("Quiet")), Is.Null);
            }
        }

        [Test]
        public async Task CountItemsOfLeafUnitAlsoReadByAnother_CountsOnlyThatLeafUnitsItemsAnotherLeafUnitReadsToo()
        {
            var platform = ATeam("Platform");
            var checkout = ATeam("Checkout");
            var quiet = ATeam("Quiet");
            var writer = CreateSubject();
            foreach (var referenceId in new[] { "WI-1", "WI-2", "WI-3", "WI-4" })
            {
                writer.Add(new WorkItem(AnItem(referenceId, string.Empty), platform));
            }

            writer.Add(new WorkItem(AnItem("WI-2", string.Empty), checkout));
            writer.Add(new WorkItem(AnItem("WI-9", string.Empty), checkout));
            writer.Add(new WorkItem(AnItem("WI-7", string.Empty), quiet));
            await writer.Save();

            var subject = new WorkItemRepository(AFreshContext(), Mock.Of<ILogger<WorkItemRepository>>());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(subject.CountItemsOfLeafUnitAlsoReadByAnother(platform.Id), Is.EqualTo(1));
                Assert.That(subject.CountItemsOfLeafUnitAlsoReadByAnother(checkout.Id), Is.EqualTo(1));
                Assert.That(subject.CountItemsOfLeafUnitAlsoReadByAnother(quiet.Id), Is.Zero);
            }
        }

        [Test]
        public async Task ItemsOfLeafUnitWithIds_ReadsNeitherAnotherUnitsItemNorOneNotAskedFor()
        {
            var platform = ATeam("Platform");
            var asked = new WorkItem(AnItem("WI-1", string.Empty), platform);
            var notAsked = new WorkItem(AnItem("WI-2", string.Empty), platform);
            var ofAnotherUnit = new WorkItem(AnItem("WI-3", string.Empty), ATeam("Checkout"));
            var writer = CreateSubject();
            writer.Add(asked);
            writer.Add(notAsked);
            writer.Add(ofAnotherUnit);
            await writer.Save();

            var read = CreateSubject().ItemsOfLeafUnitWithIds(platform.Id, [asked.Id, ofAnotherUnit.Id]);

            Assert.That(read.Select(item => item.ReferenceId).Single(), Is.EqualTo("WI-1"));
        }

        private static Team ATeam(string name)
        {
            var connection = new WorkTrackingSystemConnection { Name = name, WorkTrackingSystem = WorkTrackingSystems.AzureDevOps };
            connection.Options.Add(new WorkTrackingSystemConnectionOption { Key = "key", Value = "value" });
            return new Team { Name = name, StoredOn = connection };
        }

        private static WorkItemBase AnItem(string referenceId, string parentReferenceId, string state = "Done")
            => new() { ClosedDate = DateTime.UtcNow, StartedDate = DateTime.UtcNow, Name = referenceId, Order = "12", ReferenceId = referenceId, ParentReferenceId = parentReferenceId, State = state, StateCategory = StateCategories.Done, Type = "Bug", Url = "https://letpeople.work/1886" };

        private WorkItemRepository CreateSubject()
        {
            return new WorkItemRepository(DatabaseContext, Mock.Of<ILogger<WorkItemRepository>>());
        }
    }
}
