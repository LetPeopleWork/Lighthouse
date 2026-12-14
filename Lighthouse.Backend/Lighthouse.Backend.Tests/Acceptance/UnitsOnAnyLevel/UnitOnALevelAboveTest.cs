using System.Reflection;
using System.Security.Claims;
using Lighthouse.Backend.API;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Services.Implementation.Seeding;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.Acceptance.OneStructure;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.UnitsOnAnyLevel
{
    /// <summary>
    /// A unit is created on any level above the Teams, also on a third or fourth level: it takes its number from the
    /// one counter of all levels, is listed on its own level only, refreshes from Jira or Azure DevOps and then holds
    /// the items of its level that its query returns. Its address is checked with the rights of an upper unit, as a
    /// unit on the second level is.
    ///
    /// The installation is the upgrade fixture's: Teams called Squads (Payments on Jira among them), Initiatives
    /// Checkout on Jira and Roadmap on Azure DevOps, and a level of Programs, whose items are Changes, added on top.
    /// </summary>
    [TestFixture]
    public class UnitOnALevelAboveTest
    {
        private const string Jira = "letpeoplework.atlassian.net";

        private const string AzureDevOps = "dev.azure.com/letpeoplework";

        private const string Payments = "Payments";

        private const string Digital = "Digital";

        private const string Platform = "Platform";

        private const string Growth = "Growth";

        private const int AnUpperUnitNumber = 12;

        private static readonly DateOnly Today = new(2026, 12, 1);

        private static readonly LevelId TheLeaf = LevelId.Team;

        private static readonly LevelId Initiatives = LevelId.Portfolio;

        private static readonly LevelId Programs = LevelId.FromNumber(3);

        private static readonly LevelId ValueStreams = LevelId.FromNumber(4);

        private static readonly LevelNames ProgramNames = new("Program", "Programs", "Change", "Changes");

        private static readonly LevelNames ValueStreamNames = new("Value Stream", "Value Streams", "Capability", "Capabilities");

        private ServicePortHarness harness = null!;

        [SetUp]
        public void SetUp()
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
        }

        [TearDown]
        public void TearDown() => harness.Dispose();

        [Test]
        public async Task A_unit_created_on_the_third_level_takes_the_next_number_of_all_levels_and_is_listed_on_that_level_only()
        {
            await GivenTheInstallationHasProgramsOnTop();
            var numbersHeld = await NumbersHeldOnTheLowerLevels();
            var initiativesBefore = await UnitsOn(Initiatives);

            var outcome = await WhenAUnitIsCreatedOn(Programs, Digital, Jira, TrackerRecords.CheckoutQuery, "Change");

            using var _ = Assert.EnterMultipleScope();
            var created = ThenTheUnitIsSavedOn(Programs, outcome);
            Assert.That(created.Number, Is.GreaterThan(numbersHeld.Max()),
                $"WHAT: the Program took number {created.Number}, while the Squads and Initiatives hold [{string.Join(", ", numbersHeld)}]. WHY: one counter numbers "
                + "the units of every level, so no number is held twice and code that still passes a bare number cannot reach the wrong unit. HOW: take the number "
                + "from the one counter, as a new Initiative does.");
            ThenTheUnitsAre(Programs, await UnitsOn(Programs), new UnitView(created, Digital, ConnectionNamed(Jira)));
            ThenTheUnitsAre(Initiatives, await UnitsOn(Initiatives), [.. initiativesBefore]);
        }

        [Test]
        public async Task A_Program_on_Jira_lists_the_Changes_its_query_returns_after_its_refresh_and_holds_no_work_of_a_Squad()
        {
            await GivenTheInstallationHasProgramsOnTop();
            await GivenPaymentsHasRefreshed();
            await GivenAUnitWasCreatedOn(Programs, Digital, Jira, TrackerRecords.CheckoutQuery, "Change");

            await WhenTheUnitIsRefreshed(Digital);

            using var _ = Assert.EnterMultipleScope();
            ThenTheItemsAre(Digital, await ItemsOf(Digital), "PAY-101");
            ThenNoSquadWorksOnTheItemsOf(Digital, await SquadsWorkingOnTheItemsOf(Digital));
        }

        [Test]
        public async Task A_Program_on_Azure_DevOps_lists_the_items_of_its_level_that_its_query_returns_after_its_refresh()
        {
            await GivenTheInstallationHasProgramsOnTop();
            await GivenAUnitWasCreatedOn(Programs, Platform, AzureDevOps, TrackerRecords.RoadmapQuery, "Feature");

            await WhenTheUnitIsRefreshed(Platform);

            ThenTheItemsAre(Platform, await ItemsOf(Platform), "4202");
        }

        [Test]
        public async Task A_unit_on_a_fourth_level_is_listed_on_that_level_and_lists_the_items_of_its_level_after_its_refresh()
        {
            await GivenTheInstallationHasProgramsOnTop();
            await GivenALevelWasAddedAbove(Programs, ValueStreamNames);
            await GivenJiraTicks(ValueStreams, "Story");
            var created = await GivenAUnitWasCreatedOn(ValueStreams, Growth, Jira, TrackerRecords.CheckoutQuery, "Story");

            await WhenTheUnitIsRefreshed(Growth);

            using var _ = Assert.EnterMultipleScope();
            ThenTheUnitsAre(ValueStreams, await UnitsOn(ValueStreams), new UnitView(created, Growth, ConnectionNamed(Jira)));
            ThenTheItemsAre(Growth, await ItemsOf(Growth), "PAY-103");
        }

        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        public async Task A_person_with_the_right_to_read_upper_units_opens_a_unit_on_any_level_above_the_Squads(int level)
        {
            var check = TheRightsCheckOfOpeningAUnit();

            var answer = await WhenTheRightsAreChecked(check, level, RbacGuardRequirement.PortfolioRead, granted: true);

            Assert.That(answer, Is.Null,
                $"WHAT: opening unit {AnUpperUnitNumber} on level {level} with the right to read it answered {answer?.GetType().Name}. WHY: until rules per level exist, "
                + "every level above the Squads is checked with the rights of an upper unit. HOW: map each level above the first to the upper-unit form of the right.");
        }

        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        public async Task A_person_without_the_right_to_read_upper_units_finds_no_unit_on_any_level_above_the_Squads(int level)
        {
            var check = TheRightsCheckOfOpeningAUnit();

            var answer = await WhenTheRightsAreChecked(check, level, RbacGuardRequirement.PortfolioRead, granted: false);

            Assert.That(answer, Is.InstanceOf<NotFoundResult>(),
                $"WHAT: opening unit {AnUpperUnitNumber} on level {level} without the right to read it answered {answer?.GetType().Name ?? "allowed"}. WHY: a unit "
                + "the person may not read is not shown, so that it is not even known to exist. HOW: check the upper-unit read right and answer not found when it is refused.");
        }

        [TestCase(3, true)]
        [TestCase(3, false)]
        [TestCase(4, true)]
        [TestCase(4, false)]
        public async Task Adding_a_unit_on_a_level_above_the_Initiatives_takes_the_right_to_create_upper_units(int level, bool granted)
        {
            var check = TheRightsCheckOfAddingAUnit();

            var answer = await WhenTheRightsAreChecked(check, level, RbacGuardRequirement.CanCreatePortfolio, granted);

            Assert.That(answer?.GetType().Name ?? "allowed", Is.EqualTo(granted ? "allowed" : nameof(ForbidResult)),
                $"WHAT: adding a unit on level {level} {(granted ? "with" : "without")} the right to create upper units answered {answer?.GetType().Name ?? "allowed"}. "
                + "WHY: the Add button of every level above the Squads creates an upper unit, and a refusal must say it is forbidden, not that the level is missing. "
                + "HOW: map the create right of each level above the first to the right to create upper units.");
        }

        // --- Given ---

        /// <summary>The upgraded installation with a level of Programs on top; Jira ticks Change and Azure DevOps Feature for the Programs.</summary>
        private async Task GivenTheInstallationHasProgramsOnTop()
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

            await GivenALevelWasAddedAbove(Initiatives, ProgramNames);
            await GivenJiraTicks(Programs, "Change");
            await GivenTheTypesTicked(AzureDevOps, new Dictionary<LevelId, IReadOnlyList<string>>
            {
                [TheLeaf] = ["User Story", "Bug"],
                [Initiatives] = ["Epic"],
                [Programs] = ["Feature"],
            });
        }

        private Task GivenJiraTicks(LevelId level, string type)
        {
            var ticked = new Dictionary<LevelId, IReadOnlyList<string>>
            {
                [TheLeaf] = ["User Story", "Bug"],
                [Initiatives] = ["Epic"],
                [Programs] = ["Change"],
            };
            ticked[level] = [type];
            return GivenTheTypesTicked(Jira, ticked);
        }

        private async Task GivenTheTypesTicked(string connection, Dictionary<LevelId, IReadOnlyList<string>> typesByLevel)
        {
            using var scope = harness.NewScope();
            await scope.ServiceProvider.GetRequiredService<IConnectionMappingStore>()
                .Save(ConnectionMapping.From(ConnectionNamed(connection), typesByLevel), CancellationToken.None);
        }

        private async Task GivenALevelWasAddedAbove(LevelId below, LevelNames names)
        {
            using var scope = harness.NewScope();
            var outcome = await scope.ServiceProvider.GetRequiredService<ILevelAdministration>().AddLevelAbove(below, names);
            Assert.That(outcome, Is.InstanceOf<LevelWriteOutcome.Done>(), $"a level of {names.UnitPlural} must be added above {below} before the scenario's step; the add answered {outcome}");
        }

        private async Task GivenPaymentsHasRefreshed()
        {
            using var scope = harness.NewScope();
            var team = scope.ServiceProvider.GetRequiredService<IRepository<Team>>().GetAll().Single(candidate => candidate.Name == Payments);
            await scope.ServiceProvider.GetRequiredService<ITeamDataService>().UpdateTeamData(team.OnItsConnection());
        }

        private async Task<UnitId> GivenAUnitWasCreatedOn(LevelId level, string name, string connection, string query, string type)
            => ThenTheUnitIsSavedOn(level, await WhenAUnitIsCreatedOn(level, name, connection, query, type));

        // --- When ---

        private async Task<UnitSaveOutcome> WhenAUnitIsCreatedOn(LevelId level, string name, string connection, string query, string type)
        {
            var unit = new Portfolio
            {
                Name = name,
                WorkTrackingSystemConnectionId = ConnectionNamed(connection),
                DataRetrievalValue = query,
                WorkItemTypes = [type],
                ToDoStates = ["To Do"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
            };
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<IUnitLifecycle>().CreateUpperUnit(level, unit, CancellationToken.None);
        }

        private async Task WhenTheUnitIsRefreshed(string name)
        {
            using var scope = harness.NewScope();
            var upperUnits = scope.ServiceProvider.GetRequiredService<IRepository<Portfolio>>();
            await scope.ServiceProvider.GetRequiredService<IUpperUnitRefresh>().UpdateFeaturesForPortfolio(upperUnits.GetAll().Single(candidate => candidate.Name == name).OnItsConnection());
            await upperUnits.Save();
        }

        private static async Task<IActionResult?> WhenTheRightsAreChecked(RbacGuardAttribute check, int level, RbacGuardRequirement upperUnitRight, bool granted)
        {
            var rights = new Mock<IRbacAdministrationService>();
            rights.Setup(service => service.CanSatisfyRequirementAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<RbacGuardRequirement>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);
            rights.Setup(service => service.CanSatisfyRequirementAsync(It.IsAny<ClaimsPrincipal>(), upperUnitRight, It.IsIn<int?>(AnUpperUnitNumber, null), It.IsAny<CancellationToken>()))
                .ReturnsAsync(granted);
            var context = ARequestTo(level, rights.Object);

            await check.OnAuthorizationAsync(context);

            return context.Result;
        }

        // --- Then ---

        private static UnitId ThenTheUnitIsSavedOn(LevelId level, UnitSaveOutcome outcome)
        {
            Assert.That(outcome is UnitSaveOutcome.UnitSaved saved ? (LevelId?)saved.Unit.Level : null, Is.EqualTo(level),
                $"WHAT: creating a unit on level {level} answered {outcome}. WHY: a unit can be created on any level the organization has above the Squads, and it "
                + "is named by that level and its number. HOW: create the upper unit on the given level and answer UnitSaved with the unit's level and number.");
            return outcome is UnitSaveOutcome.UnitSaved unitSaved ? unitSaved.Unit : default;
        }

        private static void ThenTheUnitsAre(LevelId level, IReadOnlyList<UnitView> units, params UnitView[] expected)
            => Assert.That(units, Is.EqualTo(expected),
                $"WHAT: level {level} lists [{string.Join("; ", units)}], expected [{string.Join("; ", expected)}]. WHY: each level lists the units created on it and "
                + "no other, so a Program never shows among the Initiatives. HOW: list the units by the level they were created on.");

        private static void ThenTheItemsAre(string unit, IReadOnlyList<string> items, params string[] expected)
            => Assert.That(items, Is.EqualTo(expected),
                $"WHAT: {unit} holds [{string.Join(", ", items)}] after its refresh, expected [{string.Join(", ", expected)}]. WHY: a unit on any level above the "
                + "Squads refreshes from its tracker and holds the items of its level that its query returns. HOW: refresh the units of every upper level "
                + "by the query and the types they were created with.");

        private static void ThenNoSquadWorksOnTheItemsOf(string unit, IReadOnlyList<string> work)
            => Assert.That(work, Is.Empty,
                $"WHAT: the items of {unit} hold work of [{string.Join("; ", work)}]. WHY: only items right above the Squads count their work per Squad; an item "
                + "on a higher level would otherwise be counted twice. HOW: write no per-Squad work for items of a unit off the second place.");

        // --- Reading ---

        private async Task<IReadOnlyList<UnitView>> UnitsOn(LevelId level)
        {
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<IUnitDirectory>().UnitsOn(level, CancellationToken.None);
        }

        private async Task<IReadOnlyList<int>> NumbersHeldOnTheLowerLevels()
            => [.. (await UnitsOn(TheLeaf)).Concat(await UnitsOn(Initiatives)).Select(unit => unit.Id.Number)];

        private async Task<IReadOnlyList<string>> ItemsOf(string name)
        {
            using var scope = harness.NewScope();
            var unit = scope.ServiceProvider.GetRequiredService<IRepository<Portfolio>>().GetAll().Single(candidate => candidate.Name == name);
            return [.. scope.ServiceProvider.GetRequiredService<IFeatureRepository>().EveryFeatureOfPortfolio(unit.Id)
                .Select(item => item.ReferenceId).Order(StringComparer.Ordinal)];
        }

        private async Task<IReadOnlyList<string>> SquadsWorkingOnTheItemsOf(string name)
        {
            using var scope = harness.NewScope();
            var services = scope.ServiceProvider;
            var unit = services.GetRequiredService<IRepository<Portfolio>>().GetAll().Single(candidate => candidate.Name == name);
            var ids = services.GetRequiredService<IFeatureRepository>().EveryFeatureOfPortfolio(unit.Id).Select(item => item.Id).ToList();
            var items = await services.GetRequiredService<IFeatureWorkReader>().FeaturesWithTheirWork(ids);
            return [.. items.SelectMany(item => item.FeatureWork.Select(work => $"{item.ReferenceId}: Squad {work.TeamId}"))];
        }

        private int ConnectionNamed(string name)
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().WorkTrackingSystemConnections.Single(connection => connection.Name == name).Id;
        }

        private static RbacGuardAttribute TheRightsCheckOfOpeningAUnit() => RightsCheckOf(typeof(UnitController), nameof(UnitController.Get));

        private static RbacGuardAttribute TheRightsCheckOfAddingAUnit() => RightsCheckOf(typeof(UnitsController), nameof(UnitsController.Create));

        private static RbacGuardAttribute RightsCheckOf(Type controller, string action)
            => controller.GetMethod(action)?.GetCustomAttribute<RbacGuardAttribute>()
                ?? throw new InvalidOperationException($"{controller.Name}.{action} carries no rights check to ask.");

        private static AuthorizationFilterContext ARequestTo(int level, IRbacAdministrationService rights)
        {
            var services = new ServiceCollection();
            services.AddSingleton(rights);
            var httpContext = new DefaultHttpContext
            {
                RequestServices = services.BuildServiceProvider(),
                User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", "auth0|someone")], "TestAuth")),
            };
            var routeData = new RouteData();
            routeData.Values["levelId"] = level;
            routeData.Values["unitId"] = AnUpperUnitNumber;
            return new AuthorizationFilterContext(new ActionContext(httpContext, routeData, new ActionDescriptor()), []);
        }
    }
}
