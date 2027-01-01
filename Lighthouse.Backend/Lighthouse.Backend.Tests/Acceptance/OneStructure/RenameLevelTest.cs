using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Startup;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;

using Lighthouse.Backend.Modules.Licensing.Contracts;

using Microsoft.Extensions.DependencyInjection.Extensions;

using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.OneStructure
{
    /// <summary>
    /// A System Admin renames a level's unit and item, and every read answers the new words: the levels and
    /// Terminology alike. One saved rename announces the level once. A rename with a field left empty, of a level that
    /// does not exist, or that another admin overtook, changes nothing and announces nothing. Terminology no longer
    /// writes the eight words that name the levels: a request holding any of them is refused whole.
    /// </summary>
    [TestFixture]
    public class RenameLevelTest
    {
        private const int Seed = 6488;

        private const int Cases = 100;

        private const string Alphabet = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789 .,;:!?'&()-_/éèàüöäçñÉÜÅø";

        private static readonly string[] TheEightKeys = ["team", "teams", "workItem", "workItems", "portfolio", "portfolios", "feature", "features"];

        private static readonly string[] TheOtherKeys =
        [
            "cycleTime", "throughput", "workInProgress", "wip", "workItemAge", "tag", "workTrackingSystem", "workTrackingSystems",
            "blocked", "serviceLevelExpectation", "sle", "delivery", "deliveries", "refinement", "refinements",
        ];

        private static readonly string[] TheFourFields = ["UnitSingular", "UnitPlural", "ItemSingular", "ItemPlural"];

        private static readonly string[] SquadWords = ["Squad", "Squads", "Task", "Tasks"];

        private static readonly LevelNames Squad = new("Squad", "Squads", "Task", "Tasks");

        private ServicePortHarness harness = null!;

        private LevelsRenamedSeen announced = null!;

        private readonly TheOtherAdmin otherAdmin = new();

        [SetUp]
        public void SetUp() => harness = TheProduct(anotherAdminRenamesInBetween: false);

        [TearDown]
        public void TearDown() => harness.Dispose();

        [Test]
        public async Task An_admin_renames_level_one_and_the_levels_and_Terminology_answer_the_new_words()
        {
            await GivenTheApplicationHasStarted();

            var outcome = await WhenLevelIsRenamed(LevelId.Team, Squad);

            using var _ = Assert.EnterMultipleScope();
            ThenTheRenameIsDone(outcome);
            ThenTheLevelsAre(await LevelsRead(),
                new LevelView(LevelId.Team, 1, "Squad", "Squads", "Task", "Tasks"),
                new LevelView(LevelId.Portfolio, 2, "Portfolio", "Portfolios", "Feature", "Features"));
            ThenTerminologyShows(TerminologyShown(), new Dictionary<string, string>
            {
                ["team"] = "Squad", ["teams"] = "Squads", ["workItem"] = "Task", ["workItems"] = "Tasks",
                ["portfolio"] = "Portfolio", ["portfolios"] = "Portfolios", ["feature"] = "Feature", ["features"] = "Features",
            });
            ThenTheTerminologyRowsOfLevelOneHold("Squad", "Squads", "Task", "Tasks");
            ThenTheLevelsAnnouncedAre([LevelId.Team]);
        }

        /// <summary>A rename with any field empty or blank is refused naming every such field, and nothing changes.</summary>
        [TestCaseSource(nameof(EveryCombinationOfEmptyFields))]
        public async Task A_rename_with_a_field_left_empty_is_refused_naming_every_empty_field_and_nothing_changes(EmptyFieldsCase example)
        {
            await GivenTheApplicationHasStarted();
            var levelsBefore = await LevelsRead();
            var terminologyBefore = TerminologyShown();

            var outcome = await WhenLevelIsRenamed(LevelId.Team, example.Names);

            using var _ = Assert.EnterMultipleScope();
            ThenTheRenameIsRefusedNaming(outcome, example.EmptyFields);
            ThenNothingChanged(levelsBefore, terminologyBefore);
            ThenTheLevelsAnnouncedAre([]);
        }

        [Test]
        public async Task A_rename_of_a_level_that_does_not_exist_is_refused_and_nothing_changes()
        {
            await GivenTheApplicationHasStarted();
            var levelsBefore = await LevelsRead();
            var terminologyBefore = TerminologyShown();

            var outcome = await WhenLevelIsRenamed(new LevelId(3), Squad);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(outcome, Is.InstanceOf<LevelWriteOutcome.NotFound>(),
                $"WHAT: renaming a level Epic, which Lighthouse does not hold, answered {outcome}. WHY: there is no such level to rename, and the "
                + "admin must learn so rather than see a success. HOW: answer NotFound when the structure holds no level with that key.");
            ThenNothingChanged(levelsBefore, terminologyBefore);
            ThenTheLevelsAnnouncedAre([]);
        }

        [Test]
        public async Task A_rename_that_another_admin_overtook_is_refused_and_keeps_the_other_admins_words()
        {
            harness.Dispose();
            harness = TheProduct(anotherAdminRenamesInBetween: true);
            await GivenTheApplicationHasStarted();
            otherAdmin.WillRenameLevelOneOnce();

            var outcome = await WhenLevelIsRenamed(LevelId.Team, Squad);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(outcome, Is.InstanceOf<LevelWriteOutcome.ChangedMeanwhile>(),
                $"WHAT: a rename to Squad, saved after another admin renamed level 1 to Crew since it was read, answered {outcome}. WHY: the admin "
                + "chose Squad looking at words that are no longer there, so the save must not silently overwrite Crew. HOW: save by compare-and-set "
                + "on the read token and answer ChangedMeanwhile when it was lost.");
            ThenTheLevelsAre(await LevelsRead(),
                new LevelView(LevelId.Team, 1, "Crew", "Crews", "Job", "Jobs"),
                new LevelView(LevelId.Portfolio, 2, "Portfolio", "Portfolios", "Feature", "Features"));
            ThenTheLevelsAnnouncedAre([]);
        }

        /// <summary>For any four non-empty names, the levels and Terminology answer exactly those names, trimmed, and the other level is unchanged.</summary>
        [TestCaseSource(nameof(RenamedLevels))]
        public async Task Any_four_names_are_answered_trimmed_by_the_levels_and_by_Terminology_and_the_other_level_keeps_its_words(RenameCase example)
        {
            await GivenTheApplicationHasStarted();
            await GivenTheTerminologyRowsHold(example.RowsBefore);
            var otherLevelBefore = (await LevelsRead()).Single(level => level.Level != example.Level);

            var outcome = await WhenLevelIsRenamed(example.Level, example.Names);

            var levels = await LevelsRead();
            var renamed = levels.Single(level => level.Level == example.Level);
            var trimmed = new[] { example.Names.UnitSingular, example.Names.UnitPlural, example.Names.ItemSingular, example.Names.ItemPlural }
                .Select(name => name.Trim()).ToArray();
            var shown = TerminologyShown();
            var keys = KeysOf(example.Level);

            using var _ = Assert.EnterMultipleScope();
            ThenTheRenameIsDone(outcome);
            Assert.That(new[] { renamed.UnitSingular, renamed.UnitPlural, renamed.ItemSingular, renamed.ItemPlural }, Is.EqualTo(trimmed),
                $"WHAT: for {example} the levels read {renamed}. WHY: the Levels box shows what the admin typed, without the spaces around it. "
                + "HOW: trim each name and store it on the level.");
            Assert.That(levels.Single(level => level.Level != example.Level), Is.EqualTo(otherLevelBefore),
                $"WHAT: for {example} the other level changed from {otherLevelBefore}. WHY: a rename names one level only. HOW: write only the named level.");
            Assert.That(keys.Select(key => shown[key]).ToArray(), Is.EqualTo(trimmed),
                $"WHAT: for {example} Terminology shows [{string.Join(", ", keys.Select(key => $"{key}={shown[key]}"))}]. WHY: every screen reads its "
                + "words from Terminology, which a different path than the levels read; showing an old or untrimmed word hides the rename. "
                + "HOW: answer each of the level's keys from the level, also where its row was empty or held another word.");
            ThenTheLevelsAnnouncedAre([example.Level]);
        }

        [Test]
        public async Task A_Terminology_change_holding_a_word_that_names_a_level_is_refused_whole()
        {
            await GivenTheApplicationHasStarted();
            var before = TerminologyStored();

            var outcome = await WhenTerminologyIsChanged(new() { ["team"] = "Squad", ["cycleTime"] = "Lead Time" });

            using var _ = Assert.EnterMultipleScope();
            ThenTerminologyIsRefusedNaming(outcome, ["team"]);
            Assert.That(TerminologyStored(), Is.EquivalentTo(before),
                "WHAT: after a refused change of team and cycleTime the Terminology rows changed. WHY: the refusal tells the admin to rename the level "
                + "instead, so saving cycleTime alone would be a half-done change they did not ask for. HOW: check every key before writing any.");
        }

        /// <summary>Terminology saves a change exactly when no word in it names a level; otherwise it saves nothing and names every such word.</summary>
        [TestCaseSource(nameof(TerminologyChanges))]
        public async Task A_Terminology_change_is_saved_whole_or_refused_whole_naming_every_word_that_names_a_level(TerminologyCase example)
        {
            await GivenTheApplicationHasStarted();
            var before = TerminologyStored();

            var outcome = await WhenTerminologyIsChanged(example.Change);

            var after = TerminologyStored();
            var levelKeys = example.Change.Keys.Where(key => TheEightKeys.Contains(key)).ToList();
            using var _ = Assert.EnterMultipleScope();
            if (levelKeys.Count > 0)
            {
                ThenTerminologyIsRefusedNaming(outcome, levelKeys);
                Assert.That(after, Is.EquivalentTo(before),
                    $"WHAT: for {example} the refused change still wrote rows. WHY: a refusal saves nothing. HOW: check every key before writing any.");
            }
            else
            {
                Assert.That(outcome, Is.InstanceOf<TerminologyUpdateOutcome.Updated>(),
                    $"WHAT: for {example}, which names no level, the change answered {outcome}. WHY: words that name no level stay Terminology's own. HOW: save it and answer Updated.");
                var expected = before.ToDictionary(row => row.Key, row => example.Change.GetValueOrDefault(row.Key, row.Value));
                Assert.That(after, Is.EquivalentTo(expected),
                    $"WHAT: for {example} the rows hold [{Show(after)}]. WHY: exactly the changed words take their new value. HOW: write each given key and no other.");
            }
        }

        private static IEnumerable<TestCaseData> EveryCombinationOfEmptyFields()
        {
            for (var mask = 1; mask < 16; mask++)
            {
                // Odd combinations leave their fields as spaces only, so a blank field counts as empty too.
                var blank = mask % 2 == 1 ? "   " : string.Empty;
                var names = SquadWords.Select((name, field) => (mask & (1 << field)) != 0 ? blank : name).ToArray();
                var example = new EmptyFieldsCase(
                    new LevelNames(names[0], names[1], names[2], names[3]),
                    [.. TheFourFields.Where((_, field) => (mask & (1 << field)) != 0)],
                    blank);
                yield return new TestCaseData(example).SetArgDisplayNames(example.ToString());
            }
        }

        private static IEnumerable<TestCaseData> RenamedLevels()
        {
            var random = new Random(Seed);
            for (var number = 0; number < Cases; number++)
            {
                var level = random.Next(2) == 0 ? LevelId.Team : LevelId.Portfolio;
                var names = number switch
                {
                    0 => new LevelNames("Team", "Teams", "Work Item", "Work Items"),
                    1 => new LevelNames("portfolio", "PORTFOLIOS", "feature", "FEATURES"),
                    _ => new LevelNames(AName(random), AName(random), AName(random), AName(random)),
                };
                level = number switch { 0 => LevelId.Team, 1 => LevelId.Portfolio, _ => level };

                // The first cases keep every row empty, the case that hides a rename when an empty row is answered as stored.
                var rowsBefore = number < 3 || random.Next(2) == 0
                    ? new Dictionary<string, string>()
                    : KeysOf(level).ToDictionary(key => key, _ => AName(random).Trim());
                var example = new RenameCase(level, names, rowsBefore);
                yield return new TestCaseData(example).SetArgDisplayNames($"seed {Seed} case {number}: {example}");
            }
        }

        private static IEnumerable<TestCaseData> TerminologyChanges()
        {
            var random = new Random(Seed + 1);
            var allKeys = TheEightKeys.Concat(TheOtherKeys).ToArray();
            for (var number = 0; number < Cases; number++)
            {
                var pool = number switch { 0 => TheEightKeys, 1 => TheOtherKeys, _ => allKeys };
                var size = random.Next(1, Math.Min(10, pool.Length) + 1);
                var keys = pool.OrderBy(_ => random.Next()).Take(size).ToList();
                if (number == 2 && keys.All(key => TheEightKeys.Contains(key)))
                {
                    keys[0] = "wip";
                }
                else if (number == 2 && keys.All(key => !TheEightKeys.Contains(key)))
                {
                    keys[0] = "features";
                }

                var example = new TerminologyCase(keys.ToDictionary(key => key, _ => AName(random).Trim()));
                yield return new TestCaseData(example).SetArgDisplayNames($"seed {Seed + 1} case {number}: {example}");
            }
        }

        private static string AName(Random random)
        {
            var length = random.Next(1, 41);
            var name = new string([.. Enumerable.Range(0, length).Select(_ => Alphabet[random.Next(Alphabet.Length)])]).Trim();
            name = name.Length == 0 ? "x" : name;
            return random.Next(3) == 0 ? $"  {name} " : name;
        }

        private static string[] KeysOf(LevelId level) => level == LevelId.Team ? TheEightKeys[..4] : TheEightKeys[4..];

        // --- The product ---

        private ServicePortHarness TheProduct(bool anotherAdminRenamesInBetween)
        {
            announced = new LevelsRenamedSeen();
            var seen = announced;
            return new ServicePortHarness(services =>
            {
                services.AddScoped<ITerminologyStore, TerminologyStore>();
                services.AddScoped<TerminologySeeder>();
                services.AddScoped<ITerminologyService, TerminologyService>();
                services.AddScoped<SetUpLicence>();
                services.TryAddSingleton(Mock.Of<ILicenseService>(licence => licence.CanUsePremiumFeatures()));
                services.AddOrganisationStructure();
                services.AddSingleton<IDomainEventDispatcher, DomainEventDispatcher>();
                services.AddSingleton<IDomainEventHandler<LevelRenamed>>(seen);
                if (anotherAdminRenamesInBetween)
                {
                    services.AddScoped<IOrganisationStructureStore>(provider => new AnotherAdminRenamesInBetween(
                        new OrganisationStructureStore(provider.GetRequiredService<LighthouseAppContext>()),
                        provider.GetRequiredService<IServiceScopeFactory>(),
                        otherAdmin));
                }
            });
        }

        // --- Given ---

        private async Task GivenTheApplicationHasStarted()
        {
            using var scope = harness.NewScope();
            await scope.ServiceProvider.GetRequiredService<TerminologySeeder>().Seed();
            foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
            {
                await seeder.Seed();
            }
        }

        private async Task GivenTheTerminologyRowsHold(IReadOnlyDictionary<string, string> rows)
        {
            using var scope = harness.NewScope();
            var terminologyStore = scope.ServiceProvider.GetRequiredService<ITerminologyStore>();
            foreach (var (key, value) in rows)
            {
                var row = terminologyStore.FindByKey(key)
                    ?? throw new InvalidOperationException($"The Terminology seeder wrote no row {key}.");
                row.Value = value;
            }

            await terminologyStore.Save();
        }

        // --- When ---

        private async Task<LevelWriteOutcome> WhenLevelIsRenamed(LevelId level, LevelNames names)
        {
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<ILevelAdministration>().Rename(level, names);
        }

        private async Task<TerminologyUpdateOutcome> WhenTerminologyIsChanged(Dictionary<string, string> change)
        {
            using var scope = harness.NewScope();
            var service = scope.ServiceProvider.GetRequiredService<ITerminologyService>();
            var entries = service.GetAll().Where(entry => change.ContainsKey(entry.Key))
                .Select(entry => new TerminologyEntry
                {
                    Id = entry.Id, Key = entry.Key, Description = entry.Description, DefaultValue = entry.DefaultValue, Value = change[entry.Key],
                })
                .ToList();
            return await service.UpdateTerminology(entries);
        }

        // --- Then ---

        private static void ThenTheRenameIsDone(LevelWriteOutcome outcome)
            => Assert.That(outcome, Is.InstanceOf<LevelWriteOutcome.Done>(),
                $"WHAT: the rename answered {outcome}. WHY: four non-empty names for a level that exists are a valid rename. HOW: save it and answer Done.");

        private static void ThenTheRenameIsRefusedNaming(LevelWriteOutcome outcome, IReadOnlyList<string> fields)
        {
            Assert.That(outcome, Is.InstanceOf<LevelWriteOutcome.NameMissing>(),
                $"WHAT: a rename leaving [{string.Join(", ", fields)}] empty answered {outcome}. WHY: a level needs all four names. HOW: answer NameMissing.");
            if (outcome is LevelWriteOutcome.NameMissing missing)
            {
                Assert.That(missing.Fields, Is.EquivalentTo(fields),
                    $"WHAT: the refusal named [{string.Join(", ", missing.Fields)}], expected [{string.Join(", ", fields)}]. WHY: the admin fixes every "
                    + "empty field at once only if each is named. HOW: list every field that is empty or blank after trimming.");
            }
        }

        private static void ThenTerminologyIsRefusedNaming(TerminologyUpdateOutcome outcome, IReadOnlyList<string> keys)
        {
            Assert.That(outcome, Is.InstanceOf<TerminologyUpdateOutcome.KeysNameALevel>(),
                $"WHAT: a Terminology change holding [{string.Join(", ", keys)}] answered {outcome}. WHY: the levels own these words now. HOW: refuse the change.");
            if (outcome is TerminologyUpdateOutcome.KeysNameALevel refused)
            {
                Assert.That(refused.Keys, Is.EquivalentTo(keys),
                    $"WHAT: the refusal named [{string.Join(", ", refused.Keys)}], expected [{string.Join(", ", keys)}]. WHY: a caller removes every "
                    + "such word at once only if each is named. HOW: list every key in the change that names a level.");
            }
        }

        private static void ThenTheLevelsAre(IReadOnlyList<LevelView> levels, params LevelView[] expected)
            => Assert.That(levels, Is.EqualTo(expected),
                $"WHAT: the levels read [{string.Join("; ", levels)}], expected [{string.Join("; ", expected)}]. WHY: the Levels box shows what this "
                + "read answers. HOW: store the names the rename saved, and only those.");

        private static void ThenTerminologyShows(Dictionary<string, string> shown, Dictionary<string, string> expected)
            => Assert.That(TheEightKeys.ToDictionary(key => key, key => shown[key]), Is.EquivalentTo(expected),
                $"WHAT: Terminology shows [{Show(shown)}]. WHY: every screen other than the Levels box reads its words from Terminology. "
                + "HOW: answer the eight structure words from the levels.");

        private void ThenTheTerminologyRowsOfLevelOneHold(params string[] words)
        {
            var stored = TerminologyStored();
            Assert.That(TheEightKeys[..4].Select(key => stored[key]).ToArray(), Is.EqualTo(words),
                $"WHAT: the Terminology rows of level 1 hold [{string.Join(", ", TheEightKeys[..4].Select(key => stored[key]))}]. WHY: a previous release "
                + "rolled back to reads the words from these rows, and must show the same words. HOW: write the four rows of the level on a rename.");
        }

        private void ThenNothingChanged(IReadOnlyList<LevelView> levelsBefore, Dictionary<string, string> terminologyBefore)
        {
            using var _ = Assert.EnterMultipleScope();
            Assert.That(LevelsRead().GetAwaiter().GetResult(), Is.EqualTo(levelsBefore),
                "WHAT: a refused rename changed the levels. WHY: a refusal saves nothing. HOW: decide before writing.");
            Assert.That(TerminologyShown(), Is.EquivalentTo(terminologyBefore),
                "WHAT: a refused rename changed what Terminology shows. WHY: a refusal saves nothing. HOW: write the rows only after the rename is decided.");
        }

        private void ThenTheLevelsAnnouncedAre(LevelId[] levels)
            => Assert.That(announced.Levels, Is.EqualTo(levels),
                $"WHAT: the levels announced as renamed are [{string.Join(", ", announced.Levels)}], expected [{string.Join(", ", levels)}]. WHY: "
                + "whoever reacts to a rename counts one per saved rename and none for a refused one. HOW: publish LevelRenamed once, after the save.");

        // --- Reading ---

        private async Task<IReadOnlyList<LevelView>> LevelsRead()
        {
            using var scope = harness.NewScope();
            var read = await scope.ServiceProvider.GetRequiredService<IOrganisationStructureQuery>().Structure(CancellationToken.None);
            return read is StructureRead.Migrated migrated
                ? migrated.Structure.Levels
                : throw new InvalidOperationException($"The levels read answers {read} after the start-up step.");
        }

        /// <summary>Each word as a screen shows it: the answered value, or the default word where the value is empty.</summary>
        private Dictionary<string, string> TerminologyShown()
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<ITerminologyService>().GetAll()
                .ToDictionary(entry => entry.Key, entry => string.IsNullOrEmpty(entry.Value) ? entry.DefaultValue : entry.Value);
        }

        private Dictionary<string, string> TerminologyStored()
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<ITerminologyStore>().AllById().ToDictionary(entry => entry.Key, entry => entry.Value);
        }

        private static string Show(IReadOnlyDictionary<string, string> words) => string.Join(", ", words.Select(word => $"{word.Key}={word.Value}"));

        public sealed record EmptyFieldsCase(LevelNames Names, IReadOnlyList<string> EmptyFields, string LeftAs)
        {
            public override string ToString() => $"[{string.Join(", ", EmptyFields)}] left as '{LeftAs}'";
        }

        public sealed record RenameCase(LevelId Level, LevelNames Names, IReadOnlyDictionary<string, string> RowsBefore)
        {
            public override string ToString()
                => $"{Level} renamed to ['{Names.UnitSingular}', '{Names.UnitPlural}', '{Names.ItemSingular}', '{Names.ItemPlural}'], rows before [{Show(RowsBefore)}]";
        }

        public sealed record TerminologyCase(Dictionary<string, string> Change)
        {
            public override string ToString() => $"change [{Show(Change)}]";
        }
    }

    /// <summary>Every level announced as renamed, in the order it was announced.</summary>
    internal sealed class LevelsRenamedSeen : IDomainEventHandler<LevelRenamed>
    {
        private readonly List<LevelId> levels = [];

        private readonly Lock guard = new();

        public IReadOnlyList<LevelId> Levels
        {
            get
            {
                lock (guard)
                {
                    return [.. levels];
                }
            }
        }

        public Task HandleAsync(LevelRenamed domainEvent, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(domainEvent);
            lock (guard)
            {
                levels.Add(domainEvent.Level);
            }

            return Task.CompletedTask;
        }
    }

    /// <summary>
    /// The real structure store, where another System Admin renames level 1 to Crew, Crews, Job, Jobs right after the
    /// first admin's rename has read the structure, once.
    /// </summary>
    internal sealed class AnotherAdminRenamesInBetween(IOrganisationStructureStore real, IServiceScopeFactory scopes, TheOtherAdmin otherAdmin) : IOrganisationStructureStore
    {
        public Task<OrganisationStructure?> Load(CancellationToken cancellationToken) => real.Load(cancellationToken);

        public Task Save(OrganisationStructure structure, CancellationToken cancellationToken) => real.Save(structure, cancellationToken);

        public async Task<StructureForChange?> LoadForChange(CancellationToken cancellationToken)
        {
            var read = await real.LoadForChange(cancellationToken);
            if (otherAdmin.TakesTheirTurn())
            {
                using var scope = scopes.CreateScope();
                var otherAdmins = new OrganisationStructureStore(scope.ServiceProvider.GetRequiredService<LighthouseAppContext>());
                var structure = await otherAdmins.Load(cancellationToken)
                    ?? throw new InvalidOperationException("The start-up step built no levels, so the other admin has nothing to rename.");
                structure.Rename(LevelId.Team, new TermPair("Crew", "Crews"), new TermPair("Job", "Jobs"));
                await otherAdmins.Save(structure, cancellationToken);
            }

            return read;
        }

        public Task<bool> SaveIfUnchanged(StructureForChange change, CancellationToken cancellationToken) => real.SaveIfUnchanged(change, cancellationToken);
    }

    /// <summary>A second System Admin, who renames level 1 once when told to, between another admin's read and save.</summary>
    internal sealed class TheOtherAdmin
    {
        private int renamesLeft;

        public void WillRenameLevelOneOnce() => Interlocked.Exchange(ref renamesLeft, 1);

        public bool TakesTheirTurn() => Interlocked.Decrement(ref renamesLeft) >= 0;
    }
}
