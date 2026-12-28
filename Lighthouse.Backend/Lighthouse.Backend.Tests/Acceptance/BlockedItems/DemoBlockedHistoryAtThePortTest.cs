using System.Text.Json;
using Lighthouse.Backend.Cache;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.AppSettings;
using Lighthouse.Backend.Models.WorkItemRules;
using Lighthouse.Backend.Modules.FlowMetrics;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Application.Policies;
using Lighthouse.Backend.Modules.OrganisationSetup;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using NUnit.Framework;

namespace Lighthouse.Backend.Tests.Acceptance.BlockedItems
{
    /// <summary>
    /// The blocked history a demo unit is given when it is refreshed, asked for with no web host, over a real
    /// database that checks its foreign keys.
    /// </summary>
    [TestFixture]
    public class DemoBlockedHistoryAtThePortTest
    {
        private ServicePortHarness harness = null!;
        private DateTime today;

        [SetUp]
        public void SetUp()
        {
            harness = new ServicePortHarness(RegisterWhatTheDemoHistoryReadsAndWrites);

            using var scope = harness.NewScope();
            today = scope.ServiceProvider.GetRequiredService<ILighthouseClock>().TodayAsUtcMidnight;
        }

        [TearDown]
        public void TearDown() => harness.Dispose();

        [Test]
        public async Task A_refreshed_demo_upper_unit_gains_backdated_blocked_spells()
        {
            var upperUnit = GivenAnUpperUnitWhoseRulesBlockAState(isDemo: true);
            GivenTwoBlockedItems(upperUnit);

            await WhenTheUpperUnitIsRefreshed(upperUnit);

            var spells = SpellsOfUpperUnits(upperUnit);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(spells, Has.Count.EqualTo(2), "one backdated spell per blocked demo item");
                Assert.That(spells.TrueForAll(spell => spell.EnteredAt.Date <= today && spell.EnteredAt.Date >= today.AddDays(-15)), Is.True,
                    $"the spells spread across the demo history window: {string.Join(", ", spells.Select(spell => spell.EnteredAt))}");
            }
        }

        [Test]
        public async Task Refreshing_a_demo_upper_unit_twice_adds_no_blocked_spell()
        {
            var upperUnit = GivenAnUpperUnitWhoseRulesBlockAState(isDemo: true);
            GivenTwoBlockedItems(upperUnit);

            await WhenTheUpperUnitIsRefreshed(upperUnit);
            var afterTheFirstRefresh = SpellsOfUpperUnits(upperUnit);
            await WhenTheUpperUnitIsRefreshed(upperUnit);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(afterTheFirstRefresh, Is.Not.Empty, "the first refresh must write spells for a second one to leave alone");
                Assert.That(SpellsOfUpperUnits(upperUnit), Has.Count.EqualTo(afterTheFirstRefresh.Count));
            }
        }

        [Test]
        public async Task No_backdated_spell_starts_before_its_item_was_started()
        {
            var upperUnit = GivenAnUpperUnitWhoseRulesBlockAState(isDemo: true);
            GivenBlockedItem(upperUnit, "DEMO-YOUNG", startedDate: today.AddDays(-3));

            await WhenTheUpperUnitIsRefreshed(upperUnit);

            var spells = SpellsOfUpperUnits(upperUnit);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(spells, Is.Not.Empty);
                Assert.That(spells.TrueForAll(spell => spell.EnteredAt.Date >= today.AddDays(-3)), Is.True,
                    $"no spell may predate its item's start: {string.Join(", ", spells.Select(spell => spell.EnteredAt))}");
            }
        }

        [Test]
        public async Task A_past_day_of_a_demo_upper_unit_lists_the_items_blocked_then()
        {
            var upperUnit = GivenAnUpperUnitWhoseRulesBlockAState(isDemo: true);
            GivenTwoBlockedItems(upperUnit);

            await WhenTheUpperUnitIsRefreshed(upperUnit);

            Assert.That(ReferencesBlockedYesterday<Portfolio>(upperUnit), Is.Not.Empty,
                "a backdated bar must drill into the items blocked that day");
        }

        [Test]
        public async Task A_non_demo_upper_unit_gains_no_blocked_spells()
        {
            var upperUnit = GivenAnUpperUnitWhoseRulesBlockAState(isDemo: false);
            GivenTwoBlockedItems(upperUnit);

            await WhenTheUpperUnitIsRefreshed(upperUnit);

            Assert.That(SpellsOfUpperUnits(upperUnit), Is.Empty);
        }

        [Test]
        public async Task A_leaf_item_sharing_an_id_with_a_blocked_demo_item_reads_not_blocked_on_a_past_day()
        {
            var upperUnit = GivenAnUpperUnitWhoseRulesBlockAState(isDemo: true);
            var (leafUnit, leafItem) = GivenALeafItemThatWasNeverBlockedSharingAnIdWithABlockedItem(upperUnit);

            await WhenTheUpperUnitIsRefreshed(upperUnit);

            using var scope = harness.NewScope();
            var readings = scope.ServiceProvider.GetRequiredService<IBlockedHistoryQuery>()
                .InProgressAsOf(Read<Team>(scope, leafUnit), today.AddDays(-1));

            Assert.That(readings.Select(reading => (reading.Item.ReferenceId, reading.IsBlocked)), Is.EqualTo(new[] { (leafItem, false) }),
                "a demo item's blocked history must not reach a leaf item that has the same number");
        }

        [Test]
        public async Task The_past_day_of_a_leaf_unit_leaves_out_an_id_shared_with_a_blocked_demo_item()
        {
            var upperUnit = GivenAnUpperUnitWhoseRulesBlockAState(isDemo: true);
            var (leafUnit, leafItem) = GivenALeafItemThatWasNeverBlockedSharingAnIdWithABlockedItem(upperUnit);

            await WhenTheUpperUnitIsRefreshed(upperUnit);

            Assert.That(ReferencesBlockedYesterday<Team>(leafUnit), Has.No.Member(leafItem));
        }

        [Test]
        public async Task Backdated_counts_are_stored_even_when_a_demo_item_shares_its_id_with_no_leaf_item()
        {
            var upperUnit = GivenAnUpperUnitWhoseRulesBlockAState(isDemo: true);
            GivenALeafItemThatWasNeverBlocked(GivenALeafUnit(), "WI-1");
            GivenTwoBlockedItems(upperUnit);

            await WhenTheUpperUnitIsRefreshed(upperUnit);

            using var scope = harness.NewScope();
            var days = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().BlockedCountSnapshots
                .Where(snapshot => snapshot.OwnerId == upperUnit && snapshot.OwnerType == OwnerType.Portfolio)
                .Select(snapshot => snapshot.RecordedAt)
                .ToList();

            Assert.That(days.Exists(day => day < DateOnly.FromDateTime(today)), Is.True,
                "a write that no leaf item can carry would stop the backfill before the counts are saved");
        }

        [Test]
        public async Task The_blocked_trend_of_a_demo_upper_unit_shows_its_backdated_history()
        {
            var upperUnit = GivenAnUpperUnitWhoseRulesBlockAState(isDemo: true);
            GivenALeafItemThatWasNeverBlockedSharingAnIdWithABlockedItem(upperUnit);

            await WhenTheUpperUnitIsRefreshed(upperUnit);

            using var scope = harness.NewScope();
            var unit = UnitId.Of(Read<Portfolio>(scope, upperUnit));
            var history = scope.ServiceProvider.GetRequiredService<IBlockedHistoryQuery>()
                .CountHistory(unit, DateOnly.FromDateTime(today.AddDays(-15)), DateOnly.FromDateTime(today));

            Assert.That(history.Any(point => point.BlockedCount > 0 && point.Day < DateOnly.FromDateTime(today)), Is.True,
                "the trend must keep its backdated history");
        }

        private static void RegisterWhatTheDemoHistoryReadsAndWrites(IServiceCollection services)
        {
            services.AddSingleton<Cache<string, object>>();
            services.AddScoped<IWorkItemRepository, WorkItemRepository>();
            services.AddScoped<IWorkItemStateTransitionRepository, WorkItemStateTransitionRepository>();
            services.AddScoped<IFeatureRepository, FeatureRepository>();
            services.AddScoped<IFeatureStateTransitionRepository, FeatureStateTransitionRepository>();
            services.AddScoped<IWorkItemBlockedTransitionRepository, WorkItemBlockedTransitionRepository>();
            services.AddScoped<IFeatureBlockedTransitionRepository, FeatureBlockedTransitionRepository>();
            services.AddOrganisationSetup();
            services.AddWorkItems();
            services.AddFlowMetrics();
            services.AddScoped<DemoBlockedHistoryBackfillHandler>();
            services.AddScoped(_ => Mock.Of<IAppSettingService>(settings =>
                settings.GetFeatureRefreshSettings() == new RefreshSettings { Interval = 60 }
                && settings.GetTeamDataRefreshSettings() == new RefreshSettings { Interval = 60 }));
        }

        private int GivenAnUpperUnitWhoseRulesBlockAState(bool isDemo)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

            var connection = new WorkTrackingSystemConnection { Name = "Upper unit connection", WorkTrackingSystem = WorkTrackingSystems.Jira };
            connection.Options.Add(new WorkTrackingSystemConnectionOption
            {
                Key = CsvWorkTrackingOptionNames.SynthesizeStateJourneyForDemo,
                Value = isDemo ? bool.TrueString : bool.FalseString,
            });

            var upperUnit = new Portfolio
            {
                Name = "Upper unit",
                StoredOn = connection,
                DoneItemsCutoffDays = 365,
                ToDoStates = ["New"],
                DoingStates = ["In Progress", "Blocked"],
                DoneStates = ["Done"],
                BlockedRuleSetJson = JsonSerializer.Serialize(new WorkItemRuleSet
                {
                    Mode = WorkItemRuleSet.ModeOr,
                    Conditions = [new WorkItemRuleCondition { FieldKey = "feature.state", Operator = RuleOperators.Equals, Value = "Blocked" }],
                }),
            };

            context.Portfolios.Add(upperUnit);
            context.SaveChanges();

            return upperUnit.Id;
        }

        private void GivenTwoBlockedItems(int upperUnitId)
        {
            GivenBlockedItem(upperUnitId, "DEMO-1", startedDate: today.AddDays(-30));
            GivenBlockedItem(upperUnitId, "DEMO-2", startedDate: today.AddDays(-30));
        }

        private int GivenBlockedItem(int upperUnitId, string referenceId, DateTime startedDate)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

            var item = new Feature
            {
                ReferenceId = referenceId,
                Name = referenceId,
                Type = "Epic",
                State = "Blocked",
                StateCategory = StateCategories.Doing,
                CreatedDate = today.AddDays(-60),
                StartedDate = startedDate,
                CurrentStateEnteredAt = today.AddDays(-10),
                Order = referenceId,
            };
            item.IsHeldBy(Read<Portfolio>(scope, upperUnitId));
            context.Features.Add(item);
            context.SaveChanges();
            StoredItemHolders.GiveEachClaimedItemItsHolderNow(context);

            return item.Id;
        }

        private int GivenALeafUnit()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

            var leafUnit = new Team
            {
                Name = "Leaf unit",
                StoredOn = new WorkTrackingSystemConnection { Name = "Leaf unit connection", WorkTrackingSystem = WorkTrackingSystems.Jira },
                ToDoStates = ["New"],
                DoingStates = ["In Progress", "Blocked"],
                DoneStates = ["Done"],
            };

            context.Teams.Add(leafUnit);
            context.SaveChanges();

            return leafUnit.Id;
        }

        private int GivenALeafItemThatWasNeverBlocked(int leafUnitId, string referenceId)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var leafUnit = Read<Team>(scope, leafUnitId);

            var item = new WorkItem
            {
                Team = leafUnit,
                TeamId = leafUnit.Id,
                ReferenceId = referenceId,
                Name = referenceId,
                Type = "Story",
                State = "In Progress",
                StateCategory = StateCategories.Doing,
                CreatedDate = today.AddDays(-60),
                StartedDate = today.AddDays(-30),
                CurrentStateEnteredAt = today.AddDays(-10),
                Order = referenceId,
            };
            context.WorkItems.Add(item);
            context.SaveChanges();

            return item.Id;
        }

        private (int LeafUnitId, string LeafItem) GivenALeafItemThatWasNeverBlockedSharingAnIdWithABlockedItem(int upperUnitId)
        {
            var leafUnitId = GivenALeafUnit();
            var leafItemId = GivenALeafItemThatWasNeverBlocked(leafUnitId, "WI-1");
            var blockedItemId = GivenBlockedItem(upperUnitId, "DEMO-1", startedDate: today.AddDays(-30));

            Assert.That(blockedItemId, Is.EqualTo(leafItemId), "the scenario needs a blocked item and a leaf item with the same number");

            return (leafUnitId, "WI-1");
        }

        private async Task WhenTheUpperUnitIsRefreshed(int upperUnitId)
        {
            using var scope = harness.NewScope();
            var handler = scope.ServiceProvider.GetRequiredService<DemoBlockedHistoryBackfillHandler>();

            await handler.HandleAsync(new UnitItemsRefreshed(upperUnitId), CancellationToken.None);
        }

        private List<FeatureBlockedTransition> SpellsOfUpperUnits(int upperUnitId)
        {
            using var scope = harness.NewScope();
            return
            [
                .. scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().FeatureBlockedTransitions
                    .Where(spell => spell.PortfolioId == upperUnitId),
            ];
        }

        private List<string> ReferencesBlockedYesterday<TUnit>(int unitId)
            where TUnit : Unit
        {
            using var scope = harness.NewScope();
            var readings = scope.ServiceProvider.GetRequiredService<IBlockedHistoryQuery>()
                .BlockedItemsAt(Read<TUnit>(scope, unitId), DateOnly.FromDateTime(today.AddDays(-1)));

            return [.. readings.Select(reading => reading.Item.ReferenceId)];
        }

        private static TUnit Read<TUnit>(IServiceScope scope, int unitId)
            where TUnit : Unit
        {
            var units = scope.ServiceProvider.GetRequiredService<IUnitReader>();
            Unit? unit = typeof(TUnit) == typeof(Team) ? units.FindTeam(unitId) : units.FindUpperUnit(unitId);

            return unit as TUnit ?? throw new InvalidOperationException($"Unit {unitId} is not stored.");
        }
    }
}
