using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.WorkItems.Adapters.Persistence;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.WorkItems.Adapters.Persistence
{
    /// <summary>
    /// The children of an item are the ones that name its reference as their parent and that a unit on the level directly below
    /// holds, read with their work and the units that hold them.
    /// </summary>
    public class FeatureWorkReaderChildrenTest
    {
        // The numbers of the levels from the place right above the leaf up, on purpose not in the order of their places.
        private static readonly int[] LevelsAboveTheLeafUp = [2, 5, 3, 4];

        private SqliteConnection sqlite = null!;
        private LighthouseAppContext context = null!;

        [SetUp]
        public void SetUp()
        {
            sqlite = new SqliteConnection("DataSource=:memory:");
            sqlite.Open();
            var options = new DbContextOptionsBuilder<LighthouseAppContext>().UseSqlite(sqlite).AddInterceptors(ConnectionsOfUnitsAreStoredFirst.Instance).Options;
            context = new LighthouseAppContext(options, new Mock<ICryptoService>().Object, Mock.Of<ILogger<LighthouseAppContext>>());
            context.Database.EnsureCreated();
        }

        [TearDown]
        public void TearDown()
        {
            context.Dispose();
            sqlite.Dispose();
        }

        [Test]
        public async Task Every_item_naming_an_item_in_no_unit_as_parent_is_its_child_with_its_work_and_holders()
        {
            var connection = new WorkTrackingSystemConnection { Name = "Tracker", WorkTrackingSystem = WorkTrackingSystems.Jira };
            var team = new Team { Name = "Atlas", StoredOn = connection };
            var unit = new Portfolio { Name = "Epics", StoredOn = connection };
            context.Teams.Add(team);
            context.Portfolios.Add(unit);
            await context.SaveChangesAsync();

            var change = AnItem("CH-1", "Change", parent: string.Empty);
            var otherChange = AnItem("CH-2", "Other change", parent: string.Empty);
            var firstEpic = AnItem("EP-1", "First", parent: "CH-1");
            var secondEpic = AnItem("EP-2", "Second", parent: "CH-1");
            var strayEpic = AnItem("EP-3", "Elsewhere", parent: "CH-9");
            firstEpic.FeatureWork.Add(new FeatureWork(team, 2, 5, firstEpic));
            firstEpic.IsHeldBy(unit);
            context.Features.AddRange(change, otherChange, firstEpic, secondEpic, strayEpic);
            await context.SaveChangesAsync();
            context.ChangeTracker.Clear();

            var answer = await new FeatureWorkReader(context).ChildrenOf([change.Id, otherChange.Id], BuiltLevels.UpTo(3).Read);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer.Keys, Is.EquivalentTo(new[] { change.Id, otherChange.Id }));
                Assert.That(answer[change.Id].Select(child => child.ReferenceId), Is.EqualTo(new List<string> { "EP-1", "EP-2" }));
                Assert.That(answer[otherChange.Id], Is.Empty, "An item nobody names as parent has no children, and a stray parent is not matched.");
                Assert.That(answer[change.Id][0].FeatureWork.Select(work => work.RemainingWorkItems), Is.EqualTo(new List<int> { 2 }));
                Assert.That(answer[change.Id][0].UpperUnits.Select(held => held.Id), Is.EqualTo(new[] { unit.Id }));
            }
        }

        [Test]
        public async Task An_item_of_a_unit_has_the_items_of_the_level_on_the_next_place_down_as_children_whatever_the_level_numbers_are()
        {
            var levels = new BuiltLevels([LevelId.Team, .. LevelsAboveTheLeafUp.Select(LevelId.FromNumber)]);
            var connection = new WorkTrackingSystemConnection { Name = "Tracker", WorkTrackingSystem = WorkTrackingSystems.Jira };
            var units = LevelsAboveTheLeafUp.ToDictionary(level => level, level => AUnitOn(level, connection));
            context.Portfolios.AddRange(units.Values);
            var parent = AnItem("P", "The parent", parent: string.Empty);
            parent.IsHeldBy(units[3]);
            context.Features.Add(parent);
            foreach (var (reference, level) in new[] { ("DIRECTLY-BELOW", 5), ("TWO-BELOW", 2), ("SAME-LEVEL", 3), ("ABOVE", 4) })
            {
                var item = AnItem(reference, reference, parent: "P");
                item.IsHeldBy(units[level]);
                context.Features.Add(item);
            }

            context.Features.Add(AnItem("IN-NO-UNIT", "In no unit", parent: "P"));
            await context.SaveChangesAsync();
            context.ChangeTracker.Clear();

            var answer = await new FeatureWorkReader(context).ChildrenOf([parent.Id], levels.Read);

            Assert.That(answer[parent.Id].Select(child => child.ReferenceId), Is.EqualTo(new List<string> { "DIRECTLY-BELOW" }));
        }

        [Test]
        public async Task Nothing_asked_or_an_item_without_a_reference_gives_nothing_to_read()
        {
            var withoutReference = AnItem(string.Empty, "Nameless", parent: string.Empty);
            context.Features.AddRange(withoutReference, AnItem("EP-1", "Unparented", parent: string.Empty));
            await context.SaveChangesAsync();

            var reader = new FeatureWorkReader(context);

            var nothingAsked = await reader.ChildrenOf([], BuiltLevels.UpTo(3).Read);
            var withoutAReference = await reader.ChildrenOf([withoutReference.Id], BuiltLevels.UpTo(3).Read);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(nothingAsked, Is.Empty);
                Assert.That(withoutAReference[withoutReference.Id], Is.Empty, "An empty parent reference names no item as its parent.");
            }
        }

        private static Portfolio AUnitOn(int level, WorkTrackingSystemConnection connection)
        {
            var unit = new Portfolio { Name = $"Unit on level {level}", StoredOn = connection };
            unit.PlaceOnUpperLevel(LevelId.FromNumber(level));
            return unit;
        }

        private static Feature AnItem(string reference, string name, string parent)
            => new(new WorkItemBase { ReferenceId = reference, Name = name, Type = "Epic", ParentReferenceId = parent, State = "In Progress", StateCategory = StateCategories.Doing, Order = reference });
    }
}
