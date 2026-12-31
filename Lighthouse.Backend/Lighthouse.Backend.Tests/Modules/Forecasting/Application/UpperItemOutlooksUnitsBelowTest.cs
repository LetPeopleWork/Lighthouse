using System.Text.Json;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Tests.TestDoubles;
using Moq;
using static Lighthouse.Backend.Tests.Modules.Forecasting.Contracts.ItemsOfTheOutlookTests;

namespace Lighthouse.Backend.Tests.Modules.Forecasting.Application
{
    /// <summary>Which units on the level directly below hold the children of an item on level 4, and how far each one is.</summary>
    [TestFixture]
    public class UpperItemOutlooksUnitsBelowTest
    {
        private const int Cases = 60;

        private static readonly int[] LevelTwoUnits = [201, 202];

        private static readonly int[] LevelThreeUnits = [301, 302, 303, 304];

        private static readonly int[] SameNamedUnitsByTheirId = [301, 302];

        private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

        private sealed record Child(bool Done, int[] Holders, Child[] Grandchildren);

        private sealed record Holder(int UnitId, string Name, int Level, int Total, int Done);

        [Test]
        public async Task Each_unit_on_the_level_directly_below_counts_the_children_it_holds_and_how_many_are_done_whatever_lies_elsewhere()
        {
            for (var seed = 1; seed <= Cases; seed++)
            {
                var children = AForestOfChildren(new Random(seed));
                var outlook = await OutlookOfTheRootOver(children);

                var observed = HoldersOf(outlook).OrderBy(holder => holder.UnitId).ToList();
                var expected = ExpectedHoldersOf(children);
                var because = $"seed {seed}: {children.Length} items name it as parent, replay with this seed";

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(observed.Select(holder => (holder.UnitId, holder.Total, holder.Done)), Is.EqualTo(expected.Select(holder => (holder.UnitId, holder.Total, holder.Done))), because);
                    Assert.That(observed.Select(holder => (holder.Name, holder.Level)), Is.EqualTo(expected.Select(holder => (holder.Name, holder.Level))), because);
                    Assert.That(observed.All(holder => holder.Total >= 1 && holder.Done <= holder.Total), Is.True, because);
                    Assert.That((outlook.ItemsBelow, outlook.ItemsBelowDone), Is.EqualTo((children.Count(IsHeldDirectlyBelow), children.Count(child => IsHeldDirectlyBelow(child) && child.Done))), because);
                }
            }
        }

        [Test]
        public async Task An_item_with_no_item_below_it_has_no_holders()
        {
            var outlook = await OutlookOfTheRootOver([]);

            Assert.That(HoldersOf(outlook), Is.Empty);
        }

        [Test]
        public async Task Units_sharing_a_name_are_listed_by_their_id()
        {
            var outlook = await OutlookOfTheRootOver([new Child(false, [302, 301], [])], unitName: _ => "Same name");

            Assert.That(HoldersOf(outlook).Select(holder => holder.UnitId), Is.EqualTo(SameNamedUnitsByTheirId));
        }

        private static Child[] AForestOfChildren(Random random)
        {
            // Every forest holds the shapes the count is about: held by two units, by none, by a unit of the level directly
            // below and one of another level, by a unit of another level only, and a done one.
            var shapes = new List<Child>
            {
                new(false, [301, 302], []),
                new(false, [], []),
                new(false, [301, 201], []),
                new(true, [202], []),
                new(true, [303], []),
            };

            var extras = random.Next(0, 6);
            for (var index = 0; index < extras; index++)
            {
                var holders = LevelThreeUnits.Concat(LevelTwoUnits).Where(_ => random.Next(3) == 0).ToArray();
                var grandchildren = Enumerable.Range(0, random.Next(0, 3))
                    .Select(_ => new Child(random.Next(2) == 0, [.. LevelTwoUnits.Where(_ => random.Next(2) == 0)], []))
                    .ToArray();
                shapes.Add(new Child(random.Next(2) == 0, holders, grandchildren));
            }

            return [.. shapes];
        }

        private static bool IsHeldDirectlyBelow(Child child) => child.Holders.Intersect(LevelThreeUnits).Any();

        private static List<Holder> ExpectedHoldersOf(Child[] children)
            => [.. LevelThreeUnits
                .Select(unitId => (UnitId: unitId, Held: children.Where(child => child.Holders.Contains(unitId)).ToList()))
                .Where(unit => unit.Held.Count > 0)
                .Select(unit => new Holder(unit.UnitId, $"Unit {unit.UnitId}", unit.UnitId / 100, unit.Held.Count, unit.Held.Count(child => child.Done)))];

        private static async Task<UpperItemOutlook> OutlookOfTheRootOver(Child[] children, Func<int, string>? unitName = null)
        {
            var items = new Dictionary<int, Feature>();
            var units = new Dictionary<int, Portfolio>();

            Portfolio UnitOn(int unitId)
            {
                if (!units.TryGetValue(unitId, out var unit))
                {
                    unit = new Portfolio { Id = unitId, Name = unitName?.Invoke(unitId) ?? $"Unit {unitId}" };
                    unit.PlaceOnUpperLevel(LevelId.FromNumber(unitId / 100));
                    units[unitId] = unit;
                }

                return unit;
            }

            var root = AFeature(1);
            root.UpperUnits.Add(UnitOn(400));
            items[1] = root;

            var nextId = 2;
            foreach (var child in children)
            {
                var item = AFeature(nextId, child.Done, parent: "F-1");
                foreach (var holder in child.Holders)
                {
                    item.UpperUnits.Add(UnitOn(holder));
                }

                items[nextId] = item;
                var childReference = item.ReferenceId;
                nextId++;
                foreach (var grandchild in child.Grandchildren)
                {
                    var below = AFeature(nextId, grandchild.Done, parent: childReference);
                    foreach (var holder in grandchild.Holders)
                    {
                        below.UpperUnits.Add(UnitOn(holder));
                    }

                    items[nextId] = below;
                    nextId++;
                }
            }

            var forecasts = new Mock<IItemForecastReader>();
            forecasts.Setup(r => r.ForecastsOf(It.IsAny<IReadOnlyCollection<int>>(), ForecastParts.Completion))
                .ReturnsAsync((IReadOnlyCollection<int> ids, ForecastParts _) => (IReadOnlyDictionary<int, ItemForecast>)ids.ToDictionary(id => id, id => AForecast(id)));

            var answer = await new UpperItemOutlooks(new FeaturesHeldInMemory(() => items.Values), forecasts.Object, BuiltLevels.UpTo(4)).OutlookOfEach([1]);

            return answer[1];
        }

        private static List<Holder> HoldersOf(UpperItemOutlook outlook)
        {
            var carried = typeof(UpperItemOutlook).GetProperty("UnitsBelow");
            Assert.That(carried, Is.Not.Null, "The outlook of an upper item must carry the units holding its directly-below items, so a reader can show how far each one is.");

            var holders = JsonSerializer.SerializeToElement(carried!.GetValue(outlook), Web);

            return [.. holders.EnumerateArray().Select(holder => new Holder(
                NumberOf(holder, "unitId", "id"),
                holder.GetProperty("name").GetString() ?? string.Empty,
                NumberOf(holder, "level", "levelId"),
                NumberOf(holder, "total"),
                NumberOf(holder, "done")))];
        }

        private static int NumberOf(JsonElement holder, params string[] names)
        {
            foreach (var name in names)
            {
                if (holder.TryGetProperty(name, out var value))
                {
                    return value.GetInt32();
                }
            }

            throw new AssertionException($"A holder must state its {names[0]}.");
        }
    }
}
