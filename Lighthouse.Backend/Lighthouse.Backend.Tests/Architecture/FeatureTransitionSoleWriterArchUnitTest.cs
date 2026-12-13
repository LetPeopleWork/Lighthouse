using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Domain;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Mono.Cecil;

namespace Lighthouse.Backend.Tests.Architecture
{
    /// <summary>
    /// The Feature half of the Portfolio refresh runs in classes of its own, read from the compiled production
    /// assembly. The classes the split creates are named by string, so a class that does not exist yet fails these
    /// rules by assertion and is named, never by a build error. The behaviour of the refresh itself stays pinned by
    /// the existing refresh tests, which stay unmodified.
    /// </summary>
    [TestFixture]
    public class FeatureTransitionSoleWriterArchUnitTest
    {
        private const string FeatureTransitionWriter = "Lighthouse.Backend.Modules.WorkItems.Application.FeatureTransitionWriter";

        private const string FeatureSync = "Lighthouse.Backend.Modules.WorkItems.Application.FeatureSync";

        private const string UpperUnitHolding = "Lighthouse.Backend.Modules.WorkItems.Application.UpperUnitHolding";

        private const string ParentPlacementPolicy = "Lighthouse.Backend.Modules.WorkItems.Application.ParentPlacementPolicy";

        // Every type of the production assembly, whichever namespace or context it sits in.
        private const string AnyNamespace = ".*";

        // The repository adapter implements the port, the Flow metrics service only reads the transitions to
        // compute its percentiles, and the composition root registers the adapter. None of them writes a transition.
        private static readonly string[] SanctionedNonWriters =
        [
            typeof(IFeatureStateTransitionRepository).FullName!,
            typeof(FeatureStateTransitionRepository).FullName!,
            typeof(PortfolioMetricsService).FullName!,
            typeof(Program).FullName!,
        ];

        private static readonly object[] CrossContextEdgesOfTheFeatureHalf =
        [
            new object[] { typeof(IFeatureOrdering).FullName!, UpperUnitHolding },
            new object[] { typeof(ParentSourceSelector).FullName!, ParentPlacementPolicy },
        ];

        // Each class of the Feature half, the names its callers reach it by, and how many distinct callers it has at
        // least. The parent placement and the findings report serve the Team half and the Feature half alike.
        private static readonly object[] ClassesOfTheFeatureHalf =
        [
            new object[] { "Lighthouse.Backend.Modules.WorkItems.Application.PortfolioFeatureRefresh", new[] { "Lighthouse.Backend.Modules.WorkItems.Application.PortfolioFeatureRefresh", "Lighthouse.Backend.Modules.WorkItems.Application.IPortfolioFeatureRefresh" }, 1 },
            new object[] { FeatureSync, new[] { FeatureSync }, 1 },
            new object[] { "Lighthouse.Backend.Modules.WorkItems.Application.FeatureDownload", new[] { "Lighthouse.Backend.Modules.WorkItems.Application.FeatureDownload" }, 1 },
            new object[] { FeatureTransitionWriter, new[] { FeatureTransitionWriter }, 1 },
            new object[] { "Lighthouse.Backend.Modules.WorkItems.Application.FeatureBlockedEvents", new[] { "Lighthouse.Backend.Modules.WorkItems.Application.FeatureBlockedEvents" }, 1 },
            new object[] { "Lighthouse.Backend.Modules.WorkItems.Application.StoredFeatureUpdate", new[] { "Lighthouse.Backend.Modules.WorkItems.Application.StoredFeatureUpdate" }, 1 },
            new object[] { "Lighthouse.Backend.Modules.WorkItems.Application.ParentFeatureRefresh", new[] { "Lighthouse.Backend.Modules.WorkItems.Application.ParentFeatureRefresh" }, 1 },
            new object[] { "Lighthouse.Backend.Modules.WorkItems.Application.FetchShapeStore", new[] { "Lighthouse.Backend.Modules.WorkItems.Application.FetchShapeStore" }, 1 },
            new object[] { ParentPlacementPolicy, new[] { ParentPlacementPolicy }, 2 },
            new object[] { "Lighthouse.Backend.Modules.WorkItems.Application.RefreshFindingsReporter", new[] { "Lighthouse.Backend.Modules.WorkItems.Application.RefreshFindingsReporter" }, 2 },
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

        [Test]
        public void TheFeatureTransitionWriter_IsTheOnlyTypeThatWritesFeatureStateTransitions()
        {
            var writers = IlDependencies.DependentsIn(ProductionModule.Value, AnyNamespace, type => type.FullName == typeof(IFeatureStateTransitionRepository).FullName)
                .Select(dependent => dependent.TypeName)
                .Where(dependent => !SanctionedNonWriters.Contains(dependent))
                .ToList();

            Assert.That(
                writers,
                Is.EqualTo(new[] { FeatureTransitionWriter }),
                $"Expected {FeatureTransitionWriter} to be the only type, besides the repository adapter, the Flow metrics reader and " +
                "the composition root, that depends on the Feature state transition store. Why it matters: a Feature's state moves " +
                "are recorded by one diff rule, and a second writer can record a move twice, record one the rule corrects, or miss " +
                "one, so the cycle times and the time in each state of a Feature would be wrong. How to fix: let only the Feature " +
                "transition writer take the store, and have the Feature sync hand it the Features whose state moved.");
        }

        [TestCaseSource(nameof(CrossContextEdgesOfTheFeatureHalf))]
        public void EachEdgeOfTheFeatureHalfIntoAnotherContext_IsHeldByTheOneClassThatUsesIt(string otherContextType, string holder)
        {
            var dependents = IlDependencies.DependentsIn(ProductionModule.Value, AnyNamespace, type => type.FullName == otherContextType)
                .Select(dependent => dependent.TypeName)
                .Where(dependent => IsInWorkItems(dependent) && dependent != typeof(WorkItemsModule).FullName)
                .ToList();

            Assert.That(
                dependents,
                Is.EqualTo(new[] { holder }),
                $"Expected {holder} to be the only Work Items type that reaches {otherContextType}. Why it matters: each edge from Work " +
                "Items into another context is listed in the architecture rules by the one class that holds it, and the Feature " +
                "half splits so that the ordering of Features and the choice of a parent each live in one class. How to fix: move " +
                "every use of that type into the named class and take it out of every other Work Items type.");
        }

        [TestCaseSource(nameof(ClassesOfTheFeatureHalf))]
        public void EachClassOfTheFeatureHalf_IsCalledByTheRefresh(string featureHalfClass, string[] reachedThrough, int fewestCallers)
        {
            var callers = IlDependencies.DependentsIn(ProductionModule.Value, AnyNamespace, type => reachedThrough.Contains(type.FullName))
                .Select(dependent => dependent.TypeName)
                .Where(caller => !reachedThrough.Contains(caller) && caller != typeof(WorkItemsModule).FullName)
                .ToList();

            Assert.That(
                callers,
                Has.Count.GreaterThanOrEqualTo(fewestCallers),
                $"Expected {featureHalfClass} to exist and be called by at least {fewestCallers} other production class(es), found " +
                $"[{string.Join(", ", callers)}]. Why it matters: a class the module only registers is never run, so its step would " +
                "still run from the old code, or not at all; a placement or findings class used by one half only leaves a copy of " +
                "the same rule in the other half. How to fix: move the step into the class and call it from the place the step ran " +
                "before, from both halves where it is shared.");
        }

        private static bool IsInWorkItems(string typeName)
            => typeName.StartsWith(typeof(WorkItemsModule).Namespace + ".", StringComparison.Ordinal);
    }
}
