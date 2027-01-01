using System.Collections;
using Lighthouse.Backend.Cache;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Models.WorkItemRules;
using Lighthouse.Backend.Modules.FlowMetrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Domain;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.OptionalFeatures;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Modules.WorkItems.Application.Dependencies;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Domain.Dependencies;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Services.Implementation;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Lighthouse.Backend.Tests.Architecture
{
    /// <summary>
    /// The finished items of a unit are a value of their own, which Flow metrics gives and nobody can change. Which
    /// days and which of those items a forecast draws from is Forecasting's decision; Flow metrics only asks for it.
    /// Read from the compiled production assembly, with the types named by their full name.
    ///
    /// What the value promises when items are kept or days left out is tried on windows drawn from a fixed list of
    /// seeds. The last tests are about the numbers, which stay what they were: the ones no other test writes out.
    /// </summary>
    [TestFixture]
    public class ThroughputIsAValueOfItsOwnArchUnitTest
    {
        private const string AnyNamespace = ".*";

        private static string FlowMetricsContracts => $"{ContextContractsMembership.TheModulesRoot}.FlowMetrics.Contracts";

        private static string ForecastingContracts => $"{ContextContractsMembership.TheModulesRoot}.Forecasting.Contracts";

        private static string ForecastingApplication => $"{ContextContractsMembership.TheModulesRoot}.Forecasting.Application";

        private static string Throughput => $"{FlowMetricsContracts}.Throughput";

        private static string FilteredThroughput => $"{FlowMetricsContracts}.FilteredThroughput";

        private const string ForecastSample = "Lighthouse.Backend.Modules.Forecasting.Domain.ForecastSample";

        private const string ForecastThroughputStatus = "ForecastThroughputStatus";

        private const int RunsPerForecast = 20;

        private static readonly DateTimeOffset Now = new(2026, 10, 18, 9, 30, 0, TimeSpan.Zero);

        private static readonly DateTime Today = new(2026, 10, 18, 0, 0, 0, DateTimeKind.Utc);

        private static readonly int[] AnUnevenFortnight = [3, 0, 1, 2, 0, 4, 1, 0, 2, 5, 0, 1, 3, 0];

        private static readonly int[] TheFourPercentiles = [50, 70, 85, 95];

        private static readonly int[] NoForecast = [-1, -1, -1, -1];

        private static readonly WorkItem[] WorkItems = [.. Enumerable.Range(0, 500).Select(number => new WorkItem { Id = number, ReferenceId = $"ITEM-{number}" })];

        private static readonly Lazy<ModuleDefinition> ProductionModule = new(() => IlDependencies.ReadModule(typeof(Feature).Assembly));

        private static readonly string[] TypesThatCanBeChangedByWhoeverHoldsThem =
        [
            typeof(List<>).FullName!, typeof(IList<>).FullName!, typeof(ICollection<>).FullName!,
            typeof(Dictionary<,>).FullName!, typeof(IDictionary<,>).FullName!,
            typeof(HashSet<>).FullName!, typeof(ISet<>).FullName!, typeof(RunChartData).FullName!,
        ];

        private static readonly string[] WaysToWorkOutATeamsWindowOrRules =
        [
            $"{typeof(Team).FullName}.{nameof(Team.GetThroughputSettings)}",
            $"{typeof(Team).FullName}.get_{nameof(Team.UseFixedDatesForThroughput)}",
            $"{typeof(Team).FullName}.get_{nameof(Team.ThroughputHistory)}",
            $"{typeof(Team).FullName}.get_{nameof(Team.ThroughputHistoryStartDate)}",
            $"{typeof(Team).FullName}.get_{nameof(Team.ThroughputHistoryEndDate)}",
            $"{typeof(Team).FullName}.get_{nameof(Team.ForecastFilterRuleSetJson)}",
            $"{typeof(ThroughputSettings).FullName}.{nameof(ThroughputSettings.For)}",
            $"{typeof(ThroughputSettings).FullName}..ctor",
        ];

        private static readonly string[] WhatDecidesAForecastsDataReadsTheSample = [typeof(ForecastRunPlan).FullName!, typeof(ForecastDataSufficiencyPolicy).FullName!];

        private static readonly string[] OnlyTheHowManySimulationForCreatedItems = [$"{ForecastingApplication}.HowManySimulation"];

        private static readonly string[] ForecastQuestionsFlowMetricsMustNotAnswer = ["GetCurrentThroughputForTeamForecast", "GetForecastThroughputStatus"];

        private static readonly string[] QuestionsFlowMetricsAsksForecasting = ["IHowManyForecaster", "IThroughputFilter", "ITeamForecastWindow"];

        private static readonly string[] WhereAThroughputTravels =
        [
            "IUnitThroughput.Of answers Throughput",
            "IUnitThroughput.WithoutBlackoutDays answers Throughput",
            "IHowManyForecaster.HowMany takes Throughput",
            "IHowManySimulation.HowMany takes Throughput",
        ];

        [Test]
        public void Throughput_CannotBeChangedOnceItIsMade()
        {
            var ways = WaysToChange(TheType(Throughput));

            Assert.That(
                ways,
                Is.Empty,
                $"{Throughput} can be changed by: {string.Join(", ", ways)}. Many callers share one cached throughput, so one that changes " +
                "it changes every forecast and chart after it. Set everything in the constructor and give out only read-only collections.");
        }

        [Test]
        public void TheFinishedItemsOfAUnit_AreAnsweredAndForecastAsAThroughput()
        {
            var found = AnswersOf(typeof(IUnitThroughput), nameof(IUnitThroughput.Of), nameof(IUnitThroughput.WithoutBlackoutDays))
                .Concat(FirstParameterOf(typeof(IHowManyForecaster), nameof(IHowManyForecaster.HowMany)))
                .Concat(FirstParameterOf(typeof(IHowManySimulation), nameof(IHowManySimulation.HowMany)))
                .Distinct(StringComparer.Ordinal);

            Assert.That(
                found,
                Is.EquivalentTo(WhereAThroughputTravels),
                "Finished items must travel as a Throughput. A run chart also holds arrivals and work in progress, so nothing stops one of " +
                "those being forecast from. Change the method that answers or takes a run chart to the Throughput of Flow metrics' Contracts.");
        }

        [Test]
        public void AForecast_DrawsFromAForecastSampleAndNeverFromARunChart()
        {
            TheType(ForecastSample);

            var drawing = NamesOfTypesNaming(ForecastSample, ModuleBoundariesArchUnitTest.ForecastingPattern);
            var readingARunChart = NamesOfTypesNaming(typeof(RunChartData).FullName!, ModuleBoundariesArchUnitTest.ForecastingPattern);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    drawing,
                    Is.SupersetOf(WhatDecidesAForecastsDataReadsTheSample),
                    "The plan of a forecast's runs and the rule for enough data must both read the ForecastSample, or the two can judge " +
                    "different data.");
                Assert.That(
                    readingARunChart.Except(OnlyTheHowManySimulationForCreatedItems),
                    Is.Empty,
                    "A run chart can be changed by anyone who holds it and is not only throughput. Make a ForecastSample from the Throughput; " +
                    "only the how-many simulation may name a run chart, for the created items it predicts from.");
            }
        }

        [Test]
        public void AForecastSample_IsNamedOnlyInForecasting()
        {
            TheType(ForecastSample);

            var outsiders = NamesOfTypesNaming(ForecastSample, AnyNamespace)
                .Except(NamesOfTypesNaming(ForecastSample, ModuleBoundariesArchUnitTest.ForecastingPattern));

            Assert.That(
                outsiders,
                Is.Empty,
                "A ForecastSample is what Forecasting simulates with. A caller that names one decides what a forecast draws from. Hand " +
                "Forecasting the Throughput instead.");
        }

        [Test]
        public void TheStatusOfAForecastsThroughput_IsForecastingsOwnAnswer()
        {
            TheType($"{ForecastingContracts}.{ForecastThroughputStatus}");
            var port = TheType($"{ForecastingContracts}.IForecastThroughput");

            var portsOfFlowMetrics = ProductionModule.Value.Types
                .Where(type => type.IsInterface && type.Namespace.StartsWith($"{ContextContractsMembership.TheModulesRoot}.FlowMetrics.", StringComparison.Ordinal))
                .ToList();
            var stillAskedOfFlowMetrics = portsOfFlowMetrics
                .SelectMany(type => type.Methods)
                .Select(method => method.Name)
                .Intersect(ForecastQuestionsFlowMetricsMustNotAnswer);
            var statusesElsewhere = ProductionModule.Value.Types
                .Where(type => type.Name == ForecastThroughputStatus && type.Namespace != ForecastingContracts)
                .Select(type => type.FullName);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    port.Methods.Select(method => method.ReturnType.FullName),
                    Has.Some.Contains($"{ForecastingContracts}.{ForecastThroughputStatus}"),
                    "IForecastThroughput must answer the status, so that a forecast, the Reality Check and Refinement all ask one place.");
                Assert.That(
                    portsOfFlowMetrics.Select(type => type.FullName),
                    Does.Contain(typeof(IUnitThroughput).FullName),
                    "The rule reads the ports of Flow metrics; finding none of them, it would pass while it guards nothing.");
                Assert.That(
                    stillAskedOfFlowMetrics,
                    Is.Empty,
                    "Flow metrics still answers what a forecast draws from. Move the question to IForecastThroughput.");
                Assert.That(
                    statusesElsewhere,
                    Is.Empty,
                    "A second status type outside Forecasting lets two places answer differently. Keep the one in Forecasting's Contracts.");
            }
        }

        [Test]
        public void FlowMetrics_NeverWorksOutATeamsForecastWindowOrRulesItself()
        {
            var offenders = CallsFrom(ModuleRules.FlowMetricsModule)
                .Where(call => WaysToWorkOutATeamsWindowOrRules.Contains(NameOf(call.Called)) || NamesARuleSet(call.Called))
                .Select(call => $"{call.Caller} -> {NameOf(call.Called)}")
                .Distinct(StringComparer.Ordinal)
                .Order(StringComparer.Ordinal);

            Assert.That(
                offenders,
                Is.Empty,
                "Which days and which rules a forecast uses belongs to the capacity Forecasting stores. Worked out again in Flow metrics, it " +
                "can differ from what the forecast used. Ask ITeamForecastWindow for the days and IThroughputFilter for the filtered throughput.");
        }

        [Test]
        public void EachQuestionFlowMetricsAsksForecasting_IsAPortOfItsOwnThatForecastingAnswers()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    QuestionsFlowMetricsAsksForecasting.Where(question => !IsAnsweredByForecasting($"{FlowMetricsContracts}.{question}")),
                    Is.Empty,
                    "Each question must be an interface in Flow metrics' Contracts that a Forecasting type implements, so Flow metrics never " +
                    "depends on Forecasting.");
                Assert.That(
                    ProductionModule.Value.GetType(typeof(IThroughputFilter).FullName).Methods.Select(method => method.ReturnType.FullName),
                    Does.Contain(FilteredThroughput),
                    "The filter must answer a FilteredThroughput, so the rule for a filter that leaves nothing sits inside it and not in each caller.");
                Assert.That(
                    ProductionModule.Value.Types.Where(type => type.Name == "IForecastDataSufficiency"),
                    Is.Empty,
                    "Flow metrics gives no forecast status, so it has no reason to ask whether there is enough data. Remove the port.");
            }
        }

        [TestCase("Filter excluded all throughput")]
        [TestCase("via the forecast filter")]
        public void WhatTheForecastFilterDid_IsSaidInOnePlaceInForecasting(string sentence)
        {
            var speakers = ProductionModule.Value.Types
                .SelectMany(type => MethodsOf(type)
                    .SelectMany(method => method.Body.Instructions)
                    .Where(instruction => instruction.Operand is string text && text.Contains(sentence, StringComparison.Ordinal))
                    .Select(_ => type.Namespace))
                .ToList();

            Assert.That(
                speakers,
                Has.Count.EqualTo(1).And.All.Match(ModuleBoundariesArchUnitTest.ForecastingPattern),
                $"\"{sentence}\" must be said once, in Forecasting, which owns the filter. A second copy of the filter lets a chart and a " +
                "forecast count different items. Answer the sentence with the FilteredThroughput.");
        }

        /// <summary>L3</summary>
        [Test]
        public void KeepingSomeItems_NeverChangesTheNumberOfDays()
            => Holds(window => Same(
                Keeping(ThroughputOf(window.Days), window.Kept),
                ThroughputOf([.. window.Days.Select(day => Those(day, window.Kept))])));

        /// <summary>L4</summary>
        [Test]
        public void LeavingOutDays_NeverChangesTheItemsOfTheOtherDays()
            => Holds(window => Same(
                WithoutDays(ThroughputOf(window.Days), window.LeftOut),
                ThroughputOf([.. window.Days.Where((_, day) => !window.LeftOut.Contains(day))])));

        /// <summary>L5</summary>
        [Test]
        public void KeepingItemsAndLeavingOutDays_CanBeDoneInEitherOrder()
            => Holds(window => Same(
                WithoutDays(Keeping(ThroughputOf(window.Days), window.Kept), window.LeftOut),
                Keeping(WithoutDays(ThroughputOf(window.Days), window.LeftOut), window.Kept)));

        /// <summary>L6</summary>
        [Test]
        public void TwoWindowsSideBySide_KeepTheSameItemsAsOneWindowOverBoth()
            => Holds(window =>
            {
                var firstDays = window.Days.Count / 2;
                var both = Keeping(ThroughputOf(window.Days), window.Kept);

                return Same(Keeping(ThroughputOf([.. window.Days.Take(firstDays)]), window.Kept), WithoutDays(both, [.. Enumerable.Range(firstDays, window.Days.Count - firstDays)]))
                    && Same(Keeping(ThroughputOf([.. window.Days.Skip(firstDays)]), window.Kept), WithoutDays(both, [.. Enumerable.Range(0, firstDays)]));
            });

        [Test]
        public void AThroughput_IsTheSameOnlyAsOneWithTheSameItemsOnTheSameDays()
        {
            var throughput = ThroughputOf([[1, 2], [], [3]]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Same(throughput, ThroughputOf([[1, 2], [], [3]])), Is.True, "Two throughputs with the same items on the same days must be equal, or no one can tell whether a history changed.");
                Assert.That(Same(throughput, ThroughputOf([[1, 2], [], [4]])), Is.False, "Another item finished must make another throughput.");
                Assert.That(Same(throughput, ThroughputOf([[], [1, 2], [3]])), Is.False, "Items finished on other days must make another throughput.");
                Assert.That(Same(throughput, ThroughputOf([[1, 2], [], [3], []])), Is.False, "One more day without items must make another throughput, since a forecast draws from that day too.");
            }
        }

        [Test]
        public void AThroughput_IsNotChangedThroughTheListsItWasMadeFrom()
        {
            List<int>[] days = [[1, 2], [3]];
            List<IReadOnlyList<WorkItemBase>> given = [.. days.Select(ItemsOf)];
            var throughput = New(given);

            ((List<WorkItemBase>)given[0]).Clear();
            given.Clear();

            Assert.That(
                Same(throughput, ThroughputOf(days)),
                Is.True,
                "Clearing the lists a throughput was made from changed it. Whoever built the lists could change a cached throughput; copy them in the constructor.");
        }

        /// <summary>L2, a history of no days and one of only days without items.</summary>
        [TestCase(0)]
        [TestCase(14)]
        public async Task ATeamThatFinishedNothing_ForecastsTheSameAsBefore(int daysOfHistory)
        {
            using var harness = new ServicePortHarness(RegisterWhatATeamsNumbersNeed);
            var team = GivenATeamThatFinishedNothingFor(harness, daysOfHistory);

            var completion = await WhenAskedWhenTwentyItemsAreDone(harness, team);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(completion.HasSufficientData, Is.False, "A history without a finished item is not enough to forecast from, however many days it has.");
                Assert.That(TheFourPercentiles.Select(completion.GetProbability), Is.EqualTo(NoForecast), "A Team that finished nothing must read the forecast it reads today.");
            }
        }

        [Test]
        public async Task ATeamsForecastsAndCharts_ReadTheSameNumbersAsBefore()
        {
            using var harness = new ServicePortHarness(RegisterWhatATeamsNumbersNeed);
            var team = GivenATeamThatLeavesItsTwoBugsOutOfItsForecasts(harness);

            var numbers = await WhenItsNumbersAreRead(harness, team);

            ThenTheyRead(numbers);
        }

        private static void Holds(Func<AWindow, bool> law)
        {
            foreach (var window in WindowsToTry)
            {
                if (!law(window))
                {
                    Assert.Fail($"Broken on {Smallest(window, law)}. A forecast or a filtered chart would count other days or items than the ones its Team finished. Change only what was asked for: the items kept or the days left out.");
                }
            }
        }

        private static IEnumerable<AWindow> WindowsToTry =>
        [
            new("no days", [], [], []),
            new("a day without items", [[1], [], [2]], [1], [2]),
            new("everything kept", [[1, 2], [3]], [1, 2, 3], [0]),
            new("nothing kept", [[1, 2], [3]], [], [1]),
            new("every day left out", [[1], [2, 3]], [2], [0, 1]),
            .. Enumerable.Range(1, 40).Select(DrawnFrom),
        ];

        private static AWindow DrawnFrom(int seed)
        {
            var random = new Random(seed);
            var number = 0;
            List<List<int>> days = [.. Enumerable.Range(0, random.Next(0, 61)).Select(_ => Enumerable.Range(0, random.Next(0, 9)).Select(_ => ++number).ToList())];

            return new AWindow(
                $"seed {seed}",
                days,
                [.. days.SelectMany(day => day).Where(_ => random.Next(2) == 0)],
                [.. Enumerable.Range(0, days.Count).Where(_ => random.Next(3) == 0)]);
        }

        private static AWindow Smallest(AWindow broken, Func<AWindow, bool> law)
        {
            while (Smaller(broken).FirstOrDefault(window => !law(window)) is { } smaller)
            {
                broken = smaller;
            }

            return broken;
        }

        private static IEnumerable<AWindow> Smaller(AWindow window)
        {
            var half = window.Days.Count / 2;

            if (half > 0)
            {
                yield return window with { Days = [.. window.Days.Take(half)], LeftOut = [.. window.LeftOut.Where(day => day < half)] };
            }

            if (window.Days.Any(day => day.Count > 1))
            {
                yield return window with { Days = [.. window.Days.Select(day => day.Take((day.Count + 1) / 2).ToList())] };
            }
        }

        private static List<int> Those(List<int> day, List<int> kept) => [.. day.Where(kept.Contains)];

        private static List<WorkItemBase> ItemsOf(List<int> day) => [.. day.Select(number => WorkItems[number])];

        private static object ThroughputOf(IReadOnlyList<List<int>> days) => New([.. days.Select(ItemsOf)]);

        private static object New(List<IReadOnlyList<WorkItemBase>> itemsPerDay)
        {
            TheType(Throughput);
            var type = typeof(Feature).Assembly.GetType(Throughput)!;
            var constructor = type.GetConstructor([typeof(IReadOnlyList<IReadOnlyList<WorkItemBase>>)]);
            Assert.That(constructor, Is.Not.Null, $"{Throughput} must be made from the items of each day: new Throughput(IReadOnlyList<IReadOnlyList<WorkItemBase>> itemsPerDay).");

            return constructor!.Invoke([itemsPerDay]);
        }

        private static object Keeping(object throughput, List<int> kept)
        {
            var items = kept.Select(number => WorkItems[number]).ToList();

            return Ask(throughput, "Keeping", [items, items.ToHashSet(), items.ToList<WorkItemBase>(), items.ToHashSet<WorkItemBase>()]);
        }

        private static object WithoutDays(object throughput, List<int> days) => Ask(throughput, "WithoutDays", [days, days.ToHashSet()]);

        // The parameter may be any collection of items or of days; the first collection that fits is handed over.
        private static object Ask(object throughput, string question, IEnumerable[] possibleCollections)
        {
            var method = throughput.GetType().GetMethods().SingleOrDefault(method => method.Name == question && method.GetParameters().Length == 1);
            var collection = possibleCollections.FirstOrDefault(collection => method?.GetParameters()[0].ParameterType.IsInstanceOfType(collection) == true);
            Assert.That(collection, Is.Not.Null, $"{Throughput} must have one method {question} that takes a collection and answers another Throughput.");

            return method!.Invoke(throughput, [collection])!;
        }

        private static bool Same(object left, object right) => left.Equals(right) && left.GetHashCode() == right.GetHashCode();

        private static TypeDefinition TheType(string fullName)
        {
            var type = ProductionModule.Value.GetType(fullName);

            Assert.That(
                type,
                Is.Not.Null,
                $"{fullName} does not exist. Finished items and what a forecast makes of them must be types of their own, so that no one " +
                "can mistake another chart for them or change them. Create the type there.");

            return type!;
        }

        private static List<string> WaysToChange(TypeDefinition type)
        {
            var settable = type.Properties.Where(property => property.SetMethod is { IsPublic: true } setter && !IsInitOnly(setter)).Select(property => $"setting {property.Name}");
            var openFields = type.Fields.Where(field => !field.IsPrivate && !field.IsInitOnly && !field.IsLiteral).Select(field => $"setting {field.Name}");
            var rewriting = type.Methods.Where(method => RewritesItsOwnFields(type, method)).Select(method => $"calling {method.Name}");
            var givingOut = type.Methods.Where(method => method.IsPublic && CanBeChanged(method.ReturnType)).Select(method => $"changing what {method.Name} gives out");
            var inherited = type.IsValueType || type.BaseType.FullName == typeof(object).FullName ? [] : new[] { $"what it inherits from {type.BaseType.FullName}" };

            return [.. settable.Concat(openFields).Concat(rewriting).Concat(givingOut).Concat(inherited)];
        }

        private static bool RewritesItsOwnFields(TypeDefinition type, MethodDefinition method)
            => method is { HasBody: true, IsConstructor: false }
                && !(method.IsSetter && IsInitOnly(method))
                && method.Body.Instructions.Any(instruction => instruction.OpCode == OpCodes.Stfld && ((FieldReference)instruction.Operand).DeclaringType.FullName == type.FullName);

        private static bool IsInitOnly(MethodDefinition setter) => setter.ReturnType is RequiredModifierType { ModifierType.Name: "IsExternalInit" };

        private static bool CanBeChanged(TypeReference type)
            => type is ArrayType
                || TypesThatCanBeChangedByWhoeverHoldsThem.Contains(type.GetElementType().FullName)
                || (type is GenericInstanceType generic && generic.GenericArguments.Any(CanBeChanged));

        private static IEnumerable<string> AnswersOf(Type port, params string[] questions)
            => ProductionModule.Value.GetType(port.FullName).Methods
                .Where(method => questions.Contains(method.Name))
                .Select(method => $"{port.Name}.{method.Name} answers {NameOf(method.ReturnType)}");

        private static IEnumerable<string> FirstParameterOf(Type port, string question)
            => ProductionModule.Value.GetType(port.FullName).Methods
                .Where(method => method.Name == question)
                .Select(method => $"{port.Name}.{method.Name} takes {NameOf(method.Parameters[0].ParameterType)}");

        private static string NameOf(TypeReference type) => type.FullName == Throughput ? nameof(Throughput) : type.FullName;

        private static string NameOf(MethodReference method) => $"{method.DeclaringType.FullName}.{method.Name}";

        private static List<string> NamesOfTypesNaming(string typeName, string inNamespaces)
            => [.. IlDependencies.DependentsIn(ProductionModule.Value, inNamespaces, type => type.FullName == typeName)
                .Select(dependent => dependent.TypeName)
                .Where(name => name != typeName)];

        private static bool NamesARuleSet(MethodReference called)
            => called.Parameters.Select(parameter => parameter.ParameterType)
                .Append(called.ReturnType)
                .Append(called.DeclaringType)
                .Any(type => type.FullName.Contains(typeof(WorkItemRuleSet).FullName!, StringComparison.Ordinal));

        private static bool IsAnsweredByForecasting(string port)
            => ProductionModule.Value.GetType(port) is { IsInterface: true }
                && ProductionModule.Value.Types.Any(type =>
                    IlDependencies.ResidesInNamespaceMatching(type, ModuleBoundariesArchUnitTest.ForecastingPattern)
                    && type.Interfaces.Any(implemented => implemented.InterfaceType.FullName == port));

        private static IEnumerable<(string Caller, MethodReference Called)> CallsFrom(string namespacePattern)
            => ProductionModule.Value.Types
                .Where(type => IlDependencies.ResidesInNamespaceMatching(type, namespacePattern))
                .SelectMany(type => MethodsOf(type)
                    .SelectMany(method => method.Body.Instructions)
                    .Select(instruction => instruction.Operand)
                    .OfType<MethodReference>()
                    .Select(called => (type.FullName, called)));

        private static IEnumerable<MethodDefinition> MethodsOf(TypeDefinition type)
            => type.Methods.Where(method => method.HasBody).Concat(type.NestedTypes.SelectMany(MethodsOf));

        private static Team GivenATeamThatLeavesItsTwoBugsOutOfItsForecasts(ServicePortHarness harness)
        {
            using var scope = harness.NewScope();
            var database = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = new WorkTrackingSystemConnection { Name = "Connection", WorkTrackingSystem = WorkTrackingSystems.Csv };
            database.WorkTrackingSystemConnections.Add(connection);
            database.SaveChanges();

            var team = new Team
            {
                Name = "Team",
                WorkTrackingSystemConnectionId = connection.Id,
                ThroughputHistory = AnUnevenFortnight.Length,
                ForecastFilterRuleSetJson = WorkItemRuleSetJson.Serialize(new WorkItemRuleSet
                {
                    Conditions = [new WorkItemRuleCondition { FieldKey = "workitem.type", Operator = "equals", Value = "Bug" }],
                }),
            };
            database.Teams.Add(team);
            database.SaveChanges();

            var closedOn = AnUnevenFortnight.SelectMany((count, day) => Enumerable.Repeat(Today.AddDays(day + 1 - AnUnevenFortnight.Length).AddHours(12), count));
            database.WorkItems.AddRange(closedOn.Select((day, number) => new WorkItem
            {
                ReferenceId = $"ITEM-{number}",
                Name = $"Work Item {number}",
                Type = number < 2 ? "Bug" : "Task",
                State = "Done",
                StateCategory = StateCategories.Done,
                TeamId = team.Id,
                Url = string.Empty,
                ParentReferenceId = string.Empty,
                Order = $"{number}",
                CreatedDate = day,
                StartedDate = day.AddDays(-3),
                ClosedDate = day,
            }));
            database.SaveChanges();

            return team;
        }

        private static Team GivenATeamThatFinishedNothingFor(ServicePortHarness harness, int daysOfHistory)
        {
            using var scope = harness.NewScope();
            var database = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = new WorkTrackingSystemConnection { Name = "Connection", WorkTrackingSystem = WorkTrackingSystems.Csv };
            database.WorkTrackingSystemConnections.Add(connection);
            database.SaveChanges();

            var team = new Team
            {
                Name = "Team",
                WorkTrackingSystemConnectionId = connection.Id,
                UseFixedDatesForThroughput = true,
                ThroughputHistoryStartDate = Today.AddDays(1 - daysOfHistory),
                ThroughputHistoryEndDate = Today,
            };
            database.Teams.Add(team);
            database.SaveChanges();

            return team;
        }

        private static async Task<WhenForecast> WhenAskedWhenTwentyItemsAreDone(ServicePortHarness harness, Team stored)
        {
            using var scope = harness.NewScope();
            var team = scope.ServiceProvider.GetRequiredService<IRepository<Team>>().GetById(stored.Id)!;

            return await scope.ServiceProvider.GetRequiredService<IForecastService>().When(team, 20);
        }

        private static async Task<TheNumbersOfATeam> WhenItsNumbersAreRead(ServicePortHarness harness, Team stored)
        {
            using var scope = harness.NewScope();
            var team = scope.ServiceProvider.GetRequiredService<IRepository<Team>>().GetById(stored.Id)!;
            var metrics = scope.ServiceProvider.GetRequiredService<IUnitMetrics>();

            return new TheNumbersOfATeam(
                metrics.PredictabilityScore(team, Today.AddDays(1 - AnUnevenFortnight.Length), Today),
                metrics.ThroughputProcessBehaviour(team, Today.AddDays(-AnUnevenFortnight.Length), Today),
                await scope.ServiceProvider.GetRequiredService<IForecastService>().When(team, 20),
                scope.ServiceProvider.GetRequiredService<IHowManySimulation>().PredictWorkItemCreation(team, ["Task", "Bug"], Today.AddDays(1 - AnUnevenFortnight.Length), Today, 30));
        }

        private static void ThenTheyRead(TheNumbersOfATeam numbers)
        {
            const string why = " The random numbers, the history and the rules are pinned, so a change here changed what a user reads. Find it and undo it.";

            int[] predictability = [46, 38, 38, 29];
            double[] itemsPerDay = [0, .. AnUnevenFortnight];
            int[] averageAndLimits = [1, 8, 0];
            int[] completion = [15, 17, 18, 18];

            int[] creation = [50, 48, 40, 32];

            var chart = numbers.ProcessBehavior;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(numbers.Predictability.Percentiles.Select(percentile => percentile.Value), Is.EqualTo(predictability), "The predictability percentiles changed." + why);
                Assert.That(numbers.Predictability.PredictabilityScore, Is.EqualTo(29 / 46.0).Within(0.0001), "The predictability score changed." + why);
                Assert.That(chart.DataPoints.Select(point => point.YValue), Is.EqualTo(itemsPerDay), "The items per day of the chart changed." + why);
                Assert.That(
                    new[] { chart.Average, chart.UpperNaturalProcessLimit, chart.LowerNaturalProcessLimit },
                    Is.EqualTo(averageAndLimits),
                    "The average or a limit of the chart changed." + why);
                Assert.That(numbers.Completion.ExcludedSummary, Is.EqualTo("Excluded 2 items via the forecast filter"), "What the forecast says it left out changed, so every stored forecast is computed again." + why);
                Assert.That(TheFourPercentiles.Select(numbers.Completion.GetProbability), Is.EqualTo(completion), "The forecast without the Bugs changed." + why);
                Assert.That(TheFourPercentiles.Select(numbers.Creation.GetProbability).ToArray(), Is.EqualTo(creation), "The prediction of created items changed." + why);
            }
        }

        private static void RegisterWhatATeamsNumbersNeed(IServiceCollection services)
        {
            services.AddSingleton<ILighthouseClock>(new FakeLighthouseClock(Now));
            services.AddSingleton<TimeProvider>(new Microsoft.Extensions.Time.Testing.FakeTimeProvider(Now));
            services.AddScoped(_ => PortDoubles.PremiumLicence());
            services.AddScoped<Lighthouse.Backend.Modules.OrganisationSetup.Application.SetUpLicence>();
            services.AddScoped(_ => PortDoubles.SettingsAsSeeded());
            services.AddSingleton<Cache<string, object>>();
            services.AddSingleton<IDomainEventDispatcher, DomainEventDispatcher>();
            services.AddScoped<IRepository<Team>>(provider => provider.GetRequiredService<TeamRepository>());
            services.AddScoped<IPortfolioRepository>(provider => provider.GetRequiredService<PortfolioRepository>());
            services.AddScoped<IWorkItemRepository, WorkItemRepository>();
            services.AddScoped<IWorkItemStateTransitionRepository, WorkItemStateTransitionRepository>();
            services.AddScoped<IFeatureRepository, FeatureRepository>();
            services.AddScoped<IFeatureStateTransitionRepository, FeatureStateTransitionRepository>();
            services.AddScoped<IFeatureOrdering, FeatureOrdering>();
            services.AddScoped<IFeatureOrderingPolicyProvider, FeatureOrderingPolicyProvider>();
            services.AddScoped<IOptionalFeatureReader, OptionalFeatureReader>();
            services.AddScoped<IOptionalFeatureStore, OptionalFeatureStore>();
            services.AddScoped<IBlackoutPeriodStore, BlackoutPeriodStore>();
            services.AddScoped<IRecurringBlackoutRuleStore, RecurringBlackoutRuleStore>();
            services.AddScoped<IBlackoutPeriodService, BlackoutPeriodService>();
            services.AddScoped<IRuleEvaluator<WorkItem>, RuleEvaluator<WorkItem>>();
            services.AddScoped<IRuleFieldProvider<WorkItem>, WorkItemFieldProvider>();
            services.AddScoped<IDependencyHonourPolicy, DependencyHonourPolicy>();
            services.AddScoped<IDependencyDecision, DependencyDecision>();
            services.AddScoped<IWhatTheForecastWaitsFor, WhatTheForecastWaitsFor>();

            services.AddFlowMetrics();
            services.AddForecasting();
            services.AddLeafCapacity();
            services.AddDefaultSizeGuess();
            services.AddForecastFingerprint();
            RegisterThePortsForecastingAnswers(services);

            services.AddSingleton<IDrawStreamFactory>(new DrawsFromAPinnedStartingNumber(7_310_492_118));
            services.AddSingleton(new ForecastSimulationLimits(RunsPerForecast, ForecastSimulationLimits.Default.MostDaysOneSimulatedRunMayCover) { CoresSeen = 4 });
        }

        // Found by what Forecasting implements rather than listed, because the ports between the two modules are what changes.
        private static void RegisterThePortsForecastingAnswers(IServiceCollection services)
        {
            var answers = typeof(IForecastService).Assembly.GetTypes()
                .Where(type => type is { IsClass: true, IsAbstract: false } && type.Namespace == ForecastingApplication)
                .SelectMany(type => type.GetInterfaces().Select(port => (Port: port, Type: type)))
                .Where(answer => answer.Port.Namespace == FlowMetricsContracts || answer.Port.Namespace == ForecastingContracts);

            foreach (var (port, type) in answers)
            {
                services.TryAddScoped(port, type);
            }
        }

        private sealed record AWindow(string Origin, IReadOnlyList<List<int>> Days, List<int> Kept, List<int> LeftOut)
        {
            public override string ToString() => $"{Origin}: days [{string.Join("] [", Days.Select(day => string.Join(" ", day)))}], items kept {string.Join(" ", Kept)}, days left out {string.Join(" ", LeftOut)}";
        }

        private sealed record TheNumbersOfATeam(ForecastPredictabilityScore Predictability, ProcessBehaviourChart ProcessBehavior, WhenForecast Completion, HowManyForecast Creation);
    }
}
