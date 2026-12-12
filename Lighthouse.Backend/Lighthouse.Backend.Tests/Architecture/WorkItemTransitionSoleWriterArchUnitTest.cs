using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Mono.Cecil;

namespace Lighthouse.Backend.Tests.Architecture
{
    /// <summary>
    /// The Team half of the refresh runs in classes of its own, read from the compiled production assembly. The
    /// classes the split creates are named by string, so a class that does not exist yet fails these rules by
    /// assertion and is named, never by a build error. What a Team refresh stores and announces stays pinned by the
    /// existing refresh tests, which stay unmodified.
    /// </summary>
    [TestFixture]
    public class WorkItemTransitionSoleWriterArchUnitTest
    {
        private const string TeamWorkItemRefresh = "Lighthouse.Backend.Modules.WorkItems.Application.TeamWorkItemRefresh";

        private const string TheTeamRefreshPort = "Lighthouse.Backend.Modules.WorkItems.Application.ITeamWorkItemRefresh";

        private const string TeamItemSync = "Lighthouse.Backend.Modules.WorkItems.Application.TeamItemSync";

        private const string TeamItemDownload = "Lighthouse.Backend.Modules.WorkItems.Application.TeamItemDownload";

        private const string WorkItemTransitionWriter = "Lighthouse.Backend.Modules.WorkItems.Application.WorkItemTransitionWriter";

        private const string WorkItemRefreshEvents = "Lighthouse.Backend.Modules.WorkItems.Application.WorkItemRefreshEvents";

        // Every type of the production assembly, whichever namespace or context it sits in.
        private const string AnyNamespace = ".*";

        // The repository adapter implements the port, the Flow metrics service only reads the transitions to
        // compute the time Work Items spend in each state, and the composition root registers the adapter. None
        // of them writes a transition.
        private static readonly string[] SanctionedNonWriters =
        [
            typeof(IWorkItemStateTransitionRepository).FullName!,
            typeof(WorkItemStateTransitionRepository).FullName!,
            typeof(TeamMetricsService).FullName!,
            typeof(Program).FullName!,
        ];

        // Each step of a Team refresh and the class that runs it. A step may serve another class as well; what
        // matters here is that the Team refresh reaches it through the step before it.
        private static readonly object[] StepsOfTheTeamHalf =
        [
            new object[] { TeamItemDownload, TeamItemSync },
            new object[] { WorkItemTransitionWriter, TeamItemSync },
            new object[] { WorkItemRefreshEvents, TeamItemSync },
        ];

        private static readonly Lazy<ModuleDefinition> ProductionModule = new(() => IlDependencies.ReadModule(typeof(WorkItem).Assembly));

        [OneTimeTearDown]
        public void DisposeModule()
        {
            if (ProductionModule.IsValueCreated)
            {
                ProductionModule.Value.Dispose();
            }
        }

        [Test]
        public void TheWorkItemTransitionWriter_IsTheOnlyTypeThatWritesWorkItemStateTransitions()
        {
            var writers = DependentsOf(typeof(IWorkItemStateTransitionRepository).FullName!)
                .Where(dependent => !SanctionedNonWriters.Contains(dependent))
                .ToList();

            Assert.That(
                writers,
                Is.EqualTo(new[] { WorkItemTransitionWriter }),
                $"Expected {WorkItemTransitionWriter} to be the only type, besides the repository adapter, the Flow metrics reader " +
                $"and the composition root, that depends on the Work Item state transition store, found [{string.Join(", ", writers)}]. " +
                "Why it matters: a Work Item's state moves and the moment it entered its current state are recorded by one diff " +
                "rule, and a second writer can record a move twice, keep one the rule corrects, or drop the move a refresh " +
                "notices between two downloads, so cycle times and the time in each state would be wrong. How to fix: let only " +
                "the Work Item transition writer take the store, and have the Team refresh hand it the Work Items it synced.");
        }

        [Test]
        public void TheTeamRefresh_IsCalledFromOutsideTheTeamHalf()
        {
            var reachedThrough = new[] { TeamWorkItemRefresh, TheTeamRefreshPort };

            var callers = CallersOf(reachedThrough)
                .Where(caller => !reachedThrough.Contains(caller))
                .ToList();

            Assert.That(
                callers,
                Is.Not.Empty,
                $"Expected {TeamWorkItemRefresh} to exist and to be called, directly or through {TheTeamRefreshPort}, by another " +
                "production class than the module that registers it. Why it matters: a Team refresh that nobody runs leaves the " +
                "Team half running from the old code, or not at all. How to fix: create the Team refresh with its port and let " +
                "the Team update call it where it called the Work Items refresh before.");
        }

        [Test]
        public void TheTeamItemSync_IsRunOnlyByTheTeamRefresh()
        {
            var callers = CallersOf(TeamItemSync)
                .Where(caller => caller != TeamItemSync)
                .ToList();

            Assert.That(
                callers,
                Is.EqualTo(new[] { TeamWorkItemRefresh }),
                $"Expected {TeamWorkItemRefresh} to be the only class that runs {TeamItemSync}, found [{string.Join(", ", callers)}]. " +
                "Why it matters: the sync of a Team's Work Items is one step of the Team refresh, which decides the fetch shape " +
                "before it and updates the remaining work after it; a class that runs the sync on its own skips both, and a " +
                "sync that does not exist means the old code still runs it. How to fix: move the sync into its own class and " +
                "let only the Team refresh call it.");
        }

        [TestCaseSource(nameof(StepsOfTheTeamHalf))]
        public void EachStepOfTheTeamHalf_IsRunByTheStepBeforeIt(string step, string runBy)
        {
            var callers = CallersOf(step)
                .Where(caller => caller != step)
                .ToList();

            Assert.That(
                callers,
                Does.Contain(runBy),
                $"Expected {step} to exist and to be run by {runBy}, found its callers [{string.Join(", ", callers)}]. Why it " +
                "matters: a step of the Team refresh that the sync does not run is either dead, with its work still done by the " +
                "old code, or run from somewhere that skips the sync's order of download, save, transitions, save and announce. " +
                "How to fix: move the step into its own class and call it from the Team Work Item sync, where it ran before.");
        }

        private static List<string> DependentsOf(params string[] targets)
            => IlDependencies.DependentsIn(ProductionModule.Value, AnyNamespace, type => targets.Contains(type.FullName))
                .Select(dependent => OutermostTypeOf(dependent.TypeName))
                .Distinct(StringComparer.Ordinal)
                .ToList();

        // The module only registers the classes; registering one is not running it.
        private static List<string> CallersOf(params string[] targets)
            => [.. DependentsOf(targets).Where(dependent => dependent != typeof(WorkItemsModule).FullName)];

        // A record nested in a class is part of that class, so its references count as the class's own.
        private static string OutermostTypeOf(string typeName)
        {
            var firstNestedLevel = typeName.IndexOf('+', StringComparison.Ordinal);

            return firstNestedLevel < 0 ? typeName : typeName[..firstNestedLevel];
        }
    }
}
