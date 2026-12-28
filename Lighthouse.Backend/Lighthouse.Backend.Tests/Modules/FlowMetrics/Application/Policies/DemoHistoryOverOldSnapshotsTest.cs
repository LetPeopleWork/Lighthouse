using System.Text.Json;
using Lighthouse.Backend.Cache;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.AppSettings;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Models.WorkItemRules;
using Lighthouse.Backend.Modules.FlowMetrics;
using Lighthouse.Backend.Modules.FlowMetrics.Application.Policies;
using Lighthouse.Backend.Modules.OrganisationSetup;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using NUnit.Framework;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application.Policies
{
    [TestFixture]
    public class DemoHistoryOverOldSnapshotsTest
    {
        private ServicePortHarness harness = null!;

        [SetUp]
        public void SetUp() => harness = new ServicePortHarness(RegisterWhatTheDemoHistoryReadsAndWrites);

        [TearDown]
        public void TearDown() => harness.Dispose();

        [Test]
        public async Task A_demo_upper_unit_with_snapshots_from_before_and_no_blocked_spells_still_gains_its_spells()
        {
            var today = TodayOfTheInstance();
            var (unitId, firstItem, secondItem) = GivenADemoUpperUnitWithTwoBlockedItemsAndSnapshotsFromBefore(today);

            await WhenTheUnitIsRefreshed(unitId);

            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var spells = context.FeatureBlockedTransitions.AsEnumerable()
                .OrderBy(spell => spell.FeatureId)
                .Select(spell => (spell.FeatureId, spell.PortfolioId, spell.EnteredAt, spell.LeftAt));
            var snapshots = context.BlockedCountSnapshots.AsEnumerable()
                .OrderBy(snapshot => snapshot.RecordedAt)
                .Select(snapshot => (snapshot.RecordedAt, snapshot.BlockedCount));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(spells, Is.EqualTo(new (int, int, DateTime, DateTime?)[]
                {
                    (firstItem, unitId, today.AddDays(-14), null),
                    (secondItem, unitId, today.AddDays(-7), null),
                }), "snapshots from before must not stop the made-up blocked spells");
                Assert.That(snapshots, Is.EqualTo(SnapshotsFromBefore(today)), "the snapshots from before stay as they were");
            }
        }

        private static (DateOnly RecordedAt, int BlockedCount)[] SnapshotsFromBefore(DateTime today)
            =>
            [
                (DateOnly.FromDateTime(today.AddDays(-3)), 5),
                (DateOnly.FromDateTime(today.AddDays(-2)), 5),
                (DateOnly.FromDateTime(today.AddDays(-1)), 5),
            ];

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
            services.AddScoped(_ => Mock.Of<IAppSettingService>(settings =>
                settings.GetFeatureRefreshSettings() == new RefreshSettings { Interval = 60 }
                && settings.GetTeamDataRefreshSettings() == new RefreshSettings { Interval = 60 }));
        }

        private DateTime TodayOfTheInstance()
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<ILighthouseClock>().TodayAsUtcMidnight;
        }

        private (int UnitId, int FirstItem, int SecondItem) GivenADemoUpperUnitWithTwoBlockedItemsAndSnapshotsFromBefore(DateTime today)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

            var connection = new WorkTrackingSystemConnection { Name = "Demo connection", WorkTrackingSystem = WorkTrackingSystems.Csv };
            connection.Options.Add(new WorkTrackingSystemConnectionOption
            {
                Key = CsvWorkTrackingOptionNames.SynthesizeStateJourneyForDemo,
                Value = bool.TrueString,
            });

            var upperUnit = new Portfolio
            {
                Name = "Demo upper unit",
                StoredOn = connection,
                BlockedRuleSetJson = JsonSerializer.Serialize(new WorkItemRuleSet
                {
                    Mode = WorkItemRuleSet.ModeOr,
                    Conditions = [new WorkItemRuleCondition { FieldKey = "feature.state", Operator = RuleOperators.Equals, Value = "Blocked" }],
                }),
            };
            var first = BlockedItem("DEMO-1", today, upperUnit);
            var second = BlockedItem("DEMO-2", today, upperUnit);
            context.Features.AddRange(first, second);
            context.SaveChanges();
            StoredItemHolders.GiveEachClaimedItemItsHolderNow(context);

            context.BlockedCountSnapshots.AddRange(SnapshotsFromBefore(today).Select(before => new BlockedCountSnapshot
            {
                OwnerId = upperUnit.Id,
                OwnerType = OwnerType.Portfolio,
                RecordedAt = before.RecordedAt,
                BlockedCount = before.BlockedCount,
            }));
            context.SaveChanges();

            return (upperUnit.Id, first.Id, second.Id);
        }

        private static Feature BlockedItem(string referenceId, DateTime today, Portfolio upperUnit)
        {
            var item = new Feature
            {
                ReferenceId = referenceId,
                Name = referenceId,
                Type = "Epic",
                State = "Blocked",
                StateCategory = StateCategories.Doing,
                StartedDate = today.AddDays(-30),
                Order = referenceId,
            };
            item.IsHeldBy(upperUnit);
            return item;
        }

        // Built from the container, so what the handler asks for in its constructor is not written down here.
        private async Task WhenTheUnitIsRefreshed(int unitId)
        {
            using var scope = harness.NewScope();
            var handler = ActivatorUtilities.CreateInstance<DemoBlockedHistoryBackfillHandler>(scope.ServiceProvider);

            await handler.HandleAsync(new UnitItemsRefreshed(unitId), CancellationToken.None);
        }
    }
}
