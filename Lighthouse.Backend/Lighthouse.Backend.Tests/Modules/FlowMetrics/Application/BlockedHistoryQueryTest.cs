using System.Reflection;
using System.Runtime.ExceptionServices;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestDoubles;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application
{
    /// <summary>
    /// A reader opens the blocked items of a leaf unit or an upper unit at a date, the in-progress list as of a
    /// past day, and the daily blocked count history. The items, blocked flags, blocked-since dates and the single
    /// warning for a captured count that disagrees with the rebuilt list stay what they were before the reads moved
    /// out of the controllers. Every case runs for both kinds of unit, because each kind keeps its blocked spells in
    /// its own place, and the id numbers of the two places overlap on purpose.
    /// </summary>
    public class BlockedHistoryQueryTest
    {
        private const string ApplicationNamespace = "Lighthouse.Backend.Modules.FlowMetrics.Application.";

        private static readonly DateOnly December10 = new(2026, 12, 10);

        private static readonly DateTime December10At1530 = new(2026, 12, 10, 15, 30, 0);

        public enum Kind
        {
            Leaf,
            Upper,
        }

        private enum SpellShape
        {
            OpenOnTheDay,
            OpenAcrossTheDay,
            EnteredAtTheEndOfTheDay,
            LeftAtTheStartOfTheDay,
            EndedTheDayBefore,
            EnteredAtTheStartOfTheNextDay,
            NeverBlocked,
        }

        [Test]
        public void KnowExactlyTheDeclaredOperationsReadingsAndConstruction()
        {
            var port = Named("IBlockedHistoryQuery", "readers ask blocked history through one capability per request, not through a controller");
            var query = Named("BlockedHistoryQuery", "one class answers for both kinds of unit and carries the single warning");
            var itemReading = Named("BlockedItemReading", "a blocked-items answer is a list of item, blocked flag and blocked-since");
            var countPoint = Named("BlockedCountPoint", "a count history answer is a list of day and count");
            var leafStrategy = Named("LeafUnitBlockedHistory", "leaf units read their blocked spells in their own place");
            var upperStrategy = Named("UpperUnitBlockedHistory", "upper units read their blocked spells in their own place");

            var operations = port.GetMethods().ToDictionary(method => method.Name, method => string.Join(", ", method.GetParameters().Select(parameter => parameter.ParameterType.Name)));
            var constructors = query.GetConstructors().Select(constructor => constructor.GetParameters().Select(parameter => parameter.ParameterType).ToArray()).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(operations, Is.EquivalentTo(new Dictionary<string, string>
                {
                    ["BlockedItemsAt"] = "Unit, DateOnly",
                    ["InProgressAsOf"] = "Unit, DateTime",
                    ["CountHistory"] = "UnitId, DateOnly, DateOnly",
                }), "WHAT: the capability does not offer exactly BlockedItemsAt(unit, day), InProgressAsOf(unit, asOfDate) and CountHistory(unit, start, end). WHY: these three are everything the two controllers read. HOW: declare exactly these operations.");
                Assert.That(PropertiesOf(itemReading), Is.EquivalentTo(new Dictionary<string, Type> { ["Item"] = typeof(WorkItemBase), ["IsBlocked"] = typeof(bool), ["BlockedSince"] = typeof(DateTime?) }),
                    "WHAT: a blocked item reading does not hold exactly the item, the blocked flag and the blocked-since date. WHY: the response is built from these three. HOW: declare exactly Item, IsBlocked and BlockedSince.");
                Assert.That(PropertiesOf(countPoint), Is.EquivalentTo(new Dictionary<string, Type> { ["Day"] = typeof(DateOnly), ["BlockedCount"] = typeof(int) }),
                    "WHAT: a count point does not hold exactly the day and the count. WHY: the response is one count per day. HOW: declare exactly Day and BlockedCount.");
                Assert.That(port.IsAssignableFrom(query), Is.True, "WHAT: the query class does not implement the capability. WHY: the controllers ask it through the interface. HOW: implement it.");
                Assert.That(constructors, Has.Count.EqualTo(1).And.Some.EqualTo(new[] { leafStrategy, upperStrategy, typeof(IBlockedCountSnapshotRepository), typeof(ILogger<>).MakeGenericType(query) }),
                    "WHAT: the query is not built from the leaf unit strategy, the upper unit strategy, the captured counts and its logger. WHY: it only chooses the strategy by kind of unit and carries the one warning. HOW: take exactly these four.");
            }
        }

        [TestCase(Kind.Leaf)]
        [TestCase(Kind.Upper)]
        public void ServeTheRebuiltListAndLogOneWarning_WhenTheCapturedCountDisagreesWithIt(Kind kind)
        {
            var scenario = new Scenario(kind);
            scenario.Item(11);
            scenario.Item(12);
            scenario.Item(13);
            scenario.EveryItemIsBlockedNow();
            scenario.Spell(11, new DateTime(2026, 12, 8, 8, 0, 0), null);
            scenario.Spell(12, new DateTime(2026, 12, 9, 12, 0, 0), new DateTime(2026, 12, 11, 8, 0, 0));
            scenario.Spell(13, new DateTime(2026, 12, 5, 8, 0, 0), new DateTime(2026, 12, 9, 23, 59, 0));
            scenario.Snapshot(December10, 3);

            var served = scenario.Port().BlockedItemsAt(scenario.Unit, December10);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(served, Is.EqualTo(new[] { scenario.RebuiltReading(11), scenario.RebuiltReading(12) }),
                    "WHAT: the list for 2026-12-10 was not the two items that had a blocked spell open that day. WHY: the rebuilt list is still served when the captured count of 3 disagrees. HOW: serve the rebuilt list, never a list shaped by the captured count.");
                Assert.That(scenario.Warnings(), Has.Count.EqualTo(1), "WHAT: the disagreement did not log exactly one warning. WHY: the operator relies on one line per disagreement. HOW: log once when a captured count exists and differs from the rebuilt count.");
                Assert.That(scenario.Warnings().Single().Level, Is.EqualTo(LogLevel.Warning), "The disagreement is logged as a warning.");
                Assert.That(scenario.Warnings().Single().Message, Does.Contain("2026-12-10").And.Contain("reconstructed 2, snapshot 3"), "The warning names the day and both counts.");
            }
        }

        [TestCase(Kind.Leaf, 2)]
        [TestCase(Kind.Upper, 2)]
        [TestCase(Kind.Leaf, null)]
        [TestCase(Kind.Upper, null)]
        public void LogNoWarning_WhenTheCapturedCountAgreesOrNoCountWasCaptured(Kind kind, int? capturedCount)
        {
            var scenario = new Scenario(kind);
            scenario.Item(11);
            scenario.Item(12);
            scenario.Spell(11, new DateTime(2026, 12, 8, 8, 0, 0), null);
            scenario.Spell(12, new DateTime(2026, 12, 9, 12, 0, 0), new DateTime(2026, 12, 11, 8, 0, 0));

            if (capturedCount.HasValue)
            {
                scenario.Snapshot(December10, capturedCount.Value);
            }

            var served = scenario.Port().BlockedItemsAt(scenario.Unit, December10);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(served, Is.EqualTo(new[] { scenario.RebuiltReading(11), scenario.RebuiltReading(12) }), "The two items with a spell open on 2026-12-10 are served.");
                Assert.That(scenario.Warnings(), Is.Empty, "WHAT: a warning was logged although the counts agree or none was captured. WHY: a warning means transitions were missed. HOW: warn only when a captured count exists and differs.");
            }
        }

        [TestCase(Kind.Leaf, 0)]
        [TestCase(Kind.Leaf, 3)]
        [TestCase(Kind.Upper, 0)]
        [TestCase(Kind.Upper, 3)]
        public void ServeTheItemsBlockedNowAndNeverWarn_WhenTheDateIsTodayOrLater(Kind kind, int daysAfterToday)
        {
            var scenario = new Scenario(kind);
            var day = Scenario.Today.AddDays(daysAfterToday);
            scenario.Item(21);
            scenario.Item(22);
            scenario.Item(23);
            scenario.Item(24, eligible: false);
            scenario.LiveBlocked(21, 23, 24);
            scenario.Spell(22, day.ToDateTime(TimeOnly.MinValue).AddDays(-2), null);
            scenario.Snapshot(day, 9);

            var served = scenario.Port().BlockedItemsAt(scenario.Unit, day);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(served, Is.EqualTo(new[] { scenario.LiveReading(21), scenario.LiveReading(23) }),
                    "WHAT: today or a later date did not serve exactly the eligible items that are blocked now, with the date they entered their state. WHY: only past days are rebuilt from spells. HOW: apply the live blocked rule to the eligible items for today and later.");
                Assert.That(scenario.Warnings(), Is.Empty, "A live read has nothing to reconcile, so it logs nothing.");
            }
        }

        [Test]
        public void ServeEveryItemOfTheLeafUnitThatWasBlockedThatDay_EvenWhenNotOfferedAsBlockedEligible()
        {
            var scenario = new Scenario(Kind.Leaf);
            scenario.Item(31);
            scenario.Item(32, eligible: false);
            scenario.Spell(31, new DateTime(2026, 12, 9, 8, 0, 0), null);
            scenario.Spell(32, new DateTime(2026, 12, 9, 8, 0, 0), null);

            var served = scenario.Port().BlockedItemsAt(scenario.Unit, December10);

            Assert.That(served, Is.EqualTo(new[] { scenario.RebuiltReading(31), scenario.RebuiltReading(32) }),
                "WHAT: a leaf unit's item with a spell that day was left out because it is not blocked-eligible now. WHY: a past day lists every item of the unit that was blocked then. HOW: read the leaf unit's own items, not the blocked-eligible ones, for a past day.");
        }

        [Test]
        public void LeaveOutTheFeaturesThatLeftTheUpperUnit_EvenWhenTheyHadASpellThatDay()
        {
            var scenario = new Scenario(Kind.Upper);
            scenario.Item(31);
            scenario.Item(32, eligible: false);
            scenario.Spell(31, new DateTime(2026, 12, 9, 8, 0, 0), null);
            scenario.Spell(32, new DateTime(2026, 12, 9, 8, 0, 0), null);

            var served = scenario.Port().BlockedItemsAt(scenario.Unit, December10);

            Assert.That(served, Is.EqualTo(new[] { scenario.RebuiltReading(31) }),
                "WHAT: a feature that is no longer offered as blocked-eligible was served for a past day. WHY: a feature that left the upper unit is excluded even on days inside its spell. HOW: intersect the spells of that day with the blocked-eligible features.");
        }

        [TestCase(Kind.Leaf)]
        [TestCase(Kind.Upper)]
        public void ReadBlockedFromTheSpellsOfThatDay_WhenTheInProgressListIsAskedForAPastDay(Kind kind)
        {
            var scenario = new Scenario(kind);
            scenario.Item(41);
            scenario.Item(42);
            scenario.Item(43);
            scenario.Item(44);
            scenario.Item(45);
            scenario.LiveBlocked(42, 43);
            scenario.Spell(41, new DateTime(2026, 12, 9, 7, 0, 0), new DateTime(2026, 12, 11, 9, 0, 0));
            scenario.Spell(42, new DateTime(2026, 12, 2, 7, 0, 0), new DateTime(2026, 12, 9, 9, 0, 0));
            scenario.ForeignSpell(45, new DateTime(2026, 12, 9, 7, 0, 0), null);
            scenario.InProgress(December10At1530, 41, 42, 43, 44, 45);

            var served = scenario.Port().InProgressAsOf(scenario.Unit, December10At1530);

            Assert.That(served, Is.EqualTo(new[]
            {
                new Reading(41, true, new DateTime(2026, 12, 9, 7, 0, 0)),
                new Reading(42, false, null),
                scenario.LiveFallbackReading(43, isBlocked: true),
                scenario.LiveFallbackReading(44, isBlocked: false),
                scenario.LiveFallbackReading(45, isBlocked: false),
            }),
                "WHAT: the in-progress list of a past day was not read from the spells of that day. WHY: an item with spell history is blocked exactly when a spell was open that day, whatever the rule says now (41 blocked since its spell began, 42 not blocked), while an item with no history of its own falls back to the rule now (43 blocked, 44 and 45 not). HOW: prefer the unit's own spells for a past day, and use the live rule only without history.");
        }

        [TestCase(Kind.Leaf, 0)]
        [TestCase(Kind.Leaf, 1)]
        [TestCase(Kind.Upper, 0)]
        [TestCase(Kind.Upper, 1)]
        public void ReadBlockedFromTheRuleNow_WhenTheInProgressListIsAskedForTodayOrLater(Kind kind, int daysAfterToday)
        {
            var scenario = new Scenario(kind);
            var asOf = Scenario.Today.AddDays(daysAfterToday).ToDateTime(new TimeOnly(8, 0));
            scenario.Item(51);
            scenario.Item(52);
            scenario.Item(53);
            scenario.LiveBlocked(51, 53);
            scenario.Spell(51, new DateTime(2026, 12, 5, 8, 0, 0), null);
            scenario.Spell(52, asOf.Date.AddDays(-3), asOf.Date.AddDays(-1));
            scenario.InProgress(asOf, 51, 52, 53);

            var served = scenario.Port().InProgressAsOf(scenario.Unit, asOf);

            Assert.That(served, Is.EqualTo(new[]
            {
                scenario.LiveFallbackReading(51, isBlocked: true, openSpellStart: new DateTime(2026, 12, 5, 8, 0, 0)),
                new Reading(52, false, null),
                scenario.LiveFallbackReading(53, isBlocked: true),
            }),
                "WHAT: the in-progress list of today or later did not follow the rule now. WHY: stored spells answer only for past days; today the rule decides, and the blocked-since date is where the item entered its state for a leaf unit and where its open spell began for an upper unit. HOW: use the live rule for today and later.");
        }

        [Test]
        public void ServeNoBlockedSince_WhenItIsNotKnownWhenABlockedLeafUnitItemEnteredItsState()
        {
            var scenario = new Scenario(Kind.Leaf);
            scenario.Item(61, stateEntryKnown: false);
            scenario.LiveBlocked(61);
            scenario.InProgress(December10At1530, 61);

            var served = scenario.Port().InProgressAsOf(scenario.Unit, December10At1530);

            Assert.That(served, Is.EqualTo(new[] { new Reading(61, true, null) }),
                "WHAT: a blocked item first seen now was given a date it is blocked since. WHY: a made-up date shows a number of blocked days nobody recorded. HOW: leave blocked-since empty when the state entry is unknown.");
        }

        /// <summary>
        /// For a past day, a unit's blocked items are exactly the items with a spell open on that day in that unit's own
        /// place, in the order the unit lists them, each once; and one warning is logged exactly when a count was captured
        /// on that day and differs from the number served. Cases are generated from a fixed seed each (a failure names it):
        /// 0 to 20 items, days from 2026-11-20 to 2026-12-13, spells that are open on the day, open across it, entered
        /// in its last minute, left at its first instant, ended the day before it or begin the day after it, and a
        /// captured count that is missing, equal, different, or sits only on neighbouring days, another kind of unit or
        /// another unit. The other kind of unit's place holds a spell for every item, so reading it fails the case.
        /// </summary>
        [TestCase(Kind.Leaf)]
        [TestCase(Kind.Upper)]
        public void ServeExactlyTheItemsWithASpellOpenThatDayAndWarnExactlyOnADifferingCount(Kind kind)
        {
            for (var seed = 1; seed <= 140; seed++)
            {
                var random = new Random(seed);
                var day = new DateOnly(2026, 12, 13).AddDays(-random.Next(0, 24));
                var scenario = new Scenario(kind);
                var expectation = scenario.WithGeneratedSpellsAround(day, seed, random);

                var served = scenario.Port().BlockedItemsAt(scenario.Unit, day);

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(served, Is.EqualTo(expectation.Readings), $"Seed {seed}, {kind}, day {day:yyyy-MM-dd}: the served items are the items with a spell open on the day, in the unit's order, each once.");
                    Assert.That(scenario.Warnings(), Has.Count.EqualTo(expectation.Warnings), $"Seed {seed}, {kind}, day {day:yyyy-MM-dd}: one warning exactly when a count captured on the day differs from {expectation.Readings.Count} items served.");
                }
            }
        }

        /// <summary>
        /// The count history has one point for every day from the first captured count to the end of the window, each
        /// carrying the latest count captured on or before that day for that unit, and nothing before the first capture.
        /// Cases are generated from a fixed seed each: no capture, one capture before the window, on its first day, on
        /// its last day, or several, with captures of the same number on the other kind of unit, of another unit and
        /// after the window that must not count.
        /// </summary>
        [TestCase(Kind.Leaf)]
        [TestCase(Kind.Upper)]
        public void ServeTheLatestCapturedCountForEveryDayFromTheFirstCapture(Kind kind)
        {
            for (var seed = 1; seed <= 140; seed++)
            {
                var random = new Random(seed);
                var scenario = new Scenario(kind);
                var start = new DateOnly(2026, 12, 1).AddDays(random.Next(0, 11));
                var end = start.AddDays(random.Next(0, 14));
                var expected = scenario.WithGeneratedCapturesAround(start, end, seed, random);

                var served = scenario.Port().CountHistory(scenario.UnitId, start, end);

                Assert.That(served, Is.EqualTo(expected), $"Seed {seed}, {kind}, window {start:yyyy-MM-dd} to {end:yyyy-MM-dd}: one point per day from the first capture, each the latest capture of this unit on or before it.");
            }
        }

        private static Type Named(string name, string why)
        {
            var type = typeof(Team).Assembly.GetType(ApplicationNamespace + name);

            if (type == null)
            {
                Assert.Fail($"WHAT: {ApplicationNamespace}{name} does not exist. WHY: {why}. HOW: add {name} as declared for the blocked history capability.");
            }

            return type!;
        }

        private static Dictionary<string, Type> PropertiesOf(Type type)
            => type.GetProperties(BindingFlags.Public | BindingFlags.Instance).ToDictionary(property => property.Name, property => property.PropertyType);

        private sealed record Reading(int ItemId, bool IsBlocked, DateTime? BlockedSince);

        private sealed record CountPoint(DateOnly Day, int BlockedCount);

        private sealed record LogLine(string Category, LogLevel Level, string Message);

        private sealed record GeneratedReadings(IReadOnlyList<Reading> Readings, int Warnings);

        private sealed class Scenario
        {
            public static readonly DateOnly Today = new(2026, 12, 14);

            private const int OtherUnitNumber = 2;

            private readonly Kind kind;

            private readonly WorkItemSpells workItemSpells = new();

            private readonly FeatureSpells featureSpells = new();

            private readonly CapturedCounts capturedCounts = new();

            private readonly Mock<IBlockedItemService> blockedRule = new();

            private readonly Mock<ILeafUnitItems> leafUnitItems = new();

            private readonly Mock<IUpperUnitItems> upperUnitItems = new();

            private readonly Mock<IWorkItemRepository> workItems = new();

            private readonly LogCapture logs = new();

            private readonly List<WorkItemBase> items = [];

            private readonly HashSet<int> offeredAsBlockedEligible = [];

            private readonly HashSet<int> blockedNow = [];

            public Scenario(Kind kind)
            {
                this.kind = kind;
                Unit = kind == Kind.Leaf ? new Team { Id = 1 } : new Portfolio { Id = 1 };
                UnitId = Lighthouse.Backend.Models.UnitId.Of(Unit);
                blockedRule.Setup(rule => rule.IsBlocked(It.IsAny<WorkItem>(), It.IsAny<Team>())).Returns((WorkItem item, Team _) => blockedNow.Contains(item.Id));
                blockedRule.Setup(rule => rule.IsBlocked(It.IsAny<Feature>(), It.IsAny<Portfolio>())).Returns((Feature item, Portfolio _) => blockedNow.Contains(item.Id));
                workItems.Setup(repository => repository.ItemsOfTeam(1)).Returns(() => items.OfType<WorkItem>().ToList());
                leafUnitItems.Setup(reader => reader.ToDoOrInProgress(It.Is<Team>(team => team.Id == 1))).Returns(() => items.OfType<WorkItem>().Where(item => offeredAsBlockedEligible.Contains(item.Id)).ToList());
                upperUnitItems.Setup(reader => reader.ToDoOrInProgress(It.Is<Portfolio>(portfolio => portfolio.Id == 1))).Returns(() => items.OfType<Feature>().Where(item => offeredAsBlockedEligible.Contains(item.Id)).ToList());
            }

            public Unit Unit { get; }

            public UnitId UnitId { get; }

            public static DateTime StateEnteredAt(int itemId) => new DateTime(2026, 11, 1, 9, 0, 0).AddDays(itemId);

            public void Item(int id, bool eligible = true, bool stateEntryKnown = true)
            {
                WorkItemBase item = kind == Kind.Leaf
                    ? new WorkItem { Id = id, ReferenceId = $"ITEM-{id}", TeamId = 1, CurrentStateEnteredAt = stateEntryKnown ? StateEnteredAt(id) : null }
                    : new Feature { Id = id, ReferenceId = $"ITEM-{id}", CurrentStateEnteredAt = stateEntryKnown ? StateEnteredAt(id) : null };

                items.Add(item);

                if (eligible)
                {
                    offeredAsBlockedEligible.Add(id);
                }
            }

            public void EveryItemIsBlockedNow() => LiveBlocked([.. items.Select(item => item.Id)]);

            public void LiveBlocked(params int[] ids) => blockedNow.UnionWith(ids);

            public void Spell(int itemId, DateTime enteredAt, DateTime? leftAt)
            {
                if (kind == Kind.Leaf)
                {
                    workItemSpells.Stored.Add(new WorkItemBlockedTransition { WorkItemId = itemId, EnteredAt = enteredAt, LeftAt = leftAt });
                }
                else
                {
                    featureSpells.Stored.Add(new FeatureBlockedTransition { PortfolioId = 1, FeatureId = itemId, EnteredAt = enteredAt, LeftAt = leftAt });
                }
            }

            /// <summary>A spell that belongs to another unit: an item the leaf unit does not hold, or the same feature in another upper unit.</summary>
            public void ForeignSpell(int itemId, DateTime enteredAt, DateTime? leftAt)
            {
                if (kind == Kind.Leaf)
                {
                    workItemSpells.Stored.Add(new WorkItemBlockedTransition { WorkItemId = 900 + itemId, EnteredAt = enteredAt, LeftAt = leftAt });
                }
                else
                {
                    featureSpells.Stored.Add(new FeatureBlockedTransition { PortfolioId = OtherUnitNumber, FeatureId = itemId, EnteredAt = enteredAt, LeftAt = leftAt });
                }
            }

            /// <summary>A spell kept in the place the other kind of unit uses, under the same id.</summary>
            public void SpellInTheOtherKindsPlace(int itemId, DateTime enteredAt, DateTime? leftAt)
            {
                if (kind == Kind.Leaf)
                {
                    featureSpells.Stored.Add(new FeatureBlockedTransition { PortfolioId = 1, FeatureId = itemId, EnteredAt = enteredAt, LeftAt = leftAt });
                }
                else
                {
                    workItemSpells.Stored.Add(new WorkItemBlockedTransition { WorkItemId = itemId, EnteredAt = enteredAt, LeftAt = leftAt });
                }
            }

            public void Snapshot(DateOnly day, int count) => capturedCounts.Stored.Add(CountOf(1, kind == Kind.Leaf ? OwnerType.Team : OwnerType.Portfolio, day, count));

            public void SnapshotOfTheOtherKind(DateOnly day, int count) => capturedCounts.Stored.Add(CountOf(1, kind == Kind.Leaf ? OwnerType.Portfolio : OwnerType.Team, day, count));

            public void SnapshotOfAnotherUnit(DateOnly day, int count) => capturedCounts.Stored.Add(CountOf(OtherUnitNumber, kind == Kind.Leaf ? OwnerType.Team : OwnerType.Portfolio, day, count));

            public void InProgress(DateTime asOf, params int[] ids)
            {
                var listed = ids.Select(id => items.Single(item => item.Id == id)).ToList();

                leafUnitItems.Setup(reader => reader.InProgressOn(It.Is<Team>(team => team.Id == 1), asOf)).Returns(() => listed.OfType<WorkItem>().ToList());
                upperUnitItems.Setup(reader => reader.InProgressOn(It.Is<Portfolio>(portfolio => portfolio.Id == 1), asOf)).Returns(() => listed.OfType<Feature>().ToList());
            }

            public Reading RebuiltReading(int itemId) => new(itemId, true, kind == Kind.Leaf ? null : StateEnteredAt(itemId));

            public Reading LiveReading(int itemId) => new(itemId, true, StateEnteredAt(itemId));

            /// <summary>An item with no history of its own is read by the rule now; its blocked-since is where it entered its state for a leaf unit and where its open spell began for an upper unit.</summary>
            public Reading LiveFallbackReading(int itemId, bool isBlocked, DateTime? openSpellStart = null)
                => new(itemId, isBlocked, !isBlocked ? null : kind == Kind.Leaf ? StateEnteredAt(itemId) : openSpellStart);

            public IReadOnlyList<LogLine> Warnings()
                => [.. logs.Lines.Where(line => line.Category == ApplicationNamespace + "BlockedHistoryQuery" && line.Level >= LogLevel.Warning)];

            public GeneratedReadings WithGeneratedSpellsAround(DateOnly day, int seed, Random random)
            {
                var shapesThatCover = new[] { SpellShape.OpenOnTheDay, SpellShape.OpenAcrossTheDay, SpellShape.EnteredAtTheEndOfTheDay, SpellShape.LeftAtTheStartOfTheDay };
                var closedShapes = new[] { SpellShape.OpenAcrossTheDay, SpellShape.LeftAtTheStartOfTheDay, SpellShape.EndedTheDayBefore, SpellShape.EnteredAtTheStartOfTheNextDay };
                var allShapes = Enum.GetValues<SpellShape>();
                var served = new List<Reading>();

                for (var index = 0; index < seed % 21; index++)
                {
                    var id = index + 1;
                    var first = allShapes[(seed + index) % allShapes.Length];
                    var second = random.Next(3) == 0 && first is not (SpellShape.OpenOnTheDay or SpellShape.EnteredAtTheEndOfTheDay) ? closedShapes[random.Next(closedShapes.Length)] : SpellShape.NeverBlocked;
                    var eligible = random.Next(5) != 0;

                    Item(id, eligible);
                    blockedNow.Add(id);
                    SpellInTheOtherKindsPlace(id, day.ToDateTime(TimeOnly.MinValue).AddDays(-30), null);

                    foreach (var shape in new[] { first, second })
                    {
                        SpellOfShape(id, shape, day);
                    }

                    if ((shapesThatCover.Contains(first) || shapesThatCover.Contains(second)) && (kind == Kind.Leaf || eligible))
                    {
                        served.Add(RebuiltReading(id));
                    }
                }

                ForeignSpell(seed % 21 + 1, day.ToDateTime(TimeOnly.MinValue).AddDays(-2), null);
                ForeignSpell(1, day.ToDateTime(TimeOnly.MinValue).AddDays(-2), null);

                return new GeneratedReadings(served, WithGeneratedCaptureAround(day, seed, served.Count));
            }

            public List<CountPoint> WithGeneratedCapturesAround(DateOnly start, DateOnly end, int seed, Random random)
            {
                var days = Enumerable.Range(0, 40).Select(offset => new DateOnly(2026, 11, 20).AddDays(offset)).OrderBy(_ => random.Next()).ToList();
                List<DateOnly> captured = (seed % 5) switch
                {
                    0 => [],
                    1 => [start.AddDays(-1 - random.Next(0, 8))],
                    2 => [start],
                    3 => [end],
                    _ => [.. days.Take(random.Next(1, 7))],
                };

                var own = captured.ToDictionary(day => day, _ => random.Next(0, 13));

                foreach (var (day, count) in own)
                {
                    Snapshot(day, count);
                    SnapshotOfTheOtherKind(day, count + 1);
                    SnapshotOfAnotherUnit(day, count + 2);
                }

                SnapshotOfTheOtherKind(start, 20);
                SnapshotOfAnotherUnit(end, 21);

                if (!own.ContainsKey(end.AddDays(1)))
                {
                    Snapshot(end.AddDays(1), 22);
                }

                var expected = new List<CountPoint>();
                for (var day = start; day <= end; day = day.AddDays(1))
                {
                    var latest = own.Where(entry => entry.Key <= day).OrderByDescending(entry => entry.Key).Select(entry => (int?)entry.Value).FirstOrDefault();

                    if (latest.HasValue)
                    {
                        expected.Add(new CountPoint(day, latest.Value));
                    }
                }

                return expected;
            }

            public PortUnderTest Port()
            {
                var port = Named("IBlockedHistoryQuery", "readers ask blocked history through one capability");
                var query = Named("BlockedHistoryQuery", "one class answers for both kinds of unit");
                var leafStrategy = Named("LeafUnitBlockedHistory", "leaf units read their blocked spells in their own place");
                var upperStrategy = Named("UpperUnitBlockedHistory", "upper units read their blocked spells in their own place");
                var services = new ServiceCollection();
                services.AddLogging(logging => logging.AddProvider(logs));
                services.AddSingleton<ILighthouseClock>(new FakeLighthouseClock(new DateTimeOffset(2026, 12, 14, 10, 0, 0, TimeSpan.Zero)));
                services.AddSingleton<IWorkItemBlockedTransitionRepository>(workItemSpells);
                services.AddSingleton<IFeatureBlockedTransitionRepository>(featureSpells);
                services.AddSingleton<IBlockedCountSnapshotRepository>(capturedCounts);
                services.AddSingleton(blockedRule.Object);
                services.AddSingleton(leafUnitItems.Object);
                services.AddSingleton(upperUnitItems.Object);
                services.AddSingleton(workItems.Object);
                services.AddSingleton(leafStrategy);
                services.AddSingleton(upperStrategy);
                services.AddSingleton(query);
                services.AddSingleton(port, provider => provider.GetRequiredService(query));

                try
                {
                    return new PortUnderTest(services.BuildServiceProvider().GetRequiredService(port), port);
                }
                catch (InvalidOperationException problem)
                {
                    Assert.Fail($"WHAT: the capability could not be composed: {problem.Message} WHY: it may use only the blocked spell reads of both kinds, the captured counts, the blocked rule, the leaf and upper unit items, the work items, the clock and logging. HOW: depend on nothing else.");
                    throw;
                }
            }

            private static BlockedCountSnapshot CountOf(int ownerId, OwnerType ownerType, DateOnly day, int count)
                => new() { OwnerId = ownerId, OwnerType = ownerType, RecordedAt = day, BlockedCount = count };

            private void SpellOfShape(int id, SpellShape shape, DateOnly day)
            {
                var start = day.ToDateTime(TimeOnly.MinValue);

                switch (shape)
                {
                    case SpellShape.OpenOnTheDay:
                        Spell(id, start.AddHours(id % 24), null);
                        break;
                    case SpellShape.OpenAcrossTheDay:
                        Spell(id, start.AddDays(-3), start.AddDays(2).AddHours(5));
                        break;
                    case SpellShape.EnteredAtTheEndOfTheDay:
                        Spell(id, start.AddHours(23).AddMinutes(59), null);
                        break;
                    case SpellShape.LeftAtTheStartOfTheDay:
                        Spell(id, start.AddDays(-4), start);
                        break;
                    case SpellShape.EndedTheDayBefore:
                        Spell(id, start.AddDays(-5), start.AddMinutes(-1));
                        break;
                    case SpellShape.EnteredAtTheStartOfTheNextDay:
                        Spell(id, start.AddDays(1), start.AddDays(4));
                        break;
                    case SpellShape.NeverBlocked:
                        break;
                }
            }

            private int WithGeneratedCaptureAround(DateOnly day, int seed, int servedCount)
            {
                var other = servedCount + 1;

                switch (seed % 4)
                {
                    case 0:
                        SnapshotOfTheOtherKind(day, other);
                        SnapshotOfAnotherUnit(day, other);
                        return 0;
                    case 1:
                        Snapshot(day, servedCount);
                        SnapshotOfTheOtherKind(day, other);
                        SnapshotOfAnotherUnit(day, other);
                        return 0;
                    case 2:
                        Snapshot(day, servedCount + 1 + seed % 3);
                        SnapshotOfTheOtherKind(day, servedCount);
                        SnapshotOfAnotherUnit(day, servedCount);
                        return 1;
                    default:
                        Snapshot(day.AddDays(-1), other);
                        Snapshot(day.AddDays(1), other);
                        SnapshotOfTheOtherKind(day, other);
                        SnapshotOfAnotherUnit(day, other);
                        return 0;
                }
            }
        }

        /// <summary>Reaches the capability through its interface, found by name, so that a capability that is not there yet fails the assertion about what a reader sees and not the build of the whole test project.</summary>
        private sealed class PortUnderTest(object instance, Type portType)
        {
            public List<Reading> BlockedItemsAt(Unit unit, DateOnly day)
                => [.. Enumerate(Invoke("BlockedItemsAt", unit, day)).Select(reading => new Reading(
                    ((WorkItemBase)ValueOf(reading, "Item")).Id, (bool)ValueOf(reading, "IsBlocked"), (DateTime?)ValueOf(reading, "BlockedSince")))];

            public List<Reading> InProgressAsOf(Unit unit, DateTime asOfDate)
                => [.. Enumerate(Invoke("InProgressAsOf", unit, asOfDate)).Select(reading => new Reading(
                    ((WorkItemBase)ValueOf(reading, "Item")).Id, (bool)ValueOf(reading, "IsBlocked"), (DateTime?)ValueOf(reading, "BlockedSince")))];

            public List<CountPoint> CountHistory(UnitId unit, DateOnly start, DateOnly end)
                => [.. Enumerate(Invoke("CountHistory", unit, start, end)).Select(point => new CountPoint((DateOnly)ValueOf(point, "Day"), (int)ValueOf(point, "BlockedCount")))];

            private static IEnumerable<object> Enumerate(object? answer) => ((System.Collections.IEnumerable)answer!).Cast<object>();

            private static object ValueOf(object reading, string property)
            {
                var found = reading.GetType().GetProperty(property);

                if (found == null)
                {
                    Assert.Fail($"WHAT: a reading has no {property}. WHY: the response is built from it. HOW: add {property} to the reading.");
                }

                return found!.GetValue(reading)!;
            }

            private object? Invoke(string name, params object[] arguments)
            {
                var method = portType.GetMethod(name);

                if (method == null)
                {
                    Assert.Fail($"WHAT: the capability has no {name}. WHY: the controllers ask it. HOW: add {name}.");
                }

                try
                {
                    return method!.Invoke(instance, arguments);
                }
                catch (TargetInvocationException failure)
                {
                    ExceptionDispatchInfo.Capture(failure.InnerException!).Throw();
                    throw;
                }
            }
        }

        private sealed class LogCapture : ILoggerProvider
        {
            public List<LogLine> Lines { get; } = [];

            public ILogger CreateLogger(string categoryName) => new Capturing(categoryName, Lines);

            public void Dispose()
            {
            }

            private sealed class Capturing(string category, List<LogLine> lines) : ILogger
            {
                public IDisposable? BeginScope<TState>(TState state)
                    where TState : notnull => null;

                public bool IsEnabled(LogLevel logLevel) => true;

                public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
                    => lines.Add(new LogLine(category, logLevel, formatter(state, exception)));
            }
        }

        /// <summary>Stores spells in memory and answers a day from the dates alone: a spell is open on a day when it was entered on or before the day and left on or after it, or never left. A read that tries to write fails.</summary>
        private sealed class WorkItemSpells : IWorkItemBlockedTransitionRepository
        {
            public List<WorkItemBlockedTransition> Stored { get; } = [];

            public void Add(WorkItemBlockedTransition item) => throw new NotSupportedException("A read must not write.");

            public void Update(WorkItemBlockedTransition item) => throw new NotSupportedException("A read must not write.");

            public Task Save() => throw new NotSupportedException("A read must not write.");

            public IReadOnlyList<int> GetBlockedWorkItemIdsAt(DateOnly date) => [.. GetBlockedTransitionsAt(date).Select(spell => spell.WorkItemId).Distinct()];

            public WorkItemBlockedTransition? GetOpenSpell(int workItemId) => Stored.SingleOrDefault(spell => spell.WorkItemId == workItemId && spell.LeftAt == null);

            public IReadOnlyList<WorkItemBlockedTransition> GetBlockedTransitionsAt(DateOnly date)
                => [.. Stored.Where(spell => DateOnly.FromDateTime(spell.EnteredAt) <= date && (spell.LeftAt == null || DateOnly.FromDateTime(spell.LeftAt.Value) >= date))];

            public IReadOnlyList<int> GetWorkItemIdsWithBlockedHistory(IReadOnlyCollection<int> workItemIds)
                => [.. Stored.Where(spell => workItemIds.Contains(spell.WorkItemId)).Select(spell => spell.WorkItemId).Distinct()];
        }

        private sealed class FeatureSpells : IFeatureBlockedTransitionRepository
        {
            public List<FeatureBlockedTransition> Stored { get; } = [];

            public void Add(FeatureBlockedTransition item) => throw new NotSupportedException("A read must not write.");

            public void Update(FeatureBlockedTransition item) => throw new NotSupportedException("A read must not write.");

            public Task Save() => throw new NotSupportedException("A read must not write.");

            public FeatureBlockedTransition? GetOpenSpell(int portfolioId, int featureId)
                => Stored.SingleOrDefault(spell => spell.PortfolioId == portfolioId && spell.FeatureId == featureId && spell.LeftAt == null);

            public Dictionary<int, FeatureBlockedTransition> GetOpenSpellsForPortfolio(int portfolioId)
                => Stored.Where(spell => spell.PortfolioId == portfolioId && spell.LeftAt == null).ToDictionary(spell => spell.FeatureId);

            public IReadOnlyList<FeatureBlockedTransition> GetBlockedTransitionsAt(int portfolioId, DateOnly date)
                => [.. Stored.Where(spell => spell.PortfolioId == portfolioId && DateOnly.FromDateTime(spell.EnteredAt) <= date && (spell.LeftAt == null || DateOnly.FromDateTime(spell.LeftAt.Value) >= date))];

            public IReadOnlyList<int> GetFeatureIdsWithBlockedHistory(int portfolioId, IReadOnlyCollection<int> featureIds)
                => [.. Stored.Where(spell => spell.PortfolioId == portfolioId && featureIds.Contains(spell.FeatureId)).Select(spell => spell.FeatureId).Distinct()];
        }

        private sealed class CapturedCounts : IBlockedCountSnapshotRepository
        {
            public List<BlockedCountSnapshot> Stored { get; } = [];

            public void Add(BlockedCountSnapshot item) => throw new NotSupportedException("A read must not write.");

            public Task Save() => throw new NotSupportedException("A read must not write.");

            public Task RemoveAllOf(int ownerId, OwnerType ownerType) => throw new NotSupportedException("A read must not write.");

            public BlockedCountSnapshot? GetLatestAtOrBefore(int ownerId, OwnerType ownerType, DateOnly date)
                => Stored.Where(count => count.OwnerId == ownerId && count.OwnerType == ownerType && count.RecordedAt <= date).OrderByDescending(count => count.RecordedAt).FirstOrDefault();

            public BlockedCountSnapshot? GetOnDate(int ownerId, OwnerType ownerType, DateOnly date)
                => Stored.SingleOrDefault(count => count.OwnerId == ownerId && count.OwnerType == ownerType && count.RecordedAt == date);

            public IReadOnlyList<BlockedCountSnapshot> GetBetween(int ownerId, OwnerType ownerType, DateOnly start, DateOnly end)
                => [.. Stored.Where(count => count.OwnerId == ownerId && count.OwnerType == ownerType && count.RecordedAt >= start && count.RecordedAt <= end).OrderBy(count => count.RecordedAt)];

            public bool HasSnapshotBefore(int ownerId, OwnerType ownerType, DateOnly day)
                => Stored.Any(count => count.OwnerId == ownerId && count.OwnerType == ownerType && count.RecordedAt < day);
        }
    }
}
