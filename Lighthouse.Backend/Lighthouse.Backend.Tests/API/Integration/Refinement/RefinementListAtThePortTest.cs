using System.Text.Json;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Refinement.Application;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Lighthouse.Backend.Tests.API.Integration.Refinement
{
    /// <summary>
    /// The Refinement tab lists every Work Item that sits in one of the states the unit refines in, in backlog
    /// order. An empty refinement and a unit nobody set up are both stated, never answered as an error. The
    /// states are chosen through the same rule the settings save applies to them.
    /// </summary>
    [TestFixture]
    public class RefinementListAtThePortTest : RefinementAtThePortTest
    {
        private const string Next = RefinementPortGivens.Next;

        private const string Analysing = RefinementPortGivens.Analysing;

        private const string Grooming = "Grooming";

        private const string Refining = "Refining";

        private const string ReportingFeature = "GR-010";

        private const string NoParent = "";

        private const int ThreeHundred = 300;

        [Test]
        public void The_coach_sees_every_Work_Item_in_refinement_in_backlog_order()
        {
            var gravity = GivenGravityRefinesInBacklogAnalysingAndNextAndItsTrackerHoldsWorkInEveryState();

            var tab = WhenTheCoachOpensTheRefinementTab(gravity);

            ThenTheRowsAre(tab, "GR-058", "GR-059", "GR-051", "GR-073");
        }

        [Test]
        public void Each_row_names_the_Work_Item_links_to_the_tracker_and_gives_its_state_and_parent()
        {
            var gravity = GivenGravityRefinesInBacklogAnalysingAndNextAndItsTrackerHoldsWorkInEveryState();

            var tab = WhenTheCoachOpensTheRefinementTab(gravity);

            using (Assert.EnterMultipleScope())
            {
                ThenTheRowReads(tab, "GR-051", "Advanced reporting module", Analysing, ReportingFeature);
                ThenTheRowReads(tab, "GR-073", "Configuration management", Backlog, NoParent);
            }
        }

        [Test]
        public void A_state_chosen_by_its_mapped_name_lists_the_Work_Items_held_under_that_name()
        {
            var orbit = ATeam("Team Orbit", new TeamStates([Backlog], [Refining, Implementation], [Done]),
                new StateMapping { Name = Refining, States = [Analysing, Grooming] });
            TheTrackerHolds(orbit,
                new Held("OR-003", "Telemetry pipeline", Implementation, StateCategories.Doing, "0"),
                new Held("OR-001", "Orbit planner", Refining, StateCategories.Doing, "2"),
                new Held("OR-002", "Launch window finder", Refining, StateCategories.Doing, "1"));
            TheAdminHasChosen(orbit, Refining);

            var tab = WhenTheCoachOpensTheRefinementTab(orbit);

            ThenTheRowsAre(tab, "OR-002", "OR-001");
        }

        [Test]
        public void A_state_typed_in_other_case_than_the_trackers_still_lists_its_Work_Items()
        {
            var nova = ATeam("Team Nova", new TeamStates(["backlog"], [Next, Implementation], [Done]));
            TheTrackerHolds(nova,
                new Held("NV-001", "Offline mode", Backlog, StateCategories.ToDo, "2"),
                new Held("NV-002", "Bulk import", "BACKLOG", StateCategories.ToDo, "1"));
            TheAdminHasChosen(nova, "backlog");

            var tab = WhenTheCoachOpensTheRefinementTab(nova);

            ThenTheRowsAre(tab, "NV-002", "NV-001");
        }

        [Test]
        public void An_empty_refinement_is_stated_not_answered_as_an_error()
        {
            var zenith = ATeamMappedLikeGravity("Team Zenith");
            TheTrackerHolds(zenith, new Held("ZN-010", "Release notes generator", Implementation, StateCategories.Doing, "1"));
            TheAdminHasChosen(zenith, Backlog);

            var tab = WhenTheCoachOpensTheRefinementTab(zenith);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(tab.RefinementConfigured, Is.True);
                Assert.That(tab.WorkItems, Is.Empty);
            }
        }

        // The tab is disabled for such a unit, but an old link or a client can still ask.
        [Test]
        public void A_unit_nobody_set_up_answers_that_it_has_no_refinement_states_and_lists_nothing()
        {
            var zenith = ATeamMappedLikeGravity("Team Zenith");
            TheTrackerHolds(zenith, new Held("ZN-020", "Dark mode", Backlog, StateCategories.ToDo, "1"));

            var tab = WhenTheCoachOpensTheRefinementTab(zenith);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(tab.RefinementConfigured, Is.False);
                Assert.That(tab.WorkItems, Is.Empty);
            }
        }

        [Test]
        public void Another_units_Work_Items_in_the_same_state_are_not_listed()
        {
            var gravity = ATeamMappedLikeGravity("Team Gravity");
            var pulsar = ATeamMappedLikeGravity("Team Pulsar");
            TheTrackerHolds(gravity, new Held("GR-073", "Configuration management", Backlog, StateCategories.ToDo, "2"));
            TheTrackerHolds(pulsar, new Held("PU-073", "Sprint report", Backlog, StateCategories.ToDo, "1"));
            TheAdminHasChosen(gravity, Backlog);

            var tab = WhenTheCoachOpensTheRefinementTab(gravity);

            ThenTheRowsAre(tab, "GR-073");
        }

        // The Work Items keep reading Analysing until the tracker is read again, so only the unit's current
        // mapping can keep them off the list.
        [Test]
        public void Work_Items_in_a_state_taken_out_of_Doing_are_no_longer_listed()
        {
            var gravity = ATeamMappedLikeGravity("Team Gravity");
            TheTrackerHolds(gravity,
                new Held("GR-051", "Advanced reporting module", Analysing, StateCategories.Doing, "1"),
                new Held("GR-052", "Custom dashboards", Analysing, StateCategories.Doing, "2"),
                new Held("GR-073", "Configuration management", Backlog, StateCategories.ToDo, "3"));
            TheAdminHasChosen(gravity, Backlog, Analysing);
            ThenTheRowsAre(WhenTheCoachOpensTheRefinementTab(gravity), "GR-051", "GR-052", "GR-073");

            TheAdminSaves(gravity, [Next, Implementation], chosen: null);

            var tab = WhenTheCoachOpensTheRefinementTab(gravity);
            using (Assert.EnterMultipleScope())
            {
                ThenTheRowsAre(tab, "GR-073");
                Assert.That(StoredStatesOf(gravity), Does.Not.Contain(Analysing));
            }
        }

        [Test]
        public void Opening_the_tab_changes_nothing_about_the_unit_or_its_Work_Items()
        {
            var gravity = GivenGravityRefinesInBacklogAnalysingAndNextAndItsTrackerHoldsWorkInEveryState();
            var settingsBefore = StoredSettingsOf(gravity);
            var heldBefore = WorkItemsStoredFor(gravity);

            var first = WhenTheCoachOpensTheRefinementTab(gravity);
            var second = WhenTheCoachOpensTheRefinementTab(gravity);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(first.WorkItems, Is.Not.Empty, "Two empty answers agree with each other whatever the read does.");
                Assert.That(JsonSerializer.Serialize(second), Is.EqualTo(JsonSerializer.Serialize(first)));
                Assert.That(StoredSettingsOf(gravity), Is.EqualTo(settingsBefore));
                Assert.That(WorkItemsStoredFor(gravity), Is.EqualTo(heldBefore));
            }
        }

        // Stored in the reverse of the tracker's rank, so that a list which kept the order of storing reads wrong.
        [Test]
        public void Three_hundred_Work_Items_in_refinement_come_back_in_backlog_order()
        {
            var gravity = ATeamMappedLikeGravity("Team Gravity");
            string[] states = [Backlog, Analysing, Next];
            TheTrackerHolds(gravity, [.. Enumerable.Range(0, ThreeHundred).Select(index => new Held(
                $"GR-{1000 + index}",
                $"Refinement candidate {index}",
                states[index % 3],
                index % 3 == 0 ? StateCategories.ToDo : StateCategories.Doing,
                $"{ThreeHundred - index}"))]);
            TheAdminHasChosen(gravity, states);

            var tab = WhenTheCoachOpensTheRefinementTab(gravity);

            ThenTheRowsAre(tab, [.. Enumerable.Range(0, ThreeHundred).Select(index => $"GR-{1000 + index}").Reverse()]);
        }

        private int GivenGravityRefinesInBacklogAnalysingAndNextAndItsTrackerHoldsWorkInEveryState()
        {
            var gravity = ATeamMappedLikeGravity("Team Gravity");
            TheTrackerHolds(gravity,
                new Held("GR-040", "Billing export", Implementation, StateCategories.Doing, "1"),
                new Held("GR-058", "User activity tracking", Next, StateCategories.Doing, "2"),
                new Held("GR-059", "Advanced search filters", Next, StateCategories.Doing, "3"),
                new Held("GR-051", "Advanced reporting module", Analysing, StateCategories.Doing, "4", ReportingFeature),
                new Held("GR-073", "Configuration management", Backlog, StateCategories.ToDo, "5"),
                new Held("GR-001", "User authentication system", Done, StateCategories.Done, "6"));
            TheAdminHasChosen(gravity, Backlog, Analysing, Next);
            return gravity;
        }

        private int ATeamMappedLikeGravity(string name) => ATeam(name, RefinementPortGivens.GravitysStates);

        private int ATeam(string name, TeamStates states, params StateMapping[] mappings)
        {
            var id = Givens.ATeam(name, states, ThroughputHistoryDays);

            using var scope = NewScope();
            var units = scope.ServiceProvider.GetRequiredService<IRepository<Team>>();
            units.GetById(id)!.StateMappings = [.. mappings];
            units.Save().GetAwaiter().GetResult();
            return id;
        }

        private void TheTrackerHolds(int unitId, params Held[] held)
        {
            using var scope = NewScope();
            var owner = scope.ServiceProvider.GetRequiredService<IRepository<Team>>().GetById(unitId)!;
            var workItems = scope.ServiceProvider.GetRequiredService<IWorkItemRepository>();

            foreach (var item in held)
            {
                workItems.Add(new WorkItem
                {
                    Team = owner,
                    TeamId = owner.Id,
                    ReferenceId = item.ReferenceId,
                    Name = item.Name,
                    Type = "User Story",
                    State = item.State,
                    StateCategory = item.Category,
                    Order = item.Rank,
                    Url = TrackerAddressOf(item.ReferenceId),
                    ParentReferenceId = item.Parent,
                });
            }

            workItems.Save().GetAwaiter().GetResult();
        }

        private void TheAdminHasChosen(int unitId, params string[] states) => TheAdminSaves(unitId, doingStates: null, chosen: states);

        /// <summary>The settings save as it treats refinement: the Doing states it is given, and only the states that can still be chosen.</summary>
        private void TheAdminSaves(int unitId, List<string>? doingStates, string[]? chosen)
        {
            using var scope = NewScope();
            var units = scope.ServiceProvider.GetRequiredService<IRepository<Team>>();
            var store = scope.ServiceProvider.GetRequiredService<IRefinementSettingsStore>();
            var unit = units.GetById(unitId)!;
            unit.DoingStates = doingStates ?? unit.DoingStates;

            var form = new TeamSettingDto
            {
                Refinement = chosen is null ? null : new RefinementSettingsDto { States = [.. chosen.Select(state => new RefinementStateSettingDto { State = state })] },
            };
            var saved = new TeamOnItsConnection(unit, new WorkTrackingSystemConnection { Id = unit.WorkTrackingSystemConnectionId }).RefinementSettingsAsSaved(form, store.Of(unitId))
                ?? throw new InvalidOperationException($"the save of unit {unitId} chose no refinement states");

            store.Stage(unit, saved);
            units.Save().GetAwaiter().GetResult();
        }

        private List<string> StoredStatesOf(int unitId)
        {
            using var scope = NewScope();
            return [.. scope.ServiceProvider.GetRequiredService<IRefinementSettingsStore>().Of(unitId)!.States.Select(setting => setting.State)];
        }

        private string StoredSettingsOf(int unitId)
        {
            using var scope = NewScope();
            return JsonSerializer.Serialize(scope.ServiceProvider.GetRequiredService<IRefinementSettingsStore>().Of(unitId));
        }

        private int WorkItemsStoredFor(int unitId)
        {
            using var scope = NewScope();
            return scope.ServiceProvider.GetRequiredService<IWorkItemRepository>().ItemsOfTeam(unitId).Count;
        }

        private static string TrackerAddressOf(string referenceId) => $"https://tracker.example/browse/{referenceId}";

        private static void ThenTheRowsAre(RefinementViewDto tab, params string[] referenceIds)
            => Assert.That(tab.WorkItems.Select(row => row.ReferenceId), Is.EqualTo(referenceIds));

        private static void ThenTheRowReads(RefinementViewDto tab, string referenceId, string name, string state, string parentReferenceId)
        {
            var row = tab.WorkItems.Single(candidate => candidate.ReferenceId == referenceId);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(row.Name, Is.EqualTo(name));
                Assert.That(row.Url, Is.EqualTo(TrackerAddressOf(referenceId)));
                Assert.That(row.State, Is.EqualTo(state));
                Assert.That(row.ParentReferenceId, Is.EqualTo(parentReferenceId));
            }
        }

        private sealed record Held(string ReferenceId, string Name, string State, StateCategories Category, string Rank, string Parent = "");
    }
}
