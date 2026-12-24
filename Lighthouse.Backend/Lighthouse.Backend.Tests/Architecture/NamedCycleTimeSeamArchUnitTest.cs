using System.Reflection;
using ArchUnitNET.NUnit;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Tests.Architecture.StateHistoryUseFixtures;
using Mono.Cecil;
using Mono.Cecil.Cil;
using ArchitectureModel = ArchUnitNET.Domain.Architecture;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace Lighthouse.Backend.Tests.Architecture
{
    [TestFixture]
    public class NamedCycleTimeSeamArchUnitTest
    {
        private const byte CallOpcode = 0x28;
        private const byte CallVirtOpcode = 0x6F;
        private const string ValidityMethodName = "IsCycleTimeDefinitionValid";

        private static readonly ArchitectureModel Architecture = LighthouseArchitecture.Production;

        private static readonly Assembly ProductionAssembly = typeof(BaseMetricsService).Assembly;

        private static readonly Lazy<ModuleDefinition> ProductionModule = new(() => IlDependencies.ReadModule(typeof(BaseMetricsService).Assembly));

        private static readonly Lazy<ModuleDefinition> TestModule = new(() => IlDependencies.ReadModule(typeof(NamedCycleTimeSeamArchUnitTest).Assembly));

        private static readonly BindingFlags AllMemberFlags =
            BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        [Test]
        public void InsideTheModulesDomain_OnlyTheStateHistoryWorksOnAnItemsStateChanges()
        {
            var offenders = MethodsWorkingOnStateChangesThemselves(TypesOfTheModulesDomain(), $"{TheDomain()}.StateHistory");

            Assert.That(offenders, Is.Empty,
                $"These work on an item's state changes themselves:{Environment.NewLine}{string.Join(Environment.NewLine, offenders)}{Environment.NewLine}" +
                "Why it matters: a second walk over the changes can disagree with the first. " +
                "How to fix: hand the changes to a StateHistory method and ask it for the answer. Only counting them is fine.");
        }

        [Test]
        public void TheStateChangeCheck_NamesAWalkOfItsOwn_ButNotHandingTheChangesOnOrCountingThem()
        {
            var made = TestModule.Value.Types.Where(type => type.Namespace == typeof(AStateHistory).Namespace);

            var offenders = MethodsWorkingOnStateChangesThemselves(made, typeof(AStateHistory).FullName!);

            Assert.That(offenders, Is.EquivalentTo(new[]
            {
                $"{typeof(AReaderOfStateChanges).FullName}.{nameof(AReaderOfStateChanges.LoopsOverThem)}",
                $"{typeof(AReaderOfStateChanges).FullName}.{nameof(AReaderOfStateChanges.FiltersThemBeforeHandingThemOn)}",
            }));
        }

        [Test]
        public void OutsideTheModulesDomain_OnlyTheMappingReadsWhenAFeatureChangedState()
        {
            var readers = ReadersOfWhenAFeatureChangedState(
                ProductionModule.Value.Types.Where(type => type.Namespace.StartsWith(TheModule(), StringComparison.Ordinal) && type.Namespace != TheDomain()));

            InlineBaseline.AssertMatches(
                readers,
                [$"{TheModule()}.Application.UpperUnitMetricsService.ToWorkItemStateTransition"],
                "Why it matters: whoever reads that instant can walk a Feature's state changes by hand, and a second walk can disagree with the first. " +
                "How to fix: copy the change with ToWorkItemStateTransition and ask StateHistory for the answer.");
        }

        [Test]
        public void TheFeatureChangeCheck_NamesAWalkOverAFeaturesOwnChanges()
        {
            var made = TestModule.Value.Types.Where(type => type.Namespace == typeof(AStateHistory).Namespace);

            Assert.That(ReadersOfWhenAFeatureChangedState(made),
                Is.EqualTo(new[] { $"{typeof(AReaderOfFeatureChanges).FullName}.{nameof(AReaderOfFeatureChanges.Latest)}" }));
        }

        [Test]
        public void WorkItemBaseCycleTime_StaysASummaryDateComputationOffTheOwner()
        {
            var cycleTime = typeof(WorkItemBase).GetMethod(nameof(WorkItemBase.CycleTime), BindingFlags.Instance | BindingFlags.Public);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(cycleTime, Is.Not.Null,
                    "ADR-061 §3: WorkItemBase.CycleTime must still exist as the summary-date duration.");
                Assert.That(cycleTime!.ReturnType, Is.EqualTo(typeof(int)),
                    "ADR-061 §3: WorkItemBase.CycleTime stays an int summary-date duration.");
                Assert.That(typeof(WorkItemBase).GetProperty(nameof(WorkItemBase.CycleTime)), Is.Null,
                    "ADR-061 §3: WorkItemBase.CycleTime stays computed — it is not turned into a stored/settable value.");
            }

            var parameters = cycleTime.GetParameters();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(parameters, Has.Length.EqualTo(1),
                    "ADR-061 §3 as amended 2026-07-27 (Bug #5567): the shape constraint is relaxed to admit the " +
                    "calendar zone both ends are reduced in, and nothing else.");
                Assert.That(parameters[0].ParameterType, Is.EqualTo(typeof(TimeZoneInfo)),
                    "ADR-061 §3 as amended 2026-07-27 (Bug #5567): a TimeZoneInfo is a BCL value. Anything richer " +
                    "would be the owner's state universe arriving by the back door.");
            }

            var dependsOnOwner = ScanCallTargets(cycleTime)
                .Any(target => DeclaresOn(target, typeof(Unit)));

            Assert.That(dependsOnOwner, Is.False,
                "ADR-061 §3 blast-radius (UNCHANGED by the 2026-07-27 amendment): WorkItemBase.CycleTime must remain a " +
                "summary-date computation with NO dependency on Unit (its ordered AllStates / " +
                "GetRawStatesForCategory resolver). The named computation must not be routed through the model.");
        }

        [Test]
        public void IsCycleTimeDefinitionValid_IsTheOnlyBoundaryPresenceCheckAgainstAllStates()
        {
            var validityMethod = typeof(Unit).GetMethod(ValidityMethodName, AllMemberFlags);

            Assert.That(validityMethod, Is.Not.Null,
                "ADR-063 §1: Unit.IsCycleTimeDefinitionValid(CycleTimeDefinition) must exist " +
                "as the single backend predicate that resolves a definition's boundaries against the current AllStates.");

            var allStatesGetter = typeof(Unit)
                .GetProperty(nameof(Unit.AllStates), BindingFlags.Instance | BindingFlags.Public)!
                .GetGetMethod()!;

            var otherMembersBuildingAPresenceSetFromAllStates = AllProductionMethods()
                .Where(method => !MethodIs(method, validityMethod!)
                    && MethodConsumesType(method, typeof(CycleTimeDefinition))
                    && MethodCalls(method, allStatesGetter)
                    && MethodBuildsAMembershipSet(method))
                .Select(FullNameOf)
                .ToList();

            Assert.That(otherMembersBuildingAPresenceSetFromAllStates, Is.Empty,
                "ADR-063 §1/§2: only Unit.IsCycleTimeDefinitionValid may resolve a " +
                "CycleTimeDefinition's boundaries against AllStates for presence-validity (building a membership set over " +
                "AllStates to test boundary presence — distinct from the ordered-list read the ADR-061 computation uses). " +
                "Another member recomputes presence-validity independently instead of consuming the stamped IsValid. " +
                "Offending members: " +
                string.Join(", ", otherMembersBuildingAPresenceSetFromAllStates) + ".");
        }

        // Spelled in methods: a constant field with a namespace in it is read as a rule pattern by other rules.
        private static string TheModule() => "Lighthouse.Backend.Modules.FlowMetrics";

        private static string TheDomain() => $"{TheModule()}.Domain";

        private static IEnumerable<TypeDefinition> TypesOfTheModulesDomain()
            => ProductionModule.Value.Types.Where(type => type.Namespace == TheDomain());

        private static List<string> MethodsWorkingOnStateChangesThemselves(IEnumerable<TypeDefinition> types, string stateHistory)
            => MethodsWhere(types.Where(type => type.FullName != stateHistory), method => method.Body.Instructions
                .Where(instruction => Calls(instruction, $"get_{nameof(WorkItemBase.SyncedTransitions)}"))
                .Any(read => !IsHandedOnOrCounted(read, stateHistory)));

        // Between reading the changes and the call that takes them, only the other arguments of that call may be loaded.
        private static bool IsHandedOnOrCounted(Instruction read, string stateHistory)
        {
            var next = read.Next;
            while (next is not null && next.OpCode.Code.ToString().StartsWith("Ld", StringComparison.Ordinal))
            {
                next = next.Next;
            }

            return next?.Operand is MethodReference taker
                && (taker.DeclaringType.FullName == stateHistory || taker.Name == $"get_{nameof(List<int>.Count)}");
        }

        private static List<string> ReadersOfWhenAFeatureChangedState(IEnumerable<TypeDefinition> types)
            => MethodsWhere(types, method => method.Body.Instructions.Any(instruction =>
                Calls(instruction, $"get_{nameof(FeatureStateTransition.TransitionedAt)}")
                && ((MethodReference)instruction.Operand).DeclaringType.FullName == typeof(FeatureStateTransition).FullName));

        private static bool Calls(Instruction instruction, string method)
            => instruction.Operand is MethodReference called && called.Name == method;

        private static List<string> MethodsWhere(IEnumerable<TypeDefinition> types, Func<MethodDefinition, bool> offends)
            => [.. types
                .SelectMany(TypeAndItsNestedTypes)
                .SelectMany(type => type.Methods
                    .Where(method => method.HasBody && offends(method))
                    .Select(method => $"{IlDependencies.DeclaringTypeOf(type.FullName.Replace('/', '+'))}.{WrittenNameOf(method)}"))
                .Distinct(StringComparer.Ordinal)
                .Order(StringComparer.Ordinal)];

        // A lambda or an iterator carries the name of the method it was written in between angle brackets.
        private static string WrittenNameOf(MethodDefinition method)
        {
            var written = method.Name.StartsWith('<') ? method.Name : method.DeclaringType.Name;
            var end = written.IndexOf('>', StringComparison.Ordinal);

            return written.StartsWith('<') && end > 1 ? written[1..end] : method.Name;
        }

        private static IEnumerable<TypeDefinition> TypeAndItsNestedTypes(TypeDefinition type)
            => [type, .. type.NestedTypes.SelectMany(TypeAndItsNestedTypes)];

        private static IEnumerable<MethodInfo> AllProductionMethods()
        {
            return ProductionAssembly.GetTypes()
                .Where(type => !type.IsInterface)
                .SelectMany(type => type.GetMethods(AllMemberFlags | BindingFlags.DeclaredOnly));
        }

        private static bool MethodConsumesType(MethodInfo method, Type consumedType)
        {
            if (method.GetParameters().Any(parameter => parameter.ParameterType == consumedType))
            {
                return true;
            }

            return ScanCallTargets(method).Any(target =>
                target is MethodInfo info && info.ReturnType == consumedType);
        }

        private static bool MethodBuildsAMembershipSet(MethodInfo method)
        {
            return ScanCallTargets(method).Any(target =>
                target.Name == "ToHashSet" && target.DeclaringType == typeof(Enumerable));
        }

        private static bool MethodIs(MethodInfo candidate, MethodInfo target)
        {
            return candidate == target;
        }

        private static bool DeclaresOn(MethodBase target, Type owner)
        {
            return target.DeclaringType is not null && owner.IsAssignableFrom(target.DeclaringType);
        }

        private static string FullNameOf(MethodInfo method)
        {
            return $"{method.DeclaringType?.FullName}.{method.Name}";
        }

        private static bool MethodCalls(MethodBase caller, MethodBase callee)
        {
            return ScanCallTargets(caller).Contains(callee);
        }

        private static List<MethodBase> ScanCallTargets(MethodBase caller)
        {
            var body = SafeGetMethodBody(caller);
            var il = body?.GetILAsByteArray();
            if (il is null || il.Length == 0)
            {
                return [];
            }

            var module = caller.Module;
            var genericTypeArgs = SafeGetGenericArguments(caller.DeclaringType);
            var genericMethodArgs = caller is MethodInfo { IsGenericMethod: true } ? caller.GetGenericArguments() : Type.EmptyTypes;

            var targets = new List<MethodBase>();
            for (var offset = 0; offset < il.Length - 4; offset++)
            {
                if (il[offset] != CallOpcode && il[offset] != CallVirtOpcode)
                {
                    continue;
                }

                var resolved = ResolveCallTarget(module, il, offset, genericTypeArgs, genericMethodArgs);
                if (resolved is not null)
                {
                    targets.Add(resolved);
                }
            }

            return targets;
        }

        private static System.Reflection.MethodBody? SafeGetMethodBody(MethodBase caller)
        {
            try
            {
                return caller.GetMethodBody();
            }
            catch (InvalidOperationException)
            {
                return null;
            }
        }

        private static MethodBase? ResolveCallTarget(Module module, byte[] il, int offset, Type[] genericTypeArgs, Type[] genericMethodArgs)
        {
            var token = BitConverter.ToInt32(il, offset + 1);

            try
            {
                return module.ResolveMethod(token, genericTypeArgs, genericMethodArgs);
            }
            catch (ArgumentException)
            {
                return null;
            }
            catch (FormatException)
            {
                return null;
            }
            catch (BadImageFormatException)
            {
                return null;
            }
        }

        private static Type[] SafeGetGenericArguments(Type? type)
        {
            if (type is null || type.IsGenericTypeDefinition)
            {
                return Type.EmptyTypes;
            }

            return type.GetGenericArguments();
        }
    }
}

namespace Lighthouse.Backend.Tests.Architecture.StateHistoryUseFixtures
{
    internal static class AStateHistory
    {
        public static int Ask(IReadOnlyList<WorkItemStateTransition> changes, string state) => changes.Count + state.Length;
    }

    internal static class AReaderOfStateChanges
    {
        public static int HandsThemOn(WorkItem item, string state) => AStateHistory.Ask(item.SyncedTransitions, state);

        public static bool CountsThem(WorkItem item) => item.SyncedTransitions.Count == 0;

        public static int LoopsOverThem(WorkItem item)
        {
            var seen = 0;
            foreach (var change in item.SyncedTransitions)
            {
                seen += change.ToState.Length;
            }

            return seen;
        }

        public static int FiltersThemBeforeHandingThemOn(WorkItem item, string state)
            => AStateHistory.Ask(item.SyncedTransitions.Where(change => change.FromState == state).ToList(), state);
    }

    internal static class AReaderOfFeatureChanges
    {
        public static DateTime Latest(IEnumerable<FeatureStateTransition> changes) => changes.Max(change => change.TransitionedAt);
    }
}
