using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.Services.Implementation.Repositories
{
    /// <summary>Which references the items on one level hold, read on a relational database, whatever the reader may read of them.</summary>
    public class FeatureRepositoryHeldOnLevelTest
    {
        private static readonly LevelId Programs = LevelId.FromNumber(3);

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
        public async Task Only_the_given_references_held_by_an_item_on_the_level_are_answered_once_each()
        {
            var connection = new WorkTrackingSystemConnection { Name = "Tracker", WorkTrackingSystem = WorkTrackingSystems.Jira };
            var initiative = new Portfolio { Name = "Epics", StoredOn = connection };
            var program = new Portfolio { Name = "Changes", StoredOn = connection };
            program.PlaceOnUpperLevel(Programs);
            context.Portfolios.AddRange(initiative, program);
            await context.SaveChangesAsync();

            var held = AnItem("CH-1", program);
            var heldTwice = AnItem("CH-1", program);
            heldTwice.Order = "CH-1b";
            var notAsked = AnItem("CH-2", program);
            var onAnotherLevel = AnItem("EP-1", initiative);
            context.Features.AddRange(held, heldTwice, notAsked, onAnotherLevel);
            await context.SaveChangesAsync();
            context.ChangeTracker.Clear();

            var answer = await Subject().ReferencesHeldOn(Programs, ["CH-1", "EP-1", "NOBODY-1"], CancellationToken.None);

            Assert.That(answer, Is.EqualTo(new List<string> { "CH-1" }));
        }

        [Test]
        public async Task No_references_asked_answers_none()
        {
            var answer = await Subject().ReferencesHeldOn(Programs, [], CancellationToken.None);

            Assert.That(answer, Is.Empty);
        }

        private FeatureRepository Subject()
        {
            var ordering = new Mock<IFeatureOrdering>();
            return new FeatureRepository(context, ordering.Object, Mock.Of<ILogger<FeatureRepository>>());
        }

        private static Feature AnItem(string reference, Portfolio unit)
        {
            var item = new Feature(new WorkItemBase { ReferenceId = reference, Name = reference, Type = "Epic", State = "In Progress", StateCategory = StateCategories.Doing, Order = reference });
            item.UpperUnits.Add(unit);
            return item;
        }

        [Test]
        public async Task An_item_held_by_units_on_two_levels_counts_as_held_on_each_of_them()
        {
            var connection = new WorkTrackingSystemConnection { Name = "Tracker", WorkTrackingSystem = WorkTrackingSystems.Jira };
            var initiative = new Portfolio { Name = "Epics", StoredOn = connection };
            var program = new Portfolio { Name = "Changes", StoredOn = connection };
            program.PlaceOnUpperLevel(Programs);
            context.Portfolios.AddRange(initiative, program);
            await context.SaveChangesAsync();
            var shared = AnItem("CH-9", initiative);
            shared.UpperUnits.Add(program);
            context.Features.Add(shared);
            await context.SaveChangesAsync();
            context.ChangeTracker.Clear();

            var answer = await Subject().ReferencesHeldOn(Programs, ["CH-9"], CancellationToken.None);

            Assert.That(answer, Is.EqualTo(new List<string> { "CH-9" }));
        }
    }
}
