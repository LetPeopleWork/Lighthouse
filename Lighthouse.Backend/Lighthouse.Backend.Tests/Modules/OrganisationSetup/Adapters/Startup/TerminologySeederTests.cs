using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Startup;
using Lighthouse.Backend.Tests.TestHelpers;
using Lighthouse.Backend.Data;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Adapters.Startup
{
    [TestFixture]
    public class TerminologySeederTests
    {
        private ServicePortHarness harness = null!;

        [SetUp]
        public void SetUp() => harness = new ServicePortHarness();

        [TearDown]
        public void TearDown() => harness.Dispose();

        [Test]
        [TestCase("workItem", "Work Item")]
        [TestCase("workItems", "Work Items")]
        [TestCase("feature", "Feature")]
        [TestCase("features", "Features")]
        [TestCase("cycleTime", "Cycle Time")]
        [TestCase("throughput", "Throughput")]
        [TestCase("workInProgress", "Work In Progress")]
        [TestCase("wip", "WIP")]
        [TestCase("workItemAge", "Work Item Age")]
        [TestCase("tag", "Tag")]
        [TestCase("workTrackingSystem", "Work Tracking System")]
        [TestCase("workTrackingSystems", "Work Tracking Systems")]
        [TestCase("blocked", "Blocked")]
        [TestCase("serviceLevelExpectation", "Service Level Expectation")]
        [TestCase("sle", "SLE")]
        [TestCase("team", "Team")]
        [TestCase("teams", "Teams")]
        [TestCase("portfolio", "Portfolio")]
        [TestCase("portfolios", "Portfolios")]
        [TestCase("delivery", "Delivery")]
        [TestCase("deliveries", "Deliveries")]
        public async Task SeedAsync_AddsTerminology_WhenDatabaseIsEmpty(string key, string expectedDefaultValue)
        {
            await Seed();

            var entry = Stored(context => context.TerminologyEntries.Single(t => t.Key == key));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(entry.DefaultValue, Is.EqualTo(expectedDefaultValue));
                Assert.That(entry.Description, Is.Not.Null.And.Not.Empty);
            }
        }

        [Test]
        public async Task SeedAsync_UpdatesDefaultValueAndDescription_WhenEntryExists()
        {
            // Arrange
            await Given(new TerminologyEntry
            {
                Key = "workItem",
                DefaultValue = "Old Value",
                Description = "Old Description"
            });

            // Act
            await Seed();

            // Assert
            var entry = Stored(context => context.TerminologyEntries.Single(t => t.Key == "workItem"));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(entry.DefaultValue, Is.EqualTo("Work Item"));
                Assert.That(entry.Description, Does.Contain("Units of Value"));
            }
        }

        [Test]
        public async Task SeedAsync_DoesNotDuplicate_WhenTerminologyAlreadyExists()
        {
            // Arrange
            await Given(new TerminologyEntry
            {
                Key = "team",
                DefaultValue = "Team",
                Description = "Existing description"
            });

            // Act
            await Seed();

            // Assert
            var entries = Stored(context => context.TerminologyEntries
                .Where(t => t.Key == "team")
                .ToList());

            Assert.That(entries, Has.Count.EqualTo(1));
        }

        [Test]
        [TestCase("workItemQuery")]
        [TestCase("query")]
        public async Task SeedAsync_RemovesDeprecatedTerminology(string deprecatedKey)
        {
            // Arrange
            await Given(new TerminologyEntry
            {
                Key = deprecatedKey,
                DefaultValue = "Deprecated",
                Description = "Old terminology"
            });

            // Act
            await Seed();

            // Assert
            var deprecatedEntry = Stored(context => context.TerminologyEntries
                .FirstOrDefault(t => t.Key == deprecatedKey));

            Assert.That(deprecatedEntry, Is.Null);
        }

        [Test]
        public async Task SeedAsync_AddsAllExpectedTerminology()
        {
            await Seed();

            var entries = Stored(context => context.TerminologyEntries.ToList());

            Assert.That(entries, Has.Count.EqualTo(23));
        }

        [Test]
        public async Task SeedAsync_CanBeCalledMultipleTimes_WithoutErrors()
        {
            // Act
            await Seed();
            await Seed();
            await Seed();

            // Assert
            var entries = Stored(context => context.TerminologyEntries.ToList());
            Assert.That(entries, Has.Count.EqualTo(23)); // Should still be 23, not duplicated
        }

        [Test]
        public async Task SeedAsync_RemovesMultipleDeprecatedEntries_InSingleOperation()
        {
            // Arrange
            var deprecatedKeys = new[] { "workItemQuery", "query" };
            
            await Given(deprecatedKeys.Select(key => (object)new TerminologyEntry
            {
                Key = key,
                DefaultValue = "Deprecated",
                Description = "Old"
            }).ToArray());

            // Act
            await Seed();

            // Assert
            var remainingDeprecated = Stored(context => context.TerminologyEntries
                .Where(t => deprecatedKeys.Contains(t.Key))
                .ToList());

            Assert.That(remainingDeprecated, Is.Empty);
        }

        [Test]
        public async Task SeedAsync_PreservesId_WhenUpdatingExistingEntry()
        {
            // Arrange
            await Given(new TerminologyEntry
            {
                Key = "portfolio",
                DefaultValue = "Old",
                Description = "Old"
            });

            var originalId = Stored(context => context.TerminologyEntries.Single(t => t.Key == "portfolio").Id);

            // Act
            await Seed();

            // Assert
            var entry = Stored(context => context.TerminologyEntries.Single(t => t.Key == "portfolio"));
            Assert.That(entry.Id, Is.EqualTo(originalId)); // ID should not change
        }

        private async Task Given(params object[] rows)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            context.AddRange(rows);
            await context.SaveChangesAsync();
        }

        private async Task Seed()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            await new TerminologySeeder(context, NullLogger<TerminologySeeder>.Instance).Seed();
        }

        private TFound Stored<TFound>(Func<LighthouseAppContext, TFound> read)
        {
            using var scope = harness.NewScope();
            return read(scope.ServiceProvider.GetRequiredService<LighthouseAppContext>());
        }
    }
}
