using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Startup;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Lighthouse.Backend.Tests.Acceptance.OneStructure
{
    /// <summary>
    /// A System Admin copies the item type mapping of one connection onto another connection to the same kind of tracker,
    /// after seeing what the copy would do. The copy replaces the target's list on each level with the source's, in the
    /// source's order and spelling, narrows the Teams that read a type the target loses, marks a Team left with none as
    /// needing a type and asks for the data of those Teams to be fetched again; a copy decided on an outdated view,
    /// across tracker kinds or onto the connection itself changes nothing.
    ///
    /// The installation is an upgraded one with two Jira connections. The source lists Story, Bug, Task on its Team
    /// level (from Source Team) and Epic, Initiative on its Portfolio level. The target lists Story, Spike, Bug on its
    /// Team level (Platform Team ticks Story and Spike, Ops Team ticks Spike only) and Epic on its Portfolio level.
    /// An Azure DevOps connection and two Linear connections hold no unit.
    /// </summary>
    [TestFixture]
    public class CopyMappingTest
    {
        private const int NoSuchTarget = 9001;

        private const int NoSuchSource = 9002;

        private const string Source = "source.atlassian.net";

        private const string Target = "target.atlassian.net";

        private const string AzureDevOps = "dev.azure.com/letpeoplework";

        private const string LinearOne = "linear.app/one";

        private const string LinearTwo = "linear.app/two";

        private const string SourceTeam = "Source Team";

        private const string PlatformTeam = "Platform Team";

        private const string OpsTeam = "Ops Team";

        private static readonly LevelId TeamLevel = LevelId.Team;

        private static readonly LevelId PortfolioLevel = LevelId.Portfolio;

        private const string TheTargetBefore = "Team (2 units): Story, Spike, Bug | Portfolio (0 units): Epic";

        private static readonly string[] JustStory = ["Story"];

        private static readonly string[] StoryAndSpike = ["Story", "Spike"];

        private static readonly string[] JustSpike = ["Spike"];

        private static readonly string[] TeamSpikeOnly = ["Team: Spike"];

        private ServicePortHarness harness = null!;

        private FetchShapeChangesSeen fetchShapes = null!;

        [SetUp]
        public void SetUp()
        {
            fetchShapes = new FetchShapeChangesSeen();
            var queue = new QueueThatRunsAtOnce();
            var seen = fetchShapes;
            harness = new ServicePortHarness(services =>
            {
                UnitServicesAsTheProductBuildsThem.Register(services, [], queue, new UnitEventsSeen(), new ForecastsAskedFor());
                services.AddSingleton<IDomainEventHandler<ConnectionFetchShapeChanged>>(seen);
            });
            queue.RunIn(harness.NewScope);
        }

        [TearDown]
        public void TearDown() => harness.Dispose();

        [Test]
        public async Task The_preview_shows_each_levels_new_list_the_removed_types_and_the_Teams_that_stop_reading()
        {
            await GivenTwoJiraConnectionsHaveStarted();

            var preview = await WhenTheCopyIsPreviewed(Target, Source);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(DescribeLevels(preview), Is.EqualTo("Team: Story, Bug, Task | Portfolio: Epic, Initiative"),
                $"WHAT: the preview shows the lists [{DescribeLevels(preview)}] after the copy. WHY: the admin sees, per level, what the target will list once it has the source's list in the source's order and spelling. "
                + "HOW: answer the source's list for each level in level order.");
            Assert.That(preview.Removed.Select(removed => $"{removed.Level}: {removed.Type}"), Is.EqualTo(TeamSpikeOnly),
                $"WHAT: the preview names the removed types [{string.Join(", ", preview.Removed.Select(removed => $"{removed.Level}: {removed.Type}"))}]. WHY: only Spike is listed by the target and not by the source; Epic and Story stay. "
                + "HOW: name every type the target lists that the source does not, with its level, in the target's spelling.");
            Assert.That(preview.StopReading.Select(unit => unit.Unit), Is.EquivalentTo(new[] { UnitId.ForTeam(TeamNamed(PlatformTeam)), UnitId.ForTeam(TeamNamed(OpsTeam)) }),
                $"WHAT: the Teams that stop reading are [{string.Join(", ", preview.StopReading.Select(unit => unit.Name))}]. WHY: the admin confirms the copy for exactly the units that lose a type. HOW: name every unit that ticks a removed type, by number.");
            Assert.That(preview.StopReading.Select(unit => $"{unit.Name}: {string.Join(", ", unit.Types)}").Order(), Is.EqualTo(new[] { $"{OpsTeam}: Spike", $"{PlatformTeam}: Spike" }),
                "WHAT: the types each Team stops reading differ from what the target loses. WHY: the admin reads which type each Team loses. HOW: list the removed types each unit ticks.");
            Assert.That(preview.LeftWithNone.Select(unit => unit.Name), Is.EqualTo(new[] { OpsTeam }),
                $"WHAT: the Teams left with no type are [{string.Join(", ", preview.LeftWithNone.Select(unit => unit.Name))}]. WHY: a Jira Team with no type fetches nothing, so only Ops Team (Spike only) is told it waits for a type; Platform Team keeps Story. "
                + "HOW: name the units whose every type the copy removes.");
            Assert.That(preview.AlreadyTheSame, Is.False,
                "WHAT: the preview says the mapping is already the same. WHY: the lists differ, so the copy changes something. HOW: compare the lists level by level.");
            Assert.That(preview.TargetVersion, Is.Not.Empty.And.Not.EqualTo(preview.SourceVersion),
                "WHAT: the preview answered no distinct versions. WHY: the copy sends back the version of each mapping it was decided on. HOW: answer the version of the target and of the source.");
        }

        [Test]
        public async Task The_copy_makes_the_target_list_what_the_source_lists_on_both_levels_and_leaves_the_source_as_it_was()
        {
            await GivenTwoJiraConnectionsHaveStarted();
            var sourceBefore = Describe(await MappingOf(Source));
            var preview = await GivenTheAdminPreviewedTheCopy();

            var outcome = await WhenTheAdminCopies(preview);

            using var _ = Assert.EnterMultipleScope();
            ThenTheCopyIsDone(outcome);
            Assert.That(Describe(await MappingOf(Target)), Is.EqualTo("Team (2 units): Story, Bug, Task | Portfolio (0 units): Epic, Initiative"),
                "WHAT: the target does not list what the source lists after the copy. WHY: a copy replaces each level (a removal plus an add) instead of merging, so Spike goes and Task and Initiative come, in the source's order. "
                + "HOW: replace each level's list with the source's.");
            Assert.That(Describe(await MappingOf(Source)), Is.EqualTo(sourceBefore),
                "WHAT: the copy changed the source mapping. WHY: only the target is written. HOW: read the source, never write it.");
        }

        [Test]
        public async Task Copying_a_mapping_from_another_connection_leaves_the_source_connections_mapping_unchanged()
        {
            await GivenTwoJiraConnectionsHaveStarted();
            var sourceBefore = await MappingOf(Source);
            var preview = await GivenTheAdminPreviewedTheCopy();

            await WhenTheAdminCopies(preview);

            Assert.That(Describe(await MappingOf(Source)), Is.EqualTo(Describe(sourceBefore)),
                "WHAT: the copy changed the types the source connection lists per level. WHY: only the target is written. HOW: read the source, never write it.");
        }

        [Test]
        public async Task The_copy_narrows_the_Teams_that_read_a_removed_type_marks_the_one_left_with_none_and_asks_for_their_data_again()
        {
            await GivenTwoJiraConnectionsHaveStarted();
            var preview = await GivenTheAdminPreviewedTheCopy();

            var outcome = await WhenTheAdminCopies(preview);

            using var _ = Assert.EnterMultipleScope();
            ThenTheCopyIsDone(outcome);
            await ThenTheTeamReads(PlatformTeam, JustStory, needsItemTypes: false);
            await ThenTheTeamReads(OpsTeam, [], needsItemTypes: true);
            await ThenTheTeamReads(SourceTeam, ["Story", "Bug", "Task"], needsItemTypes: false);
            Assert.That(fetchShapes.Seen, Is.EqualTo(new[] { $"{ConnectionNamed(Target)}: Teams [{string.Join(", ", new[] { TeamNamed(PlatformTeam), TeamNamed(OpsTeam) }.Order())}], Portfolios []" }),
                $"WHAT: the copy announced [{string.Join("; ", fetchShapes.Seen)}]. WHY: the two narrowed Teams must fetch again with their new types, in one announcement, and no other unit. "
                + "HOW: after the copy commits, publish one ConnectionFetchShapeChanged naming exactly the narrowed units.");
        }

        [Test]
        public async Task After_a_copy_a_Portfolio_naming_a_type_the_copied_list_does_not_hold_is_refused_and_a_second_preview_is_already_the_same()
        {
            await GivenTwoJiraConnectionsHaveStarted();
            ThenTheCopyIsDone(await WhenTheAdminCopies(await GivenTheAdminPreviewedTheCopy()));

            var outcome = await WhenAPortfolioIsCreated("Checkout", Target, "Theme");
            var again = await WhenTheCopyIsPreviewed(Target, Source);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(outcome, Is.InstanceOf<UnitSaveOutcome.ItemTypeNotMapped>().With.Property(nameof(UnitSaveOutcome.ItemTypeNotMapped.Type)).EqualTo("Theme"),
                $"WHAT: creating a Portfolio reading Theme after the copy answered {outcome}. WHY: a copy makes both levels the admin's, so a unit can no longer add a type to them. HOW: write every copied level as written by the admin.");
            Assert.That(again.AlreadyTheSame, Is.True,
                "WHAT: a second preview of the same source does not say the mapping is already the same. WHY: the target lists exactly what the source lists. HOW: report no change when every level equals the source's.");
        }

        [Test]
        public async Task A_copy_when_the_mapping_is_already_the_same_changes_nothing_and_asks_for_nothing()
        {
            await GivenTwoJiraConnectionsHaveStarted();
            ThenTheCopyIsDone(await WhenTheAdminCopies(await GivenTheAdminPreviewedTheCopy()));
            var same = await GivenTheAdminPreviewedTheCopy();
            var before = Describe(await MappingOf(Target));
            var announced = fetchShapes.Seen.Count;

            var outcome = await WhenTheAdminCopies(same);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(outcome, Is.InstanceOf<MappingWriteOutcome.AlreadyTheSame>(),
                $"WHAT: copying a mapping that is already the same answered {outcome}. WHY: the dialog says so and disables Copy. HOW: answer AlreadyTheSame before writing.");
            Assert.That(Describe(await MappingOf(Target)), Is.EqualTo(before), "WHAT: the refused copy changed the target. WHY: a refused write writes nothing. HOW: refuse before writing.");
            Assert.That(fetchShapes.Seen, Has.Count.EqualTo(announced),
                "WHAT: the refused copy announced a change of what units fetch. WHY: nothing was narrowed. HOW: publish nothing when nothing changed.");
        }

        [Test]
        public async Task A_type_the_copy_puts_on_both_levels_is_allowed_and_flagged_on_both_in_the_preview_and_the_target()
        {
            await GivenTwoJiraConnectionsHaveStarted();
            await GivenAnAdminAdded(Source, PortfolioLevel, "story");
            var preview = await GivenTheAdminPreviewedTheCopy();

            var outcome = await WhenTheAdminCopies(preview);

            using var _ = Assert.EnterMultipleScope();
            ThenTheCopyIsDone(outcome);
            Assert.That(DescribeFlags(preview.Levels), Is.EqualTo("Team: Story (on both levels), Bug, Task | Portfolio: Epic, Initiative, story (on both levels)"),
                $"WHAT: the preview flags [{DescribeFlags(preview.Levels)}]. WHY: the source lists Story on the Team level and story on the Portfolio level, which is one type on both levels, allowed but warned about. HOW: flag a type both levels list, whatever its case.");
            Assert.That(Describe(await MappingOf(Target)), Is.EqualTo("Team (2 units): Story (on both levels), Bug, Task | Portfolio (0 units): Epic, Initiative, story (on both levels)"),
                "WHAT: the target after the copy does not carry the two-level flag. WHY: the copy is not refused for a type on both levels; the tab warns about it. HOW: copy it and flag it as the read does.");
        }

        /// <summary>Each refused preview and copy names its reason and writes nothing.</summary>
        [TestCaseSource(nameof(RefusedCopies))]
        public async Task A_refused_copy_changes_nothing(RefusedCopy copy)
        {
            await GivenTwoJiraConnectionsHaveStarted();
            var before = Describe(await MappingOf(Target));

            var preview = await ReadTheCopyPreview(copy.Target, copy.From);
            var outcome = await WhenTheAdminCopiesBlind(copy.Target, copy.From);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(preview.GetType(), Is.EqualTo(copy.ExpectedPreview),
                $"WHAT: previewing {copy.Name} answered {preview}. WHY: the admin must learn why there is nothing to preview. HOW: answer {copy.ExpectedPreview.Name}.");
            Assert.That((preview as CopyPreviewRead.ConnectionNotFound)?.ConnectionId, Is.EqualTo((copy.ExpectedWrite as MappingWriteOutcome.ConnectionNotFound)?.ConnectionId),
                $"WHAT: previewing {copy.Name} named another connection as missing. WHY: the admin must know which connection to pick again. HOW: name the target when it is missing, else the source.");
            Assert.That(outcome, Is.EqualTo(copy.ExpectedWrite),
                $"WHAT: copying {copy.Name} answered {outcome}. WHY: the admin must learn why the copy was refused. HOW: answer {copy.ExpectedWrite}.");
            Assert.That(Describe(await MappingOf(Target)), Is.EqualTo(before), "WHAT: the refused copy changed the target. WHY: a refused write writes nothing. HOW: refuse before writing.");
            await ThenTheTeamReads(PlatformTeam, StoryAndSpike, needsItemTypes: false);
            Assert.That(fetchShapes.Seen, Is.Empty, "WHAT: the refused copy announced a change of what units fetch. WHY: no unit was narrowed. HOW: publish nothing.");
        }

        private static IEnumerable<TestCaseData> RefusedCopies()
        {
            yield return Refused("a mapping from the same connection", Target, Target, typeof(CopyPreviewRead.SameConnection), new MappingWriteOutcome.SameConnection());
            yield return Refused("a mapping from an Azure DevOps connection onto a Jira one", Target, AzureDevOps, typeof(CopyPreviewRead.DifferentTrackerKind), new MappingWriteOutcome.DifferentTrackerKind());
            yield return Refused("a mapping onto a connection that does not exist", null, Source, typeof(CopyPreviewRead.ConnectionNotFound), new MappingWriteOutcome.ConnectionNotFound(NoSuchTarget));
            yield return Refused("a mapping from a connection that does not exist", Target, null, typeof(CopyPreviewRead.ConnectionNotFound), new MappingWriteOutcome.ConnectionNotFound(NoSuchSource));
            yield return Refused("a mapping between two connections that do not exist", null, null, typeof(CopyPreviewRead.ConnectionNotFound), new MappingWriteOutcome.ConnectionNotFound(NoSuchTarget));
            yield return Refused("a mapping between two Linear connections, which map no types", LinearOne, LinearTwo, typeof(CopyPreviewRead.ConnectorUsesNoItemTypes), new MappingWriteOutcome.ConnectorUsesNoItemTypes());
        }

        private static TestCaseData Refused(string name, string? target, string? from, Type expectedPreview, MappingWriteOutcome expectedWrite)
            => new TestCaseData(new RefusedCopy(name, target, from, expectedPreview, expectedWrite)).SetName($"A_refused_copy_changes_nothing_when_copying_{name.Replace(' ', '_').Replace(",", string.Empty)}");

        /// <summary>A copy decided on a mapping or readers that have since changed writes nothing.</summary>
        [Test]
        public async Task A_copy_decided_before_the_source_mapping_changed_changes_nothing()
        {
            await GivenTwoJiraConnectionsHaveStarted();
            var preview = await GivenTheAdminPreviewedTheCopy();
            await GivenAnAdminAdded(Source, TeamLevel, "Epic");

            var outcome = await WhenTheAdminCopies(preview);

            await ThenNothingWasCopied(outcome);
        }

        [Test]
        public async Task A_copy_decided_before_the_target_mapping_changed_changes_nothing()
        {
            await GivenTwoJiraConnectionsHaveStarted();
            var preview = await GivenTheAdminPreviewedTheCopy();
            await GivenAnAdminAdded(Target, TeamLevel, "Task");

            var outcome = await WhenTheAdminCopies(preview);

            await ThenNothingWasCopied(outcome, "Team (2 units): Story, Spike, Bug, Task | Portfolio (0 units): Epic");
        }

        [Test]
        public async Task A_copy_confirmed_for_fewer_Teams_than_stop_reading_changes_nothing()
        {
            await GivenTwoJiraConnectionsHaveStarted();
            var preview = await GivenTheAdminPreviewedTheCopy();
            var opsOnly = preview.StopReading.Where(unit => unit.Name == OpsTeam).Select(unit => unit.Unit).ToList();

            var outcome = await WhenTheAdminCopies(preview, opsOnly);

            await ThenNothingWasCopied(outcome);
        }

        /// <summary>
        /// Copy replaces every level with the source's list in its order and spelling, and a second copy of the same
        /// source is already the same, whatever case the two mappings spell their types in and however many types a
        /// level lists, none included.
        /// </summary>
        [TestCaseSource(nameof(Seeds))]
        public void Copy_replaces_every_level_with_the_source_list_and_a_second_copy_is_already_the_same_for_the_seed(int seed)
        {
            var random = new Random(seed);
            var target = AMapping(random, 1, forceDifferentCaseOf: null);
            var source = AMapping(random, 2, forceDifferentCaseOf: seed % 3 == 0 ? target : null, emptyPortfolio: seed % 5 == 0);

            foreach (var variant in WithEachTypeDroppedInTurn(source))
            {
                CopyReplacesEveryLevel(target, variant, seed, [LevelId.Team, LevelId.Portfolio]);
                CopyReplacesEveryLevel(target, variant, seed, [LevelId.Team]);
                CopyReplacesEveryLevel(Respelled(variant), variant, seed, [LevelId.Team, LevelId.Portfolio]);
                CopyReplacesEveryLevel(Reordered(variant), variant, seed, [LevelId.Team, LevelId.Portfolio]);
            }
        }

        private static ConnectionMapping Respelled(ConnectionMapping mapping)
            => ConnectionMapping.From(3, new Dictionary<LevelId, IReadOnlyList<string>>
            {
                [LevelId.Team] = [.. mapping.TypesOn(LevelId.Team).Select((type, index) => index == 0 ? FlippedCase(type) : type)],
                [LevelId.Portfolio] = [.. mapping.TypesOn(LevelId.Portfolio).Select((type, index) => index == 0 ? FlippedCase(type) : type)],
            });

        private static ConnectionMapping Reordered(ConnectionMapping mapping)
            => ConnectionMapping.From(3, new Dictionary<LevelId, IReadOnlyList<string>>
            {
                [LevelId.Team] = [.. mapping.TypesOn(LevelId.Team).Reverse()],
                [LevelId.Portfolio] = [.. mapping.TypesOn(LevelId.Portfolio).Reverse()],
            });

        private static string FlippedCase(string type)
            => string.Equals(type, type.ToUpperInvariant(), StringComparison.Ordinal) ? type.ToLowerInvariant() : type.ToUpperInvariant();

        private static IEnumerable<int> Seeds() => Enumerable.Range(1, 200);

        private static readonly string[] TypePool = ["Story", "Bug", "Task", "Spike", "Epic", "Initiative", "Feature", "Theme"];

        private static ConnectionMapping AMapping(Random random, int connectionId, ConnectionMapping? forceDifferentCaseOf, bool emptyPortfolio = false)
        {
            var team = ATypeList(random, emptyPortfolio ? 3 : random.Next(0, 7));
            var portfolio = emptyPortfolio ? [] : ATypeList(random, random.Next(0, 7));
            if (forceDifferentCaseOf is not null && forceDifferentCaseOf.TypesOn(LevelId.Team).Count > 0)
            {
                var shared = forceDifferentCaseOf.TypesOn(LevelId.Team)[0];
                var flipped = string.Equals(shared, shared.ToUpperInvariant(), StringComparison.Ordinal) ? shared.ToLowerInvariant() : shared.ToUpperInvariant();
                team = [flipped, .. team.Where(type => !string.Equals(type, shared, StringComparison.OrdinalIgnoreCase))];
            }

            return ConnectionMapping.From(connectionId, new Dictionary<LevelId, IReadOnlyList<string>> { [LevelId.Team] = team, [LevelId.Portfolio] = portfolio });
        }

        private static List<string> ATypeList(Random random, int count)
            => [.. TypePool.OrderBy(_ => random.Next()).Take(count).Select(type => random.Next(3) switch { 0 => type.ToUpperInvariant(), 1 => type.ToLowerInvariant(), _ => type })];

        private static IEnumerable<ConnectionMapping> WithEachTypeDroppedInTurn(ConnectionMapping source)
        {
            yield return source;
            foreach (var level in new[] { LevelId.Team, LevelId.Portfolio })
            {
                var types = source.TypesOn(level);
                for (var index = 0; index < types.Count; index++)
                {
                    var without = types.Where((_, other) => other != index).ToList();
                    yield return ConnectionMapping.From(source.ConnectionId, new Dictionary<LevelId, IReadOnlyList<string>>
                    {
                        [level] = without,
                        [level == LevelId.Team ? LevelId.Portfolio : LevelId.Team] = source.TypesOn(level == LevelId.Team ? LevelId.Portfolio : LevelId.Team),
                    });
                }
            }
        }

        private static void CopyReplacesEveryLevel(ConnectionMapping target, ConnectionMapping source, int seed, LevelId[] levels)
        {
            var sourceBefore = levels.ToDictionary(level => level, level => source.TypesOn(level).ToArray());
            var untouched = new[] { LevelId.Team, LevelId.Portfolio }.Except(levels).ToDictionary(level => level, level => target.TypesOn(level).ToArray());

            var copy = target.CopyFrom(source, levels);
            var again = copy.Result.CopyFrom(source, levels);

            using var _ = Assert.EnterMultipleScope();
            foreach (var level in levels)
            {
                Assert.That(copy.Result.TypesOn(level), Is.EqualTo(sourceBefore[level]),
                    $"WHAT: with seed {seed}, the copied {level} level lists [{string.Join(", ", copy.Result.TypesOn(level))}], expected the source's [{string.Join(", ", sourceBefore[level])}]. "
                    + "WHY: a copy replaces a level with the source's list in the source's order and spelling, never merges and never keeps the target's spelling. HOW: take the source's list as it is.");
                Assert.That(copy.Result.OriginOf(level), Is.EqualTo(MappingOrigin.WrittenByAdmin),
                    $"WHAT: with seed {seed}, the copied {level} level is not written by the admin. WHY: once an admin copied a level only an admin changes what it lists. HOW: mark every copied level as written by the admin.");
                Assert.That(source.TypesOn(level), Is.EqualTo(sourceBefore[level]), $"WHAT: with seed {seed}, the copy changed the source's {level} list. WHY: only the target is written. HOW: build a new mapping.");
            }

            foreach (var (level, kept) in untouched)
            {
                Assert.That(copy.Result.TypesOn(level), Is.EqualTo(kept), $"WHAT: with seed {seed}, a copy of the other levels changed the {level} list. WHY: a copy takes only the levels it was asked for. HOW: leave the other levels as they are.");
            }

            var removed = levels.SelectMany(level => target.TypesOn(level)
                .Where(type => !source.TypesOn(level).Contains(type, StringComparer.OrdinalIgnoreCase)).Select(type => $"{level}: {type}"));
            Assert.That(copy.Removed.Select(each => $"{each.Level}: {each.Type}"), Is.EquivalentTo(removed),
                $"WHAT: with seed {seed}, the removed types are [{string.Join(", ", copy.Removed.Select(each => $"{each.Level}: {each.Type}"))}]. WHY: a type the source lists in another case is respelled, not removed. HOW: name the target's types the source does not list, ignoring case, in the target's spelling.");
            Assert.That(again.IsAlreadyTheSame, Is.True, $"WHAT: with seed {seed}, a second copy of the same source is not reported as already the same. WHY: the target now lists exactly the source's lists. HOW: compare the lists level by level.");
            Assert.That(again.Removed, Is.Empty, $"WHAT: with seed {seed}, a second copy of the same source removes types. WHY: nothing is left to remove. HOW: remove only what the lists differ in.");
            var sameBefore = levels.All(level => target.TypesOn(level).SequenceEqual(source.TypesOn(level), StringComparer.Ordinal));
            Assert.That(copy.IsAlreadyTheSame, Is.EqualTo(sameBefore),
                $"WHAT: with seed {seed}, the first copy reports already the same = {copy.IsAlreadyTheSame}, but the lists are {(sameBefore ? "equal" : "different")} level by level, in spelling and order. "
                + "WHY: a copy that would only respell or reorder a list still changes the target, so Copy stays enabled; only identical lists are the same. HOW: compare each copied level's list with ordinal equality.");
        }

        /// <summary>A target that differs from the source only in the case of a type or in its order still changes, so it is not already the same.</summary>
        [TestCase("a respelled type", "story,Bug", "Story,Bug")]
        [TestCase("a reordered list", "Bug,Story", "Story,Bug")]
        [TestCase("identical lists", "Story,Bug", "Story,Bug")]
        public void A_copy_is_already_the_same_only_when_the_lists_are_identical_in_spelling_and_order(string kind, string targetTypes, string sourceTypes)
        {
            var target = ConnectionMapping.From(1, new Dictionary<LevelId, IReadOnlyList<string>> { [LevelId.Team] = targetTypes.Split(','), [LevelId.Portfolio] = [] });
            var source = ConnectionMapping.From(2, new Dictionary<LevelId, IReadOnlyList<string>> { [LevelId.Team] = sourceTypes.Split(','), [LevelId.Portfolio] = [] });

            var copy = target.CopyFrom(source, [LevelId.Team, LevelId.Portfolio]);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(copy.IsAlreadyTheSame, Is.EqualTo(targetTypes == sourceTypes),
                $"WHAT: copying onto {kind} reports already the same = {copy.IsAlreadyTheSame}. WHY: the copy would change the spelling or order, so it is offered. HOW: report already the same only for ordinally equal lists.");
            Assert.That(copy.Result.TypesOn(LevelId.Team), Is.EqualTo(sourceTypes.Split(',')),
                $"WHAT: copying onto {kind} leaves [{string.Join(", ", copy.Result.TypesOn(LevelId.Team))}]. WHY: the target takes the source's spelling and order. HOW: take the source list as it is.");
        }

        private async Task GivenTwoJiraConnectionsHaveStarted()
        {
            using (var scope = harness.NewScope())
            {
                await scope.ServiceProvider.GetRequiredService<TerminologySeeder>().Seed();
                var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                dbContext.WorkTrackingSystemConnections.AddRange(
                    AConnection(WorkTrackingSystems.Jira, Source),
                    AConnection(WorkTrackingSystems.Jira, Target),
                    AConnection(WorkTrackingSystems.AzureDevOps, AzureDevOps),
                    AConnection(WorkTrackingSystems.Linear, LinearOne),
                    AConnection(WorkTrackingSystems.Linear, LinearTwo));
                await dbContext.SaveChangesAsync();

                var source = dbContext.WorkTrackingSystemConnections.Single(connection => connection.Name == Source).Id;
                var target = dbContext.WorkTrackingSystemConnections.Single(connection => connection.Name == Target).Id;
                dbContext.Teams.AddRange(ATeam(SourceTeam, source, ["Story", "Bug", "Task"]), ATeam(PlatformTeam, target, StoryAndSpike), ATeam(OpsTeam, target, JustSpike));
                await dbContext.SaveChangesAsync();
            }

            using (var scope = harness.NewScope())
            {
                foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
                {
                    await seeder.Seed();
                }
            }

            await GivenAnAdminAdded(Target, TeamLevel, "Bug");
            await GivenAnAdminAdded(Source, PortfolioLevel, "Initiative");
            Assert.That(Describe(await MappingOf(Target)), Is.EqualTo(TheTargetBefore), "Setting up the scenario: the target connection does not list what the scenario starts from.");
        }

        private async Task GivenAnAdminAdded(string connection, LevelId level, string type)
        {
            var version = (await MappingOf(connection)).Version;
            var id = ConnectionNamed(connection);
            using var scope = harness.NewScope();
            var outcome = await scope.ServiceProvider.GetRequiredService<IConnectionMappingAdministration>().Add(id, level, type, version);
            Assert.That(outcome, Is.InstanceOf<MappingWriteOutcome.Done>(), $"Setting up the scenario: adding {type} to the {level} level of {connection} answered {outcome}.");
        }

        private async Task<MappingCopyPreview> GivenTheAdminPreviewedTheCopy() => await WhenTheCopyIsPreviewed(Target, Source);

        private async Task<MappingCopyPreview> WhenTheCopyIsPreviewed(string target, string source)
        {
            var read = await ReadTheCopyPreview(target, source);
            Assert.That(read, Is.InstanceOf<CopyPreviewRead.Found>(),
                $"WHAT: previewing the copy from {source} to {target} answered {read}. WHY: the dialog shows what the copy would do before it is made. HOW: answer the preview for two connections to the same kind of tracker.");
            return ((CopyPreviewRead.Found)read).Preview;
        }

        private async Task<CopyPreviewRead> ReadTheCopyPreview(string? target, string? source)
        {
            var targetId = target is null ? NoSuchTarget : ConnectionNamed(target);
            var sourceId = source is null ? NoSuchSource : ConnectionNamed(source);
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<IConnectionMappingAdministration>().CopyPreview(targetId, sourceId);
        }

        private Task<MappingWriteOutcome> WhenTheAdminCopies(MappingCopyPreview preview)
            => WhenTheAdminCopies(preview, [.. preview.StopReading.Select(unit => unit.Unit)]);

        private async Task<MappingWriteOutcome> WhenTheAdminCopies(MappingCopyPreview preview, IReadOnlyList<UnitId> confirmedUnits)
        {
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<IConnectionMappingAdministration>()
                .Copy(preview.TargetConnectionId, preview.SourceConnectionId, preview.TargetVersion, preview.SourceVersion, confirmedUnits);
        }

        private async Task<MappingWriteOutcome> WhenTheAdminCopiesBlind(string? target, string? source)
        {
            var targetId = target is null ? NoSuchTarget : ConnectionNamed(target);
            var sourceId = source is null ? NoSuchSource : ConnectionNamed(source);
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<IConnectionMappingAdministration>().Copy(targetId, sourceId, "any", "any", []);
        }

        private async Task ThenNothingWasCopied(MappingWriteOutcome outcome, string targetNow = TheTargetBefore)
        {
            using var _ = Assert.EnterMultipleScope();
            Assert.That(outcome, Is.InstanceOf<MappingWriteOutcome.ChangedMeanwhile>(),
                $"WHAT: a copy decided on what has since changed answered {outcome}. WHY: the admin confirmed it for mappings and Teams that no longer hold, and must preview again. "
                + "HOW: take both mappings only where their versions are the ones sent, compare the units found with the confirmed ones, and answer ChangedMeanwhile otherwise.");
            Assert.That(Describe(await MappingOf(Target)), Is.EqualTo(targetNow), "WHAT: the refused copy changed the target. WHY: a refused write writes nothing. HOW: refuse before writing.");
            await ThenTheTeamReads(PlatformTeam, StoryAndSpike, needsItemTypes: false);
            await ThenTheTeamReads(OpsTeam, JustSpike, needsItemTypes: false);
            Assert.That(fetchShapes.Seen, Is.Empty, "WHAT: the refused copy announced a change of what units fetch. WHY: no unit was narrowed. HOW: publish nothing.");
        }

        private static void ThenTheCopyIsDone(MappingWriteOutcome outcome)
            => Assert.That(outcome, Is.InstanceOf<MappingWriteOutcome.Done>(),
                $"WHAT: the copy answered {outcome}. WHY: a System Admin copies a mapping after a preview, decided on the versions and units the preview showed. HOW: write the target and answer Done.");

        private async Task ThenTheTeamReads(string team, string[] types, bool needsItemTypes)
        {
            var id = TeamNamed(team);
            using var scope = harness.NewScope();
            var read = await scope.ServiceProvider.GetRequiredService<IUnitSettings>().ReadTeamSettings(id, CancellationToken.None);
            var stored = ((TeamSettingsView.Found)read).Team;
            using var _ = Assert.EnterMultipleScope();
            Assert.That(stored.WorkItemTypes, Is.EqualTo(types),
                $"WHAT: {team} reads [{string.Join(", ", stored.WorkItemTypes)}], expected [{string.Join(", ", types)}]. WHY: a copy narrows exactly the Teams that read a type the target loses and keeps the rest. HOW: drop only the removed types from a Team.");
            Assert.That(stored.NeedsItemTypes, Is.EqualTo(needsItemTypes),
                $"WHAT: {team} needs item types is {stored.NeedsItemTypes}, expected {needsItemTypes}. WHY: a Jira Team left with no type would fetch nothing and must be marked. HOW: mark a Team the copy leaves with none.");
        }

        private async Task<UnitSaveOutcome> WhenAPortfolioIsCreated(string name, string connection, params string[] types)
        {
            var portfolio = new Portfolio
            {
                Name = name,
                WorkTrackingSystemConnectionId = ConnectionNamed(connection),
                DataRetrievalValue = $"project = {name.ToUpperInvariant()}",
                WorkItemTypes = [.. types],
                ToDoStates = ["To Do"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
            };
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<IUnitLifecycle>().CreatePortfolio(portfolio, CancellationToken.None);
        }

        private async Task<ConnectionMappingDetail> MappingOf(string connection)
        {
            var id = ConnectionNamed(connection);
            using var scope = harness.NewScope();
            var read = await scope.ServiceProvider.GetRequiredService<IConnectionMappingAdministration>().Read(id);
            Assert.That(read, Is.InstanceOf<MappingRead.Found>(), $"WHAT: reading the mapping of {connection} answered {read}. WHY: the tab shows every connection's mapping. HOW: answer the stored mapping.");
            return ((MappingRead.Found)read).Mapping;
        }

        private static string Describe(ConnectionMappingDetail mapping)
            => string.Join(" | ", mapping.Levels.Select(level =>
                $"{level.Level} ({level.UnitCount} units): {string.Join(", ", level.Types.Select(type => type.OnBothLevels ? $"{type.Name} (on both levels)" : type.Name))}"));

        private static string DescribeLevels(MappingCopyPreview preview)
            => string.Join(" | ", preview.Levels.Select(level => $"{level.Level}: {string.Join(", ", level.Types.Select(type => type.Name))}"));

        private static string DescribeFlags(IReadOnlyList<MappedLevel> levels)
            => string.Join(" | ", levels.Select(level =>
                $"{level.Level}: {string.Join(", ", level.Types.Select(type => type.OnBothLevels ? $"{type.Name} (on both levels)" : type.Name))}"));

        private int ConnectionNamed(string name)
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().WorkTrackingSystemConnections.Single(connection => connection.Name == name).Id;
        }

        private int TeamNamed(string name)
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Teams.Single(team => team.Name == name).Id;
        }

        private static WorkTrackingSystemConnection AConnection(WorkTrackingSystems system, string name)
        {
            var connection = new WorkTrackingSystemFactory(NullLogger<WorkTrackingSystemFactory>.Instance).CreateDefaultConnectionForWorkTrackingSystem(system);
            connection.Name = name;
            return connection;
        }

        private static Team ATeam(string name, int connectionId, string[] types) => new()
        {
            Name = name,
            WorkTrackingSystemConnectionId = connectionId,
            DataRetrievalValue = $"project = {name.Replace(' ', '_').ToUpperInvariant()}",
            WorkItemTypes = [.. types],
            ToDoStates = ["To Do"],
            DoingStates = ["In Progress"],
            DoneStates = ["Done"],
            ThroughputHistory = 30,
        };

        public sealed record RefusedCopy(string Name, string? Target, string? From, Type ExpectedPreview, MappingWriteOutcome ExpectedWrite)
        {
            public override string ToString() => Name;
        }
    }
}
