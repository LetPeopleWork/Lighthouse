using System.Text.RegularExpressions;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.OAuth;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.Architecture.SmallTablePorts.Controls;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Lighthouse.Backend.Tests.Architecture.SmallTablePorts
{
    /// <summary>
    /// OAuth credentials are read and written through named ports, and the callers that used the generic Feature
    /// repository take the existing Feature repository interface instead. Nothing in production outside the
    /// composition root and the persistence adapters may ask for the generic repository of either table, in a
    /// constructor, a field, or a generic argument in a method body, and the list of exceptions is empty.
    /// The Feature repository interface inherits the generic interface, so a caller that only calls an inherited
    /// member through it reaches the generic interface in its compiled code without asking for it; the Feature
    /// check therefore looks at what a type takes, holds or resolves, and not at the members it calls.
    /// </summary>
    [TestFixture]
    public class OAuthCredentialAndFeaturePortsArchUnitTest
    {
        private static readonly string GenericRepository = typeof(IRepository<>).FullName!;

        private static readonly Lazy<ModuleDefinition> ProductionModule = new(() => IlDependencies.ReadModule(typeof(Team).Assembly));

        private static readonly Lazy<ModuleDefinition> TestModule = new(() => IlDependencies.ReadModule(typeof(OAuthCredentialAndFeaturePortsArchUnitTest).Assembly));

        [OneTimeTearDown]
        public void DisposeModules()
        {
            foreach (var module in new[] { ProductionModule, TestModule }.Where(module => module.IsValueCreated))
            {
                module.Value.Dispose();
            }
        }

        private static string ControlNamespace => $"^{Regex.Escape(SmallTablePortsFixtures.Namespace)}$";

        private static string OwnNamespace => $"^{Regex.Escape(typeof(OAuthCredentialAndFeaturePortsArchUnitTest).Namespace!)}$";

        private static string[] TheThreeKindsOfCaller =>
        [
            ControlName(nameof(SmallTablePortsFixtures.ConstructorParameterDependent)),
            ControlName(nameof(SmallTablePortsFixtures.FieldDependent)),
            ControlName(nameof(SmallTablePortsFixtures.MethodBodyDependent)),
        ];

        [Test]
        public void No_caller_outside_the_composition_root_and_the_persistence_adapters_asks_for_the_oauth_credential_repository()
        {
            var callers = SmallTablePortsRule.TypesDependingOnRepository(ProductionModule.Value, typeof(OAuthCredential));

            Assert.That(
                callers,
                Is.Empty,
                $"These types still ask for the generic repository of OAuth credentials: {string.Join(", ", callers)}. " +
                "OAuth credentials are read through the credential reader and written through the credential store, each with only the members a caller uses, and a repository held outside the persistence adapters lets a caller reach every member of the table. " +
                "Make each named type take the credential reader or the credential store instead, and register the adapters in the module.");
        }

        [Test]
        public void No_caller_outside_the_composition_root_and_the_persistence_adapters_takes_holds_or_resolves_the_generic_feature_repository()
        {
            var callers = TypesTakingHoldingOrResolvingTheRepository(ProductionModule.Value, ".*", typeof(Feature));

            Assert.That(
                callers,
                Is.Empty,
                $"These types still take, hold or resolve the generic repository of Features: {string.Join(", ", callers)}. " +
                "The callers that need Features by their own members take the Feature repository interface, which is the same instance, so the generic interface stays a detail of the persistence adapters. " +
                "Make each named type take the Feature repository interface instead of the generic repository.");
        }

        [Test]
        public void The_oauth_credential_rule_leaves_callers_of_other_tables_alone()
        {
            var named = SmallTablePortsRule.TypesDependingOnRepository(TestModule.Value, ControlNamespace, typeof(OAuthCredential));

            Assert.That(
                named,
                Is.Empty,
                $"The rule named callers of other tables when asked about OAuth credentials: {string.Join(", ", named)}. It must pair the repository with the asked table, so a bystander holding another table's repository is never reported.");
        }

        [Test]
        public void The_feature_rule_leaves_callers_of_other_tables_alone()
        {
            var named = TypesTakingHoldingOrResolvingTheRepository(TestModule.Value, ControlNamespace, typeof(Feature));

            Assert.That(
                named,
                Is.Empty,
                $"The rule named callers of other tables when asked about Features: {string.Join(", ", named)}. It must pair the repository with the asked table, so a bystander holding another table's repository is never reported.");
        }

        [Test]
        public void The_oauth_credential_rule_names_a_caller_that_takes_holds_or_resolves_the_repository_of_a_table_it_is_asked_about()
        {
            var named = SmallTablePortsRule.TypesDependingOnRepository(TestModule.Value, ControlNamespace, typeof(SmallTablePortsFixtures.ControlTableRow));

            Assert.That(
                named,
                Is.SupersetOf(TheThreeKindsOfCaller),
                $"The rule did not name every kind of caller it must see: {string.Join(", ", named)}. A rule that names nothing would let every credential caller through. It must name a constructor parameter, a field and a generic argument in a method body.");
        }

        [Test]
        public void The_feature_rule_names_a_caller_that_takes_holds_or_resolves_the_repository_of_a_table_it_is_asked_about()
        {
            var named = TypesTakingHoldingOrResolvingTheRepository(TestModule.Value, ControlNamespace, typeof(SmallTablePortsFixtures.ControlTableRow));

            Assert.That(
                named,
                Is.SupersetOf(TheThreeKindsOfCaller),
                $"The rule did not name every kind of caller it must see: {string.Join(", ", named)}. A rule that names nothing would let every Feature caller through. It must name a constructor parameter, a field and a generic argument in a method body.");
        }

        [Test]
        public void The_feature_rule_leaves_a_caller_alone_that_only_uses_the_derived_repository_interface()
        {
            var named = TypesTakingHoldingOrResolvingTheRepository(TestModule.Value, OwnNamespace, typeof(SmallTablePortsFixtures.ControlTableRow));

            Assert.That(
                named,
                Does.Not.Contain(typeof(CallerOfTheDerivedInterface).FullName).And.Contain(typeof(CallerOfTheGenericInterface).FullName),
                $"The Feature rule's verdict on the made-up callers was wrong: {string.Join(", ", named)}. A caller that takes the derived interface and calls an inherited member must not be named, and a caller that takes the generic interface must be. Otherwise the swap to the Feature repository interface could never turn the rule green.");
        }

        private static string ControlName(string typeName) => $"{typeof(SmallTablePortsFixtures).FullName}+{typeName}";

        private static IReadOnlyList<string> TypesTakingHoldingOrResolvingTheRepository(ModuleDefinition module, string namespacePattern, Type table)
            => [.. module.Types
                .Where(type => Regex.IsMatch(type.Namespace, namespacePattern, RegexOptions.None, TimeSpan.FromSeconds(1)))
                .Where(type => !SmallTablePortsRule.IsAllowedHome(type.Namespace, type.Name))
                .SelectMany(TypeAndItsNestedTypes)
                .Where(type => WhatATypeTakesHoldsOrResolves(type).Any(reference => NamesRepositoryOf(reference, table.FullName!)))
                .Select(type => IlDependencies.DeclaringTypeOf(type.FullName.Replace('/', '+')))
                .Distinct(StringComparer.Ordinal)
                .Order(StringComparer.Ordinal)];

        private static IEnumerable<TypeDefinition> TypeAndItsNestedTypes(TypeDefinition type)
            => [type, .. type.NestedTypes.SelectMany(TypeAndItsNestedTypes)];

        private static IEnumerable<TypeReference> WhatATypeTakesHoldsOrResolves(TypeDefinition type)
            => type.Fields.Select(field => field.FieldType)
                .Concat(type.Properties.Select(property => property.PropertyType))
                .Concat(type.Methods.SelectMany(method => method.Parameters.Select(parameter => parameter.ParameterType)))
                .Concat(type.Methods.Where(method => method.HasBody).SelectMany(method => method.Body.Instructions).SelectMany(ResolvedGenericArguments));

        private static IEnumerable<TypeReference> ResolvedGenericArguments(Instruction instruction)
            => instruction.Operand is GenericInstanceMethod generic ? generic.GenericArguments : [];

        private static bool NamesRepositoryOf(TypeReference type, string table)
            => type switch
            {
                GenericInstanceType generic => (generic.ElementType.FullName == GenericRepository && generic.GenericArguments.Any(argument => argument.FullName.Replace('/', '+') == table))
                    || generic.GenericArguments.Any(argument => NamesRepositoryOf(argument, table)),
                TypeSpecification wrapper => NamesRepositoryOf(wrapper.ElementType, table),
                _ => false,
            };

        internal interface IControlRowRepository : IRepository<SmallTablePortsFixtures.ControlTableRow>
        {
        }

        internal sealed class CallerOfTheDerivedInterface(IControlRowRepository rows)
        {
            public int RowCount => rows.GetAll().Count();
        }

        internal sealed class CallerOfTheGenericInterface(IRepository<SmallTablePortsFixtures.ControlTableRow> rows)
        {
            public int RowCount => rows.GetAll().Count();
        }
    }
}
