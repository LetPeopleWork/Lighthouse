using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.LevelDefaults;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;

namespace Lighthouse.Backend.Tests.Acceptance.LevelDefaults
{
    /// <summary>
    /// The shared defaults move from one default per kind of unit (Teams, Portfolios) to one set per connection and
    /// level. On the first start after the upgrade every connection that holds no level defaults yet gets one set for
    /// every level the organisation holds: the leaf level takes the Teams' defaults, every level above takes the
    /// Portfolios' parent sources and estimation, and the level right above the leaf also their dependency, size
    /// estimate and feature owner fields. A unit that follows reads its level's default, an own value still wins,
    /// and no unit changes what it follows or owns. A level added later starts with no defaults, and a later start
    /// writes nothing.
    ///
    /// Each scenario's installation is a Jira connection as the previous release stored it, with every kind default
    /// set, unless the scenario says otherwise.
    /// </summary>
    [TestFixture]
    public class LevelDefaultsUpgradeTest
    {
        private const string Jira = "letpeoplework.atlassian.net";

        private const string OtherJira = "partners.atlassian.net";

        private const string Csv = "Weekly upload";

        private const string ParentLink = "Parent Link";

        private const string EpicLink = "Epic Link";

        private const string DependsOn = "Depends On";

        private const string FeatureSize = "Feature Size";

        private const string OwningTeam = "Owning Team";

        private const string OwnParent = "Own Parent";

        private const string OwnEstimate = "Own Estimate";

        private const string OwnDependency = "Own Dependency";

        private const string OwnSize = "Own Size";

        private const string OwnOwner = "Own Owner";

        private const int GeneratedCases = 12;

        private const int Seed = 6923;

        private const int MostShrinkSteps = 40;

        private static readonly KindDefaults EveryKindDefaultSet = new(ParentLink, Estimations.StoryPoints, EpicLink, Estimations.TShirtSize, DependsOn, FeatureSize, OwningTeam);

        private static readonly SharedSetting[] TheThreeFieldSettings = [SharedSetting.DependencyField, SharedSetting.SizeEstimateField, SharedSetting.FeatureOwnerField];

        private static readonly string?[] GeneratedFields = [null, "Field A", "Field B"];

        private static readonly string?[] GeneratedEstimations = [null, Estimations.StoryPoints, Estimations.TShirtSize, "Field C"];

        private static readonly int[] EveryPlace = [1, 2, 3, 4];

        private static readonly WorkTrackingSystems[] EveryTracker =
            [WorkTrackingSystems.Jira, WorkTrackingSystems.AzureDevOps, WorkTrackingSystems.ServiceNow, WorkTrackingSystems.Linear, WorkTrackingSystems.Csv];

        private LevelDefaultsInstallation installation = null!;

        [SetUp]
        public void SetUp() => installation = new LevelDefaultsInstallation();

        [TearDown]
        public void TearDown() => installation.Dispose();

        /// <summary>UpgradeKeepsTheKindDefault: each level held at the first start holds the kind default its place takes, and a level above the one right above the leaf holds no field setting.</summary>
        [TestCase(2)]
        [TestCase(3)]
        public async Task Each_level_held_at_the_upgrade_shows_the_default_of_the_kind_its_units_followed(int levels)
        {
            await GivenThePreviousReleaseHeld(levels, [TheJiraConnection(EveryKindDefaultSet)], []);

            await installation.Start();

            ThenTheLevelsShow(await installation.LevelsShownFor(Jira),
                [.. Enumerable.Range(1, levels).Select(place => Stored(place, WorkTrackingSystems.Jira, EveryKindDefaultSet))]);
        }

        /// <summary>UpgradeKeepsTheKindDefault on a CSV connection: a level holds only the settings a CSV upload supports, whatever the old columns hold.</summary>
        [Test]
        public async Task A_CSV_connection_holds_on_each_level_only_the_settings_a_CSV_upload_supports()
        {
            await GivenThePreviousReleaseHeld(3, [new PreviousShapeConnection(Csv, WorkTrackingSystems.Csv, EveryKindDefaultSet)], []);

            await installation.Start();

            ThenTheLevelsShow(await installation.LevelsShownFor(Csv),
                [.. Enumerable.Range(1, 3).Select(place => Stored(place, WorkTrackingSystems.Csv, EveryKindDefaultSet))]);
        }

        /// <summary>
        /// NoSourceFlip and EffectivePreserved on the example the model found: on three levels, each level has a unit that
        /// follows every default and one that owns every value. Every unit keeps its sources and reads what it read before,
        /// except that a follower on level 3 reads no dependency, size estimate or feature owner field, because level 3
        /// does not offer them; its fetch follows what it reads.
        /// </summary>
        [Test]
        public async Task Every_unit_keeps_what_it_follows_or_owns_and_what_it_reads_when_the_installation_is_upgraded()
        {
            UnitPlan[] units =
            [
                Following("Payments", 1), Owning("Platform", 1),
                Following("Checkout", 2), Owning("Roadmap", 2),
                Following("Digital", 3), Owning("Growth", 3),
            ];
            await GivenThePreviousReleaseHeld(3, [TheJiraConnection(EveryKindDefaultSet)], units);

            await installation.Start();

            await ThenEachUnitReadsWhatTheUpgradeKeeps(units, EveryKindDefaultSet);
        }

        /// <summary>LaterLevelStartsEmpty and a start on a connection that holds level defaults writes none of them.</summary>
        [Test]
        public async Task A_level_added_after_the_upgrade_starts_empty_and_a_later_start_writes_no_defaults()
        {
            await GivenThePreviousReleaseHeld(3, [TheJiraConnection(EveryKindDefaultSet)], []);
            await installation.Start();
            await installation.AddALevelOnTop();
            var newcomer = Following("Value Stream", 4);
            await installation.StoreUnits([newcomer]);
            var before = await installation.ReadTheLevelDefaults(Jira);

            var writes = await installation.Writes.DuringAsync(installation.Start);

            using var _ = Assert.EnterMultipleScope();
            ThenTheLevelsShow(await installation.LevelsShownFor(Jira),
                [.. Enumerable.Range(1, 3).Select(place => Stored(place, WorkTrackingSystems.Jira, EveryKindDefaultSet)), NotStored(4, WorkTrackingSystems.Jira)]);
            Assert.That(writes.StatementsThatWrote.Where(statement => statement.Contains("ConnectionLevelDefaults", StringComparison.Ordinal)), Is.Empty,
                "WHAT: a start on a connection that already holds level defaults wrote level defaults. WHY: the start-up step fills only a connection that holds none, "
                + "so a later start must not copy kind defaults onto a level added since, nor rewrite what an admin set. HOW: skip every connection that holds a level default row.");
            Assert.That(VersionsOf(await installation.ReadTheLevelDefaults(Jira)), Is.EqualTo(VersionsOf(before)),
                "WHAT: the versions of the stored level defaults changed over a start that should write nothing. WHY: a changed version means the rows were written "
                + "again, which turns an admin's open edit stale for no reason. HOW: write no level default row on a start when the connection holds rows.");
            await ThenTheUnitReads(newcomer, KindDefaults.None);
        }

        /// <summary>LaterLevelStartsEmpty after a removal: the values of a removed top level do not come back on the level that takes its id.</summary>
        [Test]
        public async Task A_level_added_where_a_removed_level_held_defaults_starts_empty()
        {
            await GivenThePreviousReleaseHeld(3, [TheJiraConnection(EveryKindDefaultSet)], []);
            await installation.Start();
            await installation.RemoveTheTopLevel();
            await installation.AddALevelOnTop();

            await installation.Start();

            ThenTheLevelsShow(await installation.LevelsShownFor(Jira),
                [Stored(1, WorkTrackingSystems.Jira, EveryKindDefaultSet), Stored(2, WorkTrackingSystems.Jira, EveryKindDefaultSet), NotStored(3, WorkTrackingSystems.Jira)]);
        }

        /// <summary>A unit that follows reads its level's default, not the old column: a build one release back that changes the old columns after a downgrade moves nobody.</summary>
        [Test]
        public async Task A_following_unit_keeps_its_levels_default_when_the_old_default_columns_change()
        {
            UnitPlan[] units = [Following("Payments", 1), Following("Checkout", 2), Following("Digital", 3)];
            await GivenThePreviousReleaseHeld(3, [TheJiraConnection(EveryKindDefaultSet)], units);
            await installation.Start();

            await installation.TheOldBuildStores(Jira, new KindDefaults(EpicLink, Estimations.TShirtSize, ParentLink, Estimations.StoryPoints, FeatureSize, OwningTeam, DependsOn));

            await ThenEachUnitReadsWhatTheUpgradeKeeps(units, EveryKindDefaultSet);
        }

        /// <summary>The connection page's defaults still save for one release: they move the leaf level's and the right-above level's defaults, and no level above.</summary>
        [Test]
        public async Task Saving_the_connections_defaults_moves_the_leaf_and_right_above_levels_and_keeps_the_levels_above()
        {
            var changed = new KindDefaults(EpicLink, Estimations.TShirtSize, ParentLink, Estimations.StoryPoints, FeatureSize, DependsOn, null);
            await GivenThePreviousReleaseHeld(3, [TheJiraConnection(EveryKindDefaultSet)], []);
            await installation.Start();

            var outcome = await installation.SaveTheConnection(Jira, changed);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(outcome.Refused, Is.False, $"WHAT: the connection save was refused with {string.Join(", ", outcome.FieldsInUse)}. WHY: it removes no field. HOW: store the edit.");
            ThenTheLevelsShow(await installation.LevelsShownFor(Jira),
                [Stored(1, WorkTrackingSystems.Jira, changed), Stored(2, WorkTrackingSystems.Jira, changed), Stored(3, WorkTrackingSystems.Jira, EveryKindDefaultSet)]);
        }

        /// <summary>A connection made after the upgrade gets the leaf level's and the right-above level's defaults on its first save, and nothing on a level above.</summary>
        [Test]
        public async Task A_connection_made_after_the_upgrade_gets_its_leaf_and_right_above_defaults_on_its_first_save()
        {
            await GivenThePreviousReleaseHeld(3, [TheJiraConnection(EveryKindDefaultSet)], []);
            await installation.Start();
            await installation.StoreAConnectionMadeLater(OtherJira, WorkTrackingSystems.Jira, EveryKindDefaultSet.FieldNames());

            await installation.SaveTheConnection(OtherJira, EveryKindDefaultSet);

            ThenTheLevelsShow(await installation.LevelsShownFor(OtherJira),
                [Stored(1, WorkTrackingSystems.Jira, EveryKindDefaultSet), Stored(2, WorkTrackingSystems.Jira, EveryKindDefaultSet), NotStored(3, WorkTrackingSystems.Jira)]);
        }

        /// <summary>A connection whose defaults cannot be stored does not keep the others from being filled, nor the installation from starting; a warning says so.</summary>
        [Test]
        public async Task A_connection_whose_defaults_cannot_be_stored_leaves_the_others_filled_and_the_start_logs_a_warning()
        {
            await GivenThePreviousReleaseHeld(2, [TheJiraConnection(EveryKindDefaultSet), TheJiraConnection(EveryKindDefaultSet) with { Name = OtherJira }], []);
            installation.RefuseToStore(Jira);

            await installation.Start();

            using var _ = Assert.EnterMultipleScope();
            ThenTheLevelsShow(await installation.LevelsShownFor(OtherJira),
                [Stored(1, WorkTrackingSystems.Jira, EveryKindDefaultSet), Stored(2, WorkTrackingSystems.Jira, EveryKindDefaultSet)]);
            ThenTheLevelsShow(await installation.LevelsShownFor(Jira), [NotStored(1, WorkTrackingSystems.Jira), NotStored(2, WorkTrackingSystems.Jira)]);
            Assert.That(installation.Warnings, Is.Not.Empty,
                "WHAT: a start that could not store one connection's level defaults logged no warning. WHY: that connection's followers read no default until the "
                + "next start or save, and an admin must be able to find out why. HOW: log a warning for each connection whose defaults could not be stored.");
        }

        /// <summary>The next start fills a connection a failed start left without level defaults.</summary>
        [Test]
        public async Task The_next_start_fills_a_connection_whose_defaults_could_not_be_stored()
        {
            await GivenThePreviousReleaseHeld(2, [TheJiraConnection(EveryKindDefaultSet)], []);
            installation.RefuseToStore(Jira);
            await installation.Start();
            installation.StoreEverythingAgain();

            await installation.Start();

            ThenTheLevelsShow(await installation.LevelsShownFor(Jira),
                [Stored(1, WorkTrackingSystems.Jira, EveryKindDefaultSet), Stored(2, WorkTrackingSystems.Jira, EveryKindDefaultSet)]);
        }

        [Test]
        public async Task Reading_the_level_defaults_of_a_connection_nobody_stored_answers_that_it_is_not_found()
        {
            await GivenThePreviousReleaseHeld(2, [TheJiraConnection(EveryKindDefaultSet)], []);
            await installation.Start();
            var unknown = installation.ConnectionId(Jira) + 1000;

            var read = await installation.ReadTheLevelDefaultsOf(unknown);

            Assert.That(read, Is.EqualTo(new LevelDefaultsRead.ConnectionNotFound(unknown)),
                $"WHAT: reading the level defaults of connection {unknown}, which nobody stored, answered {read}. WHY: the mapping page must tell a missing "
                + "connection from one with empty defaults. HOW: answer ConnectionNotFound with the id asked for.");
        }

        /// <summary>The setting catalogue: parent sources and estimation on every place, the three field settings only right above the leaf, each only where the tracker supports it.</summary>
        [TestCaseSource(nameof(EveryPlaceAndTracker))]
        public void A_level_offers_the_settings_its_place_and_its_tracker_allow(int place, WorkTrackingSystems tracker)
        {
            var offered = SharedSettingCatalogue.OfferedOn(LevelPosition.At(place), tracker);

            Assert.That(offered.Order(), Is.EqualTo(TheOfferOn(place, tracker).Order()),
                $"WHAT: place {place} on {tracker} offers [{string.Join(", ", offered.Order())}], expected [{string.Join(", ", TheOfferOn(place, tracker).Order())}]. "
                + "WHY: parent sources and estimation belong on every level, the dependency, size estimate and feature owner fields only right above the leaf, "
                + "and nothing a tracker cannot read. HOW: decide by the level's place and the tracker's support.");
        }

        /// <summary>
        /// NoSourceFlip, generated: whatever the units follow or own on up to four levels, and whatever the kind defaults
        /// hold, no unit follows a setting it owned or owns one it followed after the upgrade.
        /// </summary>
        [Test]
        public async Task No_unit_changes_what_it_follows_or_owns_when_the_installation_is_upgraded()
            => await ThenNoGeneratedInstallationBreaks("NoSourceFlip", async world =>
            {
                using var generated = new LevelDefaultsInstallation();
                await generated.WriteThePreviousRelease(world.Levels, [TheJiraConnection(world.Defaults)], world.Units);
                await generated.Start();
                foreach (var unit in world.Units)
                {
                    var read = await generated.ReadingOf(unit.Name);
                    var expected = SourcesOf(unit);
                    if (!read.Sources.SequenceEqual(expected))
                    {
                        return $"{unit.Name} holds [{string.Join("; ", read.Sources)}] after the upgrade, but held [{string.Join("; ", expected)}]";
                    }
                }

                return null;
            });

        /// <summary>
        /// EffectivePreserved, generated: every setting a unit holds and its level offers reads, after the upgrade, the value
        /// the previous release computed from the unit's own value or the kind default; the unit's fetch is the fetch of what
        /// it reads.
        /// </summary>
        [Test]
        public async Task Every_unit_reads_the_values_it_read_before_the_upgrade_for_every_setting_its_level_offers()
            => await ThenNoGeneratedInstallationBreaks("EffectivePreserved", async world =>
            {
                using var generated = new LevelDefaultsInstallation();
                await generated.WriteThePreviousRelease(world.Levels, [TheJiraConnection(world.Defaults)], world.Units);
                await generated.Start();
                foreach (var unit in world.Units)
                {
                    var read = await generated.ReadingOf(unit.Name);
                    var expected = Expected(unit, world.Defaults);
                    var offered = TheOfferOn(unit.Level, WorkTrackingSystems.Jira);
                    var held = unit.SettingsHeld();
                    for (var index = 0; index < held.Count; index++)
                    {
                        if (offered.Contains(held[index]) && read.Values[index] != expected.Values[index])
                        {
                            return $"{unit.Name} reads {read.Values[index]} after the upgrade, but read {expected.Values[index]} before";
                        }
                    }

                    var fetch = await generated.FetchWith(unit, ValuesAfterTheUpgrade(unit, world.Defaults));
                    if (read.Fetch != fetch)
                    {
                        return $"{unit.Name} fetches {read.Fetch} after the upgrade, but what it reads fetches {fetch}";
                    }
                }

                return null;
            });

        private static IEnumerable<TestCaseData> EveryPlaceAndTracker()
            => from place in EveryPlace
               from tracker in EveryTracker
               select new TestCaseData(place, tracker).SetName($"A_level_on_place_{place}_of_{tracker}_offers_the_settings_its_place_and_its_tracker_allow");

        // --- Given ---

        private Task GivenThePreviousReleaseHeld(int levels, IReadOnlyList<PreviousShapeConnection> connections, IReadOnlyList<UnitPlan> units)
            => installation.WriteThePreviousRelease(levels, connections, units);

        private static PreviousShapeConnection TheJiraConnection(KindDefaults defaults) => new(Jira, WorkTrackingSystems.Jira, defaults);

        private static UnitPlan Following(string name, int level) => new(name, Jira, level, new Dictionary<SharedSetting, SettingChoice>());

        private static UnitPlan Owning(string name, int level) => new(name, Jira, level, new Dictionary<SharedSetting, SettingChoice>
        {
            [SharedSetting.ParentSources] = SettingChoice.Own(OwnParent),
            [SharedSetting.Estimation] = SettingChoice.Own(OwnEstimate),
            [SharedSetting.DependencyField] = SettingChoice.Own(OwnDependency),
            [SharedSetting.SizeEstimateField] = SettingChoice.Own(OwnSize),
            [SharedSetting.FeatureOwnerField] = SettingChoice.Own(OwnOwner),
        });

        // --- Then ---

        private static void ThenTheLevelsShow(IReadOnlyList<LevelShown> shown, IReadOnlyList<LevelShown> expected)
            => Assert.That(shown, Is.EqualTo(expected),
                $"WHAT: the level defaults read [{string.Join(" | ", shown)}], expected [{string.Join(" | ", expected)}]. WHY: a connection holds one set of "
                + "shared defaults per level, filled once from the kind default its place takes, and a level offers only the settings its place and tracker "
                + "allow. HOW: answer every held level, leaf first, with the stored row or no row.");

        private async Task ThenEachUnitReadsWhatTheUpgradeKeeps(IReadOnlyList<UnitPlan> units, KindDefaults before)
        {
            using var _ = Assert.EnterMultipleScope();
            foreach (var unit in units)
            {
                await ThenTheUnitReads(unit, before);
            }
        }

        private async Task ThenTheUnitReads(UnitPlan unit, KindDefaults kindDefaultsBefore)
        {
            var read = await installation.ReadingOf(unit.Name);
            var expected = Expected(unit, kindDefaultsBefore) with { Fetch = await installation.FetchWith(unit, ValuesAfterTheUpgrade(unit, kindDefaultsBefore)) };
            Assert.That(read, Is.EqualTo(expected),
                $"WHAT: {read}, expected {expected}. WHY: the upgrade moves where a default is kept, not what a unit follows, owns or reads: an own value wins, "
                + "a follower reads its level's default, and a setting its level does not offer reads none. HOW: read a follower's value from its level's row.");
        }

        // --- What the previous release computed, and what the upgrade keeps ---

        // The sources and values a unit reads after the upgrade; its fetch is filled in by the caller.
        private static UnitReading Expected(UnitPlan unit, KindDefaults defaults)
            => new(unit.Name, SourcesOf(unit), [.. unit.SettingsHeld().Select(setting => $"{setting} {Text(setting, ValueAfterTheUpgrade(unit, setting, defaults))}")], string.Empty);

        private static IReadOnlyList<string> SourcesOf(UnitPlan unit)
            => [.. unit.SettingsHeld().Select(setting => $"{setting} {(unit.ChoiceFor(setting).Follows ? SettingSource.ConnectionDefault : SettingSource.Own)}")];

        private static Dictionary<SharedSetting, string?> ValuesAfterTheUpgrade(UnitPlan unit, KindDefaults defaults)
            => unit.SettingsHeld().ToDictionary(setting => setting, setting => ValueAfterTheUpgrade(unit, setting, defaults));

        // A follower on a level that does not offer a setting reads none of it after the upgrade; everything else is
        // what the previous release read.
        private static string? ValueAfterTheUpgrade(UnitPlan unit, SharedSetting setting, KindDefaults defaults)
            => unit.ChoiceFor(setting).Follows && unit.Level >= 3 && TheThreeFieldSettings.Contains(setting) ? null : PreviousValue(unit, setting, defaults);

        private static string? PreviousValue(UnitPlan unit, SharedSetting setting, KindDefaults defaults)
        {
            var choice = unit.ChoiceFor(setting);
            if (!choice.Follows)
            {
                return choice.OwnField;
            }

            var leaf = unit.Level == 1;
            return setting switch
            {
                SharedSetting.ParentSources => leaf ? defaults.TeamParentSources : defaults.PortfolioParentSources,
                SharedSetting.Estimation => leaf ? defaults.TeamEstimation : defaults.PortfolioEstimation,
                SharedSetting.DependencyField => defaults.DependencyField,
                SharedSetting.SizeEstimateField => defaults.SizeEstimateField,
                _ => defaults.FeatureOwnerField,
            };
        }

        private static string Text(SharedSetting setting, string? value) => setting switch
        {
            SharedSetting.ParentSources => LevelDefaultsInstallation.ParentSourcesText(value),
            SharedSetting.Estimation => Estimations.Text(value),
            _ => value ?? "none",
        };

        // --- What each level offers and holds ---

        private static HashSet<SharedSetting> TheOfferOn(int place, WorkTrackingSystems tracker)
        {
            HashSet<SharedSetting> byPlace = place == 2
                ? [.. Enum.GetValues<SharedSetting>()]
                : [SharedSetting.ParentSources, SharedSetting.Estimation];
            HashSet<SharedSetting> byTracker = tracker switch
            {
                WorkTrackingSystems.Jira or WorkTrackingSystems.AzureDevOps => [.. Enum.GetValues<SharedSetting>()],
                WorkTrackingSystems.Csv => place == 1 ? [SharedSetting.Estimation] : [SharedSetting.Estimation, SharedSetting.FeatureOwnerField],
                _ => [],
            };
            byPlace.IntersectWith(byTracker);
            return byPlace;
        }

        private static LevelShown Stored(int place, WorkTrackingSystems tracker, KindDefaults defaults)
        {
            var offered = TheOfferOn(place, tracker);
            var leaf = place == 1;
            string Held(SharedSetting setting, string text) => offered.Contains(setting) ? text : "none";
            string? parentSources = leaf ? defaults.TeamParentSources : defaults.PortfolioParentSources;
            string? estimation = leaf ? defaults.TeamEstimation : defaults.PortfolioEstimation;
            return new LevelShown(
                place,
                LevelId.FromNumber(place),
                OfferedText(offered),
                Held(SharedSetting.ParentSources, parentSources is null ? "none" : LevelDefaultsInstallation.ParentSourcesText(parentSources)),
                Held(SharedSetting.Estimation, Estimations.Text(estimation)),
                Held(SharedSetting.DependencyField, defaults.DependencyField ?? "none"),
                Held(SharedSetting.SizeEstimateField, defaults.SizeEstimateField ?? "none"),
                Held(SharedSetting.FeatureOwnerField, defaults.FeatureOwnerField ?? "none"),
                Stored: true);
        }

        private static LevelShown NotStored(int place, WorkTrackingSystems tracker)
            => new(place, LevelId.FromNumber(place), OfferedText(TheOfferOn(place, tracker)), "none", "none", "none", "none", "none", Stored: false);

        private static string OfferedText(IEnumerable<SharedSetting> offered) => string.Join(", ", offered.Order());

        private static IReadOnlyList<Guid?> VersionsOf(LevelDefaultsRead read)
            => read is LevelDefaultsRead.Found found ? [.. found.Levels.Select(level => level.Version)] : [];

        // --- Generated installations ---

        private sealed record World(int Levels, KindDefaults Defaults, IReadOnlyList<UnitPlan> Units)
        {
            public override string ToString()
                => $"{Levels} levels, kind defaults {Defaults}, units [{string.Join("; ", Units)}]";
        }

        /// <summary>
        /// Runs the law over the installation every generated run must include, then over generated ones from a fixed
        /// seed. A failing installation is shrunk to the fewest units and kind defaults that still break the law, by
        /// dropping one unit or one kind default at a time.
        /// </summary>
        private static async Task ThenNoGeneratedInstallationBreaks(string law, Func<World, Task<string?>> violationIn)
        {
            var random = new Random(Seed);
            var worlds = new List<World> { TheInstallationEveryRunIncludes() };
            worlds.AddRange(Enumerable.Range(0, GeneratedCases).Select(_ => Generate(random)));
            for (var index = 0; index < worlds.Count; index++)
            {
                var violation = await violationIn(worlds[index]);
                if (violation is null)
                {
                    continue;
                }

                var (smallest, smallestViolation) = await Shrink(worlds[index], violation, violationIn);
                Assert.Fail($"WHAT: {law} broke on case {index} of seed {Seed}: {smallestViolation}. Smallest installation that breaks it: {smallest}. "
                    + "WHY: the upgrade must move only where a default is kept, so no unit changes what it follows, owns or reads. "
                    + "HOW: fill each level from the kind default its place takes and read a follower's value from its level.");
            }
        }

        private static World TheInstallationEveryRunIncludes()
            => new(3, EveryKindDefaultSet, [Following("Digital", 3), Owning("Growth", 3) with { Choices = new Dictionary<SharedSetting, SettingChoice> { [SharedSetting.DependencyField] = SettingChoice.Own(null) } }, Following("Checkout", 2)]);

        private static World Generate(Random random)
        {
            string? Pick(string?[] pool) => pool[random.Next(pool.Length)];
            var levels = random.Next(2, 5);
            var defaults = new KindDefaults(Pick(GeneratedFields), Pick(GeneratedEstimations), Pick(GeneratedFields), Pick(GeneratedEstimations), Pick(GeneratedFields), Pick(GeneratedFields), Pick(GeneratedFields));
            var units = Enumerable.Range(1, random.Next(1, 7)).Select(number =>
            {
                var level = random.Next(1, levels + 1);
                var choices = Enum.GetValues<SharedSetting>().ToDictionary(
                    setting => setting,
                    setting => random.Next(2) == 0 ? SettingChoice.Follow : SettingChoice.Own(Pick(setting == SharedSetting.Estimation ? GeneratedEstimations : GeneratedFields)));
                return new UnitPlan($"Unit {number}", Jira, level, choices);
            });
            return new World(levels, defaults, [.. units]);
        }

        private static async Task<(World, string)> Shrink(World failing, string violation, Func<World, Task<string?>> violationIn)
        {
            var steps = 0;
            var shrunk = true;
            while (shrunk && steps < MostShrinkSteps)
            {
                shrunk = false;
                foreach (var candidate in SmallerThan(failing))
                {
                    steps++;
                    if (await violationIn(candidate) is { } stillBroken)
                    {
                        (failing, violation, shrunk) = (candidate, stillBroken, true);
                        break;
                    }

                    if (steps >= MostShrinkSteps)
                    {
                        break;
                    }
                }
            }

            return (failing, violation);
        }

        private static IEnumerable<World> SmallerThan(World world)
        {
            for (var index = 0; world.Units.Count > 1 && index < world.Units.Count; index++)
            {
                yield return world with { Units = [.. world.Units.Where((_, position) => position != index)] };
            }

            var defaults = world.Defaults;
            KindDefaults[] fewerDefaults =
            [
                defaults with { TeamParentSources = null }, defaults with { TeamEstimation = null }, defaults with { PortfolioParentSources = null },
                defaults with { PortfolioEstimation = null }, defaults with { DependencyField = null }, defaults with { SizeEstimateField = null },
                defaults with { FeatureOwnerField = null },
            ];
            foreach (var fewer in fewerDefaults.Where(fewer => fewer != defaults))
            {
                yield return world with { Defaults = fewer };
            }
        }
    }
}
