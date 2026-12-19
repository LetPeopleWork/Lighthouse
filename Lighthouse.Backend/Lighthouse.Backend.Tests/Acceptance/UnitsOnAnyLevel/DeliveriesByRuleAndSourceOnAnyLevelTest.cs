using System.Security.Claims;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models.DeliverySources;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.WorkItemRules;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.Promises;
using Lighthouse.Backend.Modules.Promises.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Modules.WorkItems.Adapters.Persistence;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Implementation.Seeding;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.Acceptance.OneStructure;
using Lighthouse.Backend.Tests.Architecture;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.UnitsOnAnyLevel
{
    /// <summary>
    /// A person sets up Deliveries by rule and Deliveries that follow a Release on a unit above the Teams, on any level, with
    /// today's screens. The Digital Program, on the level above the Checkout Initiative, holds Changes; the Checkout
    /// Initiative holds the Epics beneath them. Every Change and Epic of a Rollout carries the word Rollout in its name, so a
    /// rule or a Release that reads the Initiative's items instead of the Program's would show up. The Jira Release 'Q4' tags
    /// two Changes of the Program, one Epic of the Initiative and one item nobody tracks. The scenarios drive the refresh's
    /// rule and Release passes and the routes of the rule editor and the Release picker, in-process with no web host.
    /// </summary>
    [TestFixture]
    public class DeliveriesByRuleAndSourceOnAnyLevelTest
    {
        private const string ReleaseSource = "jira-release";

        private const string TheRelease = "Q4";

        private static readonly DateTime TheReleaseDate = new(2026, 10, 27, 0, 0, 0, DateTimeKind.Utc);

        private static readonly DateTime TheDeliveryDate = new(2026, 10, 27, 0, 0, 0, DateTimeKind.Utc);

        private static readonly string[] TheProgramsRolloutChanges = ["CH-ROLL-A", "CH-ROLL-B"];

        private static readonly LevelId Programs = LevelId.FromNumber(3);

        private readonly List<string> releaseMembers = [];

        private readonly Mock<ILicenseService> licence = new();

        private ServicePortHarness harness = null!;

        private TheOrganisation organisation = null!;

        [SetUp]
        public async Task GiveTheScenarioItsOwnInstallation()
        {
            releaseMembers.Clear();
            releaseMembers.AddRange(["CH-ROLL-A", "CH-ROLL-B", "EP-ROLL", "OTHER-9"]);
            licence.Reset();
            licence.Setup(service => service.CanUsePremiumFeatures()).Returns(true);

            harness = new ServicePortHarness(RegisterWhatTheDeliveriesUse);
            organisation = await GivenTheDigitalProgramAboveTheCheckoutInitiative();
        }

        [TearDown]
        public void RemoveTheScenariosDatabase() => harness.Dispose();

        [Test]
        public async Task A_Delivery_by_rule_on_a_Program_holds_the_Program_s_own_matching_Changes_and_follows_them_as_they_come_and_go()
        {
            await GivenARuleDelivery(organisation.Digital, "Rollouts", "Rollout");
            GivenAChangeJoinedTheProgram("CH-ROLL-C", "Rollout C");
            GivenAnItemLeftTheProgram("CH-ROLL-B");

            await WhenTheProgramIsRefreshed();

            await ThenTheDeliveryHolds(organisation.Digital, "Rollouts", "CH-ROLL-A", "CH-ROLL-C");
        }

        [Test]
        public async Task A_Delivery_following_a_Release_on_a_Program_holds_only_the_Changes_of_the_Program_the_Release_tags()
        {
            await GivenAReleaseDelivery(organisation.Digital);
            GivenAnItemLeftTheProgram("CH-ROLL-B");

            await WhenTheProgramIsRefreshed();

            await ThenTheDeliveryHolds(organisation.Digital, "Release Q4", "CH-ROLL-A");
        }

        [Test]
        public async Task The_rule_editor_of_a_Program_tries_a_rule_on_the_Program_s_own_items_and_never_those_of_the_Initiative_below()
        {
            var matching = await WhenTheRuleIsTried(organisation.Digital, "Rollout");

            Assert.That(
                matching.Select(item => item.ReferenceId),
                Is.EquivalentTo(TheProgramsRolloutChanges),
                "WHAT: the rule 'name contains Rollout' tried on the Program matches other items than the Program's own two Changes. WHY: the rule editor of a unit on any level above the Teams reads that unit's own items, and the number in its route names the Program, not the Initiative. HOW: resolve the route's number to the upper unit of any level and match its own items.");
        }

        [Test]
        public async Task The_Release_picker_of_a_Program_previews_the_Release_with_the_Program_s_own_tagged_Changes_only()
        {
            var preview = await WhenTheReleaseIsPreviewed(organisation.Digital);

            Assert.That(
                preview.Features.Select(item => item.ReferenceId),
                Is.EquivalentTo(TheProgramsRolloutChanges),
                "WHAT: the preview of the Release on the Program shows other items than the Program's two tagged Changes, which would include the tagged Epic of the Initiative or the item nobody tracks. WHY: the Release picker of a unit on any level above the Teams narrows the Release to that unit's own items. HOW: resolve the route's number to the upper unit of any level and narrow the Release's members to its items.");
        }

        [Test]
        public void The_rule_editor_offers_its_fields_for_a_Program_by_the_Program_s_number()
        {
            var answer = WhenTheRuleFieldsAreRead(organisation.Digital);

            Assert.That(
                answer,
                Is.InstanceOf<OkObjectResult>(),
                $"WHAT: the rule editor's fields for the Program answered {answer}. WHY: a unit on any level above the Teams has the rule editor. HOW: resolve the route's number to the upper unit of any level.");
        }

        [Test]
        public void The_Release_picker_lists_the_Releases_the_connection_offers_for_a_Program_by_the_Program_s_number()
        {
            var answer = WhenTheReleaseSourcesAreRead(organisation.Digital);

            Assert.That(
                (answer as OkObjectResult)?.Value,
                Is.InstanceOf<List<DeliverySourceDto>>().With.Count.EqualTo(1),
                $"WHAT: the Release picker's sources for the Program answered {answer}. WHY: a unit on any level above the Teams follows Releases of its connection. HOW: resolve the route's number to the upper unit of any level.");
        }

        [Test]
        public async Task The_rule_editor_says_Unit_with_its_number_was_not_found_when_no_unit_has_that_number()
        {
            var answer = await WhenTheRuleIsTriedOnTheUnit(organisation.NoSuchUnit, "Rollout");

            ThenTheAnswerIsNotFound(answer, $"Unit with ID {organisation.NoSuchUnit} not found");
        }

        [Test]
        public async Task The_Release_picker_says_Unit_with_its_number_was_not_found_when_no_unit_has_that_number()
        {
            var answer = await WhenTheReleaseIsPreviewedOnTheUnit(organisation.NoSuchUnit);

            ThenTheAnswerIsNotFound(answer, $"Unit with ID {organisation.NoSuchUnit} not found");
        }

        [Test]
        public async Task The_Release_picker_names_no_Portfolio_or_upper_unit_when_the_connection_offers_no_such_Release_source()
        {
            var answer = await WhenTheOptionsOfASourceTheConnectionDoesNotOfferAreRead(organisation.Digital);

            var text = (answer as ObjectResult)?.Value?.ToString() ?? string.Empty;
            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer, Is.InstanceOf<NotFoundObjectResult>(), $"WHAT: asking for the Releases of a source the connection does not offer answered {answer}. WHY: a source the connection does not offer is not found. HOW: refuse it as not found.");
                Assert.That(
                    text,
                    Does.Contain($"{organisation.Digital}").And.Contain("jira-unknown").And.Not.Contain("Portfolio").And.Not.Contain("upper unit"),
                    $"WHAT: the refusal reads '{text}'. WHY: the person reading it sees the unit by its number and never an old or internal word such as Portfolio or upper unit. HOW: name the unit as 'Unit with ID {{number}}'.");
            }
        }

        [Test]
        public void The_rule_editor_fields_say_Unit_with_its_number_was_not_found_when_no_unit_has_that_number()
        {
            var answer = WhenTheRuleFieldsAreRead(organisation.NoSuchUnit);

            ThenTheAnswerIsNotFound(answer, $"Unit with ID {organisation.NoSuchUnit} not found");
        }

        [Test]
        public async Task A_Delivery_following_a_Release_the_connection_does_not_offer_is_refused_naming_the_Program_by_its_number_and_the_Release_source()
        {
            var answer = await WhenADeliveryFollowingASourceTheConnectionDoesNotOfferIsAdded(organisation.Digital);

            ThenTheAnswerIsNotFound(answer, $"Unit with ID {organisation.Digital} offers no delivery source called 'jira-unknown'");
        }

        [Test]
        public async Task A_free_user_refused_a_second_Delivery_on_a_Program_is_told_the_limit_in_the_Program_level_s_own_word()
        {
            licence.Setup(service => service.CanUsePremiumFeatures()).Returns(false);
            await GivenAHandMadeDelivery(organisation.Digital, "First", "CH-ROLL-A");

            var second = await WhenAHandMadeDeliveryIsAdded(organisation.Digital, "Second", "CH-ROLL-B");

            var text = (second as ObjectResult)?.Value?.ToString() ?? string.Empty;
            using (Assert.EnterMultipleScope())
            {
                Assert.That((second as ObjectResult)?.StatusCode, Is.EqualTo(StatusCodes403), $"WHAT: the second Delivery of a free user on the Program answered {second}. WHY: a free user holds one Delivery per unit. HOW: refuse the second with 403.");
                Assert.That(
                    text,
                    Does.Contain("per program").IgnoreCase.And.Not.Contain("portfolio").IgnoreCase.And.Not.Contain("upper unit").IgnoreCase,
                    $"WHAT: the limit reads '{text}'. WHY: the unit is called by its level's own word of the organisation's Terminology, here Program, never the old word Portfolio and never the internal word upper unit. HOW: take the word from the level of the unit the Delivery is added on.");
            }
        }

        // --- Given ---

        private const int StatusCodes403 = 403;

        private void RegisterWhatTheDeliveriesUse(IServiceCollection services)
        {
            UnitServicesAsTheProductBuildsThem.Register(services, [], new QueueThatRunsAtOnce(), new UnitEventsSeen(), new ForecastsAskedFor());
            services.AddForecasting();
            services.AddLeafCapacity();
            services.AddDefaultSizeGuess();
            services.AddForecastFingerprint();
            UpgradeFixture.RegisterTheForecastingInstallation(services, new DateOnly(2026, 12, 1));
            services.AddPromises();
            services.AddScoped<IFeatureRepository, FeatureRepository>();
            services.AddScoped<IDeliveryMetricSnapshotRepository, DeliveryMetricSnapshotRepository>();
            services.AddScoped(_ => Mock.Of<IBlockedItemService>());
            services.AddScoped(_ => licence.Object);
            services.AddScoped(_ => TheRights());
            services.AddScoped(_ => TheConnectors());
            services.AddSingleton<ILighthouseClock>(new FakeLighthouseClock(new DateTimeOffset(2026, 10, 2, 9, 0, 0, TimeSpan.Zero)));
        }

        private static IRbacAdministrationService TheRights()
        {
            var rights = new Mock<IRbacAdministrationService>();
            rights.Setup(service => service.CanSatisfyRequirementAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<RbacGuardRequirement>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);
            return rights.Object;
        }

        // The tracker is the only thing doubled: it offers the Jira Release source and answers a Release with the items it tags now.
        private IWorkTrackingConnectorFactory TheConnectors()
        {
            var connector = new Mock<IWorkTrackingConnector>();
            var releases = connector.As<IDeliverySourceProvider>();
            releases.Setup(provider => provider.AvailableSources(It.IsAny<WorkTrackingSystemConnection>()))
                .Returns([new DeliverySourceDescriptor(ReleaseSource, "Jira releases")]);
            releases.Setup(provider => provider.ResolveMany(It.IsAny<WorkTrackingSystemConnection>(), ReleaseSource, It.IsAny<IReadOnlyList<string>>(), It.IsAny<DeliverySourceSweepPurpose>()))
                .ReturnsAsync((WorkTrackingSystemConnection _, string _, IReadOnlyList<string> references, DeliverySourceSweepPurpose _) =>
                    (IReadOnlyDictionary<string, DeliverySourceResolution>)references.ToDictionary(
                        reference => reference,
                        reference => (DeliverySourceResolution)new DeliverySourceResolution.Resolved(new DeliverySourceSnapshot($"Release {reference}", TheReleaseDate, [.. releaseMembers]))));

            var factory = new Mock<IWorkTrackingConnectorFactory>();
            factory.Setup(connectors => connectors.GetWorkTrackingConnector(It.IsAny<WorkTrackingSystems>())).Returns(connector.Object);
            return factory.Object;
        }

        private async Task<TheOrganisation> GivenTheDigitalProgramAboveTheCheckoutInitiative()
        {
            using (var installing = harness.NewScope())
            {
                UpgradeFixture.WriteTheInstallation(installing.ServiceProvider, new DateOnly(2026, 12, 1));
            }

            using (var starting = harness.NewScope())
            {
                await starting.ServiceProvider.GetRequiredService<TerminologySeeder>().Seed();
                foreach (var seeder in starting.ServiceProvider.GetServices<ISeeder>())
                {
                    await seeder.Seed();
                }

                var outcome = await starting.ServiceProvider.GetRequiredService<ILevelAdministration>().AddLevelOnTop(new LevelNames("Program", "Programs", "Change", "Changes"));
                Assert.That(outcome, Is.InstanceOf<LevelWriteOutcome.Done>(), $"a level of Programs must be added on top before the scenario's step; the add answered {outcome}");
            }

            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = context.WorkTrackingSystemConnections.Single(candidate => candidate.Name == "letpeoplework.atlassian.net");
            var checkout = context.Portfolios.Single(unit => unit.Name == "Checkout");
            var digital = AnUpperUnit("Digital", connection, "Change");
            digital.PlaceOnUpperLevel(Programs);
            context.Portfolios.Add(digital);
            context.SaveChanges();

            context.Features.AddRange(
                AnItem("CH-ROLL-A", "Rollout A", "Change", digital),
                AnItem("CH-ROLL-B", "Rollout B", "Change", digital),
                AnItem("CH-CLEAN", "Cleanup", "Change", digital),
                AnItem("EP-ROLL", "Rollout Epic", "Epic", checkout));
            context.SaveChanges();
            StoredItemHolders.GiveEachClaimedItemItsHolderNow(context);

            return new TheOrganisation(checkout.Id, digital.Id, NoSuchUnit: 9999, connection.Id);
        }

        private async Task GivenARuleDelivery(int unit, string name, string nameContains)
        {
            using var scope = harness.NewScope();
            var request = new UpdateDeliveryRequest
            {
                Name = name,
                Date = TheDeliveryDate,
                FeatureIds = [],
                SelectionMode = DeliverySelectionMode.RuleBased,
                Mode = "all",
                Rules = [new WorkItemRuleCondition { FieldKey = "feature.name", Operator = RuleOperators.Contains, Value = nameContains }],
            };

            ThenTheSaveSucceeded(await TheDeliveryService(scope.ServiceProvider).CreateDelivery(unit, request));
        }

        private async Task GivenAReleaseDelivery(int unit)
        {
            using var scope = harness.NewScope();
            var request = new UpdateDeliveryRequest
            {
                Name = "ignored",
                Date = TheDeliveryDate,
                FeatureIds = [],
                SelectionMode = DeliverySelectionMode.SourceBound,
                SourceKey = ReleaseSource,
                SourceReference = TheRelease,
            };

            ThenTheSaveSucceeded(await TheDeliveryService(scope.ServiceProvider).CreateDelivery(unit, request));
        }

        private async Task GivenAHandMadeDelivery(int unit, string name, string item)
            => ThenTheSaveSucceeded(await WhenAHandMadeDeliveryIsAdded(unit, name, item));

        private void GivenAChangeJoinedTheProgram(string reference, string name)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var digital = context.Portfolios.Single(unit => unit.Id == organisation.Digital);
            context.Features.Add(AnItem(reference, name, "Change", digital));
            context.SaveChanges();
            StoredItemHolders.GiveEachClaimedItemItsHolderNow(context);
        }

        private void GivenAnItemLeftTheProgram(string reference)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            context.Features.Remove(context.Features.Single(item => item.ReferenceId == reference));
            context.SaveChanges();
            releaseMembers.Remove(reference);
        }

        // --- When ---

        // The rule pass and the Release pass of the unit's refresh, then the one save, in the order the refresh runs them.
        private async Task WhenTheProgramIsRefreshed()
        {
            using var scope = harness.NewScope();
            var services = scope.ServiceProvider;
            var units = services.GetRequiredService<IUnitReader>();
            var program = units.FindUpperUnit(organisation.Digital)!;
            var connection = services.GetRequiredService<IConnectionReader>().Find(program.WorkTrackingSystemConnectionId)!;
            var deliveries = services.GetRequiredService<IDeliveryRepository>().GetRecordableByUpperUnit(program.Id);

            services.GetRequiredService<IDeliveryRuleService>().RecomputeRuleBasedDeliveries(program, connection, deliveries);
            await services.GetRequiredService<IDeliverySourceSyncService>().ResyncSourceBoundDeliveries(program, connection, deliveries);

            Assert.That(await services.GetRequiredService<IDeliveryRepository>().TrySaveRecomputedDeliveries(), Is.True, "The refresh of the Program could not save its Deliveries.");
        }

        private async Task<List<FeatureDto>> WhenTheRuleIsTried(int unit, string nameContains)
        {
            var answer = await WhenTheRuleIsTriedOnTheUnit(unit, nameContains);
            Assert.That(answer, Is.InstanceOf<OkObjectResult>(), $"Trying the rule on unit {unit} answered {answer}.");
            return (List<FeatureDto>)((OkObjectResult)answer).Value!;
        }

        private async Task<IActionResult> WhenTheRuleIsTriedOnTheUnit(int unit, string nameContains)
        {
            using var scope = harness.NewScope();
            return await TheRuleRoutes(scope.ServiceProvider).Validate(unit, new ValidateDeliveryRulesRequest
            {
                Mode = "all",
                Rules = [new WorkItemRuleCondition { FieldKey = "feature.name", Operator = RuleOperators.Contains, Value = nameContains }],
            });
        }

        private IActionResult WhenTheRuleFieldsAreRead(int unit)
        {
            using var scope = harness.NewScope();
            return TheRuleRoutes(scope.ServiceProvider).GetSchema(unit);
        }

        private IActionResult WhenTheReleaseSourcesAreRead(int unit)
        {
            using var scope = harness.NewScope();
            return TheSourceRoutes(scope.ServiceProvider).GetDeliverySources(unit);
        }

        private async Task<DeliverySourcePreviewDto> WhenTheReleaseIsPreviewed(int unit)
        {
            var answer = await WhenTheReleaseIsPreviewedOnTheUnit(unit);
            Assert.That(answer, Is.InstanceOf<OkObjectResult>(), $"Previewing the Release on unit {unit} answered {answer}.");
            return (DeliverySourcePreviewDto)((OkObjectResult)answer).Value!;
        }

        private async Task<IActionResult> WhenTheReleaseIsPreviewedOnTheUnit(int unit)
        {
            using var scope = harness.NewScope();
            return await TheSourceRoutes(scope.ServiceProvider).Preview(unit, ReleaseSource, new PreviewDeliverySourceRequest { SourceReference = TheRelease });
        }

        private async Task<IActionResult> WhenTheOptionsOfASourceTheConnectionDoesNotOfferAreRead(int unit)
        {
            using var scope = harness.NewScope();
            return await TheSourceRoutes(scope.ServiceProvider).GetOptions(unit, "jira-unknown");
        }

        private async Task<IActionResult> WhenADeliveryFollowingASourceTheConnectionDoesNotOfferIsAdded(int unit)
        {
            using var scope = harness.NewScope();
            return await TheDeliveryService(scope.ServiceProvider).CreateDelivery(unit, new UpdateDeliveryRequest
            {
                Name = "ignored",
                Date = TheDeliveryDate,
                FeatureIds = [],
                SelectionMode = DeliverySelectionMode.SourceBound,
                SourceKey = "jira-unknown",
                SourceReference = TheRelease,
            });
        }

        private async Task<IActionResult> WhenAHandMadeDeliveryIsAdded(int unit, string name, string item)
        {
            using var scope = harness.NewScope();
            var featureId = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Features.Single(feature => feature.ReferenceId == item).Id;
            return await TheDeliveryService(scope.ServiceProvider).CreateDelivery(unit, new UpdateDeliveryRequest
            {
                Name = name,
                Date = TheDeliveryDate,
                FeatureIds = [featureId],
                SelectionMode = DeliverySelectionMode.Manual,
            });
        }

        // --- Then ---

        private Task ThenTheDeliveryHolds(int unit, string name, params string[] items)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var delivery = scope.ServiceProvider.GetRequiredService<IDeliveryRepository>().GetByUpperUnit(unit).Single(candidate => candidate.Name == name);
            var held = context.Features.Where(feature => delivery.FeatureIds.Contains(feature.Id)).Select(feature => feature.ReferenceId).ToList();

            Assert.That(
                held,
                Is.EquivalentTo(items),
                $"WHAT: the Delivery '{name}' holds [{string.Join(", ", held)}] after the Program's refresh, expected [{string.Join(", ", items)}]. WHY: a Delivery by rule or from a Release on a unit above the Teams holds exactly that unit's own matching items, as on the level of the Initiatives, and an item that left the unit leaves the Delivery. HOW: match and narrow the Delivery's items to the items the Delivery's own unit holds.");
            return Task.CompletedTask;
        }

        private static void ThenTheSaveSucceeded(IActionResult answer)
            => Assert.That(answer, Is.InstanceOf<OkResult>(), $"WHAT: adding the Delivery answered {answer} ({(answer as ObjectResult)?.Value}). WHY: a Delivery can be added on a unit on any level above the Teams. HOW: store the Delivery with the level of the unit it is added on.");

        private static void ThenTheAnswerIsNotFound(IActionResult answer, string text)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer, Is.InstanceOf<NotFoundObjectResult>(), $"WHAT: asking for a unit that does not exist answered {answer}. WHY: a number no unit has is not found. HOW: answer not found.");
                Assert.That(
                    (answer as ObjectResult)?.Value,
                    Is.EqualTo(text),
                    $"WHAT: the refusal for a unit that does not exist reads '{(answer as ObjectResult)?.Value}', expected '{text}'. WHY: the person sees the unit by its number in the same words on every screen, and never an old name such as Portfolio. HOW: name the missing unit as 'Unit with ID {{number}} not found'.");
            }
        }

        // --- The routes as the product builds them ---

        private static DeliveriesController TheDeliveryService(IServiceProvider services) => BuiltAsTheHostBuildsIt<DeliveriesController>(services);

        private static DeliveryRulesController TheRuleRoutes(IServiceProvider services) => BuiltAsTheHostBuildsIt<DeliveryRulesController>(services);

        private static DeliverySourcesController TheSourceRoutes(IServiceProvider services) => BuiltAsTheHostBuildsIt<DeliverySourcesController>(services);

        private static T BuiltAsTheHostBuildsIt<T>(IServiceProvider services)
        {
            var constructor = typeof(T).GetConstructors().Single();
            var arguments = constructor.GetParameters()
                .Select(parameter => WhatTheContainerBuilds(services, parameter.ParameterType) ?? ADoubleOf(parameter.ParameterType))
                .ToArray();

            return (T)constructor.Invoke(arguments);
        }

        private static object? WhatTheContainerBuilds(IServiceProvider services, Type type)
        {
            try
            {
                return services.GetService(type);
            }
            catch (InvalidOperationException)
            {
                return null;
            }
        }

        private static object ADoubleOf(Type type) => ((Mock)Activator.CreateInstance(typeof(Mock<>).MakeGenericType(type))!).Object;

        // --- Fixture builders ---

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

        private static Feature AnItem(string reference, string name, string type, Portfolio unit)
        {
            var item = new Feature(new WorkItemBase
            {
                ReferenceId = reference,
                Name = name,
                Type = type,
                ParentReferenceId = string.Empty,
                State = "In Progress",
                StateCategory = StateCategories.Doing,
                Order = reference,
            }, []);
            item.UpperUnits.Add(unit);
            return item;
        }

        private sealed record TheOrganisation(int Checkout, int Digital, int NoSuchUnit, int Connection);
    }
}
