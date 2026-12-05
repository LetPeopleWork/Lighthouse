using System.Collections.Concurrent;
using System.Reflection;
using System.Text.RegularExpressions;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Lighthouse.Backend.Tests.Architecture
{
    /// <summary>
    /// Answers "which types in these namespaces reference a type like that one" from the compiled IL.
    /// Lambdas and async methods compile to nested types the compiler names; those are walked too, and
    /// what they reference is reported against the type that wrote them.
    /// </summary>
    internal static class IlDependencies
    {
        private static readonly TimeSpan PatternTimeout = TimeSpan.FromSeconds(1);

        private static readonly ConcurrentDictionary<string, Lazy<ModuleDefinition>> Modules = new(StringComparer.Ordinal);

        private static readonly LockingAssemblyResolver Resolver = new();

        /// <summary>
        /// The assembly's compiled code, read once per test run and shared by every fixture that asks for it.
        /// A copy per fixture kept the same assembly in memory over a hundred times, which took the test
        /// process past 13 GB. The whole module, method bodies included, is read on one thread before anyone
        /// gets it, and the module is disposed straight after. So fixtures running in parallel work on what is
        /// already in memory, and a fixture that disposes the module again when it ends changes nothing for
        /// the others: that first dispose already happened before any fixture saw the module.
        /// </summary>
        public static ModuleDefinition ReadModule(Assembly assembly)
            => Modules.GetOrAdd(assembly.Location, location => new Lazy<ModuleDefinition>(() => ReadWhole(location))).Value;

        private static ModuleDefinition ReadWhole(string location)
        {
            var module = ModuleDefinition.ReadModule(location, new ReaderParameters(ReadingMode.Immediate) { InMemory = true, AssemblyResolver = Resolver });

            foreach (var method in module.Types.SelectMany(TypeAndItsNestedTypes).SelectMany(type => type.Methods).Where(method => method.HasBody))
            {
                _ = method.Body.Instructions.Count + method.Body.Variables.Count + method.Body.ExceptionHandlers.Count;
            }

            module.Dispose();

            return module;
        }

        /// <summary>The types the code's authors wrote in the namespaces matching the pattern.</summary>
        public static List<string> TypesIn(ModuleDefinition module, string namespacePattern)
            => TypesWrittenIn(module, namespacePattern)
                .SelectMany(TypeAndItsNestedTypes)
                .Select(type => DeclaringTypeOf(NameOf(type)))
                .Distinct(StringComparer.Ordinal)
                .ToList();

        /// <summary>
        /// The types in the namespaces matching the pattern that reference at least one type the predicate
        /// picks, each with the names of the types it was caught referencing.
        /// </summary>
        public static List<IlDependent> DependentsIn(ModuleDefinition module, string namespacePattern, Func<TypeReference, bool> isTarget)
            => TypesWrittenIn(module, namespacePattern)
                .SelectMany(TypeAndItsNestedTypes)
                .SelectMany(type => ReferencedTypes(type).Where(isTarget).Select(target => (Dependent: DeclaringTypeOf(NameOf(type)), Target: NameOf(target))))
                .GroupBy(edge => edge.Dependent, StringComparer.Ordinal)
                .Select(group => new IlDependent(group.Key, [.. group.Select(edge => edge.Target).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)]))
                .ToList();

        /// <summary>
        /// Each member, of the types in the namespaces matching the pattern, that references a type the predicate
        /// picks, unless the type that wrote it is exempt. A member of a compiler-made type (a lambda closure, an
        /// async state machine) is reported against the type that wrote it, prefixed with the compiler-made type's
        /// name; what a type declares about itself (its bases, its interfaces, its constraints, its attributes) is
        /// reported as its declaration.
        /// </summary>
        public static List<IlMemberReference> MembersReferencingIn(ModuleDefinition module, string namespacePattern, Func<TypeReference, bool> isTarget, Func<TypeDefinition, bool> isExempt)
            => TypesWrittenIn(module, namespacePattern)
                .Where(type => !isExempt(type))
                .SelectMany(TypeAndItsNestedTypes)
                .SelectMany(type => TypesByMember(type)
                    .Where(entry => entry.Types.SelectMany(Unwrapped).Any(isTarget))
                    .Select(entry => MemberReference(type, entry.Member)))
                .Distinct()
                .ToList();

        public static bool ResidesInNamespaceMatching(TypeReference type, string namespacePattern)
            => Regex.IsMatch(NamespaceOf(type), namespacePattern, RegexOptions.None, PatternTimeout);

        /// <summary>A nested type has no namespace of its own; it lives where its outermost type lives.</summary>
        public static string NamespaceOf(TypeReference type)
            => type.DeclaringType is null ? type.Namespace : NamespaceOf(type.DeclaringType);

        // The compiler names the nested types it makes (lambda closures, async state machines) starting
        // with '<', which no hand-written type can, so the name is cut where the first such level begins.
        public static string DeclaringTypeOf(string typeFullName)
        {
            var firstCompilerMadeLevel = typeFullName.IndexOf("+<", StringComparison.Ordinal);

            return firstCompilerMadeLevel < 0 ? typeFullName : typeFullName[..firstCompilerMadeLevel];
        }

        private static IEnumerable<TypeDefinition> TypesWrittenIn(ModuleDefinition module, string namespacePattern)
            => module.Types.Where(type => Regex.IsMatch(type.Namespace, namespacePattern, RegexOptions.None, PatternTimeout));

        private static IEnumerable<TypeDefinition> TypeAndItsNestedTypes(TypeDefinition type)
            => [type, .. type.NestedTypes.SelectMany(TypeAndItsNestedTypes)];

        private static string NameOf(TypeReference type) => type.FullName.Replace('/', '+');

        private static IEnumerable<TypeReference> ReferencedTypes(TypeDefinition type)
            => type.Interfaces.Select(implemented => implemented.InterfaceType)
                .Prepend(type.BaseType)
                .OfType<TypeReference>()
                .Concat(type.GenericParameters.SelectMany(TypesInConstraints))
                .Concat(TypesInAttributes(type))
                .Concat(type.Fields.SelectMany(field => TypesInAttributes(field).Prepend(field.FieldType)))
                .Concat(type.Properties.SelectMany(property => TypesInAttributes(property).Prepend(property.PropertyType)))
                .Concat(type.Methods.SelectMany(TypesInMethod))
                .SelectMany(Unwrapped);

        private const string ItsDeclaration = "its declaration";

        private static IEnumerable<(string Member, IEnumerable<TypeReference> Types)> TypesByMember(TypeDefinition type)
            => new (string Member, IEnumerable<TypeReference> Types)[]
                {
                    (ItsDeclaration, type.Interfaces.Select(implemented => implemented.InterfaceType)
                        .Prepend(type.BaseType)
                        .OfType<TypeReference>()
                        .Concat(type.GenericParameters.SelectMany(TypesInConstraints))
                        .Concat(TypesInAttributes(type))),
                }
                .Concat(type.Fields.Select(field => (field.Name, TypesInAttributes(field).Prepend(field.FieldType))))
                .Concat(type.Properties.Select(property => (property.Name, TypesInAttributes(property).Prepend(property.PropertyType))))
                .Concat(type.Methods.Select(method => (method.Name, TypesInMethod(method))));

        private static IlMemberReference MemberReference(TypeDefinition type, string member)
        {
            var typeName = NameOf(type);
            var writer = DeclaringTypeOf(typeName);
            var compilerMadeLevel = typeName[writer.Length..].TrimStart('+');

            return new IlMemberReference(writer, compilerMadeLevel.Length == 0 ? member : $"{compilerMadeLevel}.{member}");
        }

        private static IEnumerable<TypeReference> TypesInMethod(MethodDefinition method)
        {
            var declared = TypesInSignature(method)
                .Concat(TypesInAttributes(method))
                .Concat(method.Parameters.SelectMany(TypesInAttributes))
                .Concat(method.GenericParameters.SelectMany(TypesInConstraints));

            return method.HasBody
                ? declared
                    .Concat(method.Body.Variables.Select(variable => variable.VariableType))
                    .Concat(method.Body.ExceptionHandlers.Select(handler => handler.CatchType).OfType<TypeReference>())
                    .Concat(method.Body.Instructions.SelectMany(TypesInOperand))
                : declared;
        }

        private static IEnumerable<TypeReference> TypesInSignature(MethodReference method)
            => [method.ReturnType, .. method.Parameters.Select(parameter => parameter.ParameterType)];

        private static IEnumerable<TypeReference> TypesInConstraints(GenericParameter parameter)
            => parameter.Constraints.Select(constraint => constraint.ConstraintType);

        private static IEnumerable<TypeReference> TypesInAttributes(Mono.Cecil.ICustomAttributeProvider owner)
            => owner.CustomAttributes.SelectMany(attribute => attribute.ConstructorArguments
                .Select(argument => argument.Value)
                .OfType<TypeReference>()
                .Prepend(attribute.AttributeType));

        private static IEnumerable<TypeReference> TypesInOperand(Instruction instruction)
            => instruction.Operand switch
            {
                TypeReference type => [type],
                GenericInstanceMethod generic => [generic.DeclaringType, .. generic.GenericArguments, .. TypesInSignature(generic)],
                MethodReference method => [method.DeclaringType, .. TypesInSignature(method)],
                FieldReference field => [field.DeclaringType, field.FieldType],
                _ => [],
            };

        private static IEnumerable<TypeReference> Unwrapped(TypeReference type)
            => type switch
            {
                GenericInstanceType generic => [generic.ElementType, .. generic.GenericArguments.SelectMany(Unwrapped)],
                TypeSpecification wrapper => Unwrapped(wrapper.ElementType),
                _ => [type],
            };
    }

    /// <summary>
    /// The shared modules resolve the framework types they reference through one resolver, and its cache
    /// of assemblies is a plain dictionary, so fixtures running in parallel take turns.
    /// </summary>
    internal sealed class LockingAssemblyResolver : DefaultAssemblyResolver
    {
        private readonly Lock gate = new();

        public override AssemblyDefinition Resolve(AssemblyNameReference name)
        {
            lock (gate)
            {
                return base.Resolve(name);
            }
        }

        public override AssemblyDefinition Resolve(AssemblyNameReference name, ReaderParameters parameters)
        {
            lock (gate)
            {
                return base.Resolve(name, parameters);
            }
        }
    }

    /// <summary>A type caught referencing what a rule forbids, with the names of what it referenced.</summary>
    internal sealed record IlDependent(string TypeName, IReadOnlyList<string> Targets);

    /// <summary>A member caught referencing what a rule forbids, named with the type that wrote it.</summary>
    internal sealed record IlMemberReference(string TypeName, string Member)
    {
        public override string ToString() => $"{TypeName}.{Member}";
    }
}
