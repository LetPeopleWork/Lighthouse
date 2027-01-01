using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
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
    /// Any signed-in user reads the levels Lighthouse holds, in the organisation's own words and in their order, and
    /// Terminology answers the same eight words the levels hold (law L10), also for a word whose Terminology row was
    /// left empty. Before the start-up step has built the levels, the read says so instead of answering no levels.
    /// </summary>
    [TestFixture]
    public class LevelsShownTest
    {
        private const int Seed = 6474;

        private const int Cases = 100;

        private const string Alphabet = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789 éèàüöäçñÉÜÅø";

        private static readonly string[] TheEightKeys = ["team", "teams", "workItem", "workItems", "portfolio", "portfolios", "feature", "features"];

        private ServicePortHarness harness = null!;

        [SetUp]
        public void SetUp() => harness = new ServicePortHarness(services =>
        {
            services.AddScoped<ITerminologyStore, TerminologyStore>();
            services.AddScoped<TerminologySeeder>();
            services.AddScoped<ITerminologyService, TerminologyService>();
            services.AddScoped<SetUpLicence>();
            services.TryAddSingleton(Mock.Of<ILicenseService>(licence => licence.CanUsePremiumFeatures()));
            services.AddOrganisationStructure();
        });

        [TearDown]
        public void TearDown() => harness.Dispose();

        [Test]
        public async Task The_levels_read_in_their_order_with_the_words_the_organisation_gave_them()
        {
            await GivenTheApplicationHasStarted();
            await GivenLevelOneIsNamed(new LevelNames("Squad", "Squads", "Task", "Tasks"), andLevelTwo: null);

            var read = await WhenTheLevelsAreRead();

            ThenTheLevelsAre(read,
                new LevelView(LevelId.Team, 1, "Squad", "Squads", "Task", "Tasks"),
                new LevelView(LevelId.Portfolio, 2, "Portfolio", "Portfolios", "Feature", "Features"));
        }

        [Test]
        public async Task Before_the_levels_are_built_the_read_says_they_are_not_built_rather_than_answering_no_levels()
        {
            var read = await WhenTheLevelsAreRead();

            Assert.That(read, Is.InstanceOf<StructureRead.NotMigrated>(),
                $"Before the start-up step has run, the levels read answers {read}. It must say the levels are not built yet, so the "
                + "Levels box shows its failure look rather than an organization with no levels; the start-up step builds them.");
        }

        /// <summary>L10: the levels and Terminology answer the eight structure words name for name, whatever the rows hold.</summary>
        [TestCaseSource(nameof(RenamedLevels))]
        public async Task Terminology_answers_each_structure_word_as_the_levels_name_it(LevelsCase example)
        {
            await GivenTheApplicationHasStarted();
            await GivenLevelOneIsNamed(example.LevelOne, andLevelTwo: example.LevelTwo);
            await GivenTheTerminologyRowsHold(example.Rows);

            var read = await WhenTheLevelsAreRead();
            var answered = WhenTerminologyIsRead();

            ThenTerminologyAndTheLevelsAnswerTheSameWords(example, read, answered);
        }

        private static IEnumerable<TestCaseData> RenamedLevels()
        {
            var random = new Random(Seed);
            for (var number = 0; number < Cases; number++)
            {
                var levelOne = new LevelNames(AName(random), AName(random), AName(random), AName(random));
                var levelTwo = new LevelNames(AName(random), AName(random), AName(random), AName(random));

                // The first case leaves every row empty, the case that hides a rename when an empty row is answered empty.
                var rows = TheEightKeys.ToDictionary(key => key, key => number == 0 || random.Next(2) == 0 ? string.Empty : AName(random));
                var example = new LevelsCase(levelOne, levelTwo, rows);
                yield return new TestCaseData(example).SetArgDisplayNames($"seed {Seed} case {number}: {example}");
            }
        }

        private static string AName(Random random)
        {
            var length = random.Next(1, 41);
            var name = new string([.. Enumerable.Range(0, length).Select(_ => Alphabet[random.Next(Alphabet.Length)])]).Trim();
            return name.Length == 0 ? "x" : name;
        }

        private async Task GivenTheApplicationHasStarted()
        {
            using var scope = harness.NewScope();
            await scope.ServiceProvider.GetRequiredService<TerminologySeeder>().Seed();
            foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
            {
                await seeder.Seed();
            }
        }

        private async Task GivenLevelOneIsNamed(LevelNames levelOne, LevelNames? andLevelTwo)
        {
            using var scope = harness.NewScope();
            var store = scope.ServiceProvider.GetRequiredService<IOrganisationStructureStore>();
            var structure = await store.Load(CancellationToken.None)
                ?? throw new InvalidOperationException("The start-up step built no levels, so there is nothing to rename.");

            Assert.That(structure.Rename(LevelId.Team, new TermPair(levelOne.UnitSingular, levelOne.UnitPlural), new TermPair(levelOne.ItemSingular, levelOne.ItemPlural)),
                Is.InstanceOf<RenameOutcome.Renamed>(), "Setting up the scenario: level 1 could not be renamed.");
            if (andLevelTwo is not null)
            {
                Assert.That(structure.Rename(LevelId.Portfolio, new TermPair(andLevelTwo.UnitSingular, andLevelTwo.UnitPlural), new TermPair(andLevelTwo.ItemSingular, andLevelTwo.ItemPlural)),
                    Is.InstanceOf<RenameOutcome.Renamed>(), "Setting up the scenario: level 2 could not be renamed.");
            }

            await store.Save(structure, CancellationToken.None);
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

        private async Task<StructureRead> WhenTheLevelsAreRead()
        {
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<IOrganisationStructureQuery>().Structure(CancellationToken.None);
        }

        private Dictionary<string, string> WhenTerminologyIsRead()
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<ITerminologyService>().GetAll()
                .Where(entry => TheEightKeys.Contains(entry.Key))
                .ToDictionary(entry => entry.Key, entry => entry.Value);
        }

        private static void ThenTheLevelsAre(StructureRead read, params LevelView[] expected)
        {
            Assert.That(read, Is.InstanceOf<StructureRead.Migrated>(),
                $"The levels read answers {read} after the start-up step. It must answer the levels it built.");

            var levels = ((StructureRead.Migrated)read).Structure.Levels;
            Assert.That(levels, Is.EqualTo(expected),
                $"The levels read [{string.Join("; ", levels)}], expected [{string.Join("; ", expected)}]. The Levels box shows what this read "
                + "answers, so it must give every level in ordinal order with the unit and item names the level holds, not the default words.");
        }

        private static void ThenTerminologyAndTheLevelsAnswerTheSameWords(LevelsCase example, StructureRead read, Dictionary<string, string> answered)
        {
            Assert.That(read, Is.InstanceOf<StructureRead.Migrated>(), $"The levels read answers {read} after the start-up step.");
            var levels = ((StructureRead.Migrated)read).Structure.Levels;
            var fromTheLevels = WordsOf(levels.Single(level => level.Ordinal == 1), levels.Single(level => level.Ordinal == 2));
            var named = example.Words();

            using var _ = Assert.EnterMultipleScope();
            Assert.That(fromTheLevels, Is.EquivalentTo(named),
                $"For {example} the levels read [{Show(fromTheLevels)}], expected the names they were given [{Show(named)}].");
            Assert.That(answered, Is.EquivalentTo(fromTheLevels),
                $"For {example} Terminology answers [{Show(answered)}] while the levels read [{Show(fromTheLevels)}]. The levels own the eight "
                + "structure words, so Terminology must answer each from its level, also where the row is empty; otherwise a screen falls "
                + "back to the default word and hides a rename.");
        }

        private static Dictionary<string, string> WordsOf(LevelView one, LevelView two) => new()
        {
            ["team"] = one.UnitSingular,
            ["teams"] = one.UnitPlural,
            ["workItem"] = one.ItemSingular,
            ["workItems"] = one.ItemPlural,
            ["portfolio"] = two.UnitSingular,
            ["portfolios"] = two.UnitPlural,
            ["feature"] = two.ItemSingular,
            ["features"] = two.ItemPlural,
        };

        private static string Show(IReadOnlyDictionary<string, string> words) => string.Join(", ", words.Select(word => $"{word.Key}={word.Value}"));

        public sealed record LevelNames(string UnitSingular, string UnitPlural, string ItemSingular, string ItemPlural);

        public sealed record LevelsCase(LevelNames LevelOne, LevelNames LevelTwo, IReadOnlyDictionary<string, string> Rows)
        {
            public Dictionary<string, string> Words() => WordsOf(
                new LevelView(LevelId.Team, 1, LevelOne.UnitSingular, LevelOne.UnitPlural, LevelOne.ItemSingular, LevelOne.ItemPlural),
                new LevelView(LevelId.Portfolio, 2, LevelTwo.UnitSingular, LevelTwo.UnitPlural, LevelTwo.ItemSingular, LevelTwo.ItemPlural));

            public override string ToString()
                => $"level 1 [{LevelOne}], level 2 [{LevelTwo}], rows [{string.Join(", ", Rows.Select(row => $"{row.Key}='{row.Value}'"))}]";
        }
    }
}
