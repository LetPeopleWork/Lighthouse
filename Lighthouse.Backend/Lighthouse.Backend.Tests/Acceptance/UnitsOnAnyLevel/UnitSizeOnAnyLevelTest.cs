using System.Reflection;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Startup;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Tests.Acceptance.OneStructure;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.UnitsOnAnyLevel
{
    /// <summary>
    /// The size check in a unit's settings works on every level above the Teams: a unit that exists on a level above the
    /// Teams answers how many items it holds and the threshold above which its pages get slow, and a level or number
    /// that holds no such unit is not found. The installation is the upgrade fixture's (Initiatives Checkout on Jira), with
    /// a level of Programs on top and a Program called Digital.
    ///
    /// The size is asked on the level address of a unit, GET size. The test finds that action by its route and calls it
    /// as the controller of every unit does, so a size that is not served on a level shows as a missing answer.
    /// </summary>
    [TestFixture]
    public class UnitSizeOnAnyLevelTest
    {
        private const string Jira = "letpeoplework.atlassian.net";

        private const int AThresholdOfOneHundredItems = 100;

        private const int ANumberNoUnitHolds = 9999;

        private static readonly DateOnly Today = new(2026, 12, 1);

        private static readonly LevelId Initiatives = LevelId.Portfolio;

        private static readonly LevelId Programs = LevelId.FromNumber(3);

        private static readonly LevelNames ProgramNames = new("Program", "Programs", "Change", "Changes");

        private ServicePortHarness harness = null!;

        [SetUp]
        public async Task GiveTheScenarioItsInstallation()
        {
            var queue = new QueueThatRunsAtOnce();
            harness = new ServicePortHarness(services =>
            {
                UnitServicesAsTheProductBuildsThem.Register(services, [], queue, new UnitEventsSeen(), new ForecastsAskedFor());
                services.AddLeafCapacity();
                services.AddDefaultSizeGuess();
                services.AddForecastFingerprint();
                UpgradeFixture.RegisterTheForecastingInstallation(services, Today);
                services.AddScoped<IUnitDirectory, UnitDirectory>();
            });
            queue.RunIn(harness.NewScope);

            await GivenTheInstallationHasPrograms();
        }

        [TearDown]
        public void RemoveTheScenariosDatabase() => harness.Dispose();

        [Test]
        public async Task A_Program_that_exists_answers_how_many_items_it_holds_and_the_threshold()
        {
            var digital = await GivenAProgramHolding("Digital", "CH-1", "CH-2", "CH-3");

            var answer = await WhenTheSizeIsAskedOn(Programs, digital);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(answer.Status, Is.EqualTo(StatusCodes.Status200OK), AWhat(Programs, digital, answer, "the size is answered") + AWhy());
            Assert.That(answer.Size?.FeatureCount, Is.EqualTo(3), AWhat(Programs, digital, answer, "the Program holds three items") + AWhy());
            Assert.That(answer.Size?.Threshold, Is.EqualTo(AThresholdOfOneHundredItems), AWhat(Programs, digital, answer, "the threshold is one hundred items") + AWhy());
            Assert.That(answer.Size?.IsOverThreshold, Is.False, AWhat(Programs, digital, answer, "three items are not over the threshold") + AWhy());
        }

        [Test]
        public async Task A_Program_holding_more_items_than_the_threshold_says_it_is_over()
        {
            var references = Enumerable.Range(1, AThresholdOfOneHundredItems + 1).Select(position => $"CH-{position}").ToArray();
            var digital = await GivenAProgramHolding("Digital", references);

            var answer = await WhenTheSizeIsAskedOn(Programs, digital);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(answer.Size?.FeatureCount, Is.EqualTo(AThresholdOfOneHundredItems + 1), AWhat(Programs, digital, answer, "the Program holds 101 items") + AWhy());
            Assert.That(answer.Size?.IsOverThreshold, Is.True, AWhat(Programs, digital, answer, "101 items are over the threshold") + AWhy());
        }

        [Test]
        public async Task An_Initiative_that_exists_answers_the_size_it_always_answered()
        {
            var checkout = UnitNumberOf("Checkout");
            await GivenTheItemsOf(checkout, "EP-1", "EP-2");
            var expected = ItemsHeldBy(checkout);

            var answer = await WhenTheSizeIsAskedOn(Initiatives, checkout);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(answer.Status, Is.EqualTo(StatusCodes.Status200OK), AWhat(Initiatives, checkout, answer, "the size is answered") + AWhy());
            Assert.That(answer.Size?.FeatureCount, Is.EqualTo(expected), AWhat(Initiatives, checkout, answer, $"the Initiative holds {expected} items") + AWhy());
        }

        [Test]
        public async Task A_number_held_on_the_Initiatives_level_is_not_found_on_the_Programs_level()
        {
            await GivenAProgramHolding("Digital", "CH-1");
            var checkout = UnitNumberOf("Checkout");

            var answer = await WhenTheSizeIsAskedOn(Programs, checkout);

            Assert.That(answer.Status, Is.EqualTo(StatusCodes.Status404NotFound), AWhat(Programs, checkout, answer, "the number is not found") + AWhy());
        }

        [Test]
        public async Task A_number_no_unit_holds_is_not_found_on_the_Programs_level()
        {
            await GivenAProgramHolding("Digital", "CH-1");

            var answer = await WhenTheSizeIsAskedOn(Programs, ANumberNoUnitHolds);

            Assert.That(answer.Status, Is.EqualTo(StatusCodes.Status404NotFound), AWhat(Programs, ANumberNoUnitHolds, answer, "the number is not found") + AWhy());
        }

        [Test]
        public async Task The_Teams_level_has_no_size_to_ask_for()
        {
            var checkout = UnitNumberOf("Checkout");

            var answer = await WhenTheSizeIsAskedOn(LevelId.Team, checkout);

            Assert.That(answer.Status, Is.EqualTo(StatusCodes.Status404NotFound), AWhat(LevelId.Team, checkout, answer, "no size is answered for the Teams level") + AWhy());
        }

        // --- Given ---

        private async Task GivenTheInstallationHasPrograms()
        {
            using (var scope = harness.NewScope())
            {
                UpgradeFixture.WriteTheInstallation(scope.ServiceProvider, Today);
            }

            using (var starting = harness.NewScope())
            {
                await starting.ServiceProvider.GetRequiredService<TerminologySeeder>().Seed();
                foreach (var seeder in starting.ServiceProvider.GetServices<ISeeder>())
                {
                    await seeder.Seed();
                }
            }

            using var scope2 = harness.NewScope();
            var outcome = await scope2.ServiceProvider.GetRequiredService<ILevelAdministration>().AddLevelOnTop(ProgramNames);
            Assert.That(outcome, Is.InstanceOf<LevelWriteOutcome.Done>(), $"a level of Programs must be added on top before the scenario's step; the add answered {outcome}");

            var connection = scope2.ServiceProvider.GetRequiredService<LighthouseAppContext>().WorkTrackingSystemConnections.Single(candidate => candidate.Name == Jira).Id;
            await scope2.ServiceProvider.GetRequiredService<IConnectionMappingStore>().Save(
                ConnectionMapping.From(connection, new Dictionary<LevelId, IReadOnlyList<string>>
                {
                    [LevelId.Team] = ["User Story", "Bug"],
                    [Initiatives] = ["Epic"],
                    [Programs] = ["Change"],
                }),
                CancellationToken.None);
        }

        private async Task<int> GivenAProgramHolding(string name, params string[] references)
        {
            using var scope = harness.NewScope();
            var connection = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().WorkTrackingSystemConnections.Single(candidate => candidate.Name == Jira).Id;
            var unit = new Portfolio
            {
                Name = name,
                WorkTrackingSystemConnectionId = connection,
                DataRetrievalValue = TrackerRecords.CheckoutQuery,
                WorkItemTypes = ["Change"],
                ToDoStates = ["To Do"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
            };
            var outcome = await scope.ServiceProvider.GetRequiredService<IUnitLifecycle>().CreateUpperUnit(Programs, unit, CancellationToken.None);
            Assert.That(outcome, Is.InstanceOf<UnitSaveOutcome.UnitSaved>(), $"the Program {name} must be created before the scenario's step; the create answered {outcome}");
            var number = ((UnitSaveOutcome.UnitSaved)outcome).Unit.Number;
            await GivenTheItemsOf(number, references);
            return number;
        }

        private async Task GivenTheItemsOf(int unitNumber, params string[] references)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var unit = context.Portfolios.Single(candidate => candidate.Id == unitNumber);
            foreach (var reference in references)
            {
                var item = new Feature(new WorkItemBase
                {
                    ReferenceId = reference,
                    Name = $"Item {reference}",
                    Type = "Change",
                    State = "In Progress",
                    StateCategory = StateCategories.Doing,
                    Order = reference,
                }, []);
                item.UpperUnits.Add(unit);
                context.Features.Add(item);
            }

            await context.SaveChangesAsync();
            StoredItemHolders.GiveEachClaimedItemItsHolderNow(context);
        }

        // --- When ---

        /// <summary>The size action of the unit controller, found by its route and called on the level and number given.</summary>
        private async Task<SizeAnswer> WhenTheSizeIsAskedOn(LevelId level, int unitNumber)
        {
            var action = typeof(UnitController).GetMethods()
                .SingleOrDefault(method => method.GetCustomAttribute<HttpGetAttribute>()?.Template == "size");
            if (action is null)
            {
                return new SizeAnswer(null, null, "the unit controller serves no size on a level address");
            }

            using var scope = harness.NewScope();
            var controller = TheUnitController(scope.ServiceProvider);
            var numbers = new Queue<int>([level.ToNumber(), unitNumber]);
            var arguments = action.GetParameters().Select(parameter => parameter.ParameterType == typeof(int)
                ? (object?)numbers.Dequeue()
                : parameter.ParameterType == typeof(CancellationToken) ? default(CancellationToken) : null).ToArray();
            Assert.That(numbers, Is.Empty,
                "WHAT: the size action does not take the level number and the unit number as its two whole-number parameters. WHY: the size is asked on the level address of a unit, by the level and then the number. HOW: declare the action as Size(int levelId, int unitId) with an optional cancellation token.");

            var returned = action.Invoke(controller, arguments);
            if (returned is Task task)
            {
                await task;
                returned = task.GetType().GetProperty("Result")?.GetValue(task);
            }

            var result = returned is IConvertToActionResult convertible ? convertible.Convert() : returned as IActionResult;
            return result switch
            {
                OkObjectResult { Value: PortfolioSizeDto size } => new SizeAnswer(StatusCodes.Status200OK, size, null),
                IStatusCodeActionResult { StatusCode: { } status } => new SizeAnswer(status, null, null),
                _ => new SizeAnswer(null, null, $"the size action answered {result?.GetType().Name ?? "nothing"}"),
            };
        }

        // --- Reading ---

        private static UnitController TheUnitController(IServiceProvider services)
            => new(
                ActivatorUtilities.CreateInstance<LeafUnitEndpoints>(services),
                ActivatorUtilities.CreateInstance<UpperUnitEndpoints>(services, UpperItemReaders.Of(services), OpenToTheReader.EveryUnitOf(services)),
                services.GetRequiredService<IUnitReader>(),
                new SettingBodies(Options.Create(new JsonOptions())),
                Mock.Of<IFeatureListService>(),
                ActivatorUtilities.CreateInstance<FeatureListRows>(services));

        private int UnitNumberOf(string name)
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Portfolios.Single(candidate => candidate.Name == name).Id;
        }

        private int ItemsHeldBy(int unitNumber)
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Features.Count(item => item.UpperUnits.Any(unit => unit.Id == unitNumber));
        }

        private static string AWhat(LevelId level, int unitNumber, SizeAnswer answer, string expected)
            => $"WHAT: asking the size of unit {unitNumber} on level {level} answered {answer.Describe()}, expected: {expected}. ";

        private static string AWhy()
            => "WHY: the size check in a unit's settings must work on every level above the Teams, and a unit that exists must never show a failed check. "
               + "HOW: answer the size on the level address of the unit, checking that the unit exists on that level and counting the items it holds, and answer not found for any other level or number.";

        private sealed record SizeAnswer(int? Status, PortfolioSizeDto? Size, string? Missing)
        {
            public string Describe() => Missing ?? (Size is null ? $"status {Status}" : $"status {Status} with {Size.FeatureCount} items over a threshold of {Size.Threshold}");
        }
    }
}
