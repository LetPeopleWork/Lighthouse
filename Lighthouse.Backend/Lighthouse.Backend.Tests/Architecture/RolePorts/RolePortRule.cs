using System.Reflection;

namespace Lighthouse.Backend.Tests.Architecture.RolePorts
{
    /// <summary>
    /// What a role port may not be: a repository contract in disguise. A type inherits the generic repository
    /// when it is assignable to any constructed form of it, whether it extends it directly, through another
    /// interface or through several bases, or, for a generic type, when a constraint on a type parameter demands
    /// it. The contract is matched by full name, never by a compiled reference, so the rule keeps compiling
    /// once the contract is no longer visible outside the persistence layer.
    /// A port also declares no member that takes or returns a filter or a query.
    /// </summary>
    internal static class RolePortRule
    {
        public const string GenericRepositoryContract = "Lighthouse.Backend.Services.Interfaces.Repositories.IRepository`1";

        private const string ExpressionNamespacePrefix = "System.Linq.Expressions.";

        private static readonly HashSet<string> FilterTypes = ["System.Linq.IQueryable`1", "System.Linq.IQueryable", "System.Action"];

        private const BindingFlags AllMembers = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

        public static bool InheritsTheGenericRepository(Type type) => InheritsContract(type, GenericRepositoryContract);

        public static bool InheritsContract(Type type, string contractFullName)
            => InheritsContract(type, contractFullName, []);

        /// <summary>The full names of the types, in order, that inherit the generic repository.</summary>
        public static IReadOnlyList<string> NamesInheriting(IEnumerable<Type> types) => NamesInheriting(types, GenericRepositoryContract);

        public static IReadOnlyList<string> NamesInheriting(IEnumerable<Type> types, string contractFullName)
            => [.. types.Where(type => InheritsContract(type, contractFullName)).Select(type => type.FullName!)];

        /// <summary>The members of a port, and of every interface it extends, that take or return a filter or a query.</summary>
        public static IReadOnlyList<string> MembersTakingOrReturningAFilter(Type port)
            => [.. new[] { port }.Concat(port.GetInterfaces())
                .SelectMany(contract => contract.GetMethods(AllMembers).Select(method => (contract, method)))
                .Where(entry => SignatureTypes(entry.method).Any(IsFilterOrQueryType))
                .Select(entry => $"{entry.contract.FullName}.{entry.method.Name}")
                .Distinct()
                .Order(StringComparer.Ordinal)];

        private static bool InheritsContract(Type type, string contractFullName, HashSet<Type> visiting)
        {
            if (!visiting.Add(type))
            {
                return false;
            }

            if (IsConstructedFrom(type, contractFullName))
            {
                return true;
            }

            var parents = type.GetInterfaces().Append(type.BaseType).OfType<Type>();

            if (parents.Any(parent => InheritsContract(parent, contractFullName, visiting)))
            {
                return true;
            }

            return type.IsGenericType
                && type.GetGenericTypeDefinition().GetGenericArguments()
                    .SelectMany(parameter => parameter.GetGenericParameterConstraints())
                    .Any(constraint => InheritsContract(constraint, contractFullName, visiting));
        }

        private static bool IsConstructedFrom(Type type, string contractFullName)
            => type.IsGenericType && type.GetGenericTypeDefinition().FullName == contractFullName;

        private static IEnumerable<Type> SignatureTypes(MethodInfo method)
            => method.GetParameters().Select(parameter => parameter.ParameterType).Append(method.ReturnType);

        private static bool IsFilterOrQueryType(Type type)
        {
            if (type.HasElementType)
            {
                return IsFilterOrQueryType(type.GetElementType()!);
            }

            var name = type.IsGenericType ? type.GetGenericTypeDefinition().FullName! : type.FullName ?? string.Empty;

            return FilterTypes.Contains(name)
                || name.StartsWith(ExpressionNamespacePrefix, StringComparison.Ordinal)
                || name.StartsWith("System.Func`", StringComparison.Ordinal)
                || name.StartsWith("System.Action`", StringComparison.Ordinal)
                || type.IsGenericType && type.GetGenericArguments().Any(IsFilterOrQueryType);
        }
    }
}
