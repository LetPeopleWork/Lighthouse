using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.AppSettings;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Models.OptionalFeatures;
using Lighthouse.Backend.Services.Implementation;
using Moq;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.OptionalFeatures;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Application
{
    public class AppSettingServiceTests
    {
        private static readonly string[] SeedThenRecord = ["seed", "record"];

        private Mock<IAppSettingStore> storeMock;
        private Mock<IOptionalFeatureReader> optionalFeatureReaderMock;
        private Mock<IOptionalFeatureStore> optionalFeatureStoreMock;
        private Mock<IFeatureOrderingPolicyProvider> policyProviderMock;
        private Mock<IFeatureRankSeeder> rankSeederMock;
        private Mock<IDomainEventDispatcher> domainEventDispatcherMock;
        private OptionalFeature orderingSetting;

        [SetUp]
        public void Setup()
        {
            storeMock = new Mock<IAppSettingStore>();
            optionalFeatureReaderMock = new Mock<IOptionalFeatureReader>();
            optionalFeatureStoreMock = new Mock<IOptionalFeatureStore>();
            policyProviderMock = new Mock<IFeatureOrderingPolicyProvider>();
            rankSeederMock = new Mock<IFeatureRankSeeder>();
            domainEventDispatcherMock = new Mock<IDomainEventDispatcher>();

            orderingSetting = new OptionalFeature { Id = 0, Key = OptionalFeatureKeys.FeatureOrderingKey, Enabled = false, IsPremium = true };
            optionalFeatureReaderMock
                .Setup(x => x.FindByKey(OptionalFeatureKeys.FeatureOrderingKey))
                .Returns(orderingSetting);
        }

        // The order of these steps is the point. The places are read off the sequence the
        // administrator was looking at, so they have to be taken before the choice is recorded.
        [Test]
        public async Task SetFeatureOrderingPolicy_TakingTheOrderOver_SeedsBeforeItRecordsTheChoice()
        {
            var steps = new List<string>();
            rankSeederMock.Setup(s => s.SeedMissingRanks()).Callback(() => steps.Add("seed")).Returns(Task.CompletedTask);
            optionalFeatureStoreMock.Setup(x => x.Save(It.IsAny<OptionalFeature>())).Callback(() => steps.Add("record")).Returns(Task.CompletedTask);

            await CreateService().SetFeatureOrderingPolicy(FeatureOrderingPolicy.ManualOrder);

            Assert.That(steps, Is.EqualTo(SeedThenRecord));
        }

        [Test]
        public async Task SetFeatureOrderingPolicy_GivingTheOrderBack_PlacesNobody()
        {
            await CreateService().SetFeatureOrderingPolicy(FeatureOrderingPolicy.SourceOrder);

            using (Assert.EnterMultipleScope())
            {
                rankSeederMock.Verify(s => s.SeedMissingRanks(), Times.Never);
                optionalFeatureStoreMock.Verify(x => x.Save(orderingSetting), Times.Once);
                Assert.That(orderingSetting.Enabled, Is.False);
            }
        }

        // Without the announcement the places move and every forecast date stays where it was.
        [TestCase(FeatureOrderingPolicy.ManualOrder)]
        [TestCase(FeatureOrderingPolicy.SourceOrder)]
        public async Task SetFeatureOrderingPolicy_AnnouncesTheChange(FeatureOrderingPolicy policy)
        {
            await CreateService().SetFeatureOrderingPolicy(policy);

            domainEventDispatcherMock.Verify(
                d => d.PublishAsync(It.Is<FeatureOrderingPolicyChanged>(e => e.Policy == policy), It.IsAny<CancellationToken>()),
                Times.Once);
        }

        // The row is put there by seeding, so its absence is a broken installation rather than something
        // to repair here: writing it back would make this a second place the setting gets created, and
        // then two writers decide what a fresh row looks like. Saying the write did not happen is what
        // lets the caller answer honestly instead of reporting success over a table that never changed.
        [Test]
        public async Task SetFeatureOrderingPolicy_SettingIsNotInTheTable_ChangesNothingAndReportsIt()
        {
            optionalFeatureReaderMock
                .Setup(x => x.FindByKey(It.IsAny<string>()))
                .Returns((OptionalFeature?)null);

            var wasApplied = await CreateService().SetFeatureOrderingPolicy(FeatureOrderingPolicy.ManualOrder);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(wasApplied, Is.False);
                optionalFeatureStoreMock.Verify(x => x.Save(It.IsAny<OptionalFeature>()), Times.Never);
                rankSeederMock.Verify(s => s.SeedMissingRanks(), Times.Never);
            }
        }

        [TestCase(FeatureOrderingPolicy.ManualOrder)]
        [TestCase(FeatureOrderingPolicy.SourceOrder)]
        public async Task SetFeatureOrderingPolicy_SettingIsInTheTable_ReportsThatItWasApplied(FeatureOrderingPolicy policy)
        {
            var wasApplied = await CreateService().SetFeatureOrderingPolicy(policy);

            Assert.That(wasApplied, Is.True);
        }

        [Test]
        public void GetFeatureOrderingPolicy_AsksTheOnlyReaderOfTheSetting()
        {
            policyProviderMock.Setup(p => p.GetPolicy()).Returns(FeatureOrderingPolicy.ManualOrder);

            Assert.That(CreateService().GetFeatureOrderingPolicy(), Is.EqualTo(FeatureOrderingPolicy.ManualOrder));
        }

        [TestCase(240, 60, 180)]
        [TestCase(150, 37, 113)]
        [TestCase(3, 1, 2)]
        public void GetFeatureRefreshSettings_FollowTheSchedulePortfolioFreshnessValueImplies(int freshnessMinutes, int interval, int refreshAfter)
        {
            storeMock.Setup(x => x.FindFreshnessMinutes(UnitId.PortfolioLevel)).Returns(freshnessMinutes);

            var settings = CreateService().GetFeatureRefreshSettings();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(settings.Interval, Is.EqualTo(interval));
                Assert.That(settings.RefreshAfter, Is.EqualTo(refreshAfter));
            }
        }

        [Test]
        public void GetTeamDataRefreshSettings_FollowTheScheduleTheTeamFreshnessValueImplies()
        {
            storeMock.Setup(x => x.FindFreshnessMinutes(UnitId.TeamLevel)).Returns(90);

            var settings = CreateService().GetTeamDataRefreshSettings();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(settings.Interval, Is.EqualTo(22));
                Assert.That(settings.RefreshAfter, Is.EqualTo(68));
            }
        }

        [Test]
        public void GetTeamDataRefreshSettings_ALevelWithoutAValue_FollowsTheNewInstallDefault()
        {
            storeMock.Setup(x => x.FindFreshnessMinutes(It.IsAny<string>())).Returns((int?)null);

            var settings = CreateService().GetTeamDataRefreshSettings();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(settings.Interval, Is.EqualTo(75));
                Assert.That(settings.RefreshAfter, Is.EqualTo(225));
            }
        }

        [Test]
        public void GetRefreshLogRetentionRuns_ReturnsParsedValue()
        {
            storeMock.Setup(x => x.FindByKey(AppSettingKeys.RefreshLogRetentionRuns)).Returns(new AppSetting { Key = AppSettingKeys.RefreshLogRetentionRuns, Value = "50" });

            var service = CreateService();

            var result = service.GetRefreshLogRetentionRuns();

            Assert.That(result, Is.EqualTo(50));
        }

        [Test]
        public void GetRefreshLogRetentionRuns_SettingMissing_ReturnsDefault30()
        {
            storeMock.Setup(x => x.FindByKey(It.IsAny<string>())).Returns((AppSetting)null);

            var service = CreateService();

            var result = service.GetRefreshLogRetentionRuns();

            Assert.That(result, Is.EqualTo(30));
        }

        [Test]
        public void GetRefreshLogRetentionRuns_ValueBelowMin_ClampsTo10()
        {
            storeMock.Setup(x => x.FindByKey(AppSettingKeys.RefreshLogRetentionRuns)).Returns(new AppSetting { Key = AppSettingKeys.RefreshLogRetentionRuns, Value = "5" });

            var service = CreateService();

            var result = service.GetRefreshLogRetentionRuns();

            Assert.That(result, Is.EqualTo(10));
        }

        [Test]
        public void GetRefreshLogRetentionRuns_ValueAboveMax_ClampsTo200()
        {
            storeMock.Setup(x => x.FindByKey(AppSettingKeys.RefreshLogRetentionRuns)).Returns(new AppSetting { Key = AppSettingKeys.RefreshLogRetentionRuns, Value = "999" });

            var service = CreateService();

            var result = service.GetRefreshLogRetentionRuns();

            Assert.That(result, Is.EqualTo(200));
        }

        [Test]
        public async Task EnsureInstallTimestamp_NoneRecorded_AddsItAndSavesOnce()
        {
            storeMock.Setup(x => x.FindByKey(AppSettingKeys.InstallTimestamp)).Returns((AppSetting?)null);

            await CreateService().EnsureInstallTimestamp();

            using (Assert.EnterMultipleScope())
            {
                storeMock.Verify(x => x.Add(It.Is<AppSetting>(s => s.Key == AppSettingKeys.InstallTimestamp)), Times.Once);
                storeMock.Verify(x => x.Save(), Times.Once);
            }
        }

        [Test]
        public async Task RecordSurveyNudgeAction_NothingRecordedYet_AddsBothSettingsAndSavesOnce()
        {
            storeMock.Setup(x => x.FindByKey(It.IsAny<string>())).Returns((AppSetting?)null);

            await CreateService().RecordSurveyNudgeAction(SurveyNudgeAction.RemindLater);

            using (Assert.EnterMultipleScope())
            {
                storeMock.Verify(x => x.Add(It.Is<AppSetting>(s => s.Key == AppSettingKeys.SurveyNudgeNextEligibleAt)), Times.Once);
                storeMock.Verify(x => x.Add(It.Is<AppSetting>(s => s.Key == AppSettingKeys.SurveyNudgeRemindLaterCount)), Times.Once);
                storeMock.Verify(x => x.Save(), Times.Once);
            }
        }

        [Test]
        public async Task RecordSurveyNudgeAction_SettingsAlreadyRecorded_UpdatesThemAndSavesOnce()
        {
            SetupStoreForKeys(AppSettingKeys.SurveyNudgeNextEligibleAt, "old", AppSettingKeys.SurveyNudgeRemindLaterCount, "1");

            await CreateService().RecordSurveyNudgeAction(SurveyNudgeAction.RemindLater);

            using (Assert.EnterMultipleScope())
            {
                storeMock.Verify(x => x.Update(It.Is<AppSetting>(s => s.Key == AppSettingKeys.SurveyNudgeNextEligibleAt)), Times.Once);
                storeMock.Verify(x => x.Update(It.Is<AppSetting>(s => s.Key == AppSettingKeys.SurveyNudgeRemindLaterCount && s.Value == "2")), Times.Once);
                storeMock.Verify(x => x.Add(It.IsAny<AppSetting>()), Times.Never);
                storeMock.Verify(x => x.Save(), Times.Once);
            }
        }

        private AppSettingService CreateService()
        {
            var orderingApplier = new FeatureOrderingApplier(
                optionalFeatureStoreMock.Object,
                rankSeederMock.Object,
                domainEventDispatcherMock.Object);

            var applierRegistry = new OptionalFeatureApplierRegistry(
                [orderingApplier],
                new DefaultOptionalFeatureApplier(optionalFeatureStoreMock.Object));

            return new AppSettingService(
                storeMock.Object,
                optionalFeatureReaderMock.Object,
                policyProviderMock.Object,
                applierRegistry,
                TimeProvider.System);
        }

        private void SetupStoreForKeys(params string[] keyValuePairs)
        {
            for (int i = 0; i < keyValuePairs.Length; i += 2)
            {
                var key = keyValuePairs[i];
                var value = keyValuePairs[i + 1];
                storeMock.Setup(x => x.FindByKey(key)).Returns(new AppSetting { Key = key, Value = value });
            }
        }

        private void VerifyUpdateCalled(string key, string value)
        {
            storeMock.Verify(x => x.Update(It.Is<AppSetting>(s => s.Key == key && s.Value == value)), Times.Once);
        }
    }
}