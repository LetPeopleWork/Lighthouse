using System.Reflection;
using ArchUnitNET.NUnit;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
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

        private static readonly BindingFlags AllMemberFlags =
            BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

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

        private static MethodBody? SafeGetMethodBody(MethodBase caller)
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
