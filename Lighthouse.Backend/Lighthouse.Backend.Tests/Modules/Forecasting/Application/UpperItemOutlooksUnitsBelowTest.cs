using System.Text.Json;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Moq;
using static Lighthouse.Backend.Tests.Modules.Forecasting.Contracts.ItemsOfTheOutlookTests;

namespace Lighthouse.Backend.Tests.Modules.Forecasting.Application
{
    /// <summary>Which units hold the items directly below an upper item, and how far each one is.</summary>
    [TestFixture]
    public class UpperItemOutlooksUnitsBelowTest
    {
        private const int Cases = 60;

        private static readonly int[] LevelTwoUnits = [201, 202, 203, 204];

        private static readonly int[] LevelThreeUnits = [301, 302];

        private static readonly int[] SameNamedUnitsByTheirId = [201, 202];

        private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

        private sealed record Child(bool IsUpper, bool Done, int[] Holders, Child[] Grandchildren);

        private sealed record Holder(int UnitId, string Name, int Level, int Total, int Done);

        [Test]
        public async Task Each_unit_holding_items_directly_below_an_item_counts_its_items_and_how_many_are_done_whatever_lies_deeper()
        {
            for (var seed = 1; seed <= Cases; seed++)
            {
                var children = AForestOfChildren(new Random(seed));
                var outlook = await OutlookOfTheRootOver(children);

                var observed = HoldersOf(outlook).OrderBy(holder => holder.UnitId).ToList();
                var expected = ExpectedHoldersOf(children);
                var because = $"seed {seed}: {children.Length} items directly below, replay with this seed";

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(observed.Select(holder => (holder.UnitId, holder.Total, holder.Done)), Is.EqualTo(expected.Select(holder => (holder.UnitId, holder.Total, holder.Done))), because);
                    Assert.That(observed.Select(holder => (holder.Name, holder.Level)), Is.EqualTo(expected.Select(holder => (holder.Name, holder.Level))), because);
                    Assert.That(observed.All(holder => holder.Total >= 1 && holder.Done <= holder.Total), Is.True, because);
                    Assert.That((outlook.ItemsBelow, outlook.ItemsBelowDone), Is.EqualTo((children.Length, children.Count(child => child.Done))), because);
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
            var outlook = await OutlookOfTheRootOver([new Child(false, false, [202, 201], [])], unitName: _ => "Same name");

            Assert.That(HoldersOf(outlook).Select(holder => holder.UnitId), Is.EqualTo(SameNamedUnitsByTheirId));
        }

        private static Child[] AForestOfChildren(Random random)
        {
            // Every forest holds the three shapes the law is about: an item held by two units, one held by none, and a done one.
            var shapes = new List<Child>
            {
                new(false, false, [201, 202], []),
                new(false, false, [], []),
                new(false, true, [203], []),
            };

            var extras = random.Next(0, 6);
            for (var index = 0; index < extras; index++)
            {
                var isUpper = random.Next(3) == 0;
                var pool = isUpper ? LevelThreeUnits : LevelTwoUnits;
                var holders = pool.Where(unit => random.Next(2) == 0).Take(3).ToArray();
                if (isUpper && holders.Length == 0)
                {
                    holders = [pool[random.Next(pool.Length)]];
                }

                var grandchildren = isUpper
                    ? Enumerable.Range(0, random.Next(0, 3)).Select(position => new Child(false, random.Next(2) == 0, LevelTwoUnits.Where(unit => random.Next(2) == 0).ToArray(), [])).ToArray()
                    : [];
                shapes.Add(new Child(isUpper, random.Next(2) == 0, holders, grandchildren));
            }

            return [.. shapes];
        }

        private static List<Holder> ExpectedHoldersOf(Child[] children)
            => [.. LevelTwoUnits.Concat(LevelThreeUnits).Order()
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

            var work = new Mock<IFeatureWorkReader>();
            work.Setup(w => w.FeaturesWithTheirWork(It.IsAny<IReadOnlyCollection<int>>()))
                .ReturnsAsync((IReadOnlyCollection<int> ids) => [.. items.Values.Where(item => ids.Contains(item.Id)).OrderBy(item => item.Id)]);
            work.Setup(w => w.ChildrenOf(It.IsAny<IReadOnlyCollection<int>>()))
                .ReturnsAsync((IReadOnlyCollection<int> ids) => (IReadOnlyDictionary<int, IReadOnlyList<Feature>>)ids.Distinct().ToDictionary(
                    id => id,
                    id => (IReadOnlyList<Feature>)[.. items.Values.Where(child => child.ParentReferenceId == items[id].ReferenceId && child.Id != id).OrderBy(child => child.Id)]));
            var forecasts = new Mock<IItemForecastReader>();
            forecasts.Setup(r => r.ForecastsOf(It.IsAny<IReadOnlyCollection<int>>(), ForecastParts.Completion))
                .ReturnsAsync((IReadOnlyCollection<int> ids, ForecastParts _) => (IReadOnlyDictionary<int, ItemForecast>)ids.ToDictionary(id => id, id => AForecast(id)));

            var answer = await new UpperItemOutlooks(work.Object, forecasts.Object).OutlookOfEach([1]);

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
