using System.Security.Claims;
using Lighthouse.Backend.API;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Adapters.Persistence;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Tests.Acceptance.FlowMetricsOverGraphQl;
using Lighthouse.Backend.Tests.TestDoubles;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.ForecastingOverGraphQl
{
    /// <summary>
    /// Someone asks for a new forecast of a unit. Leaf unit 7 works for the upper units 12 and 13, leaf unit 8 for 14 and
    /// leaf unit 9 for none. Unit 15 sits a level higher. Each of 12, 13 and 14 remembers what its last forecast was made
    /// from, which would let the next run skip it. Only units right above the leaf units remember that, so a higher one is
    /// always calculated again.
    /// </summary>
    public class AskingForForecastsOverGraphQlTest : FlowMetricsAtThePortTest
    {
        private const int LeafUnitForTwo = 7;

        private const int LeafUnitForOne = 8;

        private const int LeafUnitForNone = 9;

        private const int HighestUnit = 15;

        private const int NotStored = 999;

        private static readonly int[] UnitsThatRememberTheirInputs = [12, 13, 14];

        private readonly List<string> queued = [];

        private Mock<IForecastUpdater> queue = new();

        [TestCase(2, 12, 1, "12 forgotten before it was queued", "12 forgotten, 13 kept, 14 kept", TestName = "An upper unit asks for its own forecast")]
        [TestCase(1, LeafUnitForTwo, 2, "12 forgotten before it was queued, 13 forgotten before it was queued", "12 forgotten, 13 forgotten, 14 kept", TestName = "A leaf unit asks for each of the two units it works for")]
        [TestCase(1, LeafUnitForOne, 1, "14 forgotten before it was queued", "12 kept, 13 kept, 14 forgotten", TestName = "A leaf unit asks for the one unit it works for")]
        [TestCase(1, LeafUnitForNone, 0, "", "12 kept, 13 kept, 14 kept", TestName = "A leaf unit that works for no unit asks for nothing and is told so")]
        [TestCase(3, HighestUnit, 1, "15 had nothing remembered", "12 kept, 13 kept, 14 kept", TestName = "A unit two levels up asks for its own forecast")]
        public async Task Asking_forgets_what_the_last_forecast_was_made_from_and_then_queues_the_forecast(int level, int number, int requested, string expectedQueue, string remembered)
        {
            await GivenUnitsThatWorkForEachOther();

            var answer = await WhenAsked(Alex, Asking(level, number));

            await ThenTheForecastsWereAskedFor(answer, requested, expectedQueue, remembered);
        }

        [TestCase(2, 12, 1, "12 forgotten before it was queued", "12 forgotten, 13 kept, 14 kept", TestName = "Asking a second time for an upper unit queues it again")]
        [TestCase(1, LeafUnitForTwo, 2, "12 forgotten before it was queued, 13 forgotten before it was queued", "12 forgotten, 13 forgotten, 14 kept", TestName = "Asking a second time for a leaf unit queues its units again")]
        [TestCase(3, HighestUnit, 1, "15 had nothing remembered", "12 kept, 13 kept, 14 kept", TestName = "Asking a second time for a unit two levels up queues it again")]
        public async Task Asking_again_with_nothing_changed_leads_to_a_new_forecast(int level, int number, int requested, string expectedQueue, string remembered)
        {
            await GivenUnitsThatWorkForEachOther();
            await WhenAsked(Alex, Asking(level, number));
            await GivenAForecastRunRememberedItsInputsAgain();
            queued.Clear();
            queue.Invocations.Clear();

            var answer = await WhenAsked(Alex, Asking(level, number));

            await ThenTheForecastsWereAskedFor(answer, requested, expectedQueue, remembered);
        }

        [TestCase(1, LeafUnitForTwo, true, 2, TestName = "A reader of a leaf unit may not ask for its forecasts")]
        [TestCase(2, 12, true, 1, TestName = "A reader of an upper unit may not ask for its forecast")]
        [TestCase(1, LeafUnitForTwo, false, 2, TestName = "A stranger to a leaf unit may not ask and does not learn whether it exists")]
        [TestCase(2, 12, false, 1, TestName = "A stranger to an upper unit may not ask and does not learn whether it exists")]
        public async Task Without_the_right_to_change_the_unit_nothing_is_asked_for_and_nothing_is_forgotten(int level, int number, bool mayRead, int requestedOnceAllowed)
        {
            await GivenUnitsThatWorkForEachOther();
            var unit = new UnitId(LevelId.FromNumber(level), number);
            if (mayRead)
            {
                await GivenInesMayRead(unit);
            }

            var stored = await WhenAsked(Ines, Asking(level, number));
            var missing = await WhenAsked(Ines, Asking(level, NotStored));
            var queuedWhileRefused = queue.Invocations.Count;
            var rememberedWhileRefused = await WhatIsRemembered();
            await GivenInesMayChange(unit);
            var allowed = await WhenAsked(Ines, Asking(level, number));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(CodesIn(stored), Is.EqualTo("not-allowed"), $"WHAT: Ines, who may not change the unit, was answered {stored}. WHY: a new forecast takes server time and changes what everybody sees. HOW: guard updateForecasts with the right to change the unit.");
                Assert.That(missing, Is.EqualTo(stored), "WHAT: the refusal changes with whether the unit exists. WHY: a stranger could find out which units exist. HOW: check the right before the unit is looked for.");
                Assert.That(queuedWhileRefused, Is.Zero, "WHAT: a refused request queued a forecast. WHY: somebody without the right could keep the server busy. HOW: check the right before anything is asked for.");
                Assert.That(rememberedWhileRefused, Is.EqualTo("12 kept, 13 kept, 14 kept"), "WHAT: a refused request forgot what a forecast was made from. WHY: the next run would calculate for somebody who was told no. HOW: check the right before anything is forgotten.");
                Assert.That(allowed, Is.EqualTo(Answering(requestedOnceAllowed)), $"WHAT: with the right to change the unit Ines was answered {allowed}. WHY: that right is enough to ask. HOW: ask for no more than the right to change this unit.");
            }
        }

        [TestCase(1, NotStored, TestName = "A leaf unit that does not exist is not found")]
        [TestCase(2, NotStored, TestName = "An upper unit that does not exist is not found")]
        [TestCase(3, NotStored, TestName = "A unit two levels up that does not exist is not found")]
        [TestCase(2, LeafUnitForTwo, TestName = "A leaf unit's number is not found among the upper units")]
        [TestCase(1, 12, TestName = "An upper unit's number is not found among the leaf units")]
        public async Task A_unit_that_does_not_exist_on_its_level_is_not_found_and_nothing_is_forgotten(int level, int number)
        {
            await GivenUnitsThatWorkForEachOther();

            var answer = await WhenAsked(Alex, Asking(level, number));

            var remembered = await WhatIsRemembered();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(CodesIn(answer), Is.EqualTo("not-found"), $"WHAT: unit {number} of level {level}, which that level does not have, was answered {answer}. WHY: a number of zero would read as a unit that works for nothing. HOW: look the unit up on its level before asking for anything.");
                Assert.That(queue.Invocations, Is.Empty, "WHAT: a forecast was queued for a unit that does not exist there. WHY: that run can never answer. HOW: stop once the unit is not found.");
                Assert.That(remembered, Is.EqualTo("12 kept, 13 kept, 14 kept"), "WHAT: something was forgotten for a unit that does not exist there. WHY: a wrong number must change nothing. HOW: look the unit up before forgetting.");
            }
        }

        [TestCase(2, 12, "202 with nothing", "12 forgotten before it was queued", "12 forgotten, 13 kept, 14 kept", TestName = "The old address of an upper unit answers accepted with no body")]
        [TestCase(1, LeafUnitForTwo, "202 with 2", "12 forgotten before it was queued, 13 forgotten before it was queued", "12 forgotten, 13 forgotten, 14 kept", TestName = "The old address of a leaf unit answers with the number of forecasts")]
        [TestCase(1, LeafUnitForNone, "202 with 0", "", "12 kept, 13 kept, 14 kept", TestName = "The old address of a leaf unit that works for no unit answers zero")]
        [TestCase(2, NotStored, "404 with nothing", "", "12 kept, 13 kept, 14 kept", TestName = "The old address of a missing upper unit answers not found")]
        [TestCase(1, NotStored, "404 with nothing", "", "12 kept, 13 kept, 14 kept", TestName = "The old address of a missing leaf unit answers not found")]
        public async Task The_old_addresses_answer_and_ask_as_before(int level, int number, string expectedResponse, string expectedQueue, string expectedMemory)
        {
            await GivenUnitsThatWorkForEachOther();

            var response = await WhenTheOldAddressIsCalled(level, number);

            var remembered = await WhatIsRemembered();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(response, Is.EqualTo(expectedResponse), "WHAT: the old address answers something else. WHY: scripts read it until it is gone. HOW: keep the status codes and bodies it had.");
                Assert.That(Queued(), Is.EqualTo(expectedQueue), "WHAT: the old address queued other forecasts, or queued them before forgetting. WHY: a quick run could then skip the forecast that was asked for. HOW: let the old address ask the same class as updateForecasts.");
                Assert.That(remembered, Is.EqualTo(expectedMemory), "WHAT: other units were forgotten than the ones asked for. WHY: every forgotten unit is calculated again. HOW: forget exactly the units that are queued.");
            }
        }

        // --- Given ---

        private async Task GivenUnitsThatWorkForEachOther()
        {
            queued.Clear();
            queue = new Mock<IForecastUpdater>();
            queue.Setup(updater => updater.TriggerImmediateUpdate(It.IsAny<int>())).Callback<int>(NoteTheForecastQueued);
            await GivenAccessRulesAreOnAndMetricsCanBeAsked(services =>
            {
                services.AddForecastFingerprint();
                services.AddScoped<IFeatureWorkReader, FeatureWorkReader>();
                services.AddSingleton(queue.Object);
                services.AddSingleton<IWhatTheForecastWaitsFor, NothingWaitsForAnything>();
            });

            foreach (var number in new[] { LeafUnitForTwo, LeafUnitForOne, LeafUnitForNone })
            {
                await GivenAUnit(1, number);
            }

            foreach (var number in UnitsThatRememberTheirInputs)
            {
                await GivenAUnit(2, number);
            }

            await GivenAUnit(3, HighestUnit);

            // Two Features of leaf unit 7 sit in upper unit 12, so that unit must still be asked for once.
            await Seed(context =>
            {
                foreach (var (leafUnit, upperUnit, place) in new[] { (LeafUnitForTwo, 12, 1), (LeafUnitForTwo, 12, 2), (LeafUnitForTwo, 13, 3), (LeafUnitForOne, 14, 4) })
                {
                    var feature = new Feature(new WorkItemBase
                    {
                        ReferenceId = $"PAY-{place}",
                        Name = $"Step {place} of the work",
                        Type = "Epic",
                        State = "In Progress",
                        StateCategory = StateCategories.Doing,
                        Order = $"{place}",
                    });
                    feature.AddOrUpdateWorkForTeam(context.Teams.Single(stored => stored.Id == leafUnit), 0, 3);
                    feature.IsHeldBy(context.Portfolios.Single(stored => stored.Id == upperUnit));
                    context.Features.Add(feature);
                }
            });

            await GivenAForecastRunRememberedItsInputsAgain();
        }

        private async Task GivenAForecastRunRememberedItsInputsAgain()
        {
            using var scope = TheHarness.NewScope();
            var memory = scope.ServiceProvider.GetRequiredService<IForecastInputFingerprintStore>();
            foreach (var number in UnitsThatRememberTheirInputs)
            {
                var unit = UnitId.ForPortfolio(number);
                var stored = await memory.TrySet(unit, await memory.Read(unit, CancellationToken.None), InputsOf(number), CancellationToken.None);
                Assert.That(stored, Is.True, $"the scenario could not remember the inputs of unit {number}");
            }
        }

        private static string InputsOf(int number) => $"computed from the inputs of {number}";

        // --- When ---

        private static string Asking(int level, int number) => $"mutation {{ updateForecasts(unit: {{ level: {level}, number: {number} }}) {{ requested }} }}";

        private async Task<string> WhenTheOldAddressIsCalled(int level, int number)
        {
            using var scope = TheHarness.NewScope();
            var controller = TheController(scope.ServiceProvider, Alex);

            var result = level == 1
                ? (await controller.UpdateForecastsForUpperUnitsOfLeafUnit(number, CancellationToken.None)).Result
                : await controller.UpdateForecastForProject(number, CancellationToken.None);

            return $"{(result as IStatusCodeActionResult)?.StatusCode} with {(result as ObjectResult)?.Value ?? "nothing"}";
        }

        private static ForecastController TheController(IServiceProvider services, ClaimsPrincipal caller)
        {
            var controller = ActivatorUtilities.CreateInstance<ForecastController>(services);
            controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = caller, RequestServices = services } };
            return controller;
        }

        // --- Then ---

        private static string Answering(int requested) => "{\"data\":{\"updateForecasts\":{\"requested\":" + requested + "}}}";

        private async Task ThenTheForecastsWereAskedFor(string answer, int requested, string expectedQueue, string expectedMemory)
        {
            var remembered = await WhatIsRemembered();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer, Is.EqualTo(Answering(requested)), "WHAT: asking for a new forecast was not answered with the number of forecasts asked for. WHY: the reader must know whether anything is going to change. HOW: answer updateForecasts with requested, one for each unit queued.");
                Assert.That(Queued(), Is.EqualTo(expectedQueue), "WHAT: other units were queued, one was queued twice, or one was queued while its inputs were still remembered. WHY: a quick run could then skip the forecast somebody asked for. HOW: forget the inputs of these units first, then queue each of them once.");
                Assert.That(queue.Invocations, Has.Count.EqualTo(requested), "WHAT: the queue was used another number of times than one per forecast. WHY: a person is waiting, so each forecast is queued at once and once. HOW: call TriggerImmediateUpdate once per unit and nothing else.");
                Assert.That(remembered, Is.EqualTo(expectedMemory), "WHAT: other units were forgotten than the ones asked for. WHY: every forgotten unit is calculated again. HOW: forget exactly the units that are queued.");
            }
        }

        private string Queued() => string.Join(", ", queued.Order(StringComparer.Ordinal));

        private void NoteTheForecastQueued(int number)
        {
            using var scope = TheHarness.NewScope();
            var held = scope.ServiceProvider.GetRequiredService<IForecastInputFingerprintStore>().Read(UnitId.ForPortfolio(number), CancellationToken.None).GetAwaiter().GetResult();
            var memory = held switch
            {
                null => "had nothing remembered",
                _ when held == InputsOf(number) => "queued while still remembered",
                _ => "forgotten before it was queued",
            };
            queued.Add($"{number} {memory}");
        }

        private async Task<string> WhatIsRemembered()
        {
            using var scope = TheHarness.NewScope();
            var memory = scope.ServiceProvider.GetRequiredService<IForecastInputFingerprintStore>();
            var units = new List<string>();
            foreach (var number in UnitsThatRememberTheirInputs)
            {
                var held = await memory.Read(UnitId.ForPortfolio(number), CancellationToken.None);
                units.Add($"{number} {(held == InputsOf(number) ? "kept" : "forgotten")}");
            }

            return string.Join(", ", units);
        }
    }
}
