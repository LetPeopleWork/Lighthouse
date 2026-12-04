using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Lighthouse.Backend.Tests.Architecture.RepositoryConditions
{
    /// <summary>
    /// Finds the types that ask a repository for a condition: a call, a virtual call or a function pointer whose
    /// target is one of the condition members declared on the generic repository contract or on the repository
    /// base class. The repository base class and the classes deriving from it own every query on their table,
    /// so they, and the lambdas and async methods written inside them, may ask; nobody else may.
    /// The members and their declaring types are matched by full name, never by a compiled reference, so this
    /// rule keeps compiling once the members are no longer reachable from outside a repository.
    /// </summary>
    internal static class RepositoryConditionCallRule
    {
        private const string ConditionParameterType = "System.Linq.Expressions.Expression`1";

        private static readonly HashSet<Code> CallingInstructions = [Code.Call, Code.Callvirt, Code.Ldftn, Code.Ldvirtftn];

        /// <summary>The types the code's authors wrote in this namespace or in any namespace below it.</summary>
        public static Func<TypeDefinition, bool> InNamespaceOrBelow(string namespaceName)
            => type => type.Namespace == namespaceName || type.Namespace.StartsWith(namespaceName + ".", StringComparison.Ordinal);

        /// <summary>
        /// Every condition member asked for by a type in scope, reported against the type that wrote the call,
        /// with lambdas and async methods counted for the type they were written in.
        /// </summary>
        public static IReadOnlyList<ConditionCall> CallsIn(ModuleDefinition module, ConditionMembers members, Func<TypeDefinition, bool> isInScope)
            => [.. module.Types
                .Where(isInScope)
                .SelectMany(TypeAndItsNestedTypes)
                .Where(type => !IsWrittenInsideARepository(type, members))
                .SelectMany(type => ConditionMembersAskedBy(type, members)
                    .Select(memberName => new ConditionCall(IlDependencies.DeclaringTypeOf(NameOf(type)), memberName)))
                .Distinct()
                .OrderBy(call => call.TypeName, StringComparer.Ordinal)
                .ThenBy(call => call.MemberName, StringComparer.Ordinal)];

        private static IEnumerable<string> ConditionMembersAskedBy(TypeDefinition type, ConditionMembers members)
            => type.Methods
                .Where(method => method.HasBody)
                .SelectMany(method => method.Body.Instructions)
                .Where(instruction => CallingInstructions.Contains(instruction.OpCode.Code))
                .Select(instruction => instruction.Operand)
                .OfType<MethodReference>()
                .Where(target => IsConditionMember(target, members))
                .Select(target => target.Name);

        private static bool IsConditionMember(MethodReference target, ConditionMembers members)
        {
            var declaringType = NameOf(ElementOf(target.DeclaringType));

            return members.MemberNames.Contains(target.Name, StringComparer.Ordinal)
                && (declaringType == members.RepositoryContract || declaringType == members.RepositoryBase)
                && target.Parameters.Count == 1
                && NameOf(ElementOf(target.Parameters[0].ParameterType)) == ConditionParameterType;
        }

        private static bool IsWrittenInsideARepository(TypeDefinition type, ConditionMembers members)
        {
            for (var enclosing = type; enclosing is not null; enclosing = enclosing.DeclaringType)
            {
                if (IsRepository(enclosing, members))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsRepository(TypeDefinition type, ConditionMembers members)
        {
            for (var current = type; current is not null; current = ElementOf(current.BaseType) as TypeDefinition)
            {
                if (NameOf(current) == members.RepositoryBase)
                {
                    return true;
                }
            }

            return false;
        }

        private static TypeReference? ElementOf(TypeReference? type)
            => type is GenericInstanceType generic ? generic.ElementType : type;

        private static IEnumerable<TypeDefinition> TypeAndItsNestedTypes(TypeDefinition type)
            => [type, .. type.NestedTypes.SelectMany(TypeAndItsNestedTypes)];

        private static string NameOf(TypeReference? type) => type?.FullName.Replace('/', '+') ?? string.Empty;

        /// <summary>
        /// The condition members to look for: their names, and the full names of the generic contract and the
        /// generic base class that declare them, written as reflection writes them (nested types with '+').
        /// </summary>
        internal sealed record ConditionMembers(string RepositoryContract, string RepositoryBase, IReadOnlyCollection<string> MemberNames)
        {
            public static ConditionMembers OfTheRepositories { get; } = new(
                "Lighthouse.Backend.Services.Interfaces.Repositories.IRepository`1",
                "Lighthouse.Backend.Services.Implementation.Repositories.RepositoryBase`1",
                ["GetAllByPredicate", "GetByPredicate", "Exists"]);
        }

        /// <summary>A type caught asking a repository for a condition, with the member it asked.</summary>
        internal sealed record ConditionCall(string TypeName, string MemberName)
        {
            public override string ToString() => $"{TypeName} asks {MemberName}";
        }
    }
}
