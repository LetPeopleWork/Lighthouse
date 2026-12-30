using System.Text.Json.Nodes;
using static Lighthouse.Backend.Tests.Acceptance.ConnectionsOverGraphQl.UnitsThatFollowAConnection;

namespace Lighthouse.Backend.Tests.Acceptance.ConnectionsOverGraphQl
{
    /// <summary>
    /// The parent sources a connection holds as the default of its units. Three leaf units and an upper unit follow it, and Ledger
    /// reads a list of its own.
    /// </summary>
    [TestFixture]
    public class ParentSourcesOfAConnectionAtThePortTest
    {
        private const string FraudSignals = "Fraud Signals";

        private const string OpsTooling = "Ops Tooling";

        private const string MobileWallet = "Mobile Wallet";

        private const string Ledger = "Ledger";

        private const string CardIssuing = "Card Issuing";

        private const string LeafList = "parentSourcesForTeams";

        private const string UpperList = "parentSourcesForPortfolios";

        private const string LeafField = "parentOverrideForTeams";

        private static readonly string[] TheThreeFollowers = [FraudSignals, OpsTooling, MobileWallet];

        private static readonly string[] EachFollowerDownloadsEverything = ["Fraud Signals Full", "Ops Tooling Full", "Mobile Wallet Full"];

        private static readonly string[] OpsToolingDownloadsEverything = ["Ops Tooling Full"];

        private static readonly string[] OneLineNamingTheChangeTheFollowersAndTheUpdates =
        [
            "Connection \"Payments\" changed the Teams' Parent sources default from \"Caused by\" to \"Parent Link\"; "
            + "3 Teams follow it: Fraud Signals, Ops Tooling, Mobile Wallet; 3 updates queued; parent sources moved 3 Teams.",
        ];

        private static readonly string[] OnlyTheParentLink = [ParentLink];

        private static readonly string[] TheListOfLedger = [ParentLink, CausedBy];

        private UnitsThatFollowAConnection organisation = null!;

        /// <summary>What a client sends about the default of the leaf units, which holds Caused by, Parent Link and the tracker's own parent.</summary>
        public enum WhatIsSent
        {
            TheSingleFieldWithoutTheList,
            NeitherTheListNorTheSingleField,
            TheSingleFieldItReadWithoutTheList,
            TheListCleared,
        }

        [SetUp]
        public void GivenUnitsThatFollowTheConnection()
        {
            organisation = new UnitsThatFollowAConnection();
            organisation.ALeafUnit(FraudSignals);
            organisation.ALeafUnit(OpsTooling);
            organisation.ALeafUnit(MobileWallet);
            organisation.ALeafUnit(Ledger, TheListOfLedger);
            organisation.AnUpperUnit(CardIssuing);
        }

        [TearDown]
        public void RemoveTheDatabase() => organisation.Dispose();

        [Test]
        public async Task A_changed_order_updates_exactly_the_leaf_units_that_follow_it_and_the_tracker_is_asked_in_the_new_order()
        {
            await GivenTheDefaults(leaf: [CausedBy], upper: [ParentLink]);
            organisation.EveryLeafUnitWasRefreshedOnce();

            await organisation.WhenTheConnectionIsSaved(defaults => defaults[LeafList] = AsSent(ParentLink, CausedBy, TheTrackersOwnParent), andUnitsUpdated: true);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(organisation.UnitsQueued, Is.EquivalentTo(TheThreeFollowers), "WHAT: other units update than those that follow the default. WHY: Ledger owns its list and Card Issuing follows the default of its own level. HOW: queue only the units whose own sources moved.");
            Assert.That(organisation.RefreshesSinceTheSave(), Is.EquivalentTo(EachFollowerDownloadsEverything));
            Assert.That(TheThreeFollowers.Select(organisation.WhatTheTrackerWasAskedToReadFor), Is.All.EqualTo("Parent Link, Caused by, own parent"));
            Assert.That(organisation.TheUpperDefault(), Is.EqualTo(OnlyTheParentLink));
            Assert.That(organisation.TheOwnSourcesOf(Ledger), Is.EqualTo(TheListOfLedger));
        }

        [Test]
        public async Task Save_and_update_moves_the_items_of_the_followers_and_writes_one_line_that_names_them()
        {
            await GivenTheDefaults(leaf: [CausedBy], upper: []);
            organisation.EveryLeafUnitWasRefreshedOnce();

            await organisation.WhenTheConnectionIsSaved(defaults => defaults[LeafField] = NumberOf(ParentLink), andUnitsUpdated: true);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(organisation.WhereTheItemOfHangs(FraudSignals), Is.EqualTo(TheParentIn(ParentLink)));
            Assert.That(organisation.LinesAboutChangedDefaults, Is.EqualTo(OneLineNamingTheChangeTheFollowersAndTheUpdates));
        }

        [Test]
        public async Task After_save_only_a_follower_downloads_everything_at_its_next_scheduled_refresh()
        {
            await GivenTheDefaults(leaf: [CausedBy], upper: []);
            organisation.EveryLeafUnitWasRefreshedOnce();
            await organisation.WhenTheConnectionIsSaved(defaults => defaults[LeafList] = AsSent(ParentLink), andUnitsUpdated: false);
            var queuedByTheSave = organisation.UnitsQueued;

            organisation.WhenTheNextScheduledRefreshOf(OpsTooling);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(queuedByTheSave, Is.Empty);
            Assert.That(organisation.RefreshesSinceTheSave(), Is.EqualTo(OpsToolingDownloadsEverything));
            Assert.That(organisation.WhereTheItemOfHangs(OpsTooling), Is.EqualTo(TheParentIn(ParentLink)));
        }

        [TestCase(new[] { CausedBy, ParentLink }, "Caused by, Parent Link")]
        [TestCase(new string[0], TheTrackersOwnParent)]
        public async Task A_new_leaf_unit_that_chooses_no_source_reads_what_the_connection_says_at_its_first_refresh(string[] theDefault, string asked)
        {
            await GivenTheDefaults(leaf: theDefault, upper: []);
            organisation.ALeafUnit("Chargebacks");

            organisation.WhenTheNextScheduledRefreshOf("Chargebacks");

            Assert.That(organisation.WhatTheTrackerWasAskedToReadFor("Chargebacks"), Is.EqualTo(asked));
        }

        [TestCase(WhatIsSent.TheSingleFieldWithoutTheList, "Release Train, own parent", ReleaseTrain, true)]
        [TestCase(WhatIsSent.NeitherTheListNorTheSingleField, "Caused by, Parent Link, own parent", CausedBy, false)]
        [TestCase(WhatIsSent.TheSingleFieldItReadWithoutTheList, "Caused by, Parent Link, own parent", CausedBy, false)]
        [TestCase(WhatIsSent.TheListCleared, "", null, true)]
        public async Task A_default_becomes_what_a_client_sends_and_stays_as_it_is_where_a_client_says_nothing_new(WhatIsSent sent, string expected, string? singleField, bool theFollowersUpdate)
        {
            await GivenTheDefaults(leaf: [CausedBy, ParentLink, TheTrackersOwnParent], upper: []);

            await organisation.WhenTheConnectionIsSaved(defaults => Change(defaults, sent), andUnitsUpdated: true);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(string.Join(", ", organisation.TheLeafDefault()), Is.EqualTo(expected));
            Assert.That(organisation.TheSingleFieldAnOldClientReads().LeafUnits, Is.EqualTo(singleField));
            Assert.That(organisation.UnitsQueued, Is.EquivalentTo(theFollowersUpdate ? TheThreeFollowers : []));
        }

        [Test]
        public async Task The_default_of_the_upper_units_keeps_its_order_and_leaves_the_one_of_the_leaf_units_alone()
        {
            await GivenTheDefaults(leaf: [CausedBy], upper: []);

            await organisation.WhenTheConnectionIsSaved(defaults => defaults[UpperList] = AsSent(ParentLink, CausedBy, TheTrackersOwnParent), andUnitsUpdated: false);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(string.Join(", ", organisation.TheUpperDefault()), Is.EqualTo("Parent Link, Caused by, own parent"));
            Assert.That(string.Join(", ", organisation.TheLeafDefault()), Is.EqualTo(CausedBy));
            Assert.That(organisation.TheSingleFieldAnOldClientReads(), Is.EqualTo((CausedBy, ParentLink)));
        }

        private Task GivenTheDefaults(string[] leaf, string[] upper)
            => organisation.WhenTheConnectionIsSaved(
                defaults =>
                {
                    defaults[LeafList] = leaf.Length == 0 ? null : AsSent(leaf);
                    defaults[UpperList] = upper.Length == 0 ? null : AsSent(upper);
                },
                andUnitsUpdated: false);

        private static void Change(JsonObject defaults, WhatIsSent sent)
        {
            if (sent == WhatIsSent.TheListCleared)
            {
                defaults[LeafList] = null;
                return;
            }

            defaults.Remove(LeafList);
            if (sent == WhatIsSent.NeitherTheListNorTheSingleField)
            {
                defaults.Remove(LeafField);
            }

            if (sent == WhatIsSent.TheSingleFieldWithoutTheList)
            {
                defaults[LeafField] = NumberOf(ReleaseTrain);
            }
        }
    }
}
