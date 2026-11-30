using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Startup;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Adapters.Startup
{
    /// <summary>The start-up step gives each level without a value one, from the previous release's two settings or the new-install default.</summary>
    [TestFixture]
    public class LevelFreshnessSeederTest
    {
        private static readonly string[] PreviousReleaseKeys =
        [
            AppSettingKeys.TeamDataRefreshInterval,
            AppSettingKeys.TeamDataRefreshAfter,
            AppSettingKeys.FeaturesRefreshInterval,
            AppSettingKeys.FeaturesRefreshAfter,
        ];

        private ServicePortHarness harness = null!;
        private Mock<IOrganisationStructureStore> store = null!;
        private OrganisationStructure? saved;

        [SetUp]
        public void SetUp()
        {
            harness = new ServicePortHarness();
            saved = null;
            store = new Mock<IOrganisationStructureStore>();
            store.Setup(x => x.Save(It.IsAny<OrganisationStructure>(), It.IsAny<CancellationToken>()))
                .Callback<OrganisationStructure, CancellationToken>((structure, _) => saved = structure)
                .Returns(Task.CompletedTask);
        }

        [TearDown]
        public void TearDown() => harness.Dispose();

        [Test]
        public async Task A_level_with_both_previous_settings_keeps_its_data_no_older_than_their_sum()
        {
            await StoredSettings((AppSettingKeys.TeamDataRefreshInterval, "60"), (AppSettingKeys.TeamDataRefreshAfter, "180"));
            store.Setup(x => x.Load(It.IsAny<CancellationToken>())).ReturnsAsync(ANewStructure());

            await Seed();

            Assert.That(MinutesOf(saved, LevelId.Team), Is.EqualTo(240));
        }

        [Test]
        public async Task A_level_with_only_its_previous_interval_gets_the_new_install_default()
        {
            await StoredSettings((AppSettingKeys.TeamDataRefreshInterval, "60"));
            store.Setup(x => x.Load(It.IsAny<CancellationToken>())).ReturnsAsync(ANewStructure());

            await Seed();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(MinutesOf(saved, LevelId.Team), Is.EqualTo(DataFreshness.NewInstallDefaultMinutes));
                Assert.That(MinutesOf(saved, LevelId.Portfolio), Is.EqualTo(DataFreshness.NewInstallDefaultMinutes));
            }
        }

        [Test]
        public async Task Levels_that_all_have_a_value_are_left_as_they_are()
        {
            await StoredSettings((AppSettingKeys.TeamDataRefreshInterval, "60"), (AppSettingKeys.TeamDataRefreshAfter, "180"));
            var structure = ANewStructure();
            _ = structure.SetFreshness(LevelId.Team, Minutes(30));
            _ = structure.SetFreshness(LevelId.Portfolio, Minutes(90));
            store.Setup(x => x.Load(It.IsAny<CancellationToken>())).ReturnsAsync(structure);

            await Seed();

            using (Assert.EnterMultipleScope())
            {
                store.Verify(x => x.Save(It.IsAny<OrganisationStructure>(), It.IsAny<CancellationToken>()), Times.Never);
                Assert.That(MinutesOf(structure, LevelId.Team), Is.EqualTo(30));
            }
        }

        [Test]
        public async Task Without_a_stored_structure_nothing_is_saved()
        {
            store.Setup(x => x.Load(It.IsAny<CancellationToken>())).ReturnsAsync((OrganisationStructure?)null);

            await Seed();

            store.Verify(x => x.Save(It.IsAny<OrganisationStructure>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        private static OrganisationStructure ANewStructure()
            => OrganisationStructure.Seed(new TermPair("Team", "Teams"), new TermPair("Work Item", "Work Items"), new TermPair("Portfolio", "Portfolios"), new TermPair("Feature", "Features"));

        private static DataFreshness Minutes(int minutes) => ((FreshnessCreation.Created)DataFreshness.Create(minutes)).Freshness;

        private static int? MinutesOf(OrganisationStructure? structure, LevelId level)
            => structure?.Levels.Single(candidate => candidate.Id == level).Freshness?.MaxAgeMinutes;

        // The template database may carry rows of its own for these keys, so each test states every one it relies on.
        private async Task StoredSettings(params (string Key, string Value)[] settings)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            context.AppSettings.RemoveRange(context.AppSettings.Where(setting => PreviousReleaseKeys.Contains(setting.Key)));
            context.AppSettings.AddRange(settings.Select(setting => new AppSetting { Key = setting.Key, Value = setting.Value }));
            await context.SaveChangesAsync();
        }

        private async Task Seed()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            await new LevelFreshnessSeeder(context, store.Object, NullLogger<LevelFreshnessSeeder>.Instance).Seed();
        }
    }
}
