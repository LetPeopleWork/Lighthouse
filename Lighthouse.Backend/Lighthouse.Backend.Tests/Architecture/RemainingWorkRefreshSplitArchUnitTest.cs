using System.Reflection;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using Mono.Cecil;

namespace Lighthouse.Backend.Tests.Architecture
{
    /// <summary>
    /// The remaining-work pass and the default-size guess run in classes of their own, read from the compiled
    /// production assembly and the Work Items registrations. The classes the split creates are named by string,
    /// so a class that does not exist yet fails these rules by assertion and is named, never by a build error.
    /// The behaviour of the refresh itself stays pinned by the existing refresh tests, which stay unmodified.
    /// </summary>
    [TestFixture]
    public class RemainingWorkRefreshSplitArchUnitTest
    {
        private const string Application = "Lighthouse.Backend.Modules.WorkItems.Application.";

        private const string RemainingWorkRefresh = Application + "RemainingWorkRefresh";

        private const string DefaultFeatureSize = Application + "DefaultFeatureSize";

        private const string PortfoliosFedByTeam = Application + "PortfoliosFedByTeam";

        private const string WorkItemsNamespaces = @"^Lighthouse\.Backend\.Modules\.WorkItems(\.|$)";

        private static readonly string[] FlowMetricsEdges =
        [
            "Lighthouse.Backend.Modules.FlowMetrics.Contracts.IPortfolioMetricsService",
            "Lighthouse.Backend.Modules.FlowMetrics.Domain.PercentileCalculator",
        ];

        private static readonly Lazy<ModuleDefinition> ProductionModule = new(() => IlDependencies.ReadModule(typeof(Feature).Assembly));

        [OneTimeTearDown]
        public void DisposeModule()
        {
            if (ProductionModule.IsValueCreated)
            {
                ProductionModule.Value.Dispose();
            }
        }

        [TestCaseSource(nameof(FlowMetricsEdges))]
        public void TheDefaultFeatureSizeAlone_HoldsEachFlowMetricsEdgeOfWorkItems(string flowMetricsType)
        {
            var dependents = IlDependencies.DependentsIn(ProductionModule.Value, WorkItemsNamespaces, type => type.FullName == flowMetricsType);

            Assert.That(
                dependents.Select(dependent => dependent.TypeName).ToList(),
                Is.EqualTo(new[] { DefaultFeatureSize }),
                $"Expected {DefaultFeatureSize} to be the only Work Items type that reaches {flowMetricsType}. Why it matters: the one " +
                "edge from Work Items into Flow metrics is listed in the architecture rules by the type that holds it, and the " +
                "remaining-work pass splits so that the default-size guess is the only part that reads Flow metrics. How to fix: " +
                "move the Flow metrics call into the default-size class and take it out of every other Work Items type.");
        }

        [TestCase(RemainingWorkRefresh)]
        [TestCase(PortfoliosFedByTeam)]
        public void TheRefresh_CallsTheClassThatTookOverItsWorkFromTheClassThatOwnsTheRefreshEntry(string successor)
        {
            var callers = IlDependencies.DependentsIn(ProductionModule.Value, WorkItemsNamespaces, type => type.FullName == successor)
                .Select(dependent => dependent.TypeName)
                .Where(caller => caller != successor && caller != typeof(WorkItemsModule).FullName)
                .ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    callers,
                    Is.Not.Empty,
                    $"Expected some Work Items class to call {successor}. Why it matters: the module only registers it, and a class that exists but is never called leaves " +
                    "its step out of every refresh, and the remaining work or the fed Portfolios would not be refreshed. How to fix: " +
                    "have the class that owns the refresh entry call it, in the place the step ran before.");
                Assert.That(
                    callers,
                    Is.SubsetOf(RefreshEntryOwners),
                    $"Expected only the refresh entry classes to call {successor}. Why it matters: the step belongs to the refresh " +
                    "entry that runs it, and a call from elsewhere runs it outside a refresh. How to fix: call it from the refresh " +
                    "service or the Team or Portfolio refresh class only.");
            }
        }

        [Test]
        public void TheDefaultSizeCaches_LiveInTheDefaultFeatureSizeAndInNoOtherApplicationClass()
        {
            var holders = ApplicationTypes()
                .Select(type => (Name: IlDependencies.DeclaringTypeOf(type.FullName!), Caches: CachesHeldBy(type)))
                .Where(holder => holder.Caches.Count > 0)
                .ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    holders.Select(holder => holder.Name).Where(name => name != DefaultFeatureSize).ToList(),
                    Is.Empty,
                    "Expected no Work Items Application class other than the default-size class to hold a default-size cache. Why it " +
                    "matters: the caches are the only state the remaining-work pass shares, so they must sit in the class that is built " +
                    "once per refresh scope. How to fix: move both dictionaries into the default-size class.");
                Assert.That(
                    holders.Where(holder => holder.Name == DefaultFeatureSize).SelectMany(holder => holder.Caches).ToList(),
                    Is.EquivalentTo(CacheValueKinds),
                    $"Expected {DefaultFeatureSize} to exist and hold the percentile cache and the guess cache. Why it matters: a " +
                    "refresh that loses either cache asks the store or the percentile again for every Feature. How to fix: create " +
                    "the class and move both dictionaries into it.");
            }
        }

        [TestCase(RemainingWorkRefresh)]
        [TestCase(DefaultFeatureSize)]
        [TestCase(PortfoliosFedByTeam)]
        public void EachClassOfTheRemainingWorkPass_IsRegisteredOncePerScope(string implementation)
        {
            var registrations = new ServiceCollection()
                .AddWorkItems()
                .Where(descriptor => descriptor.ServiceType.FullName == implementation)
                .ToList();

            Assert.That(
                registrations.Select(registration => registration.Lifetime).ToList(),
                Is.EqualTo(new[] { ServiceLifetime.Scoped }),
                $"Expected exactly one scoped registration of {implementation}. Why it matters: a singleton keeps the default-size " +
                "caches across refreshes and shows a stale guess, and a transient hands each caller its own caches, so the guess is " +
                "asked again; a missing registration fails the first refresh. How to fix: register the class AddScoped, once, with " +
                "the other Work Items refresh classes.");
        }

        private static readonly string[] RefreshEntryOwners =
        [
            Application + "WorkItemService",
            Application + "PortfolioFeatureRefresh",
            Application + "TeamWorkItemRefresh",
            PortfoliosFedByTeam,
        ];

        // The default-size caches are dictionaries keyed by unit id, one holding the percentile and one the guess.
        private static readonly Type[] CacheValueKinds = [typeof(int), typeof(DefaultSizeGuessValues)];

        private static readonly Type[] DictionaryKinds =
        [
            typeof(Dictionary<,>),
            typeof(IDictionary<,>),
            typeof(IReadOnlyDictionary<,>),
            typeof(ConcurrentDictionary<,>),
        ];

        private static IEnumerable<Type> ApplicationTypes()
            => typeof(Feature).Assembly.GetTypes().Where(type => type.Namespace == Application.TrimEnd('.'));

        private static List<Type> CachesHeldBy(Type holder)
            => [.. holder
                .GetFields(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                .Select(field => field.FieldType)
                .Where(kind => kind.IsGenericType && DictionaryKinds.Contains(kind.GetGenericTypeDefinition()) && kind.GetGenericArguments()[0] == typeof(int))
                .Select(kind => kind.GetGenericArguments()[1])
                .Where(value => CacheValueKinds.Contains(value))];
    }
}
