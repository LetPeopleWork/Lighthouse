using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using System.Reflection;
using System.Security.Claims;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Lighthouse.Backend.API;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics.Domain;
using Lighthouse.Backend.Modules.Reports.Application.Metrics;
using Lighthouse.Backend.Modules.Reports.Application;
using Lighthouse.Backend.Modules.Reports.Domain;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using ArchUnitNET.Domain.Dependencies;
using ArchUnitNET.NUnit;
using Lighthouse.Backend.Modules.Reports.Adapters.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Mono.Cecil;
using Mono.Cecil.Cil;
using ArchitectureModel = ArchUnitNET.Domain.Architecture;
using static ArchUnitNET.Fluent.ArchRuleDefinition;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Tests.Architecture
{
    [TestFixture]
    public class ReportsModuleArchUnitTest
    {
        private const string ApiLayerPattern = @"^Lighthouse\.Backend\.API($|\..*)";

        private const string CompositionRootPattern = @"^Lighthouse\.Backend\.Program($|\+.*)";

        // Reports starts itself up, so its own start-up module registers the repository beside the composition root.
        private const string TheReportsStartUp = @"^Lighthouse\.Backend\.Modules\.Reports\.ReportsModule$";

        // The Reports records that still sit in the Models, named by full name. The module's own namespaces are
        // covered by the module pattern, and a namespace match here would also see types that have left.
        private static readonly string ReportModelsPattern = StayingReportModelsPattern();

        private const string RepositoryPortPattern = @"^Lighthouse\.Backend\.Services\.Interfaces\.Repositories\.IRepository`1$";

        private const string OwnersBaselineMember = "ProcessBehaviourChartBaseline";

        private static readonly string[] WritingMemberPrefixes = ["Add", "Insert", "Create", "Update", "Upsert", "Remove", "Delete", "Save"];

        private static readonly string[] ForbiddenReadMemberNames = ["then", "now"];

        private static readonly string[] AddAndRemoveMembers = [nameof(IReportWriter.Add), nameof(IReportWriter.Remove)];

        private static readonly TimeSpan PatternTimeout = TimeSpan.FromSeconds(1);

        private static readonly Type[] WriteVerbs = [typeof(HttpPostAttribute), typeof(HttpPutAttribute), typeof(HttpPatchAttribute), typeof(HttpDeleteAttribute)];

        private static readonly Dictionary<RbacGuardRequirement, RbacGuardRequirement> WriteGuardOfOwner = new()
        {
            [RbacGuardRequirement.TeamRead] = RbacGuardRequirement.TeamWrite,
            [RbacGuardRequirement.PortfolioRead] = RbacGuardRequirement.PortfolioWrite,
        };

        private static readonly string[] TheReportsControllers = [nameof(TeamReportsController), nameof(PortfolioReportsController), nameof(UnitReportsController)];

        private static readonly ArchitectureModel Architecture = LighthouseArchitecture.Production;

        [Test]
        public void Nothing_but_the_API_and_the_composition_root_depends_on_the_Reports_module()
        {
            // The module's own records sit outside its namespaces but belong to it.
            Types().That().DoNotResideInNamespaceMatching(ModuleBoundariesArchUnitTest.ReportsPattern)
                .And().DoNotHaveFullNameMatching(ReportModelsPattern)
                .And().DoNotResideInNamespaceMatching(ApiLayerPattern)
                .And().DoNotHaveFullNameMatching(CompositionRootPattern)
                .Should().NotDependOnAny(Types().That().ResideInNamespaceMatching(ModuleBoundariesArchUnitTest.ReportsPattern))
                .Because("reports sit on top of Teams, Portfolios and their metrics; anything below reaching up into them would tie the metrics to a report screen.")
                .Check(Architecture);
        }

        // A report freezes what the Metrics tab showed; it never takes over the chart's own baseline or its
        // limits, so changing the chart's baseline cannot change a report and the other way round. A report
        // computes no limits of its own either, so nothing in it can count points beyond them.
        [Test]
        public void The_Reports_module_does_not_use_the_process_behaviour_chart_or_its_baseline()
        {
            Types().That().ResideInNamespaceMatching(ModuleBoundariesArchUnitTest.ReportsPattern)
                .Or().HaveFullNameMatching(ReportModelsPattern)
                .Should().NotDependOnAny(typeof(ProcessBehaviourChart), typeof(XmRResult), typeof(XmRCalculator), typeof(BaselineValidationService))
                .Because("a report keeps its own windows and its own rules; the chart's baseline answers a different question.")
                .Check(Architecture);
        }

        // Property reads compile to calls, so the owner's baseline dates show up as call dependencies.
        [Test]
        public void The_Reports_module_does_not_read_the_owners_chart_baseline()
        {
            var reads = ReportsModuleTypes()
                .SelectMany(type => type.Dependencies.OfType<MethodCallDependency>())
                .Where(call => call.TargetMember.Name.Contains(OwnersBaselineMember, StringComparison.Ordinal))
                .Select(call => $"{call.Origin.FullName} calls {call.TargetMember.DeclaringType.FullName}.{call.TargetMember.Name}")
                .Distinct()
                .ToList();

            Assert.That(reads, Is.Empty, "a report's Then window is its own; the chart's baseline dates must not leak into it");
        }

        [Test]
        public void Every_report_metric_reads_through_the_series_port()
        {
            Classes().That().ImplementInterface(typeof(IReportMetric))
                .Should().DependOnAny(typeof(IReportMetricSeries))
                .AndShould().NotDependOnAny(typeof(IUnitMetrics), typeof(IUnitThroughput), typeof(ILeafUnitItems), typeof(IUpperUnitItems), typeof(IUnitSizeMetrics), typeof(IWorkOnFeatures), typeof(ISleRisk), typeof(ILeafUnitCreatedItems), typeof(ILeafUnitThroughputMetrics))
                .Because("a metric that reads the metrics directly could not be tested with a faked series, and would bypass the one place the levels differ.")
                .Check(Architecture);
        }

        [Test]
        public void Only_the_series_adapters_reach_the_metrics_services()
        {
            var adapters = Implementations(typeof(IReportMetricSeries));
            var others = Types().That().ResideInNamespaceMatching(ModuleBoundariesArchUnitTest.ReportsPattern);
            foreach (var adapter in adapters)
            {
                others = others.And().DoNotHaveFullNameMatching(NameAndNestedTypesOf(adapter));
            }

            using (Assert.EnterMultipleScope())
            {
                Assert.That(adapters, Is.Not.Empty, "the rule exempts the series adapters; without one it guards nothing");
                others.Should().NotDependOnAny(typeof(IUnitMetrics), typeof(IUnitThroughput), typeof(ILeafUnitItems), typeof(IUpperUnitItems), typeof(IUnitSizeMetrics), typeof(IWorkOnFeatures), typeof(ISleRisk), typeof(ILeafUnitCreatedItems), typeof(ILeafUnitThroughputMetrics))
                    .Because("the series adapters are the one seam between reports and the metrics.")
                    .Check(Architecture);
            }
        }

        [Test]
        public void Reading_reports_goes_through_the_read_port()
        {
            Types().That().HaveFullName(typeof(ReportQueries).FullName!)
                .Should().DependOnAny(typeof(IReportReader))
                .Because("reports are read through the read-only port and nothing else.")
                .Check(Architecture);
        }

        [Test]
        public void Reading_reports_and_the_templates_they_read_through_can_never_write()
        {
            var subjects = Types().That().HaveFullNameMatching(NameAndNestedTypesOf(typeof(ReportQueries)));
            foreach (var template in Implementations(typeof(IReportTemplate)))
            {
                subjects = subjects.Or().HaveFullNameMatching(NameAndNestedTypesOf(template));
            }

            subjects.Should().NotDependOnAny(typeof(IReportWriter), typeof(LighthouseAppContext))
                .AndShould().NotDependOnAny(Types().That().HaveFullNameMatching(RepositoryPortPattern))
                .Because("opening a report is a read; a writer, a repository or the database context on the read side would let it change what it shows.")
                .Check(Architecture);
        }

        [Test]
        public void A_template_does_not_read_stored_reports()
        {
            var templates = Implementations(typeof(IReportTemplate));
            var subjects = Types().That().HaveFullNameMatching(NameAndNestedTypesOf(templates[0]));
            foreach (var template in templates.Skip(1))
            {
                subjects = subjects.Or().HaveFullNameMatching(NameAndNestedTypesOf(template));
            }

            subjects.Should().NotDependOnAny(typeof(IReportReader))
                .Because("a template is handed the report it reads; fetching reports is the query side's job.")
                .Check(Architecture);
        }

        [TestCase(typeof(IReportReader))]
        [TestCase(typeof(IReportOwnerLookup))]
        public void A_read_port_offers_no_way_to_write(Type port)
        {
            var writing = port.GetMembers()
                .Select(member => member.Name)
                .Where(name => WritingMemberPrefixes.Any(prefix => name.StartsWith(prefix, StringComparison.Ordinal)))
                .ToList();

            Assert.That(writing, Is.Empty, $"{port.Name} is read-only; a member that adds, updates, removes or saves would let the read side write");
        }

        // "then" is a reserved name in JavaScript: an object carrying it is treated as a promise and never arrives.
        [Test]
        public void No_part_of_a_report_read_is_named_then_or_now()
        {
            var offending = ReadShapes()
                .SelectMany(shape => shape.GetProperties().Select(property => (shape, property)))
                .Where(pair => SerialisedNamesOf(pair.property).Any(name => ForbiddenReadMemberNames.Contains(name, StringComparer.OrdinalIgnoreCase)))
                .Select(pair => $"{pair.shape.Name}.{pair.property.Name}")
                .ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ReadShapes().Select(shape => shape.Name), Does.Contain(nameof(ReportRead)),
                    "the rule finds the read shapes from the query port; without the report read it guards nothing");
                Assert.That(offending, Is.Empty);
            }
        }

        [Test]
        public void Only_the_composition_root_names_the_report_repository()
        {
            Types().That().DoNotHaveFullNameMatching(CompositionRootPattern)
                .And().DoNotHaveFullNameMatching(TheReportsStartUp)
                .And().DoNotHaveFullNameMatching(NameAndNestedTypesOf(typeof(ReportRepository)))
                .Should().NotDependOnAny(typeof(ReportRepository))
                .Because("callers must reach reports through the read or the write port, never past them to the repository's write members.")
                .Check(Architecture);
        }

        [TestCase(typeof(ReportWindowPolicy))]
        [TestCase(typeof(DailySeriesSummary))]
        [TestCase(typeof(ReportCapPolicy))]
        public void A_report_policy_is_handed_every_input(Type policy)
        {
            Types().That().HaveFullNameMatching(NameAndNestedTypesOf(policy))
                .Should().NotDependOnAny(typeof(ILighthouseClock), typeof(ILicenseService), typeof(IReportOwnerLookup),
                    typeof(IReportReader), typeof(IReportWriter), typeof(IReportMetricSeries))
                .AndShould().NotDependOnAny(Types().That().HaveFullNameMatching(RepositoryPortPattern))
                .Because("a policy that fetches its own clock, licence or data can no longer be tested by handing it values.")
                .Check(Architecture);
        }

        // Reading a report needs only the right to read its owner, which the controller grants as a whole; every
        // action that changes a report has to raise that to the owner's write right itself, or a reader could
        // change it.
        [Test]
        public void Every_write_to_a_report_needs_the_right_to_change_its_owner()
        {
            var controllers = typeof(Program).Assembly.GetTypes()
                .Where(type => type.IsSubclassOf(typeof(ReportsControllerBase)) && !type.IsAbstract)
                .ToList();
            var unguarded = controllers
                .SelectMany(controller => controller.GetMethods()
                    .Where(action => WriteVerbs.Any(verb => action.IsDefined(verb, inherit: true)))
                    .Where(action => !IsGuardedForWriting(controller, action))
                    .Select(action => $"{controller.Name}.{action.Name}"))
                .ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(controllers.Select(controller => controller.Name), Is.EquivalentTo(TheReportsControllers),
                    "the rule finds the reports controllers by their base; without them it guards nothing");
                Assert.That(unguarded, Is.Empty);
            }
        }

        [Test]
        public void The_list_across_every_owner_is_not_one_of_the_owner_controllers_and_reaches_no_data_store()
        {
            Assert.That(typeof(ReportsController).BaseType, Is.EqualTo(typeof(ControllerBase)),
                "the owner controllers share a base whose writes are pinned to the owner's write right; the list across owners writes nothing and has no single owner");

            Types().That().HaveFullNameMatching(NameAndNestedTypesOf(typeof(ReportsController)))
                .Should().NotDependOnAny(typeof(LighthouseAppContext), typeof(ReportRepository), typeof(IReportReader), typeof(IReportWriter))
                .AndShould().NotDependOnAny(Types().That().HaveFullNameMatching(RepositoryPortPattern))
                .Because("the list across owners reads through the query port and the owner lookup; a repository in the controller would be a second way to read reports.")
                .Check(Architecture);
        }

        [Test]
        public void The_Reports_module_never_sees_who_is_asking()
        {
            Types().That().ResideInNamespaceMatching(ModuleBoundariesArchUnitTest.ReportsPattern)
                .Or().HaveFullNameMatching(ReportModelsPattern)
                .Should().NotDependOnAny(typeof(ClaimsPrincipal), typeof(HttpContext), typeof(IRbacAdministrationService))
                .Because("who may read which owner is decided once, in the API layer, and handed in as the owners to read; the module only ever receives those owners.")
                .Check(Architecture);
        }

        // Read from the compiled IL so that calls made inside async methods and lambdas are caught too, which
        // the type-level rules miss in a Release build. Member level, because a run may still use the writer to
        // drop what a failed save left behind.
        [Test]
        public void Only_the_single_report_commands_add_or_remove_a_report()
        {
            using var module = IlDependencies.ReadModule(typeof(Program).Assembly);

            var callers = module.Types
                .SelectMany(TypeAndItsNestedTypes)
                .Where(type => type.Methods.Any(method => method.HasBody && method.Body.Instructions.Any(CallsAddOrRemoveOnTheWriter)))
                .Select(type => IlDependencies.DeclaringTypeOf(type.FullName.Replace('/', '+')))
                .Distinct(StringComparer.Ordinal)
                .ToList();

            Assert.That(callers, Is.EqualTo(new[] { typeof(ReportCommands).FullName }),
                "a report is added or removed only through the single create and delete, so a bulk run cannot write around their checks");
        }

        [Test]
        public void Only_the_report_window_builds_a_Now_window_and_the_template_asks_it_when_reading()
        {
            using var module = IlDependencies.ReadModule(typeof(Program).Assembly);
            var policyMembers = typeof(ReportWindowPolicy).GetMembers(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                .Select(member => member.Name)
                .Where(name => name is "NowRefusal" or "NowWindow")
                .ToList();
            var callersOfNowEndingOn = module.Types
                .SelectMany(TypeAndItsNestedTypes)
                .Where(type => type.Methods.Any(method => method.HasBody && method.Body.Instructions.Any(instruction =>
                    instruction.Operand is MethodReference call && call.DeclaringType.FullName == typeof(ReportWindow).FullName && call.Name == "NowEndingOn")))
                .Select(type => IlDependencies.DeclaringTypeOf(type.FullName.Replace('/', '+')))
                .Distinct(StringComparer.Ordinal)
                .ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(typeof(ReportWindow).GetMethod("NowEndingOn"), Is.Not.Null,
                    "WHAT: the window value has no way to build its Now. WHY: equal length is a property of construction. HOW: add NowEndingOn(today) to the window.");
                Assert.That(policyMembers, Is.Empty,
                    "WHAT: the policy still computes a Now window. WHY: only the window value does. HOW: remove NowRefusal and NowWindow once Edit and Read stop calling them.");
                Assert.That(callersOfNowEndingOn, Is.EqualTo(new[] { typeof(ThenAndNowTemplate).FullName }),
                    "WHAT: the template does not read Now through the window. WHY: Now is derived from Then's window on every read. HOW: call NowEndingOn in Read.");
            }
        }

        [Test]
        public void The_owner_write_access_is_built_in_the_API()
        {
            var adapters = Implementations(typeof(IReportOwnerWriteAccess));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(adapters, Is.Not.Empty, "the rule checks where the adapter lives; without one it guards nothing");
                Assert.That(adapters.Where(adapter => !Regex.IsMatch(adapter.Namespace ?? string.Empty, ApiLayerPattern, RegexOptions.None, PatternTimeout)), Is.Empty,
                    "who is asking is known only in the API; an adapter inside the Reports module would need the caller handed to the module");
            }
        }

        private static bool CallsAddOrRemoveOnTheWriter(Instruction instruction)
            => instruction.Operand is MethodReference call
                && call.DeclaringType.FullName == typeof(IReportWriter).FullName
                && AddAndRemoveMembers.Contains(call.Name, StringComparer.Ordinal);

        private static IEnumerable<TypeDefinition> TypeAndItsNestedTypes(TypeDefinition type)
            => [type, .. type.NestedTypes.SelectMany(TypeAndItsNestedTypes)];

        private static bool IsGuardedForWriting(Type controller, MethodInfo action)
        {
            var ownerGuard = controller.GetCustomAttribute<RbacGuardAttribute>();
            var actionGuard = action.GetCustomAttribute<RbacGuardAttribute>();
            return ownerGuard is not null
                && actionGuard is not null
                && WriteGuardOfOwner.TryGetValue(ownerGuard.Requirement, out var writeGuard)
                && actionGuard.Requirement == writeGuard
                && actionGuard.ScopeIdRouteKey == ownerGuard.ScopeIdRouteKey;
        }

        private static List<ArchUnitNET.Domain.IType> ReportsModuleTypes()
            => [.. Types().That().ResideInNamespaceMatching(ModuleBoundariesArchUnitTest.ReportsPattern)
                .Or().HaveFullNameMatching(ReportModelsPattern)
                .GetObjects(Architecture)];

        private static string StayingReportModelsPattern()
            => "^(" + string.Join("|", typeof(Lighthouse.Backend.Models.Reports.Report).Assembly.GetTypes()
                .Where(type => !type.IsNested && IsInOrBelow(type.Namespace, typeof(Lighthouse.Backend.Models.Reports.Report).Namespace!))
                .Select(type => Regex.Escape(type.FullName!))
                .Order(StringComparer.Ordinal)) + ")($|\\+.*)";

        private static bool IsInOrBelow(string? candidate, string root)
            => candidate == root || (candidate?.StartsWith(root + ".", StringComparison.Ordinal) ?? false);

        private static string NameAndNestedTypesOf(Type type) => $"^{Regex.Escape(type.FullName!)}($|\\+.*)";

        private static List<Type> Implementations(Type port)
            => [.. typeof(Program).Assembly.GetTypes().Where(type => port.IsAssignableFrom(type) && type is { IsInterface: false, IsAbstract: false })];

        private static HashSet<Type> ReadShapes()
        {
            var shapes = new HashSet<Type>();
            var pending = new Queue<Type>(typeof(IReportQueries).GetMethods().Select(method => method.ReturnType));
            while (pending.TryDequeue(out var type))
            {
                foreach (var argument in type.GetGenericArguments())
                {
                    pending.Enqueue(argument);
                }

                var definition = type.IsGenericType ? type.GetGenericTypeDefinition() : type;
                if (definition.Namespace?.StartsWith("Lighthouse.Backend", StringComparison.Ordinal) != true || definition.IsEnum || !shapes.Add(definition))
                {
                    continue;
                }

                foreach (var property in definition.GetProperties())
                {
                    pending.Enqueue(property.PropertyType);
                }
            }

            return shapes;
        }

        private static IEnumerable<string> SerialisedNamesOf(PropertyInfo property)
        {
            yield return property.Name;

            var renamed = property.GetCustomAttribute<JsonPropertyNameAttribute>();
            if (renamed is not null)
            {
                yield return renamed.Name;
            }
        }
    }
}
