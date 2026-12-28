using Lighthouse.Backend.Models;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.Services.Implementation.Repositories
{
    public class WorkItemRepositoryTeamStateReadsTest : RepositoryAdapterFixture
    {
        private static readonly string[] DoneOnly = ["Platform-Done"];
        private static readonly string[] DoingAndDone = ["Platform-Doing", "Platform-Done"];
        private static readonly string[] ToDoAndDoing = ["Platform-ToDo", "Platform-Doing"];

        [Test]
        public async Task EachStateReadOfATeam_ReadsOnlyThatTeamsItemsInTheStatesItNames_WithTheirTeam()
        {
            var platformId = await GivenOneItemInEveryStateForTwoTeams();
            var subject = new WorkItemRepository(AFreshContext(), Mock.Of<ILogger<WorkItemRepository>>());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(subject.DoneItemsOfTeam(platformId).Select(item => item.ReferenceId), Is.EquivalentTo(DoneOnly));
                Assert.That(subject.DoingOrDoneItemsOfTeam(platformId).Select(item => item.ReferenceId), Is.EquivalentTo(DoingAndDone));
                Assert.That(subject.ToDoOrDoingItemsOfTeam(platformId).Select(item => item.ReferenceId), Is.EquivalentTo(ToDoAndDoing));
                Assert.That(subject.ToDoOrDoingItemsOfTeam(platformId).Select(item => item.Team.Name), Has.All.EqualTo("Platform"));
                Assert.That(subject.CountToDoOrDoingItemsOfTeam(platformId), Is.EqualTo(ToDoAndDoing.Length));
            }
        }

        [Test]
        public async Task ItemsOfALeafUnitWithIds_ReadsTheAskedItemsOfThatUnitOnly()
        {
            var platformId = await GivenOneItemInEveryStateForTwoTeams();
            var idsByReference = DatabaseContext.WorkItems.ToDictionary(item => item.ReferenceId, item => item.Id);
            var subject = new WorkItemRepository(AFreshContext(), Mock.Of<ILogger<WorkItemRepository>>());

            var read = subject.ItemsOfLeafUnitWithIds(platformId, [idsByReference["Platform-Done"], idsByReference["Checkout-Done"]]);

            Assert.That(read.Select(item => item.ReferenceId), Is.EqualTo(DoneOnly));
        }

        [Test]
        public async Task CountToDoOrDoingItemsOfTeam_CountsOnlyThatTeamsUnfinishedItems()
        {
            var platform = ATeam("Platform");
            var checkout = ATeam("Checkout");
            var writer = new WorkItemRepository(DatabaseContext, Mock.Of<ILogger<WorkItemRepository>>());
            AddItems(writer, platform, StateCategories.ToDo, 2);
            AddItems(writer, platform, StateCategories.Doing, 3);
            AddItems(writer, platform, StateCategories.Done, 5);
            AddItems(writer, checkout, StateCategories.ToDo, 1);
            AddItems(writer, checkout, StateCategories.Doing, 1);
            AddItems(writer, checkout, StateCategories.Done, 1);
            await writer.Save();
            var platformId = DatabaseContext.Teams.Single(team => team.Name == "Platform").Id;

            var count = new WorkItemRepository(AFreshContext(), Mock.Of<ILogger<WorkItemRepository>>()).CountToDoOrDoingItemsOfTeam(platformId);

            Assert.That(count, Is.EqualTo(5));
        }

        private static void AddItems(WorkItemRepository writer, Team team, StateCategories category, int howMany)
        {
            for (var number = 1; number <= howMany; number++)
            {
                writer.Add(new WorkItem(AnItem($"{team.Name}-{category}-{number}", category), team));
            }
        }

        private async Task<int> GivenOneItemInEveryStateForTwoTeams()
        {
            var teams = new[] { ATeam("Platform"), ATeam("Checkout") };
            var writer = new WorkItemRepository(DatabaseContext, Mock.Of<ILogger<WorkItemRepository>>());
            foreach (var team in teams)
            {
                writer.Add(new WorkItem(AnItem($"{team.Name}-ToDo", StateCategories.ToDo), team));
                writer.Add(new WorkItem(AnItem($"{team.Name}-Doing", StateCategories.Doing), team));
                writer.Add(new WorkItem(AnItem($"{team.Name}-Done", StateCategories.Done), team));
            }

            await writer.Save();
            return DatabaseContext.Teams.Single(team => team.Name == "Platform").Id;
        }

        private static Team ATeam(string name)
        {
            var connection = new WorkTrackingSystemConnection { Name = name, WorkTrackingSystem = WorkTrackingSystems.AzureDevOps };
            connection.Options.Add(new WorkTrackingSystemConnectionOption { Key = "key", Value = "value" });
            return new Team { Name = name, StoredOn = connection };
        }

        private static WorkItemBase AnItem(string referenceId, StateCategories category)
            => new() { ClosedDate = DateTime.UtcNow, StartedDate = DateTime.UtcNow, Name = referenceId, Order = "12", ReferenceId = referenceId, ParentReferenceId = string.Empty, State = category.ToString(), StateCategory = category, Type = "Bug", Url = "https://letpeople.work/1886" };
    }
}
