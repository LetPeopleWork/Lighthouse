using Lighthouse.Backend.Modules.FlowMetrics.Application;
using System.Security.Claims;
using System.Text.Json;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.Promises.Application;
using Lighthouse.Backend.Modules.WorkItems.Adapters.Persistence;
using Lighthouse.Backend.Modules.WorkItems.Application.Dependencies;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Implementation;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Domain.Dependencies;
using Lighthouse.Backend.API.DTO.Archived;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Microsoft.AspNetCore.Mvc;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.UnitsOnAnyLevel
{
    /// <summary>
    /// An item above the Teams shows when it is likely done, blended from the items one level below it, or the reasons
    /// there is no date, and how many of those items are done. The Digital Program holds Changes and the Checkout
    /// Initiative holds the Epics beneath them; Atlas and Borealis have forecasts and Comet has none. Today is 2 October
    /// 2026 and no day is blacked out. The Teams' forecasts are stored as a refresh and a forecast run leave them, and
    /// the scenarios read the unit's rows and the Deliveries over a database of their own, with no web host.
    ///
    /// Portal holds four Epics, three Done and the fourth open with all its Work Items finished; Archive holds none;
    /// Search holds three Epics that wait on Comet; Roadmap holds three Epics that Atlas and Borealis forecast; Billing
    /// holds two Epics without Work Items and one that waits on Comet.
    /// </summary>
    [TestFixture]
    public class UpperItemDatesAndProgressTest
    {
        private const int GeneratedTrees = 200;

        private const int GeneratedFeatures = 400;

        private const int Seed = 6842;

        private static readonly DateOnly Today = new(2026, 10, 2);

        private static readonly DateTime TwentyFiveDaysOn = new(2026, 10, 27, 0, 0, 0, DateTimeKind.Utc);

        private static readonly string[] OnlyComet = ["Comet"];

        private static readonly int[] TheShownPercentiles = [70, 85, 95];

        private static readonly Dictionary<int, int> AtlasRuns = new() { [10] = 30, [20] = 40, [30] = 30 };

        private static readonly Dictionary<int, int> BorealisRuns = new() { [15] = 50, [25] = 50 };

        private static readonly Dictionary<int, int> AtlasQuickRuns = new() { [12] = 100 };

        private static readonly Dictionary<int, int>[] Histograms = [AtlasRuns, BorealisRuns, AtlasQuickRuns, new() { [5] = 20, [30] = 80 }];

        private ServicePortHarness harness = null!;

        private List<Team> teams = [];

        private bool theReaderMayReadComet;

        private TheOrganisation organisation = null!;

        [SetUp]
        public void GiveTheScenarioItsOwnDatabase()
        {
            theReaderMayReadComet = true;
            harness = new ServicePortHarness(RegisterTheReads);
            organisation = GivenTheDigitalProgramAndTheCheckoutInitiative();
        }

        [TearDown]
        public void RemoveTheScenariosDatabase() => harness.Dispose();

        [Test]
        public async Task A_Change_whose_Epics_have_nothing_left_shows_three_of_four_done_and_the_date_today()
        {
            var rows = await WhenTheItemsOfTheProgramAreRead();

            var portal = rows["CH-1"];
            using (Assert.EnterMultipleScope())
            {
                ThenTheProgressIs(portal, 3, 4);
                Assert.That(
                    portal.Forecasts.Select(forecast => forecast.ExpectedDate.Date),
                    Is.Not.Empty.And.All.EqualTo(Today.ToDateTime(TimeOnly.MinValue).Date),
                    "WHAT: the Change whose Epics all have nothing left does not show today as its date. WHY: three Epics are Done and the fourth has every Work Item finished, so nothing is left beneath it and the Change is done today, never undated. HOW: blend the outlooks of its Epics and show nothing left as today.");
                ThenTheReasonsAre(portal);
            }
        }

        [Test]
        public async Task A_Change_without_Epics_shows_no_progress_and_says_it_has_no_Epics_whatever_default_size_is_on()
        {
            var rows = await WhenTheItemsOfTheProgramAreRead();

            var archive = rows["CH-2"];
            using (Assert.EnterMultipleScope())
            {
                ThenTheProgressIs(archive, 0, 0);
                Assert.That(
                    archive.Forecasts,
                    Is.Empty,
                    "WHAT: the open Change without Epics shows a date. WHY: there is no default size above the place right above the Teams, so an open item without children has no forecast and is not read as finished or guessed. HOW: give it the reason that it has no children and no date.");
                ThenTheReasonsAre(archive, ("ItemHasNoChildren", 1, []));
                Assert.That(archive.TeamsWithoutForecast, Is.Empty, "A Change without Epics names no Team without a forecast.");
            }
        }

        [Test]
        public async Task A_Change_whose_Epics_wait_on_a_Team_without_forecast_shows_no_date_and_names_that_Team_once()
        {
            var rows = await WhenTheItemsOfTheProgramAreRead();

            var search = rows["CH-3"];
            using (Assert.EnterMultipleScope())
            {
                ThenTheProgressIs(search, 0, 3);
                Assert.That(search.Forecasts, Is.Empty, "A Change whose Epics wait on a Team without a forecast must show no date.");
                ThenTheReasonsAre(search, ("TeamHasNoForecast", 1, ["Comet"]));
                Assert.That(search.TeamsWithoutForecast, Is.EqualTo(OnlyComet), "The Teams without a forecast must still list Comet, as before.");
            }
        }

        [Test]
        public async Task A_Change_groups_its_reasons_by_kind_and_counts_each_item_and_Team_once()
        {
            var rows = await WhenTheItemsOfTheProgramAreRead();

            ThenTheReasonsAre(rows["CH-5"], ("ItemHasNoWorkItems", 2, []), ("TeamHasNoForecast", 1, ["Comet"]));
        }

        [Test]
        public async Task A_Change_is_dated_as_all_the_Epics_beneath_it_blended_directly()
        {
            var rows = await WhenTheItemsOfTheProgramAreRead();
            var delivery = await WhenADeliveryHoldingIsRead("EP-41", "EP-42", "EP-43");

            var roadmap = rows["CH-4"].Forecasts.Where(forecast => TheShownPercentiles.Contains(forecast.Probability))
                .ToDictionary(forecast => forecast.Probability, forecast => forecast.ExpectedDate);
            var blendedDirectly = delivery.CompletionDates.ToDictionary(forecast => forecast.Probability, forecast => forecast.ExpectedDate);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(blendedDirectly.Keys, Is.EquivalentTo(TheShownPercentiles), "The Epics blended directly must give a date at every shown percentile, so the Change can be compared with it.");
                Assert.That(
                    roadmap,
                    Is.EqualTo(blendedDirectly),
                    "WHAT: the Change's dates differ from the dates of the same Epics blended in one step. WHY: blending is level independent, so a Change is dated exactly as a Delivery holding all the Epics beneath it. HOW: blend the Epics' outlooks and join the Teams only when the date is shown.");
                ThenTheReasonsAre(rows["CH-4"]);
            }
        }

        [Test]
        public async Task An_Epic_shows_the_Work_Items_done_and_in_total_as_its_progress()
        {
            var rows = await WhenTheItemsOfTheInitiativeAreRead();

            using (Assert.EnterMultipleScope())
            {
                ThenTheProgressIs(rows["EP-41"], 3, 8);
                ThenTheProgressIs(rows["EP-42"], 3, 6);
                ThenTheProgressIs(rows["EP-14"], 3, 3);
            }
        }

        [Test]
        public async Task The_Delivery_gives_the_same_reasons_as_the_rows_of_the_Epics_it_holds()
        {
            var rows = await WhenTheItemsOfTheInitiativeAreRead();
            var delivery = await WhenADeliveryHoldingIsRead("EP-91", "EP-92");

            using (Assert.EnterMultipleScope())
            {
                ThenTheReasonsAre(rows["EP-91"], ("ItemHasNoWorkItems", 1, []));
                ThenTheReasonsAre(rows["EP-92"], ("TeamHasNoForecast", 1, ["Comet"]));
                ThenTheReasonsAre(delivery.OutlookReasons, ("ItemHasNoWorkItems", 1, []), ("TeamHasNoForecast", 1, ["Comet"]));
                Assert.That(delivery.TeamsWithoutForecast, Is.EqualTo(OnlyComet), "The Delivery must still list Comet among the Teams without a forecast.");
            }
        }

        [Test]
        public async Task A_Team_the_reader_may_not_read_counts_on_an_Epic_row_but_is_not_named()
        {
            theReaderMayReadComet = false;

            var rows = await WhenTheItemsOfTheInitiativeAreRead();

            using (Assert.EnterMultipleScope())
            {
                ThenTheReasonsAre(rows["EP-92"], ("TeamHasNoForecast", 1, []));
                Assert.That(rows["EP-92"].TeamsWithoutForecast, Is.Empty, "A Team the reader may not read must not be named among the Teams without a forecast.");
            }
        }

        [Test]
        public async Task A_Team_the_reader_may_not_read_counts_on_the_Delivery_but_is_not_named()
        {
            theReaderMayReadComet = false;

            var delivery = await WhenADeliveryHoldingIsRead("EP-92");

            using (Assert.EnterMultipleScope())
            {
                ThenTheReasonsAre(delivery.OutlookReasons, ("TeamHasNoForecast", 1, []));
                Assert.That(delivery.TeamsWithoutForecast, Is.Empty, "A Team the reader may not read must not be named on the Delivery.");
            }
        }

        /// <summary>L7: blending is level independent.</summary>
        [Test]
        public void The_date_of_an_item_equals_blending_every_Feature_beneath_it_whatever_the_depth_order_and_grouping()
        {
            var random = new Random(Seed);

            for (var index = 0; index < GeneratedTrees; index++)
            {
                var ids = new Counter();
                var tree = AGeneratedTree(random, random.Next(1, 6), ids);

                var actual = OutlookOfTheTree(tree);
                var expected = tree.Leaves().Aggregate(CompletionOutlook.NothingLeft, (blended, leaf) => blended.Blend(leaf));

                Assert.That(actual, Is.EqualTo(expected), $"WHAT: tree {index} of seed {Seed} is dated differently from blending everything beneath it. WHY: an item's date must not depend on how many levels or groups sit between it and the Features. HOW: build an upper item's outlook as the blend of its children's outlooks.");
            }
        }

        /// <summary>L8: the Team rule has one owner.</summary>
        [Test]
        public void The_Teams_an_item_names_without_forecast_are_exactly_those_the_forecast_names()
        {
            var random = new Random(Seed);

            for (var index = 0; index < GeneratedFeatures; index++)
            {
                var generated = AGeneratedFeature(random, index + 1);
                var (feature, forecast) = Build(generated);

                var named = ItemOutlook.Of(feature, forecast) is CompletionOutlook.NoForecastOutlook noForecast
                    ? noForecast.Reasons.OfType<NoForecastReason.TeamHasNoForecast>().Select(reason => reason.TeamId).Order().ToList()
                    : [];

                Assert.That(
                    named,
                    Is.EqualTo(forecast.LeafUnitsWithoutForecast(feature.FeatureWork).Order().ToList()),
                    $"WHAT: feature {index} of seed {Seed} ({generated}) names other Teams than the forecast does. WHY: the Team rule has one owner, so the item and its chip never disagree. HOW: name the Teams the item forecast names.");
            }
        }

        /// <summary>L7: the order of the items beneath does not matter. S3 holds the order, grouping, repeat, nothing-left and reasons laws of the blend itself on every outlook.</summary>
        [Test]
        public void The_date_of_an_item_does_not_depend_on_the_order_of_the_items_beneath_it()
        {
            var random = new Random(Seed);

            for (var index = 0; index < GeneratedTrees; index++)
            {
                var tree = AGeneratedTree(random, random.Next(1, 6), new Counter());

                Assert.That(
                    OutlookOfTheTree(Shuffled(tree, random)),
                    Is.EqualTo(OutlookOfTheTree(tree)),
                    $"WHAT: tree {index} of seed {Seed} is dated differently when its items are listed in another order. WHY: the date of an item is its items' outlooks blended, and blending has no order. HOW: blend the outlooks of the items beneath without reading their order.");
            }
        }

        /// <summary>Blending twice changes nothing, and nothing left adds nothing, on the outlook an upper item builds.</summary>
        [Test]
        public void An_item_beneath_counted_twice_or_alongside_an_item_with_nothing_left_changes_no_date()
        {
            var random = new Random(Seed);

            for (var index = 0; index < GeneratedTrees; index++)
            {
                var tree = AGeneratedTree(random, 1, new Counter());
                var children = tree.Features.Select(generated => { var (feature, forecast) = Build(generated); return ItemOutlook.Of(feature, forecast); }).ToList();
                if (children.Count == 0)
                {
                    continue;
                }

                var once = ItemOutlook.OfUpper(tree.Id, tree.Done, children);

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(ItemOutlook.OfUpper(tree.Id, tree.Done, [.. children, .. children]), Is.EqualTo(once), $"Tree {index} of seed {Seed}: the same items counted twice must give the same outlook.");
                    Assert.That(ItemOutlook.OfUpper(tree.Id, tree.Done, [.. children, CompletionOutlook.NothingLeft]), Is.EqualTo(once), $"Tree {index} of seed {Seed}: an item with nothing left must add nothing.");
                }
            }
        }

        /// <summary>An item is never done while a Work Item beneath remains, and every reason beneath is kept and none is added.</summary>
        [Test]
        public void An_item_is_never_done_while_work_remains_beneath_and_keeps_every_reason_beneath()
        {
            var random = new Random(Seed);

            for (var index = 0; index < GeneratedTrees; index++)
            {
                var tree = AGeneratedTree(random, random.Next(1, 6), new Counter());
                var outlook = OutlookOfTheTree(tree);
                var leaves = tree.Leaves().ToList();
                var expectedReasons = leaves.SelectMany(ReasonsOf).ToHashSet();

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(ReasonsOf(outlook), Is.EquivalentTo(expectedReasons), $"WHAT: tree {index} of seed {Seed} keeps other reasons than the ones beneath it. WHY: a reason is never lost and never invented on the way up. HOW: keep every reason of every item beneath.");

                    if (tree.WorkRemainsBeneath())
                    {
                        Assert.That(outlook, Is.Not.EqualTo(CompletionOutlook.NothingLeft), $"WHAT: tree {index} of seed {Seed} is done while a Work Item beneath remains. WHY: an item above the Teams that holds no work of its own must not read as finished. HOW: take its outlook from the items beneath.");
                    }
                }
            }
        }

        [Test]
        public void A_Team_with_nothing_left_and_a_row_without_runs_beside_a_Team_with_work_and_no_row_names_only_the_second()
        {
            var (feature, forecast) = Build(new GeneratedFeature(7, false, [new GeneratedWork(1, 0, []), new GeneratedWork(2, 3, null)]));

            var outlook = ItemOutlook.Of(feature, forecast);

            Assert.That(
                outlook,
                Is.EqualTo(CompletionOutlook.NoForecast([new NoForecastReason.TeamHasNoForecast(2)])),
                "WHAT: the Team with nothing left is named, or the Team with work and no row is not. WHY: a Team is named only when work remains for it and it has no honest forecast row. HOW: name Team 2 alone.");
        }

        [Test]
        public async Task The_wire_carries_the_reasons_and_the_progress_under_the_names_the_page_reads()
        {
            var rows = await WhenTheItemsOfTheProgramAreRead();
            var delivery = await WhenADeliveryHoldingIsRead("EP-92");

            using var row = JsonDocument.Parse(JsonSerializer.Serialize(rows["CH-3"], JsonSerializerOptions.Web));
            using var chip = JsonDocument.Parse(JsonSerializer.Serialize(delivery, JsonSerializerOptions.Web));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(row.RootElement.GetProperty("progressDone").GetInt32(), Is.Zero, "The row must carry progressDone.");
                Assert.That(row.RootElement.GetProperty("progressTotal").GetInt32(), Is.EqualTo(3), "The row must carry progressTotal.");
                var reasons = row.RootElement.GetProperty("outlookReasons").EnumerateArray().ToList();
                var chipReasons = chip.RootElement.GetProperty("outlookReasons").EnumerateArray().ToList();
                Assert.That(reasons, Has.Count.EqualTo(1), "The row of a Change that waits on Comet must carry one reason under outlookReasons.");
                Assert.That(chipReasons, Has.Count.EqualTo(1), "The Delivery must carry its reason under outlookReasons.");
                if (reasons.Count == 1 && chipReasons.Count == 1)
                {
                    Assert.That(reasons[0].GetProperty("kind").GetString(), Is.EqualTo("TeamHasNoForecast"), "A reason must carry its kind as a string.");
                    Assert.That(reasons[0].GetProperty("count").GetInt32(), Is.EqualTo(1), "A reason must carry its count.");
                    Assert.That(reasons[0].GetProperty("names")[0].GetString(), Is.EqualTo("Comet"), "A reason must carry the names the reader may read.");
                    Assert.That(chipReasons[0].GetProperty("kind").GetString(), Is.EqualTo("TeamHasNoForecast"), "The Delivery must carry the same reasons under the same names.");
                }
            }
        }

        // --- Given ---

        private void RegisterTheReads(IServiceCollection services)
        {
            var blackouts = new Mock<IBlackoutPeriodService>();
            blackouts.Setup(service => service.GetEffectiveBlackoutDays(It.IsAny<DateTime>(), It.IsAny<DateTime>())).Returns([]);

            services.AddForecasting();
            services.AddScoped<IDeliveryRepository, DeliveryRepository>();
            services.AddScoped<IFeatureWorkReader, FeatureWorkReader>();
            services.AddScoped<DeliveryContentsReader>();
            services.AddScoped(_ =>
            {
                var ordering = new Mock<IFeatureOrdering>();
                ordering.Setup(order => order.Order(It.IsAny<IEnumerable<Feature>>())).Returns((IEnumerable<Feature> items) => items);
                return ordering.Object;
            });
            services.AddScoped<IFeatureRepository, FeatureRepository>();
            services.AddScoped<IFeatureListReader>(provider => provider.GetRequiredService<IFeatureRepository>());
            services.AddScoped<IDeliveryMetricSnapshotRepository, DeliveryMetricSnapshotRepository>();
            services.AddScoped<DeliveryMetricValuesProjector>();
            services.AddScoped(_ => blackouts.Object);
            services.AddScoped(_ => Mock.Of<IBlockedItemService>());
            services.AddSingleton<ILighthouseClock>(new FakeLighthouseClock(new DateTimeOffset(2026, 10, 2, 9, 0, 0, TimeSpan.Zero)));
            services.AddScoped(_ => UnitsOfTheTeams.Of(teams));
            services.AddScoped(_ => TheReadersRights());
        }

        private TheOrganisation GivenTheDigitalProgramAndTheCheckoutInitiative()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = new WorkTrackingSystemConnection { Name = "Northwind tracker", WorkTrackingSystem = WorkTrackingSystems.Jira };
            context.WorkTrackingSystemConnections.Add(connection);

            var atlas = ATeam("Atlas", connection);
            var borealis = ATeam("Borealis", connection);
            var comet = ATeam("Comet", connection);
            context.Teams.AddRange(atlas, borealis, comet);

            var checkout = AnUpperUnit("Checkout", connection, "Epic");
            var digital = AnUpperUnit("Digital", connection, "Change");
            digital.PlaceOnUpperLevel(LevelId.FromNumber(3));
            context.Portfolios.AddRange(checkout, digital);
            context.SaveChanges();

            var changes = new[]
            {
                AChange("CH-1", "Portal", defaultSize: false, digital),
                AChange("CH-2", "Archive", defaultSize: true, digital),
                AChange("CH-3", "Search", defaultSize: false, digital),
                AChange("CH-4", "Roadmap", defaultSize: false, digital),
                AChange("CH-5", "Billing", defaultSize: false, digital),
            };
            var epics = new[]
            {
                AnEpic("EP-11", "CH-1", done: true, checkout, (atlas, 0, 4)),
                AnEpic("EP-12", "CH-1", done: true, checkout, (atlas, 0, 2)),
                AnEpic("EP-13", "CH-1", done: true, checkout, (atlas, 0, 3)),
                AnEpic("EP-14", "CH-1", done: false, checkout, (atlas, 0, 3)),
                AnEpic("EP-31", "CH-3", done: false, checkout, (comet, 2, 2)),
                AnEpic("EP-32", "CH-3", done: false, checkout, (comet, 2, 2)),
                AnEpic("EP-33", "CH-3", done: false, checkout, (comet, 2, 2)),
                AnEpic("EP-41", "CH-4", done: false, checkout, (atlas, 5, 8)),
                AnEpic("EP-42", "CH-4", done: false, checkout, (borealis, 3, 6)),
                AnEpic("EP-43", "CH-4", done: false, checkout, (atlas, 2, 2)),
                AnEpic("EP-51", "CH-5", done: false, checkout),
                AnEpic("EP-52", "CH-5", done: false, checkout),
                AnEpic("EP-53", "CH-5", done: false, checkout, (comet, 1, 1)),
                AnEpic("EP-91", string.Empty, done: false, checkout),
                AnEpic("EP-92", string.Empty, done: false, checkout, (comet, 4, 4)),
            };
            context.Features.AddRange(changes);
            context.Features.AddRange(epics);
            context.SaveChanges();
            StoredItemHolders.GiveEachClaimedItemItsHolderNow(context);

            var byReference = changes.Concat(epics).ToDictionary(item => item.ReferenceId, item => item.Id);
            context.Set<WhenForecast>().AddRange(
                ACompletionForecast(Id(epics, "EP-41"), atlas.Id, 5, AtlasRuns),
                ACompletionForecast(Id(epics, "EP-42"), borealis.Id, 3, BorealisRuns),
                ACompletionForecast(Id(epics, "EP-43"), atlas.Id, 2, AtlasQuickRuns));
            context.SaveChanges();

            teams = [atlas, borealis, comet];

            return new TheOrganisation(checkout.Id, digital.Id, byReference);
        }

        // --- When ---

        private async Task<Dictionary<string, FeatureListRowDto>> WhenTheItemsOfTheProgramAreRead()
            => await RowsOf(organisation.Digital, [.. organisation.Items.Where(item => item.Key.StartsWith("CH-", StringComparison.Ordinal)).Select(item => item.Value)]);

        private async Task<Dictionary<string, FeatureListRowDto>> WhenTheItemsOfTheInitiativeAreRead()
            => await RowsOf(organisation.Checkout, [.. organisation.Items.Where(item => item.Key.StartsWith("EP-", StringComparison.Ordinal)).Select(item => item.Value)]);

        private async Task<DeliveryWithLikelihoodDto> WhenADeliveryHoldingIsRead(params string[] epics)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var delivery = new Delivery("Q4 release", TwentyFiveDaysOn, organisation.Checkout);
            delivery.ReplaceFeatures(epics.Select(epic => organisation.Items[epic]));
            context.Deliveries.Add(delivery);
            context.SaveChanges();

            var service = TheDeliveryService(scope.ServiceProvider);
            var answer = (OkObjectResult)await service.GetByUpperUnit(organisation.Checkout);

            return ((PortfolioDeliveriesDto)answer.Value!).Active.Single();
        }

        // The Delivery service of the product, built as the host builds it; what a read of the Deliveries does not use is a double.
        private static DeliveriesController TheDeliveryService(IServiceProvider services)
        {
            var constructor = typeof(DeliveriesController).GetConstructors().Single();
            var arguments = constructor.GetParameters()
                .Select(parameter => services.GetService(parameter.ParameterType) ?? ADoubleOf(parameter.ParameterType, services))
                .ToArray();

            return (DeliveriesController)constructor.Invoke(arguments);
        }

        private static object ADoubleOf(Type type, IServiceProvider services)
            => type.IsInterface || type.IsAbstract
                ? ((Mock)Activator.CreateInstance(typeof(Mock<>).MakeGenericType(type))!).Object
                : ActivatorUtilities.CreateInstance(services, type);

        private async Task<Dictionary<string, FeatureListRowDto>> RowsOf(int unitId, int[] itemIds)
        {
            using var scope = harness.NewScope();
            var services = scope.ServiceProvider;

            var read = await TheFeatureListService(services).ForUpperUnitAsync(new ClaimsPrincipal(), unitId, CancellationToken.None);
            var list = await ActivatorUtilities.CreateInstance<FeatureListRows>(services).Of(read);

            return list.Features.Where(row => itemIds.Contains(row.Id)).ToDictionary(row => row.ReferenceId);
        }

        private static IWorkOnFeatures NoOneIsAtWork()
        {
            var metrics = new Mock<IWorkOnFeatures>();
            metrics.Setup(service => service.InProgressReferences(It.IsAny<Team>(), It.IsAny<DateTime>())).Returns([]);
            return metrics.Object;
        }

        // The unit feature list service of the product; the order, the moves and the Teams' active work are doubles that allow everything.
        private static FeatureListService TheFeatureListService(IServiceProvider services)
        {
            var listReader = services.GetRequiredService<IFeatureListReader>();
            var rights = services.GetRequiredService<IRbacAdministrationService>();
            var positions = new Mock<IFeaturePositionMap>();
            positions.Setup(map => map.GetAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new Dictionary<int, int>());
            var moves = new Mock<IFeatureMoveAuthorization>();
            moves.Setup(authorization => authorization.GetVerdictsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IReadOnlyCollection<Feature>>(), It.IsAny<ISet<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IReadOnlyCollection<Feature> requested, ISet<int> _, CancellationToken _) => requested.ToDictionary(feature => feature.Id, _ => FeatureMoveVerdict.Allowed));
            var decision = new DependencyDecision(new DependencyHonourPolicy(), Mock.Of<ILicenseService>(licence => licence.CanUsePremiumFeatures()));
            var units = services.GetRequiredService<IUnitReader>();

            return new FeatureListService(
                listReader,
                rights,
                positions.Object,
                moves.Object,
                new FeatureDependencyRendering(listReader, rights, decision, services.GetRequiredService<IItemForecastReader>()),
                new FeatureListActiveWork(NoOneIsAtWork(), rights, services.GetRequiredService<ILighthouseClock>(), units),
                new FeatureListOwners(units));
        }

        // The reader may read every unit and every Team, or every Team but Comet.
        private IRbacAdministrationService TheReadersRights()
        {
            var rights = new Mock<IRbacAdministrationService>();
            rights.Setup(service => service.GetReadableTeamIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IEnumerable<int> asked, CancellationToken _) =>
                    [.. asked.Where(id => theReaderMayReadComet || id != teams.Single(team => team.Name == "Comet").Id)]);
            rights.Setup(service => service.GetReadableUpperUnitIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IEnumerable<int> asked, CancellationToken _) => [.. asked]);
            return rights.Object;
        }

        // --- Then ---

        private static void ThenTheProgressIs(FeatureListRowDto row, int done, int total)
            => Assert.That(
                (row.ProgressDone, row.ProgressTotal),
                Is.EqualTo((done, total)),
                $"WHAT: {row.ReferenceId} shows {row.ProgressDone} of {row.ProgressTotal} as its progress, expected {done} of {total}. WHY: progress counts the items one level below, and Work Items only on the level right above the Teams; none shows as a dash. HOW: count the done and the total of the items beneath.");

        private static void ThenTheReasonsAre(FeatureListRowDto row, params (string Kind, int Count, string[] Names)[] expected)
            => ThenTheReasonsAre(row.OutlookReasons, expected);

        private static void ThenTheReasonsAre(DeliveryWithLikelihoodDto delivery, params (string Kind, int Count, string[] Names)[] expected)
            => ThenTheReasonsAre(delivery.OutlookReasons, expected);

        private static void ThenTheReasonsAre(IEnumerable<OutlookReasonDto> reasons, params (string Kind, int Count, string[] Names)[] expected)
            => Assert.That(
                reasons.Select(reason => (reason.Kind, reason.Count, string.Join("|", reason.Names.Order()))),
                Is.EquivalentTo(expected.Select(reason => (reason.Kind, reason.Count, string.Join("|", reason.Names.Order())))),
                "WHAT: the reasons there is no date differ from the expected ones, one entry per kind with the number of distinct items or Teams and the Team names the reader may read. WHY: the Cannot forecast chip lists every reason, and the item row and the Delivery must tell the same story. HOW: take every reason from the one item outlook, group it by kind and name only readable Teams.");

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

        private static Feature AChange(string reference, string name, bool defaultSize, Portfolio unit)
        {
            var change = AnItem(reference, name, string.Empty, done: false, "Change");
            change.IsUsingDefaultFeatureSize = defaultSize;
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

        // --- Generated trees and Features ---

        private static CompletionOutlook OutlookOfTheTree(GeneratedItem item)
        {
            var children = item.Features.Count > 0
                ? item.Features.Select(generated => { var (feature, forecast) = Build(generated); return ItemOutlook.Of(feature, forecast); })
                : item.Upper.Select(OutlookOfTheTree);

            return ItemOutlook.OfUpper(item.Id, item.Done, [.. children]);
        }

        private static GeneratedItem Shuffled(GeneratedItem item, Random random)
            => item with
            {
                Features = [.. item.Features.OrderBy(_ => random.Next())],
                Upper = [.. item.Upper.Select(child => Shuffled(child, random)).OrderBy(_ => random.Next())],
            };

        private static IEnumerable<NoForecastReason> ReasonsOf(CompletionOutlook outlook)
            => outlook is CompletionOutlook.NoForecastOutlook noForecast ? noForecast.Reasons : [];

        private static GeneratedItem AGeneratedTree(Random random, int depth, Counter ids)
        {
            var id = ids.NextUpperId();
            var done = random.Next(2) == 0;

            if (depth == 1)
            {
                return new GeneratedItem(id, done, [.. Enumerable.Range(0, random.Next(0, 7)).Select(_ => AGeneratedFeature(random, ids.NextFeatureId()))], []);
            }

            return new GeneratedItem(id, done, [], [.. Enumerable.Range(0, random.Next(0, 4)).Select(_ => AGeneratedTree(random, depth - 1, ids))]);
        }

        private static GeneratedFeature AGeneratedFeature(Random random, int id)
        {
            var finished = random.Next(5) == 0;
            var teams = Enumerable.Range(1, 4).Where(_ => random.Next(2) == 0).ToList();
            var work = teams.Select(teamId =>
            {
                var remaining = random.Next(0, 6);
                var rowKind = random.Next(3);
                var histogram = rowKind switch
                {
                    0 => Histograms[random.Next(Histograms.Length)],
                    1 => [],
                    _ => null,
                };
                return new GeneratedWork(teamId, remaining, histogram);
            }).ToList();

            return new GeneratedFeature(id, finished, work);
        }

        private static (Feature Feature, ItemForecast Forecast) Build(GeneratedFeature generated)
        {
            var feature = new Feature(new WorkItemBase
            {
                ReferenceId = $"F-{generated.Id}",
                Name = $"Feature {generated.Id}",
                Type = "Epic",
                State = generated.Finished ? "Done" : "In Progress",
                StateCategory = generated.Finished ? StateCategories.Done : StateCategories.Doing,
            }, [])
            {
                Id = generated.Id,
            };

            foreach (var work in generated.Work)
            {
                feature.AddOrUpdateWorkForTeam(new Team { Id = work.TeamId, Name = $"Team {work.TeamId}" }, work.Remaining, work.Remaining + 2);
            }

            var forecast = new ItemForecast(
                generated.Id,
                [.. generated.Work.Where(work => work.Histogram is not null).Select(work => new WhenForecast(work.Histogram!)
                {
                    FeatureId = generated.Id,
                    TeamId = work.TeamId,
                    NumberOfItems = work.Remaining,
                    HasSufficientData = true,
                })],
                []);

            return (feature, forecast);
        }

        private sealed record TheOrganisation(int Checkout, int Digital, Dictionary<string, int> Items);

        private sealed record GeneratedWork(int TeamId, int Remaining, Dictionary<int, int>? Histogram)
        {
            public override string ToString() => $"Team {TeamId} with {Remaining} left, " + (Histogram is null ? "no row" : Histogram.Count == 0 ? "a row without runs" : "a forecast");
        }

        private sealed record GeneratedFeature(int Id, bool Finished, IReadOnlyList<GeneratedWork> Work)
        {
            public override string ToString() => $"Feature {Id}{(Finished ? " finished" : string.Empty)} ({string.Join(", ", Work)})";
        }

        private sealed record GeneratedItem(int Id, bool Done, IReadOnlyList<GeneratedFeature> Features, IReadOnlyList<GeneratedItem> Upper)
        {
            public bool WorkRemainsBeneath()
                => Features.Any(generated => generated.Work.Any(work => work.Remaining > 0)) || Upper.Any(child => child.WorkRemainsBeneath());

            /// <summary>What every Feature beneath adds, and a childless item what it adds itself, gathered by a plain walk.</summary>
            public IEnumerable<CompletionOutlook> Leaves()
            {
                if (Features.Count == 0 && Upper.Count == 0)
                {
                    yield return Done ? CompletionOutlook.NothingLeft : CompletionOutlook.NoForecast([new NoForecastReason.ItemHasNoChildren(Id)]);
                    yield break;
                }

                foreach (var generated in Features)
                {
                    var (feature, forecast) = Build(generated);
                    yield return ItemOutlook.Of(feature, forecast);
                }

                foreach (var leaf in Upper.SelectMany(child => child.Leaves()))
                {
                    yield return leaf;
                }
            }
        }

        private sealed class Counter
        {
            private int upper = 1000;

            private int feature;

            public int NextUpperId() => ++upper;

            public int NextFeatureId() => ++feature;
        }
    }
}
