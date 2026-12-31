using System.Text.Json;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Modules.FlowMetrics.Adapters.Persistence;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.AppSettings;
using Lighthouse.Backend.Models.Staleness;
using Lighthouse.Backend.Models.WorkItemRules;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application
{
    /// <summary>
    /// What the staleness rule is handed for the items in progress of a unit: the unit's own thresholds, the state
    /// and the blocked spell of the day asked about. The thresholds themselves are pinned on the policy.
    /// </summary>
    public class StaleWorkInProgressTest
    {
        private const string Review = "Review";

        private const string Doing = "In Progress";

        private ServicePortHarness harness = null!;

        private DateOnly pastDay;

        [SetUp]
        public void SetUp()
        {
            harness = new ServicePortHarness(services =>
            {
                services.AddMetricsServices();
                services.AddScoped(_ => Mock.Of<IFeatureRepository>());
                services.AddScoped(_ => RefreshSettingsOfUnits());
                services.AddScoped<IWorkItemBlockedTransitionRepository, WorkItemBlockedTransitionRepository>();
                services.AddScoped<IFeatureBlockedTransitionRepository, FeatureBlockedTransitionRepository>();
                services.AddScoped<IBlockedCountSnapshotRepository, BlockedCountSnapshotRepository>();
                services.AddScoped<LeafUnitBlockedHistory>();
                services.AddScoped<UpperUnitBlockedHistory>();
                services.AddScoped<IBlockedHistoryQuery, BlockedHistoryQuery>();
            });
            pastDay = DateOnly.FromDateTime(TestToday.FrozenNow.UtcDateTime).AddDays(-30);
        }

        [TearDown]
        public void TearDown() => harness.Dispose();

        [Test]
        public void A_leaf_units_past_day_judges_each_item_in_the_state_and_blocked_spell_of_that_day()
        {
            var leafUnit = Store(new Team { Name = "Payments", StoredOn = Connection(), DoingStates = [Doing, Review], StalenessThresholdDays = 5, BlockedStalenessThresholdDays = 3 });
            var moved = Store(Item<WorkItem>("STORY-1", Review, EnteredDaysBefore(-1), item => item.TeamId = leafUnit.Id));
            Store(new WorkItemStateTransition { WorkItemId = moved.Id, FromState = "New", ToState = Doing, TransitionedAt = EnteredDaysBefore(12) });
            Store(new WorkItemStateTransition { WorkItemId = moved.Id, FromState = Doing, ToState = Review, TransitionedAt = EnteredDaysBefore(-1) });
            var blocked = Store(Item<WorkItem>("STORY-2", Doing, EnteredDaysBefore(12), item => item.TeamId = leafUnit.Id));
            Store(new WorkItemBlockedTransition { WorkItemId = blocked.Id, EnteredAt = EnteredDaysBefore(4) });

            var judged = JudgedOn(pastDay, context => context.Teams.Single().OnAConnectionWithoutDefaults(), out var writes);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(judged["STORY-1"], Is.EqualTo(new[] { new StaleReason(StaleReasonKind.TimeInState, 12, Doing) }));
                Assert.That(judged["STORY-2"], Is.EqualTo(new[]
                {
                    new StaleReason(StaleReasonKind.BlockedDuration, 4, null),
                    new StaleReason(StaleReasonKind.TimeInStateWhileBlocked, 12, Doing),
                }));
                Assert.That(writes.StatementsThatWrote, Is.Empty, "A read only answers.");
            }
        }

        [Test]
        public void Todays_read_judges_an_item_by_the_thresholds_of_its_unit()
        {
            var leafUnit = Store(new Team { Name = "Payments", StoredOn = Connection(), DoingStates = [Doing], StalenessThresholdDays = 5, BlockedStalenessThresholdDays = 3 });
            var today = DateOnly.FromDateTime(TestToday.FrozenNow.UtcDateTime);
            Store(Item<WorkItem>("STORY-1", Doing, today.AddDays(-11).ToDateTime(new TimeOnly(12, 0), DateTimeKind.Utc), item => item.TeamId = leafUnit.Id));

            var judged = JudgedOn(today, context => context.Teams.Single().OnAConnectionWithoutDefaults(), out _);

            Assert.That(judged["STORY-1"], Is.EqualTo(new[] { new StaleReason(StaleReasonKind.TimeInState, 12, Doing) }));
        }

        [Test]
        public void Todays_read_judges_a_blocked_item_from_the_start_of_its_block()
        {
            var leafUnit = Store(new Team { Name = "Payments", StoredOn = Connection(), DoingStates = [Doing], BlockedStalenessThresholdDays = 3, BlockedRuleSetJson = BlockedInDoing() });
            var today = DateOnly.FromDateTime(TestToday.FrozenNow.UtcDateTime);
            DateTime DaysAgo(int days) => today.AddDays(1 - days).ToDateTime(new TimeOnly(12, 0), DateTimeKind.Utc);
            var blockedForLong = Store(Item<WorkItem>("STORY-1", Doing, DaysAgo(30), item => item.TeamId = leafUnit.Id));
            var blockedYesterday = Store(Item<WorkItem>("STORY-2", Doing, DaysAgo(30), item => item.TeamId = leafUnit.Id));
            Store(new WorkItemBlockedTransition { WorkItemId = blockedForLong.Id, EnteredAt = DaysAgo(4) });
            Store(new WorkItemBlockedTransition { WorkItemId = blockedYesterday.Id, EnteredAt = DaysAgo(2) });

            var judged = JudgedOn(today, context => context.Teams.Single().OnAConnectionWithoutDefaults(), out _);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(judged["STORY-1"], Is.EqualTo(new[] { new StaleReason(StaleReasonKind.BlockedDuration, 4, null) }));
                Assert.That(judged["STORY-2"], Is.Empty, "30 days in the state are not 30 days blocked.");
            }
        }

        private static string BlockedInDoing()
            => JsonSerializer.Serialize(new WorkItemRuleSet
            {
                Mode = WorkItemRuleSet.ModeOr,
                Conditions = [new WorkItemRuleCondition { FieldKey = "workitem.state", Operator = RuleOperators.Equals, Value = Doing }],
            });

        private static IAppSettingService RefreshSettingsOfUnits()
        {
            var settings = new Mock<IAppSettingService>();
            settings.SetReturnsDefault(new RefreshSettings { Interval = 60, RefreshAfter = 60, StartDelay = 1 });
            return settings.Object;
        }

        private Dictionary<string, IReadOnlyList<StaleReason>> JudgedOn(DateOnly day, Func<LighthouseAppContext, UnitOnItsConnection> asked, out WritesSeen writes)
        {
            using var scope = harness.NewScope();
            var services = scope.ServiceProvider;
            var unit = asked(services.GetRequiredService<LighthouseAppContext>());
            var reader = services.GetRequiredService<ItemListReader>();
            List<(WorkItemBase Item, FlowItem Row)> rows = [];

            writes = harness.Writes.During(() => rows = [.. reader.InProgressOn(unit, day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc))]);

            return rows.ToDictionary(row => row.Row.ReferenceId, row => row.Row.Staleness!.Reasons);
        }

        private DateTime EnteredDaysBefore(int days) => pastDay.AddDays(-(days - 1)).ToDateTime(new TimeOnly(12, 0), DateTimeKind.Utc);

        private static WorkTrackingSystemConnection Connection() => new() { Name = Guid.NewGuid().ToString("N"), WorkTrackingSystem = WorkTrackingSystems.Jira };

        private TItem Item<TItem>(string referenceId, string state, DateTime enteredState, Action<TItem> place)
            where TItem : WorkItemBase, new()
        {
            var item = new TItem
            {
                ReferenceId = referenceId,
                Name = referenceId,
                Type = "Story",
                State = state,
                StateCategory = StateCategories.Doing,
                Order = referenceId,
                CreatedDate = EnteredDaysBefore(40),
                StartedDate = EnteredDaysBefore(20),
                CurrentStateEnteredAt = enteredState,
            };
            place(item);

            return item;
        }

        private TStored Store<TStored>(TStored stored)
            where TStored : class
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            context.Add(stored);
            context.SaveChanges();

            return stored;
        }
    }
}
