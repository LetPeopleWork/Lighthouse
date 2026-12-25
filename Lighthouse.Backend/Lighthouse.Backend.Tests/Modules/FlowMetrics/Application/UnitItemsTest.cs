using System.Globalization;
using System.Reflection;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.AppSettings;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.OptionalFeatures;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Services.Implementation;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application
{
    /// <summary>
    /// What the metrics of a unit are made of, asked without a metrics service: its items with their state changes, its
    /// throughput, and what happens to its remembered metrics when it was refreshed. A leaf unit 3 and an upper unit 3
    /// are stored side by side, and their items carry the same numbers too, so an answer found by number alone is the
    /// wrong one. The instance is in Zurich, where 22:00 UTC on a July day is already midnight of the next day.
    /// </summary>
    [TestFixture]
    public class UnitItemsTest
    {
        public enum Level
        {
            Leaf,
            Upper,
        }

        private const int SharedNumber = 3;

        private const string RememberedMetric = "Throughput_2026-07-27_2026-07-29";

        private const string Recalculated = "calculated again";

        private const string TheReactionToARefresh = "LeafUnitRefreshedMetricsUpdateHandler";

        private const string RefreshedBefore = "2026-07-31 08:00";

        private const string RefreshedNow = "2026-08-01 22:30";

        private static readonly DateTimeOffset Now = new(2026, 8, 1, 22, 30, 0, TimeSpan.Zero);

        private static readonly string[] LeafUnitItemsInDetail =
        [
            "L-1 Write the guide|Story|EPIC-1|New ToDo|created 07-01 09:00|started -|closed -||in state since 07-01 09:00",
            "L-2 Fix the export|Bug|EPIC-1|Review Doing|created 07-02 09:00|started 07-03 09:00|closed -|New>Active 07-03 09:00, Active>Review 07-20 22:01|in state since 07-20 22:01",
            "L-3 Old cleanup|Story|EPIC-2|Done Done|created 07-04 09:00|started 07-05 09:00|closed 07-27 22:01|New>Active 07-05 09:00, Active>Done 07-27 22:01|in state since 07-27 22:01",
            "L-4 Withdrawn|Chore|EPIC-2|Removed Unknown|created 07-06 09:00|started -|closed -|New>Removed 07-08 09:00|in state since 07-08 09:00",
        ];

        private static readonly string[] UpperUnitItemsInDetail =
        [
            "U-1 Checkout|Epic|GOAL-1|Closed Done|created 06-01 09:00|started 06-02 09:00|closed 07-26 22:01|Proposed>Committed 06-02 09:00, Committed>Closed 07-26 22:01|in state since 07-26 22:01",
            "U-2 Loyalty points|Epic|GOAL-1|Proposed ToDo|created 06-03 09:00|started -|closed -||in state since 06-03 09:00",
            "U-3 Gift cards|Epic|GOAL-2|Committed Doing|created 06-04 09:00|started 06-05 09:00|closed -|Proposed>Committed 06-05 09:00|in state since 06-05 09:00",
            "U-4 Parked|Epic|GOAL-2|On hold Unknown|created 06-06 09:00|started -|closed -|Proposed>On hold 06-07 09:00|in state since 06-07 09:00",
        ];

        private ServicePortHarness harness = null!;

        private ThroughputFilterOfTheLeafUnit filter = null!;

        private SavesOfUnits saves = null!;

        private List<string> laterReactions = null!;

        [SetUp]
        public void GiveTheScenarioItsOwnDatabase()
        {
            filter = new ThroughputFilterOfTheLeafUnit();
            saves = new SavesOfUnits();
            laterReactions = [];
            harness = new ServicePortHarness(Register);
        }

        [TearDown]
        public void RemoveTheScenariosDatabase() => harness.Dispose();

        [TestCase(Level.Leaf, "L-3", "L-2,L-3", "L-1,L-2,L-3,L-4")]
        [TestCase(Level.Upper, "U-1", "U-1,U-3", "U-1,U-2,U-3,U-4")]
        public void A_unit_is_answered_its_own_items_done_in_progress_or_done_and_all(Level level, string done, string inProgressOrDone, string all)
        {
            GivenALeafUnitAndAnUpperUnitWithTheSameNumberAndTheirItems();

            var answers = WhenTheItemsAreAskedFor(level).Select(items => string.Join(',', items.Select(item => item.ReferenceId).Order(StringComparer.Ordinal))).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answers, Does.Contain(done), "No answer holds exactly the done items of the unit.");
                Assert.That(answers, Does.Contain(inProgressOrDone), "No answer holds exactly the items of the unit that are in progress or done.");
                Assert.That(answers, Does.Contain(all), "No answer holds exactly all items of the unit, whatever their state.");
            }
        }

        [TestCase(Level.Leaf)]
        [TestCase(Level.Upper)]
        public void Every_item_carries_what_the_metrics_read_and_its_own_state_changes(Level level)
        {
            GivenALeafUnitAndAnUpperUnitWithTheSameNumberAndTheirItems();
            var expected = level == Level.Leaf ? LeafUnitItemsInDetail : UpperUnitItemsInDetail;

            var answers = WhenTheItemsAreAskedFor(level);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answers.Select(items => items.Select(InDetail).ToList()), Has.Some.EquivalentTo(expected),
                    "No answer holds every item of the unit once, with its fields, its state changes and the moment it entered its state.");
                Assert.That(answers.SelectMany(items => items).Select(item => UpToTheStateChanges(InDetail(item))).Distinct(), Is.EquivalentTo(expected.Select(UpToTheStateChanges)),
                    "In one of the answers an item lost a field a metric reads, or carries the state changes of the item with the same number on the other level.");
                Assert.That(answers.SelectMany(items => items).Where(item => item.Url != LinkTo(item.ReferenceId)), Is.Empty, "An item lost its link into the tracker.");
            }
        }

        [TestCase(Level.Leaf, "L-1 / L-2 / L-3,L-4", "L-1 / L-3,L-4")]
        [TestCase(Level.Upper, "U-1,U-2 / U-3 / -", "U-1,U-2 / -")]
        public void The_throughput_of_a_unit_is_counted_per_day_of_the_instance_with_and_without_blackout_days(Level level, string everyDay, string withoutBlackoutDays)
        {
            GivenBothUnitsFinishedItemsAroundABlackoutDay();

            var answers = WhenTheThroughputIsAskedFor(level, mode: null);

            Assert.That(answers, Is.EquivalentTo(new List<string> { everyDay, withoutBlackoutDays }),
                "The throughput from 27 to 29 July is asked for once with every day and once without 28 July, the blackout day. An item closed at 22:01 UTC counts on the next day.");
        }

        [Test]
        public void The_filter_setting_of_a_leaf_unit_is_respected_applied_or_skipped_as_asked()
        {
            GivenBothUnitsFinishedItemsAroundABlackoutDay();
            filter.LeavesOut(ThroughputFilterMode.RespectTeamSetting, "Bug");
            filter.LeavesOut(ThroughputFilterMode.ApplyFilter, "Bug", "Chore");

            var skipped = WhenTheThroughputIsAskedFor(Level.Leaf, ThroughputFilterMode.SkipFilter);
            var respected = WhenTheThroughputIsAskedFor(Level.Leaf, ThroughputFilterMode.RespectTeamSetting);
            var applied = WhenTheThroughputIsAskedFor(Level.Leaf, ThroughputFilterMode.ApplyFilter);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(skipped, Is.EquivalentTo(new List<string> { "L-1 / L-2 / L-3,L-4", "L-1 / L-3,L-4" }), "Skipping the filter leaves every item in.");
                Assert.That(respected, Is.EquivalentTo(new List<string> { "L-1 / L-2 / L-4", "L-1 / L-4" }), "The setting of the unit leaves out L-3, a Bug.");
                Assert.That(applied, Is.EquivalentTo(new List<string> { "L-1 / L-2 / -", "L-1 / -" }), "The applied filter leaves out L-3 and L-4, and their day stays a day without throughput.");
            }
        }

        [Test]
        public void The_throughput_of_an_upper_unit_is_never_filtered()
        {
            GivenBothUnitsFinishedItemsAroundABlackoutDay();
            foreach (var mode in Enum.GetValues<ThroughputFilterMode>())
            {
                filter.LeavesOut(mode, "Epic");
            }

            var answers = WhenTheThroughputIsAskedFor(Level.Upper, mode: null)
                .Concat(Enum.GetValues<ThroughputFilterMode>().SelectMany(mode => WhenTheThroughputIsAskedFor(Level.Upper, mode)))
                .Distinct();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answers, Is.EquivalentTo(new List<string> { "U-1,U-2 / U-3 / -", "U-1,U-2 / -" }));
                Assert.That(filter.UnitsAskedAbout, Is.Empty, "Only a leaf unit has a filter setting; asked for the number of an upper unit, the filter answers with the setting of the leaf unit that shares it.");
            }
        }

        [Test]
        public async Task After_a_refresh_the_metrics_are_dropped_and_the_update_time_is_set_before_the_unit_is_saved()
        {
            GivenALeafUnitAndAnUpperUnitWithTheSameNumber();
            GivenMetricsAreRemembered(Level.Leaf, "12 items");
            GivenMetricsAreRemembered(Level.Upper, "5 items");

            await WhenTheReactionHandlesTheRefreshOfTheLeafUnit();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(saves.WhatWasSeen, Is.EqualTo(new List<string> { $"metrics {Recalculated}, updated {RefreshedNow}" }),
                    "The unit is saved once, through the store of units, when its old metrics are gone and its new update time is set.");
                Assert.That(StoredUpdateTimeOfTheLeafUnit(), Is.EqualTo(RefreshedNow), "The update time is the moment of the refresh in UTC.");
                Assert.That(MetricsAnsweredFor(Level.Upper), Is.EqualTo("5 items"), "The upper unit with the same number was not refreshed.");
            }
        }

        [Test]
        public async Task When_saving_after_a_refresh_fails_the_refresh_goes_on_with_dropped_metrics_and_the_next_one_stores_the_update_time()
        {
            GivenALeafUnitAndAnUpperUnitWithTheSameNumber();
            GivenMetricsAreRemembered(Level.Leaf, "12 items");
            saves.FailTheNextOne();

            await WhenTheRefreshOfTheLeafUnitIsAnnounced();
            var metrics = MetricsAnsweredFor(Level.Leaf);
            var updateTime = StoredUpdateTimeOfTheLeafUnit();
            var attempts = saves.WhatWasSeen.Count;
            var reactionsAfterTheFailure = laterReactions.Count;
            await WhenTheRefreshOfTheLeafUnitIsAnnounced();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(attempts, Is.EqualTo(1), "A failed save is not tried again within the same refresh.");
                Assert.That(reactionsAfterTheFailure, Is.EqualTo(1), "The reactions after this one still run.");
                Assert.That(metrics, Is.EqualTo(Recalculated), "The metrics of before the refresh are still answered.");
                Assert.That(updateTime, Is.EqualTo(RefreshedBefore), "The unit keeps its update time of before, so it is due again.");
                Assert.That(StoredUpdateTimeOfTheLeafUnit(), Is.EqualTo(RefreshedNow), "The next refresh stores the update time.");
            }
        }

        [Test]
        public async Task A_refresh_of_a_leaf_unit_that_was_deleted_saves_nothing_and_drops_no_other_unit_s_metrics()
        {
            GivenALeafUnitAndAnUpperUnitWithTheSameNumber();
            GivenMetricsAreRemembered(Level.Upper, "5 items");
            GivenTheLeafUnitWasDeleted();

            await WhenTheReactionHandlesTheRefreshOfTheLeafUnit();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(saves.WhatWasSeen, Is.Empty, "There is no unit left to save.");
                Assert.That(MetricsAnsweredFor(Level.Upper), Is.EqualTo("5 items"));
            }
        }

        [Test]
        public void No_metrics_class_is_built_on_a_base_class()
        {
            var metricsClasses = typeof(UnitMetricsCaches).Assembly.GetTypes()
                .Where(type => type is { IsClass: true, IsNested: false } && type.Namespace == typeof(UnitMetricsCaches).Namespace && type.Name.Contains("Metrics", StringComparison.Ordinal))
                .ToList();

            var builtOnABaseClass = metricsClasses
                .Where(type => type.BaseType != typeof(object) || type is { IsAbstract: true, IsSealed: false })
                .Select(type => type.Name);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(metricsClasses, Does.Contain(typeof(UnitMetricsCaches)), "The check no longer looks at the metrics classes.");
                Assert.That(builtOnABaseClass, Is.Empty, "A metrics class is handed the parts it needs; a shared base class ties every metric to every other one.");
            }
        }

        // --- Given ---

        private void GivenALeafUnitAndAnUpperUnitWithTheSameNumber()
        {
            Store(context =>
            {
                var connection = new WorkTrackingSystemConnection { Name = "Tracker", WorkTrackingSystem = WorkTrackingSystems.Jira };
                context.Teams.Add(new Team { Id = SharedNumber, Name = "Leaf unit 3", StoredOn = connection, UpdateTime = new DateTime(2026, 7, 31, 8, 0, 0, DateTimeKind.Utc) });
                context.Portfolios.Add(new Portfolio { Id = SharedNumber, Name = "Upper unit 3", StoredOn = connection });
            });
        }

        private void GivenALeafUnitAndAnUpperUnitWithTheSameNumberAndTheirItems()
        {
            GivenALeafUnitAndAnUpperUnitWithTheSameNumber();
            GivenAUnitNextToEachWithADoneItem();

            Store(context =>
            {
                AddToTheLeafUnit(context,
                    Item<WorkItem>(1, "L-1", "Write the guide", "Story", "EPIC-1", "New", StateCategories.ToDo, created: At(7, 1)),
                    Item<WorkItem>(2, "L-2", "Fix the export", "Bug", "EPIC-1", "Review", StateCategories.Doing, created: At(7, 2), started: At(7, 3), inStateSince: At(7, 20, 22, 1)),
                    Item<WorkItem>(3, "L-3", "Old cleanup", "Story", "EPIC-2", "Done", StateCategories.Done, created: At(7, 4), started: At(7, 5), closed: At(7, 27, 22, 1)),
                    Item<WorkItem>(4, "L-4", "Withdrawn", "Chore", "EPIC-2", "Removed", StateCategories.Unknown, created: At(7, 6), inStateSince: At(7, 8)));
                context.WorkItemStateTransitions.AddRange(
                    LeafMove(2, "New", "Active", At(7, 3)),
                    LeafMove(2, "Active", "Review", At(7, 20, 22, 1)),
                    LeafMove(3, "New", "Active", At(7, 5)),
                    LeafMove(3, "Active", "Done", At(7, 27, 22, 1)),
                    LeafMove(4, "New", "Removed", At(7, 8)));

                AddToTheUpperUnit(context,
                    Item<Feature>(1, "U-1", "Checkout", "Epic", "GOAL-1", "Closed", StateCategories.Done, created: At(6, 1), started: At(6, 2), closed: At(7, 26, 22, 1)),
                    Item<Feature>(2, "U-2", "Loyalty points", "Epic", "GOAL-1", "Proposed", StateCategories.ToDo, created: At(6, 3)),
                    Item<Feature>(3, "U-3", "Gift cards", "Epic", "GOAL-2", "Committed", StateCategories.Doing, created: At(6, 4), started: At(6, 5), inStateSince: At(6, 5)),
                    Item<Feature>(4, "U-4", "Parked", "Epic", "GOAL-2", "On hold", StateCategories.Unknown, created: At(6, 6), inStateSince: At(6, 7)));
                context.FeatureStateTransitions.AddRange(
                    UpperMove(1, "Proposed", "Committed", At(6, 2)),
                    UpperMove(1, "Committed", "Closed", At(7, 26, 22, 1)),
                    UpperMove(3, "Proposed", "Committed", At(6, 5)),
                    UpperMove(4, "Proposed", "On hold", At(6, 7)));
            });
        }

        private void GivenAUnitNextToEachWithADoneItem()
        {
            Store(context =>
            {
                var connection = context.WorkTrackingSystemConnections.Single();
                var leafUnit = new Team { Id = 4, Name = "Leaf unit 4", StoredOn = connection };
                var upperUnit = new Portfolio { Id = 5, Name = "Upper unit 5", StoredOn = connection };
                context.Teams.Add(leafUnit);
                context.Portfolios.Add(upperUnit);

                var workItem = Item<WorkItem>(5, "OTHER-L", "Not of unit 3", "Story", string.Empty, "Done", StateCategories.Done, created: At(7, 1), started: At(7, 1), closed: At(7, 27));
                workItem.Team = leafUnit;
                context.WorkItems.Add(workItem);

                var feature = Item<Feature>(5, "OTHER-U", "Not of unit 3", "Epic", string.Empty, "Closed", StateCategories.Done, created: At(7, 1), started: At(7, 1), closed: At(7, 27));
                feature.UpperUnits.Add(upperUnit);
                context.Features.Add(feature);
            });
        }

        private void GivenBothUnitsFinishedItemsAroundABlackoutDay()
        {
            GivenALeafUnitAndAnUpperUnitWithTheSameNumber();

            Store(context =>
            {
                context.BlackoutPeriods.Add(new BlackoutPeriod(new DateOnly(2026, 7, 28), new DateOnly(2026, 7, 28), "Company day"));

                AddToTheLeafUnit(context,
                    Closed<WorkItem>(1, "L-1", "Story", At(7, 26, 22, 1)),
                    Closed<WorkItem>(2, "L-2", "Story", At(7, 27, 22, 1)),
                    Closed<WorkItem>(3, "L-3", "Bug", At(7, 28, 22, 1)),
                    Closed<WorkItem>(4, "L-4", "Chore", At(7, 29, 21, 59)),
                    Closed<WorkItem>(5, "L-5", "Story", At(7, 29, 22, 1)));
                AddToTheUpperUnit(context,
                    Closed<Feature>(1, "U-1", "Epic", At(7, 27)),
                    Closed<Feature>(2, "U-2", "Epic", At(7, 27, 21, 59)),
                    Closed<Feature>(3, "U-3", "Epic", At(7, 28, 21, 59)),
                    Closed<Feature>(4, "U-4", "Epic", At(7, 26, 21, 59)));
            });
        }

        private void GivenMetricsAreRemembered(Level level, string metrics) => AskForMetrics(level, metrics);

        private void GivenTheLeafUnitWasDeleted() => Store(context => context.Teams.Remove(context.Teams.Single(unit => unit.Id == SharedNumber)));

        // --- When ---

        private List<IReadOnlyList<WorkItemBase>> WhenTheItemsAreAskedFor(Level level)
        {
            using var scope = harness.NewScope();
            var type = TypeNamed("UnitItems", "answers the items of a unit on any level, each with its state changes");
            var unit = UnitOn(level, scope.ServiceProvider);
            var questions = PublicMethodsOf(type)
                .Where(method => typeof(IEnumerable<WorkItemBase>).IsAssignableFrom(method.ReturnType) && method.GetParameters() is [{ ParameterType: var only }] && only == typeof(Unit))
                .ToList();

            Assert.That(questions, Is.Not.Empty, "UnitItems has no public method that takes a Unit and returns items.");

            var unitItems = Registered(scope.ServiceProvider, type);
            return [.. questions.Select(question => ((IEnumerable<WorkItemBase>)question.Invoke(unitItems, [unit])!).ToList())];
        }

        /// <returns>Each different answer, its days in order and the items of a day by their reference.</returns>
        private List<string> WhenTheThroughputIsAskedFor(Level level, ThroughputFilterMode? mode)
        {
            using var scope = harness.NewScope();
            var type = TypeNamed("IUnitThroughput", "answers the throughput of a unit on any level");
            var unit = UnitOn(level, scope.ServiceProvider);
            var unitThroughput = Registered(scope.ServiceProvider, type);

            return [.. PublicMethodsOf(type)
                .Where(method => method.ReturnType == typeof(Throughput))
                .Select(method => (Method: method, Arguments: ArgumentsFor(method, unit, mode)))
                .Where(question => question.Arguments is not null)
                .Select(question => PerDay((Throughput)question.Method.Invoke(unitThroughput, question.Arguments)!))
                .Distinct()];
        }

        private async Task WhenTheReactionHandlesTheRefreshOfTheLeafUnit()
        {
            using var scope = harness.NewScope();
            await TheReaction(scope.ServiceProvider).HandleAsync(new TeamDataRefreshed(SharedNumber), CancellationToken.None);
        }

        private async Task WhenTheRefreshOfTheLeafUnitIsAnnounced()
        {
            using var scope = harness.NewScope();
            await scope.ServiceProvider.GetRequiredService<IDomainEventDispatcher>().PublishAsync(new TeamDataRefreshed(SharedNumber));
        }

        // --- What is read back ---

        private string StoredUpdateTimeOfTheLeafUnit()
        {
            using var scope = harness.NewScope();
            return Minute(scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Teams.Single(unit => unit.Id == SharedNumber).UpdateTime);
        }

        private string MetricsAnsweredFor(Level level) => AskForMetrics(level, Recalculated);

        private string AskForMetrics(Level level, string calculated)
        {
            using var scope = harness.NewScope();
            return AskForMetrics(scope.ServiceProvider.GetRequiredService<UnitMetricsCaches>(), UnitOn(level, scope.ServiceProvider), calculated);
        }

        private static string AskForMetrics(UnitMetricsCaches caches, Unit unit, string calculated)
            => caches.Of(unit).GetOrCalculate(unit, RememberedMetric, () => calculated, NullLogger.Instance);

        private static string PerDay(Throughput throughput)
            => string.Join(" / ", throughput.ItemsPerDay.Select(day => day.Count == 0 ? "-" : string.Join(',', day.Select(item => item.ReferenceId).Order(StringComparer.Ordinal))));

        private static string InDetail(WorkItemBase item)
            => $"{item.ReferenceId} {item.Name}|{item.Type}|{item.ParentReferenceId}|{item.State} {item.StateCategory}"
                + $"|created {DayAndTime(item.CreatedDate)}|started {DayAndTime(item.StartedDate)}|closed {DayAndTime(item.ClosedDate)}"
                + $"|{string.Join(", ", item.SyncedTransitions.OrderBy(change => change.TransitionedAt).Select(change => $"{change.FromState}>{change.ToState} {DayAndTime(change.TransitionedAt)}"))}"
                + $"|in state since {DayAndTime(item.CurrentStateEnteredAt)}";

        private static string UpToTheStateChanges(string item) => item[..item.LastIndexOf('|')];

        private static string DayAndTime(DateTime? moment) => moment?.ToString("MM-dd HH:mm", CultureInfo.InvariantCulture) ?? "-";

        private static string Minute(DateTime moment) => moment.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

        // --- Storing ---

        private void Store(Action<LighthouseAppContext> change)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            change(context);
            context.SaveChanges();
            StoredItemHolders.GiveEachClaimedItemItsHolderNow(context);
        }

        private static void AddToTheLeafUnit(LighthouseAppContext context, params WorkItem[] items)
        {
            var leafUnit = context.Teams.Single(unit => unit.Id == SharedNumber);
            foreach (var item in items)
            {
                item.Team = leafUnit;
                context.WorkItems.Add(item);
            }
        }

        private static void AddToTheUpperUnit(LighthouseAppContext context, params Feature[] items)
        {
            var upperUnit = context.Portfolios.Single(unit => unit.Id == SharedNumber);
            foreach (var item in items)
            {
                item.UpperUnits.Add(upperUnit);
                context.Features.Add(item);
            }
        }

        private static TItem Closed<TItem>(int id, string reference, string type, DateTime closed) where TItem : WorkItemBase, new()
            => Item<TItem>(id, reference, reference, type, string.Empty, "Done", StateCategories.Done, created: At(7, 1), started: At(7, 2), closed: closed);

        private static TItem Item<TItem>(
            int id, string reference, string name, string type, string parent, string state, StateCategories category,
            DateTime created, DateTime? started = null, DateTime? closed = null, DateTime? inStateSince = null)
            where TItem : WorkItemBase, new()
        {
            return new TItem
            {
                Id = id,
                ReferenceId = reference,
                Name = name,
                Type = type,
                ParentReferenceId = parent,
                State = state,
                StateCategory = category,
                Url = LinkTo(reference),
                Order = reference,
                CreatedDate = created,
                StartedDate = started,
                ClosedDate = closed,
                CurrentStateEnteredAt = inStateSince ?? closed ?? created,
            };
        }

        private static WorkItemStateTransition LeafMove(int item, string from, string to, DateTime at)
            => new() { WorkItemId = item, FromState = from, ToState = to, TransitionedAt = at };

        private static FeatureStateTransition UpperMove(int item, string from, string to, DateTime at)
            => new() { FeatureId = item, FromState = from, ToState = to, TransitionedAt = at };

        private static string LinkTo(string reference) => $"https://example.test/{reference}";

        private static DateTime At(int month, int day, int hour = 9, int minute = 0) => new(2026, month, day, hour, minute, 0, DateTimeKind.Utc);

        private static Unit UnitOn(Level level, IServiceProvider services)
        {
            var context = services.GetRequiredService<LighthouseAppContext>();
            return level == Level.Leaf
                ? context.Teams.Single(unit => unit.Id == SharedNumber)
                : context.Portfolios.Single(unit => unit.Id == SharedNumber);
        }

        // The classes are found by name and their methods by what they take and return, so that a missing one is a
        // failed check that says what is missing instead of a test project that does not compile.
        private static Type TypeNamed(string name, string purpose, string folder = "")
            => typeof(UnitMetricsCaches).Assembly.GetType($"{typeof(UnitMetricsCaches).Namespace}{folder}.{name}")
                ?? throw new AssertionException($"{name} does not exist. Add it to {typeof(UnitMetricsCaches).Namespace}{folder}: it {purpose}.");

        private static object Registered(IServiceProvider services, Type type)
            => services.GetService(type)
                ?? throw new AssertionException($"{type.Name} is not registered. Register it with the other parts of the metrics services, in the module and in the shared wiring of the tests.");

        private static MethodInfo[] PublicMethodsOf(Type type)
            => type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);

        /// <returns>What to hand the method for 27 to 29 July, or null when it does not answer for this unit or this filter mode.</returns>
        private static object?[]? ArgumentsFor(MethodInfo method, Unit unit, ThroughputFilterMode? mode)
        {
            var days = new Queue<DateTime>([At(7, 27, 0), At(7, 29, 0)]);
            var arguments = new List<object?>();
            var takesTheMode = false;

            foreach (var parameter in method.GetParameters())
            {
                if (parameter.ParameterType.IsInstanceOfType(unit))
                {
                    arguments.Add(unit);
                }
                else if (parameter.ParameterType == typeof(DateTime) && days.TryDequeue(out var day))
                {
                    arguments.Add(day);
                }
                else if (mode is not null && parameter.ParameterType.IsInstanceOfType(mode.Value))
                {
                    arguments.Add(mode.Value);
                    takesTheMode = true;
                }
                else if (parameter.HasDefaultValue)
                {
                    arguments.Add(Type.Missing);
                }
                else
                {
                    return null;
                }
            }

            return takesTheMode == mode.HasValue && days.Count == 0 ? [.. arguments] : null;
        }

        private static IDomainEventHandler<TeamDataRefreshed> TheReaction(IServiceProvider services)
            => ActivatorUtilities.CreateInstance(services, TypeNamed(TheReactionToARefresh, "drops the metrics of a refreshed leaf unit, sets its update time and saves it", ".Policies")) as IDomainEventHandler<TeamDataRefreshed>
                ?? throw new AssertionException($"{TheReactionToARefresh} does not react to the refresh of a leaf unit.");

        private void Register(IServiceCollection services)
        {
            var refresh = new RefreshSettings { Interval = 60, RefreshAfter = 180, StartDelay = 10 };
            var settings = new Mock<IAppSettingService>(MockBehavior.Strict);
            settings.Setup(service => service.GetTeamDataRefreshSettings()).Returns(refresh);
            settings.Setup(service => service.GetFeatureRefreshSettings()).Returns(refresh);

            services.AddSingleton<ILighthouseClock>(new FakeLighthouseClock(Now, TimeZoneInfo.FindSystemTimeZoneById("Europe/Zurich")));
            services.AddSingleton(settings.Object);
            services.AddSingleton<IThroughputFilter>(filter);
            services.AddSingleton<IDomainEventDispatcher, DomainEventDispatcher>();
            services.AddScoped(_ => PortDoubles.PremiumLicence());
            services.AddScoped<IRepository<Team>>(provider => provider.GetRequiredService<TeamRepository>());
            services.AddScoped<IRepository<Portfolio>>(provider => provider.GetRequiredService<PortfolioRepository>());
            services.AddScoped<IPortfolioRepository>(provider => provider.GetRequiredService<PortfolioRepository>());
            services.AddScoped<IFeatureRepository, FeatureRepository>();
            services.AddScoped<IFeatureOrdering, FeatureOrdering>();
            services.AddScoped<IFeatureOrderingPolicyProvider, FeatureOrderingPolicyProvider>();
            services.AddScoped<IOptionalFeatureReader, OptionalFeatureReader>();
            services.AddScoped<IOptionalFeatureStore, OptionalFeatureStore>();
            services.AddMetricsServices();

            services.AddScoped<UnitStore>();
            services.AddScoped<IUnitStore>(provider => new WatchedUnitStore(
                provider.GetRequiredService<UnitStore>(), saves, provider.GetRequiredService<LighthouseAppContext>(), provider.GetRequiredService<UnitMetricsCaches>()));
            services.AddScoped(TheReaction);
            services.AddScoped<IDomainEventHandler<TeamDataRefreshed>>(_ => new ALaterReaction(laterReactions));
        }

        /// <summary>The filter setting of the leaf unit: which item types each mode leaves out.</summary>
        private sealed class ThroughputFilterOfTheLeafUnit : IThroughputFilter
        {
            private readonly Dictionary<ThroughputFilterMode, string[]> leftOut = [];

            public List<int> UnitsAskedAbout { get; } = [];

            public void LeavesOut(ThroughputFilterMode mode, params string[] types) => leftOut[mode] = types;

            public FilteredThroughput Filter(Throughput throughput, Team team, ThroughputFilterMode mode)
            {
                UnitsAskedAbout.Add(team.Id);
                var types = leftOut.GetValueOrDefault(mode, []);
                return new FilteredThroughput(throughput.Keeping(throughput.ItemsPerDay.SelectMany(day => day).Where(item => !types.Contains(item.Type))), types.Length > 0, null);
            }
        }

        private sealed class SavesOfUnits
        {
            private bool failTheNextOne;

            public List<string> WhatWasSeen { get; } = [];

            public void FailTheNextOne() => failTheNextOne = true;

            public void See(string whatIsSaved)
            {
                WhatWasSeen.Add(whatIsSaved);
                if (failTheNextOne)
                {
                    failTheNextOne = false;
                    throw new InvalidOperationException("The database refused to save the unit.");
                }
            }
        }

        /// <summary>The store of the product. At each save it notes the metrics still remembered for the leaf unit and the update time it is saved with.</summary>
        private sealed class WatchedUnitStore(IUnitStore store, SavesOfUnits saves, LighthouseAppContext context, UnitMetricsCaches caches) : IUnitStore
        {
            public Task SaveChanges()
            {
                var unit = context.Teams.Local.SingleOrDefault(held => held.Id == SharedNumber);
                saves.See(unit is null ? "no leaf unit 3" : $"metrics {AskForMetrics(caches, unit, Recalculated)}, updated {Minute(unit.UpdateTime)}");
                return store.SaveChanges();
            }

            public void Add(Team team) => store.Add(team);

            public void Add(Portfolio portfolio) => store.Add(portfolio);

            public void Update(Team team) => store.Update(team);

            public void Update(Portfolio portfolio) => store.Update(portfolio);

            public void Remove(UnitId unit) => store.Remove(unit);

            public void ApplyConcurrencyTokenForEdit(IConcurrencyTokenEntity entity, Guid clientToken) => store.ApplyConcurrencyTokenForEdit(entity, clientToken);
        }

        private sealed class ALaterReaction(List<string> ran) : IDomainEventHandler<TeamDataRefreshed>
        {
            public Task HandleAsync(TeamDataRefreshed domainEvent, CancellationToken cancellationToken)
            {
                ran.Add("ran");
                return Task.CompletedTask;
            }
        }
    }
}
