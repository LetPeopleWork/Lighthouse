using Lighthouse.Backend.Tests.TestHelpers;
using NUnit.Framework;

namespace Lighthouse.Backend.Tests.API.Integration.BehaviourSettings
{
    /// <summary>
    /// Filling in past days on the over-time charts stops being a setting. Behaviour Settings no longer
    /// offers it, on a new instance and on one upgraded from a release that did, whichever way that release
    /// left it. The upgrade also clears away the record the earlier release kept about switching it on once,
    /// and touches nothing else. Driving ports: start-up (every seeder running against the database) and the
    /// behaviour-settings read and write.
    ///
    /// That the charts then fill in, on an instance that had the fill switched off, is shown at the chart
    /// itself, by the scenarios in the PercentilesOverTime folder that sit beside the fill's own.
    /// </summary>
    [TestFixture]
    [Category("acceptance")]
    public partial class Story6084HistoryFillAlwaysOnTest
    {
        // Nobody has anything to decide about the fill, so there is nothing to show them.
        [Test]
        public async Task A_new_instance_offers_no_history_fill_setting()
        {
            GivenTheCallerAdministersTheInstance();

            var offered = await WhenTheAdminOpensBehaviourSettings();

            ThenBehaviourSettingsOffersNoHistoryFill(offered);
        }

        // The setting goes whichever way the last release left it, an admin's deliberate off included, and so
        // does the record of the one-time switch-on. Every other setting and stored value stays as it was.
        [Test]
        [TestCase(HowTheLastReleaseLeftTheFill.SwitchedOnByDefault)]
        [TestCase(HowTheLastReleaseLeftTheFill.SwitchedOffByTheAdmin)]
        [TestCase(HowTheLastReleaseLeftTheFill.SwitchedOffBeforeItWasSwitchedOnByDefault)]
        public async Task An_upgraded_instance_no_longer_offers_the_history_fill_and_keeps_everything_else_as_it_was(HowTheLastReleaseLeftTheFill lastRelease)
        {
            GivenTheCallerAdministersTheInstance();
            GivenTheInstanceAsTheLastReleaseLeftIt(lastRelease);
            var before = await GivenWhatTheInstanceHeldBeforeTheUpgrade(lastRelease);

            WhenTheInstanceIsUpgraded();
            var after = await WhenTheAdminOpensBehaviourSettings();

            using (Assert.EnterMultipleScope())
            {
                ThenOnlyTheHistoryFillLeftBehaviourSettings(before, after);
                ThenNothingIsLeftOfTheHistoryFillSetting();
                ThenOnlyTheRecordOfTheSwitchOnLeftTheStoredSettings(before);
            }
        }

        // The setting can already be gone, removed by hand or never stored, while the record of the switch-on
        // stays behind. The record goes on its own.
        [Test]
        public async Task An_instance_whose_fill_setting_was_already_removed_keeps_nothing_of_it_after_the_upgrade()
        {
            GivenTheCallerAdministersTheInstance();
            GivenTheInstanceAsTheLastReleaseLeftIt(HowTheLastReleaseLeftTheFill.SettingRemovedButTheRecordKept);
            GivenTheRecordOfTheSwitchOnIsStored();

            WhenTheInstanceIsUpgraded();
            var offered = await WhenTheAdminOpensBehaviourSettings();

            using (Assert.EnterMultipleScope())
            {
                ThenBehaviourSettingsOffersNoHistoryFill(offered);
                ThenNothingIsLeftOfTheHistoryFillSetting();
            }
        }

        // Every later start-up runs the seeders again. None of them brings the setting or the record back, and
        // none of them changes anything else either: Behaviour Settings and every stored value read as they did
        // straight after the upgrade.
        [Test]
        public async Task Restarting_again_and_again_never_brings_the_history_fill_setting_back()
        {
            GivenTheCallerAdministersTheInstance();
            var afterTheUpgrade = await GivenAnInstanceUpgradedFromAReleaseWhoseAdminHadSwitchedTheFillOff();

            WhenTheInstanceRestarts(times: 3);
            var afterTheRestarts = await WhenTheAdminOpensBehaviourSettings();

            using (Assert.EnterMultipleScope())
            {
                ThenBehaviourSettingsReadsExactlyAsItDid(afterTheUpgrade.Offered, afterTheRestarts);
                ThenEveryStoredValueReadsExactlyAsItDid(afterTheUpgrade);
                ThenNothingIsLeftOfTheHistoryFillSetting();
            }
        }

        // A script written while the fill was a setting, the way the end-to-end tests once switched it, is told
        // the setting does not exist. It does not quietly put a setting back that nothing reads.
        [Test]
        public async Task A_script_that_still_switches_the_history_fill_is_told_there_is_no_such_setting()
        {
            GivenTheCallerAdministersTheInstance();

            var read = await WhenAScriptReadsTheHistoryFillSettingByName();
            var write = await WhenAScriptSwitchesTheHistoryFillOff();

            using (Assert.EnterMultipleScope())
            {
                ThenTheScriptIsToldThereIsNoSuchSetting(read, "reading");
                ThenTheScriptIsToldThereIsNoSuchSetting(write, "switching");
                ThenNothingIsLeftOfTheHistoryFillSetting();
            }
        }
    }
}
