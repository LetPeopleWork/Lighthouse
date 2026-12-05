using System.Reflection;
using System.Text.RegularExpressions;
using Mono.Cecil;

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

        public const string RepositoryBaseClass = "Lighthouse.Backend.Services.Implementation.Repositories.RepositoryBase`1";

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

        /// <summary>
        /// Who may hold the generic repository: the composition root (Program and a module's registration class),
        /// the repository classes (the repository base and every class derived from it) and the persistence
        /// adapters of a module. Every other member, of the types in the namespaces matching the pattern, that
        /// references the contract is named with the type that wrote it.
        /// </summary>
        public static IReadOnlyList<string> HoldersOutsideTheHomes(ModuleDefinition module, string namespacePattern, string contractFullName, string repositoryBaseFullName)
            => [.. IlDependencies.MembersReferencingIn(
                    module,
                    namespacePattern,
                    type => NameOf(type) == contractFullName,
                    holder => IsAHome(holder, contractFullName, repositoryBaseFullName))
                .Select(reference => reference.ToString())
                .Distinct()
                .Order(StringComparer.Ordinal)];

        /// <summary>The public members of the assembly's public types whose signature names the contract.</summary>
        public static IReadOnlyList<string> PublicMembersNaming(Assembly assembly, string contractFullName)
            => [.. assembly.GetTypes()
                .Where(type => type.IsVisible)
                .SelectMany(type => type.GetMembers(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
                    .Select(member => (type, member)))
                .Where(entry => SignatureTypes(entry.member).Any(type => NamesContract(type, contractFullName)))
                .Select(entry => $"{entry.type.FullName}.{entry.member.Name}")
                .Distinct()
                .Order(StringComparer.Ordinal)];

        private const string CompositionRootProgram = "Lighthouse.Backend.Program";

        private static readonly TimeSpan PatternTimeout = TimeSpan.FromSeconds(1);

        private static readonly Regex ModuleNamespace = new(@"(^|\.)Modules\.(?<module>[^.]+)$", RegexOptions.None, PatternTimeout);

        private static readonly Regex PersistenceAdapterNamespace = new(@"(^|\.)Modules\.[^.]+\.Adapters\.Persistence(\.|$)", RegexOptions.None, PatternTimeout);

        private static bool IsAHome(TypeDefinition holder, string contractFullName, string repositoryBaseFullName)
        {
            var name = NameOf(holder);
            var moduleNamespace = ModuleNamespace.Match(holder.Namespace);

            return name == contractFullName
                || name == CompositionRootProgram
                || moduleNamespace.Success && holder.Name == $"{moduleNamespace.Groups["module"].Value}Module"
                || PersistenceAdapterNamespace.IsMatch(holder.Namespace)
                || IsOrDerivesFrom(holder, repositoryBaseFullName);
        }

        private static bool IsOrDerivesFrom(TypeDefinition type, string baseFullName)
        {
            for (TypeReference? current = type; current is not null; current = (ElementOf(current) as TypeDefinition)?.BaseType)
            {
                if (NameOf(ElementOf(current)) == baseFullName)
                {
                    return true;
                }
            }

            return false;
        }

        private static TypeReference ElementOf(TypeReference type) => type is GenericInstanceType generic ? generic.ElementType : type;

        private static string NameOf(TypeReference type) => type.FullName.Replace('/', '+');

        private static bool NamesContract(Type type, string contractFullName)
        {
            if (type.HasElementType)
            {
                return NamesContract(type.GetElementType()!, contractFullName);
            }

            return type.IsGenericType
                && (type.GetGenericTypeDefinition().FullName == contractFullName
                    || type.GetGenericArguments().Any(argument => NamesContract(argument, contractFullName)));
        }

        private static IEnumerable<Type> SignatureTypes(MemberInfo member)
            => member switch
            {
                MethodInfo method => SignatureTypes(method),
                ConstructorInfo constructor => constructor.GetParameters().Select(parameter => parameter.ParameterType),
                PropertyInfo property => property.GetIndexParameters().Select(parameter => parameter.ParameterType).Append(property.PropertyType),
                FieldInfo field => [field.FieldType],
                EventInfo @event => [@event.EventHandlerType!],
                _ => [],
            };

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
