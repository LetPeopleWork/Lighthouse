using System.Globalization;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using FlowThroughput = Lighthouse.Backend.Modules.FlowMetrics.Contracts.Throughput;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application
{
    /// <summary>
    /// A reader asks a leaf unit's throughput chart, its process behaviour chart and its forecast predictability
    /// score for a view. "filtered" in any letter case shows the filtered answer; any other or missing view shows
    /// the unfiltered one, and the predictability score skips the filter when no view is given.
    /// </summary>
    public class ThroughputViewQueryTest
    {
        private static readonly DateTime Start = new(2026, 12, 1);

        private static readonly DateTime End = new(2026, 12, 14);

        private CultureInfo? culture;

        [SetUp]
        public void ReadViewNamesUnderTurkishLetterCase()
        {
            culture = CultureInfo.CurrentCulture;
            CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
        }

        [TearDown]
        public void RestoreTheCulture()
        {
            CultureInfo.CurrentCulture = culture!;
        }

        [TestCase("filtered")]
        [TestCase("Filtered")]
        [TestCase("FILTERED")]
        public void ShowTheFilteredThroughput_WhenTheViewIsFilteredInAnyLetterCase(string view)
        {
            var answers = new Answers();

            var shown = answers.Port().Throughput(answers.LeafUnit, Start, End, ThroughputViewNamed(view));

            Assert.That(shown, Is.SameAs(answers.FilteredThroughput), FilteredExpected("throughput", view));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("unfiltered")]
        [TestCase("filtered ")]
        [TestCase("xfilteredx")]
        public void ShowTheUnfilteredThroughput_WhenTheViewIsMissingOrAnythingElse(string? view)
        {
            var answers = new Answers();

            var shown = answers.Port().Throughput(answers.LeafUnit, Start, End, ThroughputViewNamed(view));

            Assert.That(shown, Is.SameAs(answers.UnfilteredThroughput), UnfilteredExpected("throughput", view));
        }

        [TestCase("filtered")]
        [TestCase("Filtered")]
        public void ShowTheFilteredProcessBehaviourChart_WhenTheViewIsFilteredInAnyLetterCase(string view)
        {
            var answers = new Answers();

            var shown = answers.Port().ProcessBehaviour(answers.LeafUnit, Start, End, ThroughputViewNamed(view));

            Assert.That(shown, Is.SameAs(answers.FilteredChart), FilteredExpected("process behaviour chart", view));
        }

        [TestCase(null)]
        [TestCase("other")]
        public void ShowTheUnfilteredProcessBehaviourChart_WhenTheViewIsMissingOrAnythingElse(string? view)
        {
            var answers = new Answers();

            var shown = answers.Port().ProcessBehaviour(answers.LeafUnit, Start, End, ThroughputViewNamed(view));

            Assert.That(shown, Is.SameAs(answers.UnfilteredChart), UnfilteredExpected("process behaviour chart", view));
        }

        [TestCase("filtered")]
        [TestCase("Filtered")]
        public void ShowTheFilteredPredictabilityScore_WhenTheViewIsFilteredInAnyLetterCase(string view)
        {
            var answers = new Answers();

            var shown = answers.Port().PredictabilityScore(answers.LeafUnit, Start, End, ThroughputViewNamed(view));

            Assert.That(shown, Is.SameAs(answers.FilteredScore), FilteredExpected("predictability score", view));
        }

        [TestCase(null)]
        [TestCase("other")]
        public void SkipTheFilterForThePredictabilityScore_WhenTheViewIsMissingOrAnythingElse(string? view)
        {
            var answers = new Answers();

            var shown = answers.Port().PredictabilityScore(answers.LeafUnit, Start, End, ThroughputViewNamed(view));

            Assert.That(shown, Is.SameAs(answers.UnfilteredScore), UnfilteredExpected("predictability score", view));
        }

        /// <summary>
        /// A view is the filtered one exactly when its name equals "filtered" ignoring letter case, for any text
        /// of 0 to 12 characters, including texts that only contain "filtered" and case variants of it. Cases are
        /// generated from a fixed seed per case, so a failure names the seed that replays it.
        /// </summary>
        [Test]
        public void ChooseTheFilteredView_ExactlyWhenTheNameIsFilteredIgnoringLetterCase()
        {
            const string alphabet = "filtereDFILTERED xyz";

            for (var seed = 1; seed <= 200; seed++)
            {
                var random = new Random(seed);
                var name = seed % 7 == 0 ? null : seed % 11 == 0 ? "filtered " : seed % 3 == 0
                    ? string.Concat("filtered".Select(letter => random.Next(2) == 0 ? char.ToUpperInvariant(letter) : letter)) + (seed % 2 == 0 ? string.Empty : "d")
                    : new string([.. Enumerable.Range(0, random.Next(0, 13)).Select(_ => alphabet[random.Next(alphabet.Length)])]);
                var expectedFiltered = string.Equals(name, "filtered", StringComparison.OrdinalIgnoreCase);
                var answers = new Answers();

                var shown = answers.Port().Throughput(answers.LeafUnit, Start, End, ThroughputViewNamed(name));

                Assert.That(shown, Is.SameAs(expectedFiltered ? answers.FilteredThroughput : answers.UnfilteredThroughput),
                    $"The view named '{name ?? "(none)"}' (seed {seed}) must be {(expectedFiltered ? "filtered" : "unfiltered")}.");
            }
        }

        private static string FilteredExpected(string chart, string? view) =>
            $"WHAT: the {chart} for view '{view}' was not the filtered answer. WHY: view=filtered in any letter case shows the filtered data. HOW: ask the throughput metrics for the filtered mode.";

        private static string UnfilteredExpected(string chart, string? view) =>
            $"WHAT: the {chart} for view '{view}' was not the unfiltered answer. WHY: a missing or other view shows the leaf unit's own setting (or skips the filter for the predictability score). HOW: ask for the matching answer.";

        private static object ThroughputViewNamed(string? view)
        {
            var type = typeof(Team).Assembly.GetType(ViewTypeName);

            if (type == null)
            {
                Assert.Fail($"WHAT: the view value {ViewTypeName} does not exist. WHY: the view text is parsed once, in one place. HOW: add ThroughputView with a static Named(string? view).");
            }

            return type!.GetMethod("Named", [typeof(string)])!.Invoke(null, [view])!;
        }

        private const string ViewTypeName = "Lighthouse.Backend.Modules.FlowMetrics.Contracts.ThroughputView";

        private const string PortTypeName = "Lighthouse.Backend.Modules.FlowMetrics.Application.IThroughputViewQuery";

        private sealed class Answers
        {
            public Team LeafUnit { get; } = new() { Id = 1 };

            public Throughput FilteredThroughput { get; } = new([new List<WorkItemBase>()]);

            public Throughput UnfilteredThroughput { get; } = new([new List<WorkItemBase>(), new List<WorkItemBase>()]);

            public ProcessBehaviourChart FilteredChart { get; } = new() { Average = 1 };

            public ProcessBehaviourChart UnfilteredChart { get; } = new() { Average = 2 };

            public ForecastPredictabilityScore FilteredScore { get; } = new(new HowManyForecast());

            public ForecastPredictabilityScore UnfilteredScore { get; } = new(new HowManyForecast());

            private readonly Mock<IUnitThroughput> throughput = new();

            private readonly Mock<IUnitMetrics> unitMetrics = new();

            private readonly Mock<ILeafUnitThroughputMetrics> leafUnitMetrics = new();

            public Answers()
            {
                throughput.Setup(s => s.Of(LeafUnit, Start, End, ThroughputFilterMode.ApplyFilter)).Returns(FilteredThroughput);
                throughput.Setup(s => s.Of(LeafUnit, Start, End)).Returns(UnfilteredThroughput);
                leafUnitMetrics.Setup(s => s.ProcessBehaviour(LeafUnit, Start, End, ThroughputFilterMode.ApplyFilter, (DateOnly?)null)).Returns(FilteredChart);
                unitMetrics.Setup(s => s.ThroughputProcessBehaviour(LeafUnit, Start, End, (DateOnly?)null)).Returns(UnfilteredChart);
                leafUnitMetrics.Setup(s => s.PredictabilityScore(LeafUnit, Start, End, ThroughputFilterMode.ApplyFilter)).Returns(FilteredScore);
                leafUnitMetrics.Setup(s => s.PredictabilityScore(LeafUnit, Start, End, ThroughputFilterMode.SkipFilter)).Returns(UnfilteredScore);
            }

            public ThroughputPort Port() => ThroughputPort.Over(throughput.Object, unitMetrics.Object, leafUnitMetrics.Object);
        }

        /// <summary>
        /// Reaches the view capability through its interface, found by name, so that a capability that is not
        /// there yet fails the assertion about what a reader sees instead of failing the build of the whole test project.
        /// </summary>
        private sealed class ThroughputPort
        {
            private readonly Type portType;

            private readonly object instance;

            private ThroughputPort(Type portType, object instance)
            {
                this.portType = portType;
                this.instance = instance;
            }

            public static ThroughputPort Over(params object[] answering)
            {
                var portType = typeof(Team).Assembly.GetType(PortTypeName);

                if (portType == null)
                {
                    Assert.Fail($"WHAT: the throughput view capability {PortTypeName} does not exist. WHY: the choice of view must live in one capability the controllers call, not in the controller. HOW: add IThroughputViewQuery with Throughput, ProcessBehaviour and PredictabilityScore, each taking (leaf unit, start, end, view).");
                }

                var implementation = typeof(Team).Assembly.GetTypes().FirstOrDefault(type => type.IsClass && !type.IsAbstract && portType!.IsAssignableFrom(type));

                if (implementation == null)
                {
                    Assert.Fail($"WHAT: nothing implements {PortTypeName}. WHY: the controllers ask it for the view. HOW: add a class over the throughput metrics that implements it.");
                }

                return new ThroughputPort(portType!, Activator.CreateInstance(implementation!, answering)!);
            }

            public FlowThroughput Throughput(Team leafUnit, DateTime start, DateTime end, object view) => (FlowThroughput)Invoke(nameof(Throughput), leafUnit, start, end, view)!;

            public ProcessBehaviourChart ProcessBehaviour(Team leafUnit, DateTime start, DateTime end, object view) => (ProcessBehaviourChart)Invoke(nameof(ProcessBehaviour), leafUnit, start, end, view)!;

            public ForecastPredictabilityScore PredictabilityScore(Team leafUnit, DateTime start, DateTime end, object view) => (ForecastPredictabilityScore)Invoke(nameof(PredictabilityScore), leafUnit, start, end, view)!;

            private object? Invoke(string name, params object[] arguments)
            {
                var method = portType.GetMethod(name);

                if (method == null)
                {
                    Assert.Fail($"WHAT: the interface has no {name}. WHY: charts ask it for the chosen view. HOW: add {name}(leaf unit, start, end, view).");
                }

                return method!.Invoke(instance, arguments);
            }
        }
    }
}
