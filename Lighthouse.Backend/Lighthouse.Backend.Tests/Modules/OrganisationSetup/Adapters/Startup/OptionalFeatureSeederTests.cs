using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.OptionalFeatures;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Startup;
using Lighthouse.Backend.Tests.TestHelpers;
using Lighthouse.Backend.Data;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Adapters.Startup
{
    [TestFixture]
    public class OptionalFeatureSeederTests
    {
        private ServicePortHarness harness = null!;

        [SetUp]
        public void SetUp() => harness = new ServicePortHarness();

        [TearDown]
        public void TearDown() => harness.Dispose();

        private static readonly string[] TheSettingsTheProductSeeds =
        [
            OptionalFeatureKeys.FeatureOrderingKey,
            OptionalFeatureKeys.UsageDataKey,
        ];

        /// <summary>
        /// The key of the history fill setting, which no longer exists. Written out rather than taken from
        /// the product's constant because an instance upgrading into this release carries this exact string,
        /// so renaming the constant's value must fail these tests, not silently rename what they check.
        /// </summary>
        private const string OverTimeHistoryFillKey = "OverTimeHistoryFill";

        // A retired row goes whichever way the operator left it: once the switch is gone there is no
        // choice left to preserve.
        [Test]
        [TestCase(OptionalFeatureKeys.LighthouseChartKey, false)]
        [TestCase(OptionalFeatureKeys.CycleTimeScatterPlotKey, false)]
        [TestCase(OptionalFeatureKeys.LinearIntegrationKey, false)]
        [TestCase(OptionalFeatureKeys.McpServerKey, false)]
        [TestCase(OptionalFeatureKeys.DeltaSyncKey, true)]
        [TestCase(OptionalFeatureKeys.DeltaSyncKey, false)]
        [TestCase(OverTimeHistoryFillKey, true)]
        [TestCase(OverTimeHistoryFillKey, false)]
        public async Task SeedAsync_RemovesDeprecatedFeatures(string deprecatedKey, bool leftEnabled)
        {
            // Arrange
            await Given(new OptionalFeature
            {
                Id = 0,
                Key = deprecatedKey,
                Name = "Deprecated Feature",
                Description = "Old feature",
                Enabled = leftEnabled,
                IsPreview = false
            });

            // Act
            await Seed();

            // Assert
            var deprecatedFeature = Stored(context => context.OptionalFeatures
                .FirstOrDefault(f => f.Key == deprecatedKey));

            Assert.That(deprecatedFeature, Is.Null);
        }

        [Test]
        public async Task SeedAsync_OnAnEmptyDatabase_NeverAddsTheRetiredFasterUpdatesSwitch()
        {
            // Act
            await Seed();

            // Assert
            Assert.That(Stored(context => context.OptionalFeatures.Any(f => f.Key == OptionalFeatureKeys.DeltaSyncKey)), Is.False);
        }

        // The fill always runs, so a new instance has neither the setting nor any record of having switched it.
        [Test]
        public async Task SeedAsync_OnAnEmptyDatabase_NeverAddsTheHistoryFillNorARecordAboutIt()
        {
            await Seed();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Stored(context => context.OptionalFeatures.Any(feature => feature.Key == OverTimeHistoryFillKey)), Is.False,
                    "A new instance was given a history fill setting, though there is nothing left to switch.");
                Assert.That(Stored(context => context.AppSettings.Any(setting => setting.Key == "OptionalFeatures:HistoryFillSwitchedOnByDefault")), Is.False,
                    "A new instance was given a record of switching the history fill on, which nothing reads any more.");
            }
        }

        [Test]
        public async Task SeedAsync_CanBeCalledMultipleTimes_WithoutErrors()
        {
            // Act
            await Seed();
            await Seed();
            await Seed();

            // Assert
            var features = Stored(context => context.OptionalFeatures.ToList());

            Assert.That(features.Select(feature => feature.Key), Is.EquivalentTo(TheSettingsTheProductSeeds));
        }

        [Test]
        public async Task SeedAsync_RemovesMultipleDeprecatedFeatures_InSingleOperation()
        {
            // Arrange
            var deprecatedKeys = new[]
            {
                OptionalFeatureKeys.LighthouseChartKey,
                OptionalFeatureKeys.CycleTimeScatterPlotKey
            };

            await Given(deprecatedKeys.Select(key => (object)new OptionalFeature
            {
                Id = 12,
                Key = key,
                Name = $"Deprecated {key}",
                Description = "Old",
                Enabled = false,
                IsPreview = false
            }).ToArray());

            // Act
            await Seed();

            // Assert
            var remainingDeprecated = Stored(context => context.OptionalFeatures
                .Where(f => deprecatedKeys.Contains(f.Key))
                .ToList());

            Assert.That(remainingDeprecated, Is.Empty);
        }

        [Test]
        public async Task SeedAsync_FeatureWasRenamedOrRedescribed_RefreshesTheTextWithoutTouchingTheOperatorsChoice()
        {
            // Arrange - an instance that already carries the row from an earlier release, switched on.
            await Given(new OptionalFeature
            {
                Id = 0,
                Key = OptionalFeatureKeys.UsageDataKey,
                Name = "An older name",
                Description = "An older description that named an internal work item.",
                Enabled = true,
                IsPreview = true
            });

            // Act
            await Seed();

            // Assert
            var usageData = Stored(context => context.OptionalFeatures.Single(f => f.Key == OptionalFeatureKeys.UsageDataKey));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(usageData.Name, Is.EqualTo("Never send usage data"));
                Assert.That(usageData.Description, Does.Not.Contain("older description"));
                Assert.That(usageData.IsPreview, Is.False);
                Assert.That(usageData.Enabled, Is.True, "An upgrade must not switch off something the operator turned on.");
            }
        }

        [Test]
        public async Task SeedAsync_ASwitchItNeitherSeedsNorRetires_IsLeftAsItWas()
        {
            await Given(new OptionalFeature { Id = 0, Key = "NotTheSeedersOwn", Name = "Its name", Description = "Its words", Enabled = true, IsPreview = true, IsPremium = false });

            await Seed();

            var kept = Stored(context => context.OptionalFeatures.Single(feature => feature.Key == "NotTheSeedersOwn"));
            Assert.That((kept.Name, kept.Description, kept.Enabled, kept.IsPreview, kept.IsPremium), Is.EqualTo(("Its name", "Its words", true, true, false)));
        }

        [Test]
        [TestCase("ManualOrder", true)]
        [TestCase("SourceOrder", false)]
        [TestCase(null, false)]
        [TestCase("", false)]
        [TestCase("Nonsense", false)]
        public async Task SeedAsync_AddsFeatureOrdering_CarryingAcrossWhatTheInstanceHadAlreadyChosen(string? storedPolicy, bool expectedToBeOn)
        {
            // Arrange - the instance as it stood before the setting joined the table: the choice lived in
            // an app setting, and only the one word meant this instance had taken the order over.
            if (storedPolicy != null)
            {
                await Given(new AppSetting { Key = AppSettingKeys.FeatureOrderingPolicy, Value = storedPolicy });
            }

            // Act
            await Seed();

            // Assert
            var featureOrdering = Stored(context => context.OptionalFeatures.Single(feature => feature.Key == OptionalFeatureKeys.FeatureOrderingKey));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(featureOrdering.Enabled, Is.EqualTo(expectedToBeOn));
                Assert.That(featureOrdering.IsPremium, Is.True);
                Assert.That(featureOrdering.IsPreview, Is.False);
                Assert.That(Stored(context => context.AppSettings.SingleOrDefault(setting => setting.Key == AppSettingKeys.FeatureOrderingPolicy)?.Value), Is.EqualTo(storedPolicy),
                    "The old choice stays stored. An upgrade that turns out wrong has no way back once it is deleted.");
            }
        }

        [Test]
        public async Task SeedAsync_FeatureOrderingSwitchedOnSinceTheUpgrade_KeepsTheInstancesOwnAnswer()
        {
            await Given(new AppSetting { Key = AppSettingKeys.FeatureOrderingPolicy, Value = nameof(FeatureOrderingPolicy.SourceOrder) });
            await Seed();

            await SwitchOnFeatureOrdering();

            // Act
            await Seed();

            // Assert
            var featureOrdering = Stored(context => context.OptionalFeatures.Single(feature => feature.Key == OptionalFeatureKeys.FeatureOrderingKey));
            Assert.That(featureOrdering.Enabled, Is.True, "The carry-across happens once, when the row is added. After that the switch belongs to whoever flipped it.");
        }

        [Test]
        public async Task SeedAsync_FeatureOrdering_ReadsTheWayAnAdministratorSeesIt()
        {
            // Act
            await Seed();

            // Assert - spelled out rather than read off the seeder, because a test that compares a value
            // to the constant it came from passes even when the words are blanked. These are the words an
            // administrator reads, and the docs fold the same help text in.
            var featureOrdering = Stored(context => context.OptionalFeatures.Single(feature => feature.Key == OptionalFeatureKeys.FeatureOrderingKey));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(featureOrdering.Name, Is.EqualTo("Let Lighthouse own the order of your {{features}}"));
                Assert.That(featureOrdering.Description, Is.EqualTo("While this is on, Lighthouse forecasts your {{features}} in the order you gave them, and a refresh from your work tracking system no longer re-sequences it. Turning it off hands the order straight back to your work tracking system — the places you chose are kept, so turning it on again restores them."));
            }
        }

        private async Task SwitchOnFeatureOrdering()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            context.OptionalFeatures.Single(feature => feature.Key == OptionalFeatureKeys.FeatureOrderingKey).Enabled = true;
            await context.SaveChangesAsync();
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
            await new OptionalFeatureSeeder(context, NullLogger<OptionalFeatureSeeder>.Instance).Seed();
        }

        private TFound Stored<TFound>(Func<LighthouseAppContext, TFound> read)
        {
            using var scope = harness.NewScope();
            return read(scope.ServiceProvider.GetRequiredService<LighthouseAppContext>());
        }
    }
}
