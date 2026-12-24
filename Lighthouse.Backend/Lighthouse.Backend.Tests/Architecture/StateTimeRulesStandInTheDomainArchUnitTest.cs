using System.Text.RegularExpressions;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Tests.Architecture.StateTimeRuleFixtures.Clean;
using Lighthouse.Backend.Tests.Architecture.StateTimeRuleFixtures.Offending;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Lighthouse.Backend.Tests.Architecture
{
    /// <summary>
    /// The rules that read an item's state changes stand in classes of their own, so each can be called without a
    /// metrics service: age in state, time per state with flow efficiency, and named Cycle Time, over one shared
    /// walk through the changes. Every check runs on the compiled production code and on made-up code that breaks
    /// it next to made-up code that keeps it.
    /// </summary>
    [TestFixture]
    public class StateTimeRulesStandInTheDomainArchUnitTest
    {
        private const string StateHistory = "StateHistory";

        private const string AgeInState = "AgeInStateCalculator";

        private const string CumulativeStateTime = "CumulativeStateTimeCalculator";

        private const string NamedCycleTime = "NamedCycleTimeCalculator";

        private static readonly Dictionary<string, string[]> RulesByCalculator = new(StringComparer.Ordinal)
        {
            [StateHistory] = ["GroupTransitionsByItem", "ResolveStateAsOf"],
            [AgeInState] = ["ComputeAgeInStatePercentiles"],
            [CumulativeStateTime] =
            [
                "ComputeCumulativeStateTime",
                "ComputeCumulativeStateTimeItems",
                "ComputeFlowEfficiency",
                "IntersectsWindow",
                "IsInFlightAtWindowEnd",
            ],
            [NamedCycleTime] =
            [
                "ResolveBoundaryState",
                "ResolveValidNamedDefinitions",
                "NamedValuesForItem",
                "NamedCycleTimeWindow",
                "NamedCycleTimeDays",
            ],
        };

        private static readonly string[] SortingMethods = ["Order", "OrderDescending", "OrderBy", "OrderByDescending", "ThenBy", "ThenByDescending", "Sort"];

        private static readonly Lazy<ModuleDefinition> ProductionModule = new(() => IlDependencies.ReadModule(typeof(LighthouseAppContext).Assembly));

        private static readonly Lazy<ModuleDefinition> TestModule = new(() => IlDependencies.ReadModule(typeof(StateTimeRulesStandInTheDomainArchUnitTest).Assembly));

        [TestCase(StateHistory)]
        [TestCase(AgeInState)]
        [TestCase(CumulativeStateTime)]
        [TestCase(NamedCycleTime)]
        public void EachStateTimeRule_IsDeclaredOnce_OnItsOwnCalculatorInTheDomain(string calculator)
        {
            var problems = ProblemsOf(ProductionModule.Value.Types, TheDomain(), calculator);

            Assert.That(problems, Is.Empty,
                $"The rules of {calculator} are not where they belong:{Environment.NewLine}{string.Join(Environment.NewLine, problems)}{Environment.NewLine}" +
                "Why it matters: a rule that stays on a metrics service, on its base class or in two places cannot be tested on its own " +
                "and can drift between the levels. " +
                $"How to fix: move each named rule to the static class {TheDomain()}.{calculator}, delete every other declaration of it, " +
                "and let no interface declare it.");
        }

        [Test]
        public void OnlyTheStateHistory_PutsAnItemsStateChangesInOrder()
        {
            var sorting = TypesSortingStateChanges(InFlowMetrics(ProductionModule.Value));

            InlineBaseline.AssertMatches(
                sorting,
                [$"{TheDomain()}.{StateHistory}"],
                $"Why it matters: a second walk over the state changes can disagree with the first. How to fix: ask {TheDomain()}.{StateHistory} for the changes in order instead of sorting them here.");
        }

        [Test]
        public void OnlyTheModulesDomain_ReadsWhenAStateChangeHappened()
        {
            var readers = ReadersOfWhenAStateChanged(InFlowMetrics(ProductionModule.Value), TheDomain());

            Assert.That(readers, Is.Empty,
                $"These read when a state change happened:{Environment.NewLine}{string.Join(Environment.NewLine, readers)}{Environment.NewLine}" +
                "Why it matters: whoever reads that instant can walk the changes by hand, and a second walk can disagree with the first. " +
                $"How to fix: ask a class in {TheDomain()} for the answer instead.");
        }

        [Test]
        public void TheReadCheck_NamesAWalkWrittenByHand_ButNeitherAMappingFromAFeaturesChangeNorTheDomain()
        {
            var domain = typeof(StateTimeRuleFixtures.Clean.StateHistory).Namespace!;
            var made = TypesUnder(domain).Concat(TypesUnder(typeof(AServiceWithItsOwnCopies).Namespace!)).ToList();

            var readers = ReadersOfWhenAStateChanged(made, domain);

            Assert.That(readers, Is.EquivalentTo(new[]
            {
                $"{typeof(AServiceWithItsOwnLoop).FullName}.{nameof(AServiceWithItsOwnLoop.Earliest)}",
                $"{typeof(AServiceWithItsOwnCopies).FullName}.{nameof(AServiceWithItsOwnCopies.Walk)}",
                $"{typeof(ASorterOfDays).FullName}.{nameof(ASorterOfDays.Days)}",
                $"{typeof(ASorterInPlace).FullName}.{nameof(ASorterInPlace.Arrange)}",
            }), "A loop that picks the earliest change without sorting must be named. Writing a change from a Feature's change, and reading inside the Domain, must not.");
        }

        [TestCase(AgeInState, CumulativeStateTime)]
        [TestCase(CumulativeStateTime, AgeInState)]
        public void AgeInStateAndTimePerState_DoNotDependOnEachOther(string calculator, string other)
        {
            var calculatorName = $"{TheDomain()}.{calculator}";
            var otherName = $"{TheDomain()}.{other}";
            var present = ProductionModule.Value.Types.Select(type => type.FullName).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(present, Is.SupersetOf(new[] { calculatorName, otherName }),
                    $"Expected both {calculatorName} and {otherName} in the compiled code. Why it matters: with one of them missing there is " +
                    "nothing to keep apart. How to fix: give each of the two computations a static class of its own in the module's Domain.");
                Assert.That(Dependencies(ProductionModule.Value, TheDomain(), calculator, otherName), Is.Empty,
                    $"{calculatorName} uses {otherName}. Why it matters: the two count different items in different ways, so a change to " +
                    "one must not move the other. How to fix: take what both need from the state history, not from each other.");
            }
        }

        [TestCase(StateHistory)]
        [TestCase(AgeInState)]
        [TestCase(CumulativeStateTime)]
        [TestCase(NamedCycleTime)]
        public void TheRuleCheck_AcceptsAMadeUpCalculatorThatHoldsItsRulesAlone(string calculator)
        {
            var problems = ProblemsOf(TypesUnder(typeof(StateTimeRuleFixtures.Clean.StateHistory).Namespace!), typeof(StateTimeRuleFixtures.Clean.StateHistory).Namespace!, calculator);

            Assert.That(problems, Is.Empty, "The made-up calculators keep every rule, so a problem here means the check refuses good code.");
        }

        [Test]
        public void TheRuleCheck_NamesACopyLeftElsewhere_ALocalCopy_AnInterfaceThatDeclaresTheRule_AndACalculatorThatCanBeReplaced()
        {
            var domain = typeof(StateTimeRuleFixtures.Offending.CumulativeStateTimeCalculator).Namespace!;

            var problems = ProblemsOf(TypesUnder(domain), domain, CumulativeStateTime);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(problems, Has.Some.Contains("must be a static class"), "A calculator with instances and an interface must be refused.");
                Assert.That(problems, Has.Some.Contains("IntersectsWindow").And.Contains(nameof(AServiceWithItsOwnCopies)), "A window check left on a service as well must be named.");
                Assert.That(problems, Has.Some.Contains("IsInFlightAtWindowEnd").And.Contains(nameof(AServiceWithItsOwnCopies)), "A window check copied into a local function must be named.");
                Assert.That(problems, Has.Some.Contains("ComputeFlowEfficiency").And.Contains(nameof(IDeclaresARule)), "A rule an interface declares must be named.");
                Assert.That(problems, Has.Some.Contains("ComputeCumulativeStateTimeItems").And.Contains("nowhere"), "A rule that is gone altogether must be named.");
            }
        }

        [Test]
        public void TheRuleCheck_NamesACalculatorThatIsNotThere()
        {
            var domain = typeof(StateTimeRuleFixtures.Offending.CumulativeStateTimeCalculator).Namespace!;

            var problems = ProblemsOf(TypesUnder(domain), domain, NamedCycleTime);

            Assert.That(problems, Has.Some.Contains("does not exist"), "A missing calculator must be named, not passed over.");
        }

        [Test]
        public void TheWalkCheck_NamesASecondSortOfStateChanges_HoweverItIsWritten()
        {
            var offenders = TypesSortingStateChanges(TypesUnder(typeof(AServiceWithItsOwnCopies).Namespace!));

            Assert.That(offenders, Is.EquivalentTo(new[]
            {
                typeof(AServiceWithItsOwnCopies).FullName,
                typeof(ASorterOfDays).FullName,
                typeof(ASorterInPlace).FullName,
            }), "A sort inside a lambda, a sort of the days taken from the changes and a sort in place must each be named.");
        }

        [Test]
        public void TheDependencyCheck_NamesACalculatorThatUsesTheOther()
        {
            var domain = typeof(StateTimeRuleFixtures.Offending.CumulativeStateTimeCalculator).Namespace!;

            var found = Dependencies(TestModule.Value, domain, AgeInState, $"{domain}.{CumulativeStateTime}");

            Assert.That(found, Is.Not.Empty, "The made-up age calculator calls the made-up time calculator, so the check must see it.");
        }

        // Spelled in a method: a constant field with a namespace in it is read as a rule pattern by other rules.
        private static string TheDomain() => "Lighthouse.Backend.Modules.FlowMetrics.Domain";

        private static List<TypeDefinition> InFlowMetrics(ModuleDefinition module)
        {
            var moduleRoot = TheDomain()[..^"Domain".Length];

            return [.. module.Types.Where(type => type.Namespace.StartsWith(moduleRoot, StringComparison.Ordinal))];
        }

        private static List<TypeDefinition> TypesUnder(string namespaceName)
            => [.. TestModule.Value.Types.Where(type => type.Namespace == namespaceName)];

        private static List<string> ProblemsOf(IEnumerable<TypeDefinition> types, string domain, string calculator)
        {
            var all = types.SelectMany(TypeAndItsNestedTypes).ToList();
            var home = $"{domain}.{calculator}";
            var problems = new List<string>();

            var found = all.SingleOrDefault(type => type.FullName == home);
            if (found is null)
            {
                problems.Add($"{home} does not exist.");
            }
            else if (!found.IsAbstract || !found.IsSealed || found.HasInterfaces)
            {
                problems.Add($"{home} must be a static class, so no interface can stand in for it.");
            }

            foreach (var rule in RulesByCalculator[calculator])
            {
                var declaredOn = all
                    .SelectMany(type => type.Methods.Where(method => Declares(method, rule)).Select(_ => IlDependencies.DeclaringTypeOf(type.FullName.Replace('/', '+'))))
                    .Distinct(StringComparer.Ordinal)
                    .Order(StringComparer.Ordinal)
                    .ToList();

                if (declaredOn is not [var only] || only != home)
                {
                    var places = declaredOn.Count == 0 ? "nowhere" : string.Join(", ", declaredOn);
                    problems.Add($"{rule} is declared on {places}; expected on {home} only.");
                }
            }

            return problems;
        }

        // A local function keeps its name inside the one the compiler gives it.
        private static bool Declares(MethodDefinition method, string rule)
            => method.Name == rule || method.Name.Contains($">g__{rule}|", StringComparison.Ordinal);

        private static List<string> ReadersOfWhenAStateChanged(IEnumerable<TypeDefinition> types, string domain)
            => [.. types
                .Where(type => type.Namespace != domain)
                .SelectMany(TypeAndItsNestedTypes)
                .SelectMany(type => type.Methods
                    .Where(ReadsWhenAStateChanged)
                    .Select(method => $"{IlDependencies.DeclaringTypeOf(type.FullName.Replace('/', '+'))}.{WrittenNameOf(method)}"))
                .Distinct(StringComparer.Ordinal)
                .Order(StringComparer.Ordinal)];

        private static bool ReadsWhenAStateChanged(MethodDefinition method)
            => method.HasBody && method.Body.Instructions.Any(instruction => instruction.Operand is MethodReference called
                && called.Name == $"get_{nameof(WorkItemStateTransition.TransitionedAt)}"
                && called.DeclaringType.FullName == typeof(WorkItemStateTransition).FullName);

        // A lambda or an async method carries the name of the method it was written in between angle brackets.
        private static string WrittenNameOf(MethodDefinition method)
        {
            var written = method.Name.StartsWith('<') ? method.Name : method.DeclaringType.Name;
            var end = written.IndexOf('>', StringComparison.Ordinal);

            return written.StartsWith('<') && end > 1 ? written[1..end] : method.Name;
        }

        private static List<string> TypesSortingStateChanges(IEnumerable<TypeDefinition> types)
            => [.. types
                .SelectMany(TypeAndItsNestedTypes)
                .Where(type => type.Methods.Any(SortsStateChanges))
                .Select(type => IlDependencies.DeclaringTypeOf(type.FullName.Replace('/', '+')))
                .Distinct(StringComparer.Ordinal)];

        private static bool SortsStateChanges(MethodDefinition method)
        {
            if (!method.HasBody)
            {
                return false;
            }

            var calls = method.Body.Instructions.Select(instruction => instruction.Operand).OfType<MethodReference>().ToList();

            return calls.Any(call => SortingMethods.Contains(call.Name)) && calls.Any(HandlesStateChanges);
        }

        private static bool HandlesStateChanges(MethodReference call)
        {
            var onTheCall = call is GenericInstanceMethod generic ? generic.GenericArguments : Enumerable.Empty<TypeReference>();
            var onTheType = call.DeclaringType is GenericInstanceType type ? type.GenericArguments : Enumerable.Empty<TypeReference>();

            return onTheCall.Concat(onTheType).Any(argument => argument.FullName.Contains(typeof(WorkItemStateTransition).FullName!, StringComparison.Ordinal));
        }

        private static List<IlDependent> Dependencies(ModuleDefinition module, string domain, string calculator, string target)
            => [.. IlDependencies
                .DependentsIn(module, $"^{Regex.Escape(domain)}$", type => type.FullName == target)
                .Where(dependent => dependent.TypeName == $"{domain}.{calculator}")];

        private static IEnumerable<TypeDefinition> TypeAndItsNestedTypes(TypeDefinition type)
            => [type, .. type.NestedTypes.SelectMany(TypeAndItsNestedTypes)];
    }
}

namespace Lighthouse.Backend.Tests.Architecture.StateTimeRuleFixtures.Clean
{
    internal static class AReaderInTheDomain
    {
        public static DateTime When(WorkItemStateTransition transition) => transition.TransitionedAt;
    }

    internal static class StateHistory
    {
        public static int GroupTransitionsByItem() => 1;

        public static int ResolveStateAsOf() => 1;
    }

    internal static class AgeInStateCalculator
    {
        public static int ComputeAgeInStatePercentiles() => StateHistory.ResolveStateAsOf();
    }

    internal static class CumulativeStateTimeCalculator
    {
        public static int ComputeCumulativeStateTime() => ComputeCumulativeStateTimeItems();

        public static int ComputeCumulativeStateTimeItems() => IntersectsWindow() ? 1 : 0;

        public static int ComputeFlowEfficiency() => IsInFlightAtWindowEnd() ? 1 : 0;

        private static bool IntersectsWindow() => true;

        private static bool IsInFlightAtWindowEnd() => true;
    }

    internal static class NamedCycleTimeCalculator
    {
        public static int ResolveBoundaryState() => 1;

        public static int ResolveValidNamedDefinitions() => ResolveBoundaryState();

        public static int NamedValuesForItem() => NamedCycleTimeDays();

        public static int NamedCycleTimeDays() => NamedCycleTimeWindow();

        private static int NamedCycleTimeWindow() => StateHistory.GroupTransitionsByItem();
    }
}

namespace Lighthouse.Backend.Tests.Architecture.StateTimeRuleFixtures.Offending
{
    internal interface IDeclaresARule
    {
        int ComputeFlowEfficiency();
    }

    internal sealed class CumulativeStateTimeCalculator : IDeclaresARule
    {
        public int ComputeFlowEfficiency() => 1;

        public static int ComputeCumulativeStateTime() => 1;

        public static bool IntersectsWindow() => true;

        public static bool IsInFlightAtWindowEnd() => true;
    }

    internal static class AgeInStateCalculator
    {
        public static int ComputeAgeInStatePercentiles() => CumulativeStateTimeCalculator.ComputeCumulativeStateTime();
    }

    internal static class AServiceWithItsOwnCopies
    {
        public static bool IntersectsWindow() => true;

        public static List<List<WorkItemStateTransition>> Walk(IEnumerable<List<WorkItemStateTransition>> histories)
        {
            static bool IsInFlightAtWindowEnd(List<WorkItemStateTransition> history) => history.Count > 0;

            return histories
                .Where(IsInFlightAtWindowEnd)
                .Select(history => history.OrderBy(transition => transition.TransitionedAt).ToList())
                .ToList();
        }
    }

    internal static class AServiceWithItsOwnLoop
    {
        public static WorkItemStateTransition? Earliest(List<WorkItemStateTransition> history)
        {
            WorkItemStateTransition? earliest = null;
            foreach (var transition in history)
            {
                if (earliest is null || transition.TransitionedAt < earliest.TransitionedAt)
                {
                    earliest = transition;
                }
            }

            return earliest;
        }
    }

    internal static class AMappingFromAFeatureChange
    {
        public static WorkItemStateTransition Map(FeatureStateTransition change)
            => new() { ToState = change.ToState, TransitionedAt = change.TransitionedAt };
    }

    internal static class ASorterOfDays
    {
        public static List<DateTime> Days(IEnumerable<WorkItemStateTransition> history)
            => history.Select(transition => transition.TransitionedAt).Order().ToList();
    }

    internal static class ASorterInPlace
    {
        public static void Arrange(List<WorkItemStateTransition> history)
            => history.Sort((first, second) => first.TransitionedAt.CompareTo(second.TransitionedAt));
    }
}
