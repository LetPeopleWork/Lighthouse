using System.Text.RegularExpressions;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Tests.Architecture.SmallTablePorts.Controls;
using Mono.Cecil;

namespace Lighthouse.Backend.Tests.Architecture.SmallTablePorts
{
    /// <summary>
    /// User profiles and API-key permission rows are read and written through named ports. Nothing in production
    /// outside the composition root and the persistence adapters may ask for the generic repository of either
    /// table, in a constructor, a field, or a generic argument in a method body, and the list of exceptions is
    /// empty. The rule is shown to leave a caller of another table alone.
    /// </summary>
    [TestFixture]
    public class AccessTablePortsArchUnitTest
    {
        private static readonly Lazy<ModuleDefinition> ProductionModule = new(() => IlDependencies.ReadModule(typeof(Team).Assembly));

        private static readonly Lazy<ModuleDefinition> TestModule = new(() => IlDependencies.ReadModule(typeof(AccessTablePortsArchUnitTest).Assembly));

        [OneTimeTearDown]
        public void DisposeModules()
        {
            foreach (var module in new[] { ProductionModule, TestModule }.Where(module => module.IsValueCreated))
            {
                module.Value.Dispose();
            }
        }

        private static string ControlNamespace => $"^{Regex.Escape(SmallTablePortsFixtures.Namespace)}$";

        /// <summary>L12/F246: the production assembly names no dependent type of the user-profile repository.</summary>
        [Test]
        public void No_caller_outside_the_composition_root_and_the_persistence_adapters_asks_for_the_user_profile_repository()
        {
            var callers = SmallTablePortsRule.TypesDependingOnRepository(ProductionModule.Value, typeof(UserProfile));

            Assert.That(
                callers,
                Is.Empty,
                $"These types still ask for the generic repository of user profiles: {string.Join(", ", callers)}. " +
                "User profiles are read through a named reader with only the whole-table read the callers use, and a repository held outside the persistence adapters lets a caller reach every member of the table. " +
                "Make each named type take the user profile reader instead, and register the adapter in the module.");
        }

        /// <summary>L12/F247: the production assembly names no dependent type of the permission repository.</summary>
        [Test]
        public void No_caller_outside_the_composition_root_and_the_persistence_adapters_asks_for_the_api_key_permission_repository()
        {
            var callers = SmallTablePortsRule.TypesDependingOnRepository(ProductionModule.Value, typeof(ApiKeyPermission));

            Assert.That(
                callers,
                Is.Empty,
                $"These types still ask for the generic repository of API key permissions: {string.Join(", ", callers)}. " +
                "API key permissions are read and written through a named store with only the members the caller uses, and a repository held outside the persistence adapters lets a caller reach every member of the table. " +
                "Make each named type take the API key permission store instead, and register the adapter in the module.");
        }

        /// <summary>L12/F248: asked about one of the two tables, the rule leaves a bystander that holds another table's repository alone.</summary>
        [TestCase(typeof(UserProfile))]
        [TestCase(typeof(ApiKeyPermission))]
        public void The_rule_asked_about_an_access_table_leaves_callers_of_other_tables_alone(Type askedTable)
        {
            var named = SmallTablePortsRule.TypesDependingOnRepository(TestModule.Value, ControlNamespace, askedTable);

            Assert.That(
                named,
                Is.Empty,
                $"The rule named callers of other tables when asked about {askedTable.Name}: {string.Join(", ", named)}. It must pair the repository with the asked table, so a bystander holding another table's repository is never reported.");
        }
    }
}
