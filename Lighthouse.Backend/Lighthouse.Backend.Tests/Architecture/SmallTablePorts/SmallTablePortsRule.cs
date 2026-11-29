using System.Text.RegularExpressions;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Lighthouse.Backend.Tests.Architecture.SmallTablePorts
{
    /// <summary>
    /// Finds the production types that depend on the generic repository of given tables, in a constructor,
    /// a field, a property, a signature or a generic argument inside a method body. Only the pairing of the
    /// repository with the table counts: a type that holds the repository of another table, and names the
    /// table in some other way, is not a dependent. The persistence adapters and the composition root are the
    /// only places allowed to hold such a repository, and the allow-list is empty beyond them.
    /// </summary>
    internal static class SmallTablePortsRule
    {
        private static readonly string RepositoryContract = typeof(IRepository<>).FullName!;

        private static readonly TimeSpan PatternTimeout = TimeSpan.FromSeconds(1);

        private static readonly Regex PersistenceAdapters = new(
            @"^Lighthouse\.Backend\.(Services\.Implementation\.Repositories|Modules\.\w+\.Adapters\.Persistence)$",
            RegexOptions.None,
            PatternTimeout);

        public static IReadOnlyList<string> TypesDependingOnRepository(ModuleDefinition module, params Type[] tableTypes)
            => TypesDependingOnRepository(module, ".*", tableTypes);

        public static IReadOnlyList<string> TypesDependingOnRepository(ModuleDefinition module, string namespacePattern, params Type[] tableTypes)
        {
            var tables = tableTypes.Select(table => table.FullName!).ToHashSet(StringComparer.Ordinal);

            return [.. module.Types
                .Where(type => Regex.IsMatch(type.Namespace, namespacePattern, RegexOptions.None, PatternTimeout))
                .Where(type => !IsAllowedHome(type.Namespace, type.Name))
                .SelectMany(TypeAndItsNestedTypes)
                .Where(type => ReferencedTypes(type).Any(reference => NamesRepositoryOfATable(reference, tables)))
                .Select(type => IlDependencies.DeclaringTypeOf(type.FullName.Replace('/', '+')))
                .Distinct(StringComparer.Ordinal)
                .Order(StringComparer.Ordinal)];
        }

        public static bool IsAllowedHome(string namespaceName, string outermostTypeName)
            => (namespaceName == "Lighthouse.Backend" && outermostTypeName == "Program")
                || PersistenceAdapters.IsMatch(namespaceName);

        private static bool NamesRepositoryOfATable(TypeReference type, HashSet<string> tables)
            => type switch
            {
                GenericInstanceType generic => (generic.ElementType.FullName == RepositoryContract
                        && generic.GenericArguments.Any(argument => tables.Contains(argument.FullName.Replace('/', '+'))))
                    || generic.GenericArguments.Any(argument => NamesRepositoryOfATable(argument, tables)),
                TypeSpecification wrapper => NamesRepositoryOfATable(wrapper.ElementType, tables),
                _ => false,
            };

        private static IEnumerable<TypeDefinition> TypeAndItsNestedTypes(TypeDefinition type)
            => [type, .. type.NestedTypes.SelectMany(TypeAndItsNestedTypes)];

        private static IEnumerable<TypeReference> ReferencedTypes(TypeDefinition type)
            => type.Interfaces.Select(implemented => implemented.InterfaceType)
                .Prepend(type.BaseType)
                .OfType<TypeReference>()
                .Concat(type.Fields.Select(field => field.FieldType))
                .Concat(type.Properties.Select(property => property.PropertyType))
                .Concat(type.Methods.SelectMany(TypesInMethod));

        private static IEnumerable<TypeReference> TypesInMethod(MethodDefinition method)
        {
            var declared = TypesInSignature(method);

            return method.HasBody
                ? declared
                    .Concat(method.Body.Variables.Select(variable => variable.VariableType))
                    .Concat(method.Body.Instructions.SelectMany(TypesInOperand))
                : declared;
        }

        private static IEnumerable<TypeReference> TypesInSignature(MethodReference method)
            => [method.ReturnType, .. method.Parameters.Select(parameter => parameter.ParameterType)];

        private static IEnumerable<TypeReference> TypesInOperand(Instruction instruction)
            => instruction.Operand switch
            {
                TypeReference type => [type],
                GenericInstanceMethod generic => [generic.DeclaringType, .. generic.GenericArguments, .. TypesInSignature(generic)],
                MethodReference method => [method.DeclaringType, .. TypesInSignature(method)],
                FieldReference field => [field.DeclaringType, field.FieldType],
                _ => [],
            };
    }
}
