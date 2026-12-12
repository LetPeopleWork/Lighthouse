using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Lighthouse.Backend.Models;
using Mono.Cecil;

namespace Lighthouse.Backend.Tests.Architecture
{
    /// <summary>
    /// The shape the Work Items refresh keeps after its one big service is gone: callers ask the two ports, no class
    /// of the Application layer takes more than six constructor parameters, the classes behind the ports point only
    /// downwards, and no Work Items file silences the analyzer rule for too many parameters. The rules read the compiled
    /// production assembly and the production source files; the refresh itself stays pinned by the existing refresh
    /// tests, which stay unmodified.
    /// </summary>
    [TestFixture]
    public partial class WorkItemRefreshShapeArchUnitTest
    {
        private const string Application = "Lighthouse.Backend.Modules.WorkItems.Application.";

        private const string ApplicationNamespaces = @"^Lighthouse\.Backend\.Modules\.WorkItems\.Application(\.|$)";

        private const string ProductionProjectDirectory = "Lighthouse.Backend";

        private const int MostConstructorParameters = 6;

        private static readonly string[] TheTwoPorts =
        [
            Application + "ITeamWorkItemRefresh",
            Application + "IPortfolioFeatureRefresh",
        ];

        private static readonly string[] PortClasses =
        [
            Application + "TeamWorkItemRefresh",
            Application + "PortfolioFeatureRefresh",
        ];

        private static readonly string[] Steps =
        [
            Application + "TeamItemSync",
            Application + "FeatureSync",
            Application + "ParentFeatureRefresh",
            Application + "RemainingWorkRefresh",
            Application + "PortfoliosFedByTeam",
        ];

        private static readonly string[] DownloadsWritersEventsAndPolicies =
        [
            Application + "TeamItemDownload",
            Application + "FeatureDownload",
            Application + "WorkItemTransitionWriter",
            Application + "FeatureTransitionWriter",
            Application + "WorkItemRefreshEvents",
            Application + "FeatureBlockedEvents",
            Application + "StoredFeatureUpdate",
            Application + "DefaultFeatureSize",
            Application + "ParentPlacementPolicy",
            Application + "RefreshFindingsReporter",
        ];

        private static readonly string[] EveryClassBehindThePorts = [.. PortClasses, .. Steps, .. DownloadsWritersEventsAndPolicies];

        private static readonly string[] EveryNameOfTheShape = [.. TheTwoPorts, .. EveryClassBehindThePorts];

        // Production files that carry a pragma disabling the too-many-constructor-parameters rule, relative to the
        // production project. The list holds the files that carry it today, both ways: a file that gains the pragma
        // fails the rule until it is listed, a file that loses it fails until it leaves the list.
        private static readonly string[] FilesSilencingTheParameterCountRule =
        [
            "API/DTO/FeatureDto.cs",
            "API/DTO/WorkItemDto.cs",
            "API/DeliveriesController.cs",
            "API/FeaturesController.cs",
            "API/PortfolioController.cs",
            "API/PortfolioMetricsController.cs",
            "API/PortfoliosController.cs",
            "API/TeamMetricsController.cs",
            "Modules/FlowMetrics/Application/Policies/BlockedCountSnapshotRecordingHandler.cs",
            "Modules/FlowMetrics/Application/Policies/DemoBlockedHistoryBackfillHandler.cs",
            "Modules/FlowMetrics/Application/TeamMetricsService.cs",
            "Modules/Forecasting/Application/ForecastService.cs",
            "Modules/Forecasting/Domain/ForecastRunPlan.cs",
            "Modules/Refinement/Application/RefinementViewQuery.cs",
            "Modules/TrackerIntegration/Adapters/Connectors/Auth/WorkTrackingAuthStrategyFactory.cs",
            "Modules/TrackerIntegration/Application/ConnectionHealth/ConnectionHealthService.cs",
            "Modules/TrackerIntegration/Application/OAuth/OAuthService.cs",
            "Platform/DemoData/DemoDataService.cs",
        ];

        // The one old key left on purpose: the earlier split rule lists the former entry class among the allowed callers, and
        // it names no type once the class is gone.
        private static readonly (string File, string Line) AcceptedLeftover =
            ("RemainingWorkRefreshSplitArchUnitTest.cs", "Application + \"WorkItemService\",");

        private static readonly string[] ExcludedPathSegments = ["/obj/", "/bin/", "/StrykerOutput"];

        private static readonly Lazy<ModuleDefinition> ProductionModule = new(() => IlDependencies.ReadModule(typeof(Feature).Assembly));

        [OneTimeTearDown]
        public void DisposeModule()
        {
            if (ProductionModule.IsValueCreated)
            {
                ProductionModule.Value.Dispose();
            }
        }

        [TestCase("WorkItemService")]
        [TestCase("IWorkItemService")]
        public void NoSingleServiceRunsBothRefreshes(string typeName)
        {
            var survivors = typeof(Feature).Assembly.GetTypes()
                .Where(type => type.Name == typeName)
                .Select(type => type.FullName)
                .ToList();

            Assert.That(
                survivors,
                Is.Empty,
                $"Expected no production type named {typeName}. Why it matters: a facade left beside the two ports keeps a third way in " +
                "to the Team refresh and the Portfolio refresh, and the callers could drift back to it. How to fix: delete the type and " +
                "point each caller at the port of the refresh it runs.");
        }

        [Test]
        public void NoArchitectureRuleKeepsAKeyForTheRemovedServices()
        {
            var architectureFolder = Path.Combine(
                Path.GetDirectoryName(ProductionRoot())!,
                "Lighthouse.Backend.Tests",
                "Architecture");

            var oldKeys = Directory.EnumerateFiles(architectureFolder, "*.cs", SearchOption.TopDirectoryOnly)
                .Where(file => Path.GetFileName(file) != nameof(WorkItemRefreshShapeArchUnitTest) + ".cs")
                .SelectMany(file => File.ReadAllLines(file)
                    .Select((line, index) => (File: Path.GetFileName(file), Number: index + 1, Line: line.Trim()))
                    .Where(entry => entry.Line.Contains('"') && RemovedServiceName().IsMatch(entry.Line))
                    .Where(entry => !(entry.File == AcceptedLeftover.File && entry.Line == AcceptedLeftover.Line)))
                .Select(entry => $"{entry.File}:{entry.Number}")
                .ToList();

            Assert.That(
                oldKeys,
                Is.Empty,
                "Expected no architecture rule to keep a quoted WorkItemService or IWorkItemService key. Why it matters: a key for a type " +
                "that is gone leaves a stale entry that can hide the next real edge, and the rule lists must name the successors " +
                "instead. How to fix: re-key each listed line to the class that holds the dependency now, or to another made-up name in a fixture.");
        }

        [Test]
        public void EveryNamedClassOfTheShape_Exists()
        {
            var existing = typeof(Feature).Assembly.GetTypes().Select(type => type.FullName).ToHashSet(StringComparer.Ordinal);

            Assert.That(
                EveryNameOfTheShape.Where(name => !existing.Contains(name)).ToList(),
                Is.Empty,
                "Expected every class and port named in the layer rules to exist. Why it matters: a rule that names a class that is gone " +
                "or renamed passes over nothing, so a back edge would go unseen. How to fix: re-key the list in this test to the new name.");
        }

        [Test]
        public void EachRefreshIsAskedThroughItsPort()
        {
            var teamCallers = CallersOf(Application + "ITeamWorkItemRefresh");
            var portfolioCallers = CallersOf(Application + "IPortfolioFeatureRefresh");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    teamCallers,
                    Does.Contain(Application + "TeamDataService"),
                    "Expected the Team data service to ask ITeamWorkItemRefresh for a Team's refresh. Why it matters: the port is the one way " +
                    "in to the Team refresh, and a port nobody asks leaves the Team refresh without a caller. How to fix: inject " +
                    "ITeamWorkItemRefresh into the Team data service.");
                Assert.That(
                    portfolioCallers,
                    Does.Contain("Lighthouse.Backend.Services.Implementation.BackgroundServices.Update.PortfolioUpdater"),
                    "Expected the Portfolio updater to ask IPortfolioFeatureRefresh for a Portfolio's refresh. Why it matters: the port is the " +
                    "one way in to the Portfolio refresh, and a port nobody asks leaves the Portfolio refresh without a caller. How to fix: " +
                    "resolve IPortfolioFeatureRefresh in the Portfolio updater.");
            }
        }

        [Test]
        public void EveryApplicationClass_TakesAtMostSixConstructorParameters()
        {
            var overTheLimit = typeof(Feature).Assembly.GetTypes()
                .Where(type => type.Namespace is not null && Regex.IsMatch(type.Namespace, ApplicationNamespaces, RegexOptions.None, TimeSpan.FromSeconds(1)))
                .Where(type => !type.IsDefined(typeof(CompilerGeneratedAttribute), false))
                .SelectMany(type => type
                    .GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    .Where(constructor => constructor.GetParameters().Length > MostConstructorParameters)
                    .Select(constructor => $"{type.FullName} takes {constructor.GetParameters().Length}"))
                .ToList();

            Assert.That(
                overTheLimit,
                Is.Empty,
                $"Expected no Work Items Application class to take more than {MostConstructorParameters} constructor parameters. Why it matters: " +
                "a class with more collaborators than that holds more than one job, and the analyzer rule for too many parameters " +
                "would need a suppression to build. How to fix: split off the part that uses some of the collaborators into a class of its own.");
        }

        [Test]
        public void NoStepDependsOnAPort_AndNoLowerClassDependsOnAStepOrAPort()
        {
            var ports = new HashSet<string>([.. TheTwoPorts, .. PortClasses], StringComparer.Ordinal);
            var steps = new HashSet<string>(Steps, StringComparer.Ordinal);
            var lowerClasses = new HashSet<string>(DownloadsWritersEventsAndPolicies, StringComparer.Ordinal);

            var edges = EdgesWithin([.. ports, .. steps, .. lowerClasses]);

            var stepsThatReachUp = edges.Where(edge => steps.Contains(edge.From) && ports.Contains(edge.To)).Select(Describe).ToList();
            var lowerClassesThatReachUp = edges.Where(edge => lowerClasses.Contains(edge.From) && (steps.Contains(edge.To) || ports.Contains(edge.To))).Select(Describe).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    stepsThatReachUp,
                    Is.Empty,
                    "Expected no step of a refresh to depend on a port or on the class behind it. Why it matters: the ports run the steps, so a " +
                    "step that asks a port makes the refresh start itself again, and the container cannot build the pair. How to fix: " +
                    "pass what the step needs in as an argument, or move the shared part into a class both can use.");
                Assert.That(
                    lowerClassesThatReachUp,
                    Is.Empty,
                    "Expected no download, writer, event, policy or store class to depend on a step or a port. Why it matters: those classes " +
                    "are what the steps use, so a back edge makes a cycle the container cannot build. How to fix: pass what it " +
                    "needs from the step in as an argument.");
            }
        }

        [Test]
        public void TheClassesBehindThePorts_FormNoCycle()
        {
            var edges = EdgesWithin(EveryNameOfTheShape);

            var cycle = FirstCycleIn(edges);

            Assert.That(
                cycle,
                Is.Empty,
                "Expected the classes behind the two ports to form no dependency cycle. Why it matters: a cycle between scoped classes " +
                "cannot be built by the container, and it hides that two of them are one job. How to fix: break the cycle by moving the " +
                $"shared part down into a class both use. Cycle found: {string.Join(" -> ", cycle)}");
        }

        [Test]
        public void TheFilesSilencingTheParameterCountRule_AreTheListedOnesAndNoWorkItemsFile()
        {
            var root = ProductionRoot();

            var silencing = Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
                .Select(file => Path.GetRelativePath(root, file).Replace('\\', '/'))
                .Where(path => !ExcludedPathSegments.Any(segment => ("/" + path).Contains(segment, StringComparison.Ordinal)))
                .Where(path => DisablesTheParameterCountRule(File.ReadAllText(Path.Combine(root, path))))
                .Order(StringComparer.Ordinal)
                .ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    silencing.Except(FilesSilencingTheParameterCountRule).ToList(),
                    Is.Empty,
                    "Expected no production file beyond the listed ones to disable the too-many-constructor-parameters rule. Why it matters: " +
                    "the list only shrinks, and a new suppression grows it unseen; a Work Items class never needs one, because it splits " +
                    "instead. How to fix: split the class, or add the file to the list in this test with the reason in the pull request.");
                Assert.That(
                    FilesSilencingTheParameterCountRule.Except(silencing).ToList(),
                    Is.Empty,
                    "Expected every listed file to still disable the too-many-constructor-parameters rule. Why it matters: a file that " +
                    "got rid of the suppression must leave the list, so that the list cannot grow again unseen. How to fix: remove the " +
                    "file from the list in this test.");
            }
        }

        [GeneratedRegex(@"^[ \t]*#pragma warning disable[ \t]+(?<codes>[A-Za-z0-9_]+(?:[ \t]*,[ \t]*[A-Za-z0-9_]+)*)", RegexOptions.Multiline)]
        private static partial Regex DisablePragma();

        [GeneratedRegex(@"\bI?WorkItemService\b(?!\.cs)")]
        private static partial Regex RemovedServiceName();

        private static bool DisablesTheParameterCountRule(string source)
            => DisablePragma().Matches(source)
                .Any(match => match.Groups["codes"].Value.Split(',').Select(code => code.Trim()).Contains("S107"));

        private static List<string> CallersOf(string portName)
            => [.. IlDependencies.DependentsIn(ProductionModule.Value, ".*", type => type.FullName == portName)
                .Select(dependent => OutermostName(dependent.TypeName))
                .Where(caller => caller != portName && !PortClasses.Contains(caller) && caller != "Lighthouse.Backend.Modules.WorkItems.WorkItemsModule")
                .Distinct(StringComparer.Ordinal)];

        private static List<(string From, string To)> EdgesWithin(IReadOnlyCollection<string> names)
        {
            var inside = names.ToHashSet(StringComparer.Ordinal);

            var edges = ReadEdgesWithin(inside);

            Assert.That(
                edges,
                Does.Contain((From: Application + "TeamWorkItemRefresh", To: Application + "TeamItemSync")),
                "Expected the graph the layer and cycle rules walk to hold the edge from the Team refresh port class to the Team item sync. " +
                "Why it matters: a graph read as empty makes both rules pass over nothing. How to fix: make the IL reading return the edges " +
                "the constructors and fields declare.");

            return edges;
        }

        private static List<(string From, string To)> ReadEdgesWithin(HashSet<string> inside)
        {
            return [.. IlDependencies.DependentsIn(ProductionModule.Value, ApplicationNamespaces, type => inside.Contains(OutermostName(type.FullName.Replace('/', '+'))))
                .SelectMany(dependent => dependent.Targets.Select(target => (From: OutermostName(dependent.TypeName), To: OutermostName(target))))
                .Where(edge => inside.Contains(edge.From) && edge.From != edge.To)
                .Distinct()];
        }

        private static string OutermostName(string typeName)
        {
            var nested = typeName.IndexOf('+', StringComparison.Ordinal);

            return nested < 0 ? typeName : typeName[..nested];
        }

        private static string Describe((string From, string To) edge) => $"{edge.From} -> {edge.To}";

        private static List<string> FirstCycleIn(List<(string From, string To)> edges)
        {
            var next = edges.GroupBy(edge => edge.From).ToDictionary(group => group.Key, group => group.Select(edge => edge.To).ToList());
            var finished = new HashSet<string>();

            foreach (var start in next.Keys.Order(StringComparer.Ordinal))
            {
                var found = Walk(start, [], next, finished);
                if (found.Count > 0)
                {
                    return found;
                }
            }

            return [];
        }

        private static List<string> Walk(string current, List<string> path, Dictionary<string, List<string>> next, HashSet<string> finished)
        {
            var onPath = path.IndexOf(current);
            if (onPath >= 0)
            {
                return [.. path[onPath..], current];
            }

            if (finished.Contains(current))
            {
                return [];
            }

            path.Add(current);
            foreach (var successor in next.GetValueOrDefault(current, []))
            {
                var found = Walk(successor, path, next, finished);
                if (found.Count > 0)
                {
                    return found;
                }
            }

            path.RemoveAt(path.Count - 1);
            finished.Add(current);

            return [];
        }

        private static string ProductionRoot()
        {
            var directory = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Lighthouse.sln")))
            {
                directory = directory.Parent;
            }

            Assert.That(directory, Is.Not.Null, "Lighthouse.sln could not be found to anchor the source scan.");

            return Path.Combine(directory!.FullName, ProductionProjectDirectory);
        }
    }
}
