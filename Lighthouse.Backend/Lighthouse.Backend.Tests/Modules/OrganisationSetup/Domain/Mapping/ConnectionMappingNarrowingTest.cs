using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Domain.Mapping
{
    /// <summary>
    /// Holding a unit's types to its level's list keeps every type still listed and drops only types no longer listed:
    /// the result is the level list filtered to the unit's types whatever their case, in the list's spelling and order,
    /// and a unit whose every type is still listed in that spelling keeps its types.
    /// </summary>
    [TestFixture]
    public class ConnectionMappingNarrowingTest
    {
        private const int ConnectionId = 7;

        private static readonly string[] Pool = ["Story", "Bug", "Spike", "Task", "Epic", "Feature", "Sub-task", "Defect"];

        private static readonly string[] JustStory = ["Story"];

        private static IEnumerable<int> Seeds => Enumerable.Range(1, 200);

        [TestCaseSource(nameof(Seeds))]
        public void Narrowing_keeps_the_listed_types_in_the_lists_spelling_and_order_and_drops_only_the_unlisted_ones(int seed)
        {
            var random = new Random(seed);
            var listed = DrawnTypes(random);
            var ticked = DrawnTypes(random);

            ThenTheNarrowingFollowsTheReference(listed, ticked, $"seed {seed}");
        }

        [TestCase(new[] { "Story", "Bug" }, new[] { "story" }, TestName = "A subset holding a case variant of a listed type is respelled")]
        [TestCase(new string[0], new[] { "Story" }, TestName = "An empty level list drops every type")]
        [TestCase(new[] { "Story", "Bug" }, new[] { "Bug", "Story" }, TestName = "A subset in another order than the list is unchanged")]
        [TestCase(new[] { "Story", "Bug", "Spike" }, new[] { "Spike", "Task" }, TestName = "Only the unlisted type is dropped")]
        public void Narrowing_a_chosen_case_follows_the_reference(string[] listed, string[] ticked)
            => ThenTheNarrowingFollowsTheReference(listed, ticked, "the chosen case");

        [Test]
        public void A_case_variant_of_a_listed_type_is_kept_in_the_lists_spelling()
        {
            var change = MappingListing(["Story", "Bug"]).NarrowedSubset(LevelId.Team, ["story"]);

            Assert.That(change, Is.InstanceOf<SubsetChange.Respelled>().With.Property(nameof(SubsetChange.Respelled.Types)).EqualTo(JustStory),
                $"WHAT: narrowing [story] to [Story, Bug] answered {change}. WHY: a unit reads types in the spelling its level lists them. HOW: compare ignoring case and keep the list's spelling.");
        }

        private static void ThenTheNarrowingFollowsTheReference(string[] drawnList, string[] ticked, string drawnFrom)
        {
            // A level lists a type once whatever its case, so the reference does too.
            string[] listed = [.. drawnList.Distinct(StringComparer.OrdinalIgnoreCase)];
            var change = MappingListing(listed).NarrowedSubset(LevelId.Team, ticked);
            var kept = listed.Where(type => ticked.Contains(type, StringComparer.OrdinalIgnoreCase)).ToArray();
            var dropped = ticked.Where(type => !listed.Contains(type, StringComparer.OrdinalIgnoreCase)).ToArray();
            var input = $"{drawnFrom}: list [{string.Join(", ", listed)}], unit ticks [{string.Join(", ", ticked)}], answered {Describe(change)}";

            using var _ = Assert.EnterMultipleScope();
            switch (change)
            {
                case SubsetChange.Narrowed narrowed:
                    Assert.That(narrowed.Types, Is.EqualTo(kept), $"WHAT: {input}. WHY: a unit keeps every type still listed, in the list's spelling and order. HOW: filter the list, not the subset.");
                    Assert.That(narrowed.Dropped, Is.EqualTo(dropped), $"WHAT: {input}. WHY: only types the level no longer lists are dropped. HOW: drop the ticked types the list holds in no spelling.");
                    break;
                case SubsetChange.Respelled respelled:
                    Assert.That(dropped, Is.Empty, $"WHAT: {input}. WHY: a unit that loses a type is narrowed, not respelled. HOW: answer Narrowed when a type left the list.");
                    Assert.That(respelled.Types, Is.EqualTo(kept), $"WHAT: {input}. WHY: a respelled unit reads the list's spelling. HOW: filter the list, not the subset.");
                    Assert.That(kept.ToHashSet(StringComparer.Ordinal).SetEquals(ticked), Is.False, $"WHAT: {input}. WHY: a unit already in the list's spelling keeps its types. HOW: answer Unchanged then.");
                    break;
                case SubsetChange.Unchanged:
                    Assert.That(dropped, Is.Empty, $"WHAT: {input}. WHY: a unit that loses a type is narrowed. HOW: answer Narrowed when a type left the list.");
                    Assert.That(kept.ToHashSet(StringComparer.Ordinal).SetEquals(ticked), Is.True, $"WHAT: {input}. WHY: an unchanged unit already reads the list's spelling. HOW: answer Respelled when a spelling differs.");
                    break;
                default:
                    Assert.Fail($"WHAT: {input}. WHY: narrowing answers Unchanged, Narrowed or Respelled. HOW: answer one of them.");
                    break;
            }
        }

        // Up to six types from the pool, each in its own spelling or in a random other case.
        private static string[] DrawnTypes(Random random)
            => [.. Enumerable.Range(0, random.Next(0, 7)).Select(_ => InSomeCase(Pool[random.Next(Pool.Length)], random))];

        private static string InSomeCase(string type, Random random)
            => random.Next(3) switch
            {
                0 => type.ToUpperInvariant(),
                1 => type.ToLowerInvariant(),
                _ => type,
            };

        private static ConnectionMapping MappingListing(string[] types)
            => ConnectionMapping.From(ConnectionId, new Dictionary<LevelId, IReadOnlyList<string>> { [LevelId.Team] = types });

        private static string Describe(SubsetChange change) => change switch
        {
            SubsetChange.Narrowed narrowed => $"Narrowed [{string.Join(", ", narrowed.Types)}] dropping [{string.Join(", ", narrowed.Dropped)}]",
            SubsetChange.Respelled respelled => $"Respelled [{string.Join(", ", respelled.Types)}]",
            _ => change.ToString(),
        };
    }
}
