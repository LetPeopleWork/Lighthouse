using System.Security.Claims;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.DTO.Archived;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.Promises.Application;
using Lighthouse.Backend.Modules.Promises.Application.Policies;
using Lighthouse.Backend.Modules.WorkItems.Adapters.Persistence;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.UnitsOnAnyLevel
{
    /// <summary>
    /// A person adds a Delivery chosen by hand on a unit above the Teams, whatever its level, and sees its date, its
    /// chance or the reasons there is none, its progress over the items one level below and a daily history. The Digital
    /// Program, on the level above the Checkout Initiative, holds Changes; the Checkout Initiative holds the Epics beneath
    /// them. Roadmap holds the Epic Atlas forecasts, Search the Epic Borealis forecasts, Portal one Epic that is Done, and
    /// Archive no Epic at all. Today is 2 October 2026, no day is blacked out, and the Deliveries are due on 27 October.
    /// The scenarios save and read through the Delivery service over a database of their own, with no web host.
    /// </summary>
    [TestFixture]
    public class DeliveriesByHandOnAnyLevelTest
    {
        private static readonly DateOnly Today = new(2026, 10, 2);

        private static readonly DateTime TwentyFiveDaysOn = new(2026, 10, 27, 0, 0, 0, DateTimeKind.Utc);

        private static readonly int[] TheShownPercentiles = [70, 85, 95];

        private static readonly Dictionary<int, int> AtlasRuns = new() { [10] = 30, [20] = 40, [30] = 30 };

        private static readonly Dictionary<int, int> BorealisRuns = new() { [15] = 50, [25] = 50 };

        private ServicePortHarness harness = null!;

        private TheOrganisation organisation = null!;

        [SetUp]
        public void GiveTheScenarioItsOwnDatabase()
        {
            harness = new ServicePortHarness(RegisterWhatTheDeliveriesUse);
            organisation = GivenTheDigitalProgramAboveTheCheckoutInitiative();
        }

        [TearDown]
        public void RemoveTheScenariosDatabase() => harness.Dispose();

        [Test]
        public async Task A_Delivery_of_Changes_added_by_hand_on_the_Program_is_saved_and_listed_under_the_Program_only()
        {
            var answer = await WhenADeliveryIsAddedByHand(organisation.Digital, "Q4 release", "CH-ROADMAP", "CH-ARCHIVE");

            ThenTheSaveSucceeded(answer);
            var underTheProgram = await TheActiveDeliveriesOf(organisation.Digital);
            var underTheInitiative = await TheActiveDeliveriesOf(organisation.Checkout);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    underTheProgram.Select(delivery => (delivery.Name, delivery.PortfolioId, Items: string.Join(",", delivery.Features.Order()))),
                    Is.EqualTo(new[] { ("Q4 release", organisation.Digital, string.Join(",", new[] { organisation.Items["CH-ROADMAP"], organisation.Items["CH-ARCHIVE"] }.Order())) }),
                    "WHAT: the Delivery added on the Program does not read back under the Program with the two Changes it was given. WHY: a Delivery chosen by hand belongs to the unit it was added on, on any level above the Teams. HOW: store the Delivery with the unit's own level and read it back by that unit.");
                Assert.That(
                    underTheInitiative,
                    Is.Empty,
                    "WHAT: the Delivery added on the Program shows under the Initiative below it. WHY: a unit's Deliveries are the ones added on that unit, not on another level. HOW: keep the Delivery with the unit it was added on.");
            }
        }

        /// <summary>A Delivery of upper items whose every item has children is dated as a Delivery of all their children.</summary>
        [Test]
        public async Task A_Delivery_of_two_Changes_whose_Epics_are_forecast_is_dated_as_a_Delivery_of_those_Epics()
        {
            GivenADeliveryAddedByHand(organisation.Checkout, "Epics of the Changes", "EP-ATLAS", "EP-BOREALIS");

            var answer = await WhenADeliveryIsAddedByHand(organisation.Digital, "Q4 release", "CH-ROADMAP", "CH-SEARCH");

            ThenTheSaveSucceeded(answer);

            var ofTheChanges = (await TheActiveDeliveriesOf(organisation.Digital)).Single();
            var ofTheEpics = (await TheActiveDeliveriesOf(organisation.Checkout)).Single();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    ofTheEpics.CompletionDates.Select(forecast => forecast.Probability),
                    Is.EquivalentTo(TheShownPercentiles),
                    "The Delivery of the Epics must give a date at every shown percentile, so the Delivery of the Changes can be compared with it.");
                Assert.That(
                    ofTheChanges.CompletionDates.ToDictionary(forecast => forecast.Probability, forecast => forecast.ExpectedDate),
                    Is.EqualTo(ofTheEpics.CompletionDates.ToDictionary(forecast => forecast.Probability, forecast => forecast.ExpectedDate)),
                    "WHAT: the Delivery of the two Changes is dated differently from a Delivery of the Epics beneath them. WHY: a Delivery's date is blended from its items' forecasts on any level, and a Change is forecast as the Epics beneath it. HOW: blend the outlooks of the Delivery's items, whatever their level.");
                Assert.That(
                    ofTheChanges.LikelihoodPercentage,
                    Is.EqualTo(ofTheEpics.LikelihoodPercentage),
                    "WHAT: the chance of the Delivery of the two Changes differs from the chance of a Delivery of the Epics beneath them. WHY: the chance to make the date is read from the same blended forecast. HOW: read the chance from the blended outlook of the Delivery's items.");
                ThenTheReasonsAre(ofTheChanges);
            }
        }

        /// <summary>An item without children gives the Delivery no date and the reason.</summary>
        [Test]
        public async Task A_Delivery_holding_a_Change_without_Epics_shows_no_date_and_says_that_Change_has_no_Epics()
        {
            var answer = await WhenADeliveryIsAddedByHand(organisation.Digital, "Q4 release", "CH-ROADMAP", "CH-ARCHIVE");

            ThenTheSaveSucceeded(answer);
            var delivery = (await TheActiveDeliveriesOf(organisation.Digital)).Single();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    delivery.CompletionDates,
                    Is.Empty,
                    "WHAT: the Delivery holding a Change without Epics shows a date. WHY: an open Change without Epics has no forecast, so the Delivery cannot be forecast and must show why. HOW: give the Delivery no date when any of its items has no outlook.");
                ThenTheReasonsAre(delivery, ("ItemHasNoChildren", 1, []));
            }
        }

        [Test]
        public async Task A_Delivery_of_Changes_counts_its_progress_on_the_Epics_beneath_them()
        {
            var answer = await WhenADeliveryIsAddedByHand(organisation.Digital, "Q4 release", "CH-ROADMAP", "CH-SEARCH", "CH-PORTAL");

            ThenTheSaveSucceeded(answer);
            var delivery = (await TheActiveDeliveriesOf(organisation.Digital)).Single();
            ThenTheProgressIs(delivery.TotalWork, delivery.RemainingWork, total: 3, remaining: 2);
        }

        [Test]
        public async Task A_refresh_of_the_Initiative_records_one_day_of_history_for_the_Delivery_on_the_Program_above()
        {
            GivenADeliveryAddedByHand(organisation.Checkout, "Initiative release", "EP-ATLAS");
            GivenADeliveryAddedByHand(organisation.Digital, "Q4 release", "CH-ROADMAP", "CH-SEARCH", "CH-PORTAL");

            await WhenTheInitiativeIsRefreshedTwiceToday();

            var ofTheProgram = await TheHistoryOf((await TheActiveDeliveriesOf(organisation.Digital)).Single().Id);
            var ofTheInitiative = await TheHistoryOf((await TheActiveDeliveriesOf(organisation.Checkout)).Single().Id);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    ofTheProgram.Points.Select(point => DateOnly.FromDateTime(point.Date)),
                    Is.EqualTo(new[] { Today }),
                    "WHAT: the Delivery on the Program does not have exactly one day of history after the Initiative below it refreshed twice today. WHY: a Delivery's dates move when a unit below it refreshes, and its history keeps one entry per day. HOW: record the Deliveries of every unit above the refreshed one, one snapshot per Delivery and day.");
                ThenTheProgressIs(ofTheProgram.Points[^1].TotalWork, ofTheProgram.Points[^1].RemainingWork, total: 3, remaining: 2);
                Assert.That(
                    ofTheProgram.Points[^1].DoneWork,
                    Is.EqualTo(1),
                    "WHAT: the burnup of the Delivery on the Program does not count the one Done Epic beneath its Changes. WHY: burnup counts the items one level below that are done. HOW: record the done Epics beneath the Changes as the done work.");
                Assert.That(
                    ofTheInitiative.Points.Select(point => DateOnly.FromDateTime(point.Date)),
                    Is.EqualTo(new[] { Today }),
                    "WHAT: the Delivery on the refreshed Initiative itself does not have exactly one day of history. WHY: the refreshed unit's own Deliveries are recorded as before. HOW: keep recording the refreshed unit's Deliveries alongside those above it.");
            }
        }

        // --- Given ---

        private static void RegisterWhatTheDeliveriesUse(IServiceCollection services)
        {
            var blackouts = new Mock<IBlackoutPeriodService>();
            blackouts.Setup(service => service.GetEffectiveBlackoutDays(It.IsAny<DateTime>(), It.IsAny<DateTime>())).Returns([]);
            var rights = new Mock<IRbacAdministrationService>();
            rights.Setup(service => service.CanSatisfyRequirementAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<RbacGuardRequirement>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            services.AddForecasting();
            services.AddScoped<IOrganisationStructureQuery>(_ => BuiltLevels.UpTo(3));
            services.AddScoped<IDeliveryRepository, DeliveryRepository>();
            services.AddScoped<DeliveryContentsReader>();
            services.AddScoped(_ =>
            {
                var ordering = new Mock<IFeatureOrdering>();
                ordering.Setup(order => order.Order(It.IsAny<IEnumerable<Feature>>())).Returns((IEnumerable<Feature> items) => items);
                return ordering.Object;
            });
            services.AddScoped<IFeatureRepository, FeatureRepository>();
            services.AddScoped<IDeliveryMetricSnapshotRepository, DeliveryMetricSnapshotRepository>();
            services.AddScoped<DeliveryMetricValuesProjector>();
            services.AddScoped(_ => blackouts.Object);
            services.AddScoped(_ => Mock.Of<IBlockedItemService>());
            services.AddScoped(_ => rights.Object);
            services.AddSingleton<ILighthouseClock>(new FakeLighthouseClock(new DateTimeOffset(2026, 10, 2, 9, 0, 0, TimeSpan.Zero)));
        }

        private TheOrganisation GivenTheDigitalProgramAboveTheCheckoutInitiative()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = new WorkTrackingSystemConnection { Name = "Northwind tracker", WorkTrackingSystem = WorkTrackingSystems.Jira };
            context.WorkTrackingSystemConnections.Add(connection);

            var atlas = ATeam("Atlas", connection);
            var borealis = ATeam("Borealis", connection);
            context.Teams.AddRange(atlas, borealis);

            var checkout = AnUpperUnit("Checkout", connection, "Epic");
            var digital = AnUpperUnit("Digital", connection, "Change");
            digital.PlaceOnUpperLevel(LevelId.FromNumber(3));
            context.Portfolios.AddRange(checkout, digital);
            context.SaveChanges();

            var changes = new[]
            {
                AChange("CH-ROADMAP", "Roadmap", digital),
                AChange("CH-SEARCH", "Search", digital),
                AChange("CH-PORTAL", "Portal", digital),
                AChange("CH-ARCHIVE", "Archive", digital),
            };
            var epics = new[]
            {
                AnEpic("EP-ATLAS", "CH-ROADMAP", done: false, checkout, (atlas, 5, 8)),
                AnEpic("EP-BOREALIS", "CH-SEARCH", done: false, checkout, (borealis, 3, 6)),
                AnEpic("EP-PORTAL", "CH-PORTAL", done: true, checkout, (atlas, 0, 2)),
            };
            context.Features.AddRange(changes);
            context.Features.AddRange(epics);
            context.SaveChanges();
            StoredItemHolders.GiveEachClaimedItemItsHolderNow(context);

            context.Set<WhenForecast>().AddRange(
                ACompletionForecast(Id(epics, "EP-ATLAS"), atlas.Id, 5, AtlasRuns),
                ACompletionForecast(Id(epics, "EP-BOREALIS"), borealis.Id, 3, BorealisRuns));
            context.SaveChanges();

            return new TheOrganisation(checkout.Id, digital.Id, changes.Concat(epics).ToDictionary(item => item.ReferenceId, item => item.Id));
        }

        private void GivenADeliveryAddedByHand(int unit, string name, params string[] items)
        {
            var answer = WhenADeliveryIsAddedByHand(unit, name, items).GetAwaiter().GetResult();
            ThenTheSaveSucceeded(answer);
        }

        // --- When ---

        private async Task<SaveAnswer> WhenADeliveryIsAddedByHand(int unit, string name, params string[] items)
        {
            using var scope = harness.NewScope();
            var request = new UpdateDeliveryRequest
            {
                Name = name,
                Date = TwentyFiveDaysOn,
                FeatureIds = [.. items.Select(item => organisation.Items[item])],
                SelectionMode = DeliverySelectionMode.Manual,
            };

            try
            {
                return new SaveAnswer(await TheDeliveryService(scope.ServiceProvider).CreateDelivery(unit, request), null);
            }
            catch (Exception failure)
            {
                return new SaveAnswer(null, failure);
            }
        }

        private async Task WhenTheInitiativeIsRefreshedTwiceToday()
        {
            for (var refresh = 0; refresh < 2; refresh++)
            {
                using var scope = harness.NewScope();
                var recorder = ActivatorUtilities.CreateInstance<DeliveryMetricSnapshotRecordingHandler>(scope.ServiceProvider);
                await recorder.HandleAsync(new PortfolioForecastsUpdated(organisation.Checkout), CancellationToken.None);
            }
        }

        private async Task<List<DeliveryWithLikelihoodDto>> TheActiveDeliveriesOf(int unit)
        {
            using var scope = harness.NewScope();
            var answer = (OkObjectResult)await TheDeliveryService(scope.ServiceProvider).GetByUpperUnit(unit);
            return ((PortfolioDeliveriesDto)answer.Value!).Active;
        }

        private async Task<DeliveryMetricsHistoryDto> TheHistoryOf(int deliveryId)
        {
            using var scope = harness.NewScope();
            var answer = await TheDeliveryService(scope.ServiceProvider).GetMetricsHistory(deliveryId);
            Assert.That(answer, Is.InstanceOf<OkObjectResult>(), $"The history of Delivery {deliveryId} could not be read: {answer}.");
            return (DeliveryMetricsHistoryDto)((OkObjectResult)answer).Value!;
        }

        // The Delivery service of the product, built as the host builds it; what a Delivery chosen by hand does not use is a double.
        private static DeliveriesController TheDeliveryService(IServiceProvider services)
        {
            var constructor = typeof(DeliveriesController).GetConstructors().Single();
            var arguments = constructor.GetParameters()
                .Select(parameter => parameter.ParameterType == typeof(UnitsOpenToReaderLookup)
                    ? OpenToTheReader.EveryUnitOf(services)
                    : services.GetService(parameter.ParameterType) ?? ADoubleOf(parameter.ParameterType))
                .ToArray();

            return (DeliveriesController)constructor.Invoke(arguments);
        }

        private static object ADoubleOf(Type type) => ((Mock)Activator.CreateInstance(typeof(Mock<>).MakeGenericType(type))!).Object;

        // --- Then ---

        private static void ThenTheSaveSucceeded(SaveAnswer answer)
            => Assert.That(
                answer.Failure is null && answer.Result is OkResult,
                Is.True,
                $"WHAT: adding the Delivery by hand answered {answer.Result?.ToString() ?? "nothing"} and failed with {answer.Failure?.GetBaseException().Message ?? "no error"}. WHY: a Delivery chosen by hand can be added on a unit on any level above the Teams. HOW: store the Delivery with the level of the unit it is added on.");

        private static void ThenTheProgressIs(int actualTotal, int actualRemaining, int total, int remaining)
            => Assert.That(
                (actualTotal, actualRemaining),
                Is.EqualTo((total, remaining)),
                $"WHAT: the Delivery counts {actualTotal} in total with {actualRemaining} left, expected {total} with {remaining} left. WHY: progress, burndown and burnup of a Delivery count the items one level below its items: the Epics beneath its Changes, one of them Done. HOW: count the items one level below each item the Delivery holds.");

        private static void ThenTheReasonsAre(DeliveryWithLikelihoodDto delivery, params (string Kind, int Count, string[] Names)[] expected)
            => Assert.That(
                delivery.OutlookReasons.Select(reason => (reason.Kind, reason.Count, string.Join("|", reason.Names.Order()))),
                Is.EquivalentTo(expected.Select(reason => (reason.Kind, reason.Count, string.Join("|", reason.Names.Order())))),
                "WHAT: the reasons the Delivery has no date differ from the expected ones, one entry per kind with the number of distinct items. WHY: the Cannot forecast chip lists every reason there is no date. HOW: take every reason from the outlooks of the Delivery's items, grouped by kind.");

        // --- Fixture builders ---

        private static int Id(IEnumerable<Feature> items, string reference) => items.Single(item => item.ReferenceId == reference).Id;

        private static Team ATeam(string name, WorkTrackingSystemConnection connection)
            => new()
            {
                Name = name,
                StoredOn = connection,
                DataRetrievalValue = $"project = NORTHWIND AND team = {name}",
                WorkItemTypes = ["Story"],
                ToDoStates = ["New"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
                ThroughputHistory = 30,
            };

        private static Portfolio AnUpperUnit(string name, WorkTrackingSystemConnection connection, string type)
            => new()
            {
                Name = name,
                StoredOn = connection,
                DataRetrievalValue = $"project = NORTHWIND AND type = {type}",
                WorkItemTypes = [type],
                ToDoStates = ["New"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
            };

        private static Feature AChange(string reference, string name, Portfolio unit)
        {
            var change = AnItem(reference, name, string.Empty, done: false, "Change");
            change.UpperUnits.Add(unit);
            return change;
        }

        private static Feature AnEpic(string reference, string parent, bool done, Portfolio unit, params (Team Team, int Remaining, int Total)[] work)
        {
            var epic = AnItem(reference, $"Epic {reference}", parent, done, "Epic");
            foreach (var (team, remaining, total) in work)
            {
                epic.AddOrUpdateWorkForTeam(team, remaining, total);
            }

            epic.UpperUnits.Add(unit);
            return epic;
        }

        private static Feature AnItem(string reference, string name, string parent, bool done, string type)
            => new(new WorkItemBase
            {
                ReferenceId = reference,
                Name = name,
                Type = type,
                ParentReferenceId = parent,
                State = done ? "Done" : "In Progress",
                StateCategory = done ? StateCategories.Done : StateCategories.Doing,
                Order = reference,
            }, []);

        private static WhenForecast ACompletionForecast(int featureId, int teamId, int remaining, Dictionary<int, int> runsPerDay)
            => new(runsPerDay)
            {
                FeatureId = featureId,
                TeamId = teamId,
                NumberOfItems = remaining,
                HasSufficientData = true,
                CreationTime = Today.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            };

        private sealed record TheOrganisation(int Checkout, int Digital, Dictionary<string, int> Items);

        private sealed record SaveAnswer(IActionResult? Result, Exception? Failure);
    }
}
