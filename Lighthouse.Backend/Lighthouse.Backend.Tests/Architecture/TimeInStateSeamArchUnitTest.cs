using System.ComponentModel.DataAnnotations.Schema;
using System.Reflection;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.WorkItems.Application;

namespace Lighthouse.Backend.Tests.Architecture
{
    [TestFixture]
    public class TimeInStateSeamArchUnitTest
    {
        [Test]
        public void WorkItem_HasNoMappedNavigationProperty_ToWorkItemStateTransition()
        {
            var mappedTransitionCollections = new List<string>();

            foreach (var member in WorkItemPersistedMembers())
            {
                if (!IsTransitionCollection(MemberType(member)))
                {
                    continue;
                }

                if (member.GetCustomAttribute<NotMappedAttribute>() == null)
                {
                    mappedTransitionCollections.Add($"{member.DeclaringType?.Name}.{member.Name}");
                }
            }

            Assert.That(mappedTransitionCollections, Is.Empty,
                "ADR-015 architectural enforcement: WorkItem must not own a mapped collection " +
                "navigation property to WorkItemStateTransition. The foreign key lives on the child " +
                "(WorkItemStateTransition.WorkItemId), not as an owned collection on the parent. " +
                "The following members are mapped collections of WorkItemStateTransition: " +
                string.Join(", ", mappedTransitionCollections) + ". " +
                "Remove the navigation property (a [NotMapped] sync-input vehicle is allowed), or " +
                "update the architectural decision record first and amend this test.");
        }

        // The two transition writers derive the moment from the stored state moves; the Flow metrics services set it
        // only on the copies they build to answer a read, never on a stored Work Item or Feature.
        private static readonly string[] TypesSettingTheMomentTheCurrentStateWasEntered =
        [
            typeof(WorkItemTransitionWriter).FullName!,
            typeof(FeatureTransitionWriter).FullName!,
            typeof(TeamMetricsService).FullName!,
            typeof(PortfolioMetricsService).FullName!,
        ];

        [Test]
        public void TheTransitionWriters_AreTheOnlyRefreshTypesThatSetTheMomentTheCurrentStateWasEntered()
        {
            var setters = TypesCalling(typeof(WorkItemBase).FullName!, "set_" + nameof(WorkItemBase.CurrentStateEnteredAt));

            Assert.That(
                setters,
                Is.EquivalentTo(TypesSettingTheMomentTheCurrentStateWasEntered),
                $"Expected only [{string.Join(", ", TypesSettingTheMomentTheCurrentStateWasEntered)}] to set CurrentStateEnteredAt, " +
                $"found [{string.Join(", ", setters)}]. Why it matters: a Work Item's time in its current state is derived from " +
                "its stored state moves by the Work Item transition writer, which a Team refresh reaches only through " +
                "ITeamWorkItemRefresh.UpdateWorkItemsForTeam; a second type that sets it can disagree with the stored moves, " +
                "so aging and staleness would be wrong. How to fix: let the transition writer derive it from the moves it " +
                "records; a type that only builds a copy for a read goes on the list with the reason.");
        }

        private static List<string> TypesCalling(string declaringType, string methodName)
        {
            var module = IlDependencies.ReadModule(typeof(WorkItem).Assembly);

            return [.. module.Types
                .SelectMany(TypeAndItsNestedTypes)
                .Where(type => type.Methods.Any(method => method.HasBody && method.Body.Instructions.Any(instruction =>
                    instruction.Operand is Mono.Cecil.MethodReference called
                    && called.Name == methodName
                    && called.DeclaringType.FullName == declaringType)))
                .Select(type => IlDependencies.DeclaringTypeOf(OutermostTypeOf(type).FullName))
                .Distinct(StringComparer.Ordinal)
                .Order(StringComparer.Ordinal)];
        }

        private static IEnumerable<Mono.Cecil.TypeDefinition> TypeAndItsNestedTypes(Mono.Cecil.TypeDefinition type)
            => [type, .. type.NestedTypes.SelectMany(TypeAndItsNestedTypes)];

        private static Mono.Cecil.TypeDefinition OutermostTypeOf(Mono.Cecil.TypeDefinition type)
            => type.DeclaringType is null ? type : OutermostTypeOf(type.DeclaringType);

        private static IEnumerable<MemberInfo> WorkItemPersistedMembers()
        {
            var bindingFlags = BindingFlags.Public | BindingFlags.Instance;

            foreach (var property in typeof(WorkItem).GetProperties(bindingFlags))
            {
                yield return property;
            }

            foreach (var field in typeof(WorkItem).GetFields(bindingFlags))
            {
                yield return field;
            }
        }

        private static Type MemberType(MemberInfo member)
        {
            return member switch
            {
                PropertyInfo property => property.PropertyType,
                FieldInfo field => field.FieldType,
                _ => typeof(object)
            };
        }

        private static bool IsTransitionCollection(Type type)
        {
            if (type == typeof(string) || type == typeof(WorkItemStateTransition))
            {
                return false;
            }

            var elementTypes = CollectionElementTypes(type);
            return elementTypes.Any(elementType => elementType == typeof(WorkItemStateTransition));
        }

        private static IEnumerable<Type> CollectionElementTypes(Type type)
        {
            if (type.IsArray)
            {
                var elementType = type.GetElementType();
                if (elementType != null)
                {
                    yield return elementType;
                }

                yield break;
            }

            if (!typeof(System.Collections.IEnumerable).IsAssignableFrom(type))
            {
                yield break;
            }

            foreach (var argument in type.GetGenericArguments())
            {
                yield return argument;
            }
        }
    }
}
