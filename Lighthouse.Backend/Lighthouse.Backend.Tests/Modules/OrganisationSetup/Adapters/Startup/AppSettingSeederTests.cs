using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Startup;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Adapters.Startup
{
    [TestFixture]
    public class AppSettingSeederTests
    {
        private ServicePortHarness harness = null!;

        [SetUp]
        public void SetUp()
        {
            harness = new ServicePortHarness();
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            context.AppSettings.RemoveRange(context.AppSettings);
            context.SaveChanges();
        }

        [TearDown]
        public void TearDown() => harness.Dispose();

        // A level's data freshness now decides when a unit refreshes, so a new install gets no refresh rows of the old kind.
        [Test]
        public async Task SeedAsync_OnAnEmptyDatabase_AddsOnlyTheRefreshLogRetention()
        {
            await Seed();

            Assert.That(StoredSettings(), Is.EquivalentTo(new[] { (AppSettingKeys.RefreshLogRetentionRuns, "30") }));
        }

        [Test]
        public async Task SeedAsync_DoesNotDuplicate_WhenSettingsAlreadyExist()
        {
            await Given(new AppSetting { Id = 6, Key = AppSettingKeys.RefreshLogRetentionRuns, Value = "45" });

            await Seed();

            Assert.That(StoredSettings(), Is.EquivalentTo(new[] { (AppSettingKeys.RefreshLogRetentionRuns, "45") }));
        }

        // An upgrade reads each level's freshness from these rows, so start-up must leave them as they were.
        [Test]
        public async Task SeedAsync_KeepsThePreviousReleasesRefreshRows()
        {
            var previousRelease = new[]
            {
                new AppSetting { Id = 0, Key = AppSettingKeys.TeamDataRefreshInterval, Value = "60" },
                new AppSetting { Id = 1, Key = AppSettingKeys.TeamDataRefreshAfter, Value = "180" },
                new AppSetting { Id = 2, Key = AppSettingKeys.TeamDataRefreshStartDelay, Value = "10" },
                new AppSetting { Id = 3, Key = AppSettingKeys.FeaturesRefreshInterval, Value = "30" },
                new AppSetting { Id = 4, Key = AppSettingKeys.FeaturesRefreshAfter, Value = "90" },
                new AppSetting { Id = 5, Key = AppSettingKeys.FeaturesRefreshStartDelay, Value = "15" },
            };
            await Given(previousRelease);

            await Seed();

            Assert.That(StoredSettings(), Is.EquivalentTo(previousRelease.Select(setting => (setting.Key, setting.Value))
                .Append((AppSettingKeys.RefreshLogRetentionRuns, "30"))));
        }

        [Test]
        [TestCase(9)]
        [TestCase(15)]
        [TestCase(25)]
        [TestCase(42)]
        public async Task SeedAsync_RemovesObsoleteSettings(int obsoleteId)
        {
            await Given(new AppSetting { Id = obsoleteId, Key = $"ObsoleteSetting{obsoleteId}", Value = "old" });

            await Seed();

            Assert.That(StoredSettings().Select(setting => setting.Key), Does.Not.Contain($"ObsoleteSetting{obsoleteId}"));
        }

        [Test]
        public async Task SeedAsync_CanBeCalledMultipleTimes_WithoutErrors()
        {
            await Seed();
            await Seed();
            await Seed();

            Assert.That(StoredSettings(), Is.EquivalentTo(new[] { (AppSettingKeys.RefreshLogRetentionRuns, "30") }));
        }

        [Test]
        public async Task SeedAsync_RemovesMultipleObsoleteSettings_InSingleOperation()
        {
            var obsoleteIds = new[] { 9, 10, 15, 20, 25, 30 };
            await Given(obsoleteIds.Select(id => new AppSetting { Id = id, Key = $"ObsoleteSetting{id}", Value = "old" }).ToArray());

            await Seed();

            Assert.That(StoredSettings().Select(setting => setting.Key), Has.None.StartsWith("ObsoleteSetting"));
        }

        // The record that the history fill was switched on once is cleared by its key, because it was written
        // at runtime with the number every runtime setting gets, zero, which a default setting also carries. So
        // clearing it must not take any other setting that shares its number, and the clear-out by number must
        // go on removing exactly what it removed before and keeping everything it kept, numbers it skips included.
        [Test]
        public async Task SeedAsync_RemovesTheRecordThatTheHistoryFillWasSwitchedOn_AndKeepsEverythingTheClearOutByNumberKeeps()
        {
            await Given(
                new AppSetting { Id = 0, Key = TheRecordThatTheHistoryFillWasSwitchedOn, Value = "true" },
                new AppSetting { Id = 0, Key = AppSettingKeys.InstallTimestamp, Value = "2026-01-01T00:00:00Z" },
                new AppSetting { Id = 9, Key = "RetiredUnderNumber9", Value = "retired" },
                new AppSetting { Id = 18, Key = "KeptUnderNumber18", Value = "18" },
                new AppSetting { Id = 26, Key = "KeptUnderNumber26", Value = "26" },
                new AppSetting { Id = 37, Key = "KeptUnderNumber37", Value = "37" });

            await Seed();
            await Seed();

            Assert.That(StoredSettings().Select(setting => setting.Key), Is.EquivalentTo(WhatStartUpKeeps),
                "Start-up should remove the record that the history fill was switched on and the setting retired under number 9, and keep every other setting.");
        }

        private const string TheRecordThatTheHistoryFillWasSwitchedOn = "OptionalFeatures:HistoryFillSwitchedOnByDefault";

        private static readonly string[] WhatStartUpKeeps =
        [
            AppSettingKeys.RefreshLogRetentionRuns,
            AppSettingKeys.InstallTimestamp,
            "KeptUnderNumber18",
            "KeptUnderNumber26",
            "KeptUnderNumber37",
        ];

        private async Task Given(params AppSetting[] settings)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            context.AppSettings.AddRange(settings);
            await context.SaveChangesAsync();
        }

        private async Task Seed()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            await new AppSettingSeeder(context, NullLogger<AppSettingSeeder>.Instance).Seed();
        }

        private List<(string Key, string Value)> StoredSettings()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            return context.AppSettings.Select(setting => new { setting.Key, setting.Value }).AsEnumerable()
                .Select(setting => (setting.Key, setting.Value)).ToList();
        }
    }
}
