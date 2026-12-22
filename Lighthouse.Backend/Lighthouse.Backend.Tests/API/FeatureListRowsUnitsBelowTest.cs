using System.Text.Json;
using Lighthouse.Backend.API;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Application.Dependencies;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Tests.TestDoubles;
using Moq;
using Lighthouse.Backend.Tests.TestHelpers;
using static Lighthouse.Backend.Tests.Modules.Forecasting.Contracts.ItemsOfTheOutlookTests;

namespace Lighthouse.Backend.Tests.API
{
    /// <summary>
    /// A row of an item above the Teams names the units below that hold its items, and never one the reader may not open;
    /// the progress of the whole item stays the same either way.
    /// </summary>
    [TestFixture]
    public class FeatureListRowsUnitsBelowTest
    {
        private const int TheInitiativeUnit = 400;

        private const int Northwind = 201;

        private const int Contoso = 202;

        private static readonly DateTimeOffset Now = new(2026, 10, 24, 9, 0, 0, TimeSpan.Zero);

        private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

        private Feature initiative = null!;

        private Dictionary<int, Feature> items = [];

        [SetUp]
        public void AnInitiativeWhoseItemsAreHeldByTwoUnits()
        {
            var northwind = new Portfolio { Id = Northwind, Name = "Northwind" };
            var contoso = new Portfolio { Id = Contoso, Name = "Contoso" };
            var strategy = new Portfolio { Id = TheInitiativeUnit, Name = "Strategy" };
            strategy.PlaceOnUpperLevel(LevelId.FromNumber(4));

            initiative = AFeature(1);
            initiative.UpperUnits.Add(strategy);
            items = new Dictionary<int, Feature>
            {
                [1] = initiative,
                [2] = HeldBy(AFeature(2, done: true, parent: "F-1"), northwind),
                [3] = HeldBy(AFeature(3, parent: "F-1"), northwind),
                [4] = HeldBy(AFeature(4, parent: "F-1"), contoso),
            };
        }

        [Test]
        public async Task A_unit_the_reader_may_not_open_gets_no_row_and_no_name_while_its_items_still_count_for_the_whole_item()
        {
            var row = await TheRowOf(initiative, readable: [TheInitiativeUnit, Northwind]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(UnitsBelowOf(row).Select(unit => (unit.Id, unit.Name, unit.Level, unit.Done, unit.Total)), Is.EqualTo(new[] { (Northwind, "Northwind", 2, 1, 2) }), "Only the unit the reader may open is named, with the items it holds and how many are done.");
                Assert.That((row.ProgressDone, row.ProgressTotal), Is.EqualTo((1, 3)), "The unit the reader may not open still counts in the progress of the whole item.");
                Assert.That(JsonSerializer.Serialize(row, Web), Does.Not.Contain("Contoso"), "The name of a unit the reader may not open must not reach the reader in any field.");
            }
        }

        [Test]
        public async Task An_item_whose_holders_are_all_closed_to_the_reader_lists_none_and_keeps_its_progress()
        {
            var row = await TheRowOf(initiative, readable: [TheInitiativeUnit]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(UnitsBelowOf(row), Is.Empty);
                Assert.That((row.ProgressDone, row.ProgressTotal), Is.EqualTo((1, 3)));
            }
        }

        [Test]
        public async Task An_item_whose_holders_are_all_open_to_the_reader_lists_every_one_by_name()
        {
            var row = await TheRowOf(initiative, readable: [TheInitiativeUnit, Northwind, Contoso]);

            Assert.That(UnitsBelowOf(row).Select(unit => (unit.Id, unit.Done, unit.Total)), Is.EqualTo(new[] { (Contoso, 0, 1), (Northwind, 1, 2) }));
        }

        [Test]
        public async Task The_other_reads_of_an_item_also_leave_out_a_unit_the_reader_may_not_open_and_keep_its_items_in_the_progress()
        {
            var facts = (await UpperItemFacts.OfTheUpperItemsAmong([initiative], TheOutlookReader(), null, CancellationToken.None))[initiative.Id];

            var item = new Lighthouse.Backend.API.DTO.FeatureDto(initiative, AForecast(1), new FakeLighthouseClock(Now), [], false, null, OpenToTheReader.Teams([], TheInitiativeUnit, Northwind), upperItem: facts);

            var wire = JsonSerializer.SerializeToElement(item, Web);
            Assert.That(wire.TryGetProperty("unitsBelow", out var unitsBelow), Is.True, "An item read in full must carry unitsBelow like a row of the list.");
            using (Assert.EnterMultipleScope())
            {
                Assert.That(unitsBelow.EnumerateArray().Select(unit => unit.GetProperty("id").GetInt32()), Is.EqualTo(new[] { Northwind }));
                Assert.That((item.ProgressDone, item.ProgressTotal), Is.EqualTo((1, 3)));
                Assert.That(wire.GetRawText(), Does.Not.Contain("Contoso"), "The name of a unit the reader may not open must not reach the reader in any field.");
            }
        }

        private static Feature HeldBy(Feature item, Portfolio unit)
        {
            item.UpperUnits.Add(unit);

            return item;
        }

        private UpperItemOutlooks TheOutlookReader()
        {
            var work = new Mock<IFeatureWorkReader>();
            work.Setup(w => w.FeaturesWithTheirWork(It.IsAny<IReadOnlyCollection<int>>()))
                .ReturnsAsync((IReadOnlyCollection<int> ids) => [.. items.Values.Where(candidate => ids.Contains(candidate.Id)).OrderBy(candidate => candidate.Id)]);
            work.Setup(w => w.ChildrenOf(It.IsAny<IReadOnlyCollection<int>>()))
                .ReturnsAsync((IReadOnlyCollection<int> ids) => (IReadOnlyDictionary<int, IReadOnlyList<Feature>>)ids.Distinct().ToDictionary(
                    id => id,
                    id => (IReadOnlyList<Feature>)[.. items.Values.Where(child => child.ParentReferenceId == items[id].ReferenceId && child.Id != id).OrderBy(child => child.Id)]));
            var forecasts = new Mock<IItemForecastReader>();
            forecasts.Setup(r => r.ForecastsOf(It.IsAny<IReadOnlyCollection<int>>(), ForecastParts.Completion))
                .ReturnsAsync((IReadOnlyCollection<int> ids, ForecastParts _) => (IReadOnlyDictionary<int, ItemForecast>)ids.ToDictionary(id => id, id => AForecast(id)));

            return new UpperItemOutlooks(work.Object, forecasts.Object);
        }

        private async Task<Lighthouse.Backend.API.DTO.FeatureListRowDto> TheRowOf(Feature item, HashSet<int> readable)
        {
            var blackouts = new Mock<IBlackoutPeriodService>();
            blackouts.Setup(service => service.GetEffectiveBlackoutDays(It.IsAny<DateTime>(), It.IsAny<DateTime>())).Returns([]);

            var rows = new FeatureListRows(blackouts.Object, Mock.Of<IBlockedItemService>(), new FakeLighthouseClock(Now), new ForecastsArrangedForTheFeatures(item), UnitsOfTheTeams.Of([]), TheOutlookReader());
            var read = new FeatureListRead(
                [item],
                readable,
                new Dictionary<int, int> { [item.Id] = 1 },
                new Dictionary<int, FeatureMoveVerdict> { [item.Id] = FeatureMoveVerdict.Allowed },
                new DependenciesAsRead([], readable, []),
                [],
                [],
                [],
                teamIds => Task.FromResult(teamIds.ToHashSet()));

            return (await rows.Of(read)).Features.Single();
        }

        private static List<(int Id, string Name, int Level, int Done, int Total)> UnitsBelowOf(Lighthouse.Backend.API.DTO.FeatureListRowDto row)
        {
            var wire = JsonSerializer.SerializeToElement(row, Web);
            Assert.That(wire.TryGetProperty("unitsBelow", out var unitsBelow), Is.True, "A row of an item above the Teams must carry unitsBelow, the units below that hold its items, so the list can show how far each one is.");

            return [.. unitsBelow.EnumerateArray().Select(unit => (
                unit.GetProperty("id").GetInt32(),
                unit.GetProperty("name").GetString() ?? string.Empty,
                unit.GetProperty("level").GetInt32(),
                unit.GetProperty("done").GetInt32(),
                unit.GetProperty("total").GetInt32()))];
        }
    }
}
