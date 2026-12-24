using System.Reflection;
using Lighthouse.Backend.Cache;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.AppSettings;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application
{
    /// <summary>
    /// Units that existed before all levels shared one counter kept their numbers, so a leaf unit 3 and an upper
    /// unit 3 can both exist. Their metrics are remembered in one process-wide cache, under the same metric names,
    /// and each level has a refresh interval of its own.
    /// </summary>
    [TestFixture]
    public class UnitMetricsCachesTest
    {
        private const string Throughput = "Throughput_2026-11-01_2026-11-30";

        private const string CycleTimes = "CycleTimePercentiles_2026-11-01_2026-11-30";

        private const string Recalculated = "calculated again";

        private const int LeafUnitRefreshMinutes = 10;

        private const int UpperUnitRefreshMinutes = 40;

        private static readonly TimeSpan OneSecond = TimeSpan.FromSeconds(1);

        private RememberedMetrics metrics;

        [SetUp]
        public void SetUp()
        {
            metrics = new RememberedMetrics(LeafUnitRefreshMinutes, UpperUnitRefreshMinutes);
        }

        [TestCaseSource(nameof(UnitsOnTwoLevelsWithTheSameNumber))]
        public void Units_on_two_levels_with_the_same_number_each_get_their_own_answer(Unit askedFirst, Unit askedSecond)
        {
            var firstAnswer = metrics.Ask(askedFirst, Throughput, "12 items");
            var secondAnswer = metrics.Ask(askedSecond, Throughput, "5 items");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(firstAnswer, Is.EqualTo("12 items"));
                Assert.That(secondAnswer, Is.EqualTo("5 items"), "The unit asked second was given the numbers of the other unit.");
                Assert.That(metrics.Ask(askedFirst, Throughput, Recalculated), Is.EqualTo("12 items"), "The unit asked first lost its remembered answer to the other unit.");
                Assert.That(metrics.Ask(askedSecond, Throughput, Recalculated), Is.EqualTo("5 items"), "The unit asked second does not keep its own remembered answer.");
            }
        }

        [TestCaseSource(nameof(UnitsWithTheRefreshIntervalOfTheirLevel))]
        public void An_answer_is_remembered_until_the_refresh_interval_of_the_unit_s_own_level_is_over(Unit unit, int refreshMinutes)
        {
            metrics.Ask(unit, Throughput, "12 items");

            metrics.LetTimePass(TimeSpan.FromMinutes(refreshMinutes) - OneSecond);
            var justBefore = metrics.Ask(unit, Throughput, Recalculated);

            metrics.LetTimePass(OneSecond);
            var onceOver = metrics.Ask(unit, Throughput, Recalculated);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(justBefore, Is.EqualTo("12 items"), $"The answer was dropped before the {refreshMinutes} minutes of the unit's level were over.");
                Assert.That(onceOver, Is.EqualTo(Recalculated), $"The answer was still served after the {refreshMinutes} minutes of the unit's level.");
            }
        }

        [TestCaseSource(nameof(UnitsWhoseNumbersAreEasyToMixUp))]
        public void Dropping_a_unit_s_answers_drops_all_of_them_and_none_of_another_unit(Unit dropped, Unit kept)
        {
            metrics.Ask(dropped, Throughput, "12 items");
            metrics.Ask(dropped, CycleTimes, "8 days");
            metrics.Ask(kept, Throughput, "5 items");

            metrics.Drop(dropped);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(metrics.Ask(dropped, Throughput, Recalculated), Is.EqualTo(Recalculated), "The dropped unit is still served its old throughput.");
                Assert.That(metrics.Ask(dropped, CycleTimes, Recalculated), Is.EqualTo(Recalculated), "The dropped unit is still served its old cycle times.");
                Assert.That(metrics.Ask(kept, Throughput, Recalculated), Is.EqualTo("5 items"), "The other unit lost its answer.");
            }
        }

        private static IEnumerable<TestCaseData> UnitsOnTwoLevelsWithTheSameNumber()
        {
            yield return new TestCaseData(LeafUnit(3), UpperUnit(3)).SetArgDisplayNames("leaf unit 3 first", "upper unit 3 second");
            yield return new TestCaseData(UpperUnit(3), LeafUnit(3)).SetArgDisplayNames("upper unit 3 first", "leaf unit 3 second");
            yield return new TestCaseData(UpperUnit(3), UnitOnTheThirdLevel(3)).SetArgDisplayNames("upper unit 3 first", "unit 3 one level higher second");
        }

        private static IEnumerable<TestCaseData> UnitsWithTheRefreshIntervalOfTheirLevel()
        {
            yield return new TestCaseData(LeafUnit(3), LeafUnitRefreshMinutes).SetArgDisplayNames("leaf unit", "10 minutes");
            yield return new TestCaseData(UpperUnit(3), UpperUnitRefreshMinutes).SetArgDisplayNames("upper unit", "40 minutes");
            yield return new TestCaseData(UnitOnTheThirdLevel(3), UpperUnitRefreshMinutes).SetArgDisplayNames("unit on the third level", "40 minutes");
        }

        private static IEnumerable<TestCaseData> UnitsWhoseNumbersAreEasyToMixUp()
        {
            yield return new TestCaseData(LeafUnit(3), UpperUnit(3)).SetArgDisplayNames("leaf unit 3 dropped", "upper unit 3 kept");
            yield return new TestCaseData(UpperUnit(3), LeafUnit(3)).SetArgDisplayNames("upper unit 3 dropped", "leaf unit 3 kept");
            yield return new TestCaseData(LeafUnit(1), LeafUnit(11)).SetArgDisplayNames("leaf unit 1 dropped", "leaf unit 11 kept");
        }

        private static Team LeafUnit(int number) => new Team { Id = number, Name = $"Leaf unit {number}" };

        private static Portfolio UpperUnit(int number) => new Portfolio { Id = number, Name = $"Upper unit {number}" };

        private static Portfolio UnitOnTheThirdLevel(int number)
        {
            var unit = new Portfolio { Id = number, Name = $"Unit {number} on the third level" };
            unit.PlaceOnUpperLevel(LevelId.FromNumber(3));
            return unit;
        }

        /// <summary>
        /// Asks the metrics caches the way a metrics service does, always handing over a plain Unit. The two classes are
        /// found by name and their methods by what they take and return, so that a missing one is a failed check
        /// that says what is missing instead of a test project that does not compile.
        /// </summary>
        private sealed class RememberedMetrics
        {
            private const string Application = "Lighthouse.Backend.Modules.FlowMetrics.Application";

            private readonly FakeTimeProvider time = new(new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero));

            private readonly object cachesOfAllUnits;

            private readonly MethodInfo cacheOfAUnit;

            private readonly MethodInfo rememberedOrCalculated;

            private readonly MethodInfo dropAllOfAUnit;

            public RememberedMetrics(int leafUnitRefreshMinutes, int upperUnitRefreshMinutes)
            {
                var unitMetricsCaches = TypeNamed("UnitMetricsCaches", "gives a unit the metrics cache with the lifetime of its level");
                var metricsCache = TypeNamed("MetricsCache", "remembers and drops the metrics of a unit for one lifetime");

                var constructor = unitMetricsCaches.GetConstructor([typeof(Cache<string, object>), typeof(IAppSettingService)])
                    ?? throw new AssertionException("UnitMetricsCaches cannot be built from the process-wide Cache<string, object> and IAppSettingService. It needs exactly these two: where metrics are remembered, and the refresh interval of each level.");

                cacheOfAUnit = TheOnlyMethodOf(unitMetricsCaches, "takes a Unit and returns its MetricsCache",
                    method => method.ReturnType == metricsCache && method.GetParameters() is [{ ParameterType: var only }] && only == typeof(Unit));
                rememberedOrCalculated = TheOnlyMethodOf(metricsCache, "takes the unit, a metric name and a Func<TMetric> that calculates the metric, and returns the TMetric",
                    method => method.IsGenericMethodDefinition && method.GetGenericArguments().Length == 1 && method.GetParameters().Any(IsTheCalculation));
                dropAllOfAUnit = TheOnlyMethodOf(metricsCache, "takes the unit, returns nothing and drops all its metrics",
                    method => method.ReturnType == typeof(void) && method.GetParameters().Any(NamesTheUnit) && !method.GetParameters().Any(parameter => parameter.ParameterType == typeof(string)));

                cachesOfAllUnits = constructor.Invoke([new Cache<string, object>(time), RefreshedEvery(leafUnitRefreshMinutes, upperUnitRefreshMinutes)]);
            }

            /// <returns>The remembered answer, or <paramref name="calculated"/> when none is remembered.</returns>
            public string? Ask(Unit unit, string metric, string calculated)
                => (string?)Call(rememberedOrCalculated.MakeGenericMethod(typeof(string)), unit, metric, () => calculated);

            public void Drop(Unit unit) => Call(dropAllOfAUnit, unit);

            public void LetTimePass(TimeSpan duration) => time.Advance(duration);

            private object? Call(MethodInfo method, Unit unit, string? metric = null, Func<string>? calculate = null)
            {
                var cache = cacheOfAUnit.Invoke(cachesOfAllUnits, [unit]);

                return method.Invoke(cache, [.. method.GetParameters().Select(parameter => ArgumentFor(parameter, unit, metric, calculate))]);
            }

            private static object? ArgumentFor(ParameterInfo parameter, Unit unit, string? metric, Func<string>? calculate)
            {
                return parameter.ParameterType switch
                {
                    var type when type == typeof(Unit) => unit,
                    var type when type == typeof(UnitId) => UnitId.Of(unit),
                    var type when type == typeof(string) => metric,
                    var type when type == typeof(Func<string>) => calculate,
                    var type when type == typeof(ILogger) => NullLogger.Instance,
                    var type => throw new AssertionException($"MetricsCache.{parameter.Member.Name} asks for a {type.Name}. A metric is named by its unit and its metric name alone; besides those it may take the calculation and a logger."),
                };
            }

            private static bool IsTheCalculation(ParameterInfo parameter)
                => parameter.ParameterType.IsGenericType && parameter.ParameterType.GetGenericTypeDefinition() == typeof(Func<>);

            private static bool NamesTheUnit(ParameterInfo parameter)
                => parameter.ParameterType == typeof(Unit) || parameter.ParameterType == typeof(UnitId);

            private static Type TypeNamed(string name, string purpose)
                => typeof(Unit).Assembly.GetType($"{Application}.{name}")
                    ?? throw new AssertionException($"{Application}.{name} does not exist, so no unit gets a metrics cache of its own. Add the class: it {purpose}.");

            private static MethodInfo TheOnlyMethodOf(Type type, string description, Func<MethodInfo, bool> matches)
            {
                var found = type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Where(matches).ToList();

                return found.Count == 1
                    ? found[0]
                    : throw new AssertionException($"{type.Name} needs exactly one public method that {description}, but has {found.Count}.");
            }

            private static IAppSettingService RefreshedEvery(int leafUnitMinutes, int upperUnitMinutes)
            {
                var settings = new Mock<IAppSettingService>();
                settings.Setup(service => service.GetTeamDataRefreshSettings()).Returns(new RefreshSettings { Interval = leafUnitMinutes });
                settings.Setup(service => service.GetFeatureRefreshSettings()).Returns(new RefreshSettings { Interval = upperUnitMinutes });
                return settings.Object;
            }
        }
    }
}
