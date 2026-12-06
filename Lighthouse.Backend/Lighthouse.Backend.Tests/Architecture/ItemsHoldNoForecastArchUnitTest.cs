using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Tests.Architecture.ItemForecastFixtures;
using Mono.Cecil;

namespace Lighthouse.Backend.Tests.Architecture
{
    /// <summary>
    /// The forecast of an item is Forecasting's own aggregate, held apart from the item it forecasts. So an item names
    /// no forecast type (no forecast row, no histogram row and not the forecast of an item), and a forecast row holds
    /// only the keys of its item and its team, never a navigation to them. Both lists are empty and compared in both
    /// directions, so a newcomer fails and is named. The comparison is driven here with made-up types in a fixture
    /// namespace, because the failure cannot be shown on the real code without breaking it.
    /// </summary>
    [TestFixture]
    public class ItemsHoldNoForecastArchUnitTest
    {
        private const string AnyNamespace = ".*";

        private const string FixtureNamespace = @"^Lighthouse\.Backend\.Tests\.Architecture\.ItemForecastFixtures$";

        /// <summary>Items that name a forecast type, written "item names forecast type". Never add an entry.</summary>
        private static readonly string[] ItemsThatNameAForecastType = [];

        /// <summary>Forecast row members that navigate to an item or a team, written "row.member". Never add an entry.</summary>
        private static readonly string[] RowNavigationsToTheItemOrTheTeam = [];

        private static readonly Type[] ProductionTypes = typeof(Feature).Assembly.GetTypes();

        private static readonly string[] ProductionItems =
        [
            .. ProductionTypes.Where(type => typeof(WorkItemBase).IsAssignableFrom(type)).Select(type => type.FullName!),
        ];

        private static readonly string[] ProductionForecastRows =
        [
            .. ProductionTypes.Where(type => typeof(ForecastBase).IsAssignableFrom(type)).Select(type => type.FullName!),
            typeof(IndividualSimulationResult).FullName!,
        ];

        private static readonly string[] ForecastTypes = [.. ProductionForecastRows, typeof(ItemForecast).FullName!];

        private static readonly string[] WhatARowMayNotNavigateTo = [typeof(Feature).FullName!, typeof(Team).FullName!];

        private static readonly string[] MadeUpItems =
        [
            typeof(MadeUpItemHoldingCompletionRows).FullName!,
            typeof(MadeUpItemAskingItsForecast).FullName!,
            typeof(MadeUpItemReadingHistogramsInALambda).FullName!,
            typeof(MadeUpItemHoldingNoForecast).FullName!,
        ];

        private static readonly string[] MadeUpRows =
        [
            typeof(MadeUpRowNavigatingToItsItem).FullName!,
            typeof(MadeUpRowNavigatingToItsTeams).FullName!,
            typeof(MadeUpRowHoldingOnlyKeys).FullName!,
            typeof(MadeUpRowTakingATeamForItsKey).FullName!,
        ];

        private static readonly Lazy<ModuleDefinition> FixtureModule = new(() => IlDependencies.ReadModule(typeof(MadeUpItemHoldingNoForecast).Assembly));

        private static readonly Lazy<ModuleDefinition> ProductionModule = new(() => IlDependencies.ReadModule(typeof(Feature).Assembly));

        // ---- The real code ----

        [Test]
        public void AnItem_NamesNoForecastType()
        {
            Assert.That(ProductionItems, Does.Contain(typeof(Feature).FullName), "the scan no longer sees the Feature, so this check proves nothing");

            AssertTheItemsNamingAForecastTypeAreExactly(ProductionModule.Value, AnyNamespace, ProductionItems, ItemsThatNameAForecastType);
        }

        [Test]
        public void AForecastRow_HoldsNoNavigationToItsItemOrItsTeam()
        {
            Assert.That(
                ProductionForecastRows,
                Does.Contain(typeof(WhenForecast).FullName).And.Contain(typeof(StartForecast).FullName),
                "the scan no longer sees the completion and start rows, so this check proves nothing");

            AssertTheRowNavigationsAreExactly(ProductionModule.Value, ProductionForecastRows, RowNavigationsToTheItemOrTheTeam);
        }

        // ---- The two-way comparison, driven with made-up types ----

        [Test]
        public void AMadeUpItemNamingAForecastType_FailsAndIsNamedWithTheTypeItNames()
        {
            var failure = Assert.Throws<AssertionException>(
                () => AssertTheItemsNamingAForecastTypeAreExactly(FixtureModule.Value, FixtureNamespace, MadeUpItems, []));

            Assert.That(
                failure!.Message,
                Does.Contain($"{typeof(MadeUpItemHoldingCompletionRows).FullName} names {typeof(WhenForecast).FullName}")
                    .And.Contain($"{typeof(MadeUpItemAskingItsForecast).FullName} names {typeof(ItemForecast).FullName}")
                    .And.Contain($"{typeof(MadeUpItemReadingHistogramsInALambda).FullName} names {typeof(IndividualSimulationResult).FullName}"));
        }

        [Test]
        public void AMadeUpItemHoldingNoForecast_IsNotNamed()
        {
            var failure = Assert.Throws<AssertionException>(
                () => AssertTheItemsNamingAForecastTypeAreExactly(FixtureModule.Value, FixtureNamespace, MadeUpItems, []));

            Assert.That(
                failure!.Message,
                Does.Not.Contain(typeof(MadeUpItemHoldingNoForecast).FullName).And.Not.Contain("+<"),
                "neither an item holding no forecast nor a compiler-made nested type may be reported");
        }

        [Test]
        public void AListedItemThatNoLongerNamesAForecastType_FailsAndIsNamedUntilItIsDeleted()
        {
            var stale = $"{typeof(MadeUpItemHoldingNoForecast).FullName} names {typeof(WhenForecast).FullName}";
            var listed = ItemsNamingAForecastType(FixtureModule.Value, FixtureNamespace, MadeUpItems).Append(stale).ToList();

            var failure = Assert.Throws<AssertionException>(
                () => AssertTheItemsNamingAForecastTypeAreExactly(FixtureModule.Value, FixtureNamespace, MadeUpItems, listed));

            Assert.That(failure!.Message, Does.Contain(stale).And.Contain("delete"));
        }

        [Test]
        public void AMadeUpRowNavigatingToItsItemOrItsTeam_FailsAndIsNamedWithTheMember()
        {
            var failure = Assert.Throws<AssertionException>(() => AssertTheRowNavigationsAreExactly(FixtureModule.Value, MadeUpRows, []));

            Assert.That(
                failure!.Message,
                Does.Contain($"{typeof(MadeUpRowNavigatingToItsItem).FullName}.{nameof(MadeUpRowNavigatingToItsItem.Item)}")
                    .And.Contain($"{typeof(MadeUpRowNavigatingToItsTeams).FullName}.{nameof(MadeUpRowNavigatingToItsTeams.Teams)}"));
        }

        [Test]
        public void AMadeUpRowHoldingOnlyTheKeys_IsNotNamedEvenWhenItIsBuiltFromATeam()
        {
            var failure = Assert.Throws<AssertionException>(() => AssertTheRowNavigationsAreExactly(FixtureModule.Value, MadeUpRows, []));

            Assert.That(
                failure!.Message,
                Does.Not.Contain(typeof(MadeUpRowHoldingOnlyKeys).FullName).And.Not.Contain(typeof(MadeUpRowTakingATeamForItsKey).FullName));
        }

        [Test]
        public void AListedRowNavigationThatIsGone_FailsAndIsNamedUntilItIsDeleted()
        {
            var stale = $"{typeof(MadeUpRowHoldingOnlyKeys).FullName}.Item";
            var listed = RowNavigationsIn(FixtureModule.Value, MadeUpRows).Append(stale).ToList();

            var failure = Assert.Throws<AssertionException>(() => AssertTheRowNavigationsAreExactly(FixtureModule.Value, MadeUpRows, listed));

            Assert.That(failure!.Message, Does.Contain(stale).And.Contain("delete"));
        }

        [Test]
        public void BothListsWrittenExactlyAsTheMadeUpTypesOffend_Pass()
        {
            var items = ItemsNamingAForecastType(FixtureModule.Value, FixtureNamespace, MadeUpItems);
            var navigations = RowNavigationsIn(FixtureModule.Value, MadeUpRows);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(items, Is.Not.Empty, "the made-up items no longer name a forecast type, so this check proves nothing");
                Assert.That(navigations, Is.Not.Empty, "the made-up rows no longer navigate, so this check proves nothing");
                Assert.DoesNotThrow(() => AssertTheItemsNamingAForecastTypeAreExactly(FixtureModule.Value, FixtureNamespace, MadeUpItems, items));
                Assert.DoesNotThrow(() => AssertTheRowNavigationsAreExactly(FixtureModule.Value, MadeUpRows, navigations));
            }
        }

        // ---- The scans the comparisons are fed from ----

        private static void AssertTheItemsNamingAForecastTypeAreExactly(ModuleDefinition module, string namespacePattern, IReadOnlyCollection<string> items, IEnumerable<string> listed)
            => InlineBaseline.AssertMatches(
                ItemsNamingAForecastType(module, namespacePattern, items),
                listed,
                "The forecast of an item is Forecasting's aggregate: ask IItemForecastReader for it instead of holding or naming it on the item.");

        private static void AssertTheRowNavigationsAreExactly(ModuleDefinition module, IReadOnlyCollection<string> rows, IEnumerable<string> listed)
            => InlineBaseline.AssertMatches(
                RowNavigationsIn(module, rows),
                listed,
                "A forecast row keeps the key of its item and its team, mapped without a navigation: remove the member and keep the key.");

        // Read from the compiled IL: an item names a forecast type when its fields, properties, method signatures,
        // bodies, lambdas or async methods reference one. A lambda or async method counts for the item that wrote it.
        private static List<string> ItemsNamingAForecastType(ModuleDefinition module, string namespacePattern, IReadOnlyCollection<string> items)
            => [.. IlDependencies.DependentsIn(module, namespacePattern, type => ForecastTypes.Contains(type.FullName))
                .Where(dependent => items.Contains(dependent.TypeName))
                .SelectMany(dependent => dependent.Targets.Select(target => $"{dependent.TypeName} names {target}"))
                .Order(StringComparer.Ordinal)];

        // A navigation is a property or a hand-written field whose type, or element type, is the item or the team.
        // A constructor that takes a team only to read its key holds no navigation.
        private static List<string> RowNavigationsIn(ModuleDefinition module, IReadOnlyCollection<string> rows)
            => [.. module.Types
                .Where(type => rows.Contains(type.FullName))
                .SelectMany(type => type.Properties.Select(property => (Row: type.FullName, Member: property.Name, Type: property.PropertyType))
                    .Concat(type.Fields.Where(field => !field.Name.StartsWith('<')).Select(field => (Row: type.FullName, Member: field.Name, Type: field.FieldType))))
                .Where(member => NamesTheItemOrTheTeam(member.Type))
                .Select(member => $"{member.Row}.{member.Member}")
                .Distinct(StringComparer.Ordinal)
                .Order(StringComparer.Ordinal)];

        private static bool NamesTheItemOrTheTeam(TypeReference type)
            => WhatARowMayNotNavigateTo.Contains(type.GetElementType().FullName)
                || (type is GenericInstanceType generic && generic.GenericArguments.Any(NamesTheItemOrTheTeam));
    }
}

namespace Lighthouse.Backend.Tests.Architecture.ItemForecastFixtures
{
    internal sealed class MadeUpItemHoldingCompletionRows
    {
        public List<WhenForecast> CompletionRows { get; } = [];
    }

    internal sealed class MadeUpItemAskingItsForecast
    {
        public double LikelihoodIn(ItemForecast forecast, int days) => forecast.LikelihoodFor(days);
    }

    internal sealed class MadeUpItemReadingHistogramsInALambda
    {
        public Func<IEnumerable<object>, int> CountRuns { get; } = rows => rows.OfType<IndividualSimulationResult>().Sum(row => row.Value);
    }

    internal sealed class MadeUpItemHoldingNoForecast
    {
        public int Answer => 42;
    }

    internal sealed class MadeUpRowNavigatingToItsItem
    {
        public int FeatureId { get; set; }

        public Feature Item { get; set; } = null!;
    }

    internal sealed class MadeUpRowNavigatingToItsTeams
    {
        public List<Team> Teams { get; } = [];
    }

    internal sealed class MadeUpRowHoldingOnlyKeys
    {
        public int FeatureId { get; set; }

        public int? TeamId { get; set; }
    }

    internal sealed class MadeUpRowTakingATeamForItsKey(Team? team)
    {
        public int? TeamId { get; } = team?.Id;
    }
}
