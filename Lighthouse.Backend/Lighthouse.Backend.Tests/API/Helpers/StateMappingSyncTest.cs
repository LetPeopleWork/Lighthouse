using System.Text.Json;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Refinement;
using Lighthouse.Backend.Models.WorkItemRules;

namespace Lighthouse.Backend.Tests.API.Helpers
{
    public class StateMappingSyncTest
    {
        [Test]
        public void SyncTeamWithTeamSettings_SyncsStateMappings()
        {
            var team = new Team();
            var dto = new TeamSettingDto
            {
                WorkTrackingSystemConnectionId = 1,
                StateMappings =
                [
                    new StateMappingDto { Name = "In Progress", States = ["Active", "Resolved"] },
                    new StateMappingDto { Name = "Waiting", States = ["Blocked"] }
                ]
            };

            team.OnAConnectionWithoutDefaults().SyncTeamWithTeamSettings(dto);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(team.StateMappings, Has.Count.EqualTo(2));
                Assert.That(team.StateMappings[0].Name, Is.EqualTo("In Progress"));
                Assert.That(team.StateMappings[0].States, Is.EquivalentTo(["Active", "Resolved"]));
                Assert.That(team.StateMappings[1].Name, Is.EqualTo("Waiting"));
                Assert.That(team.StateMappings[1].States, Is.EquivalentTo(["Blocked"]));
            }
        }

        [Test]
        public void SyncTeamWithTeamSettings_EmptyStateMappings_ClearsExisting()
        {
            var team = new Team();
            team.StateMappings.Add(new StateMapping { Name = "Old", States = ["X"] });

            var dto = new TeamSettingDto
            {
                WorkTrackingSystemConnectionId = 1,
                StateMappings = []
            };

            team.OnAConnectionWithoutDefaults().SyncTeamWithTeamSettings(dto);

            Assert.That(team.StateMappings, Is.Empty);
        }

        /// <summary>A2: re-reading a raw state under a different name costs no purge - the next full cycle re-derives it.</summary>
        [Test]
        public void WorkItemRelatedSettingsChanged_StateMappingsChanged_ReturnsFalse()
        {
            var team = new Team
            {
                DataRetrievalValue = "project = X",
                WorkTrackingSystemConnectionId = 1,
                WorkItemTypes = ["Bug"],
                ToDoStates = ["New"],
                DoingStates = ["Active"],
                DoneStates = ["Closed"]
            };
            team.StateMappings.Add(new StateMapping { Name = "A", States = ["X"] });

            var dto = new TeamSettingDto
            {
                DataRetrievalValue = "project = X",
                WorkTrackingSystemConnectionId = 1,
                WorkItemTypes = ["Bug"],
                ToDoStates = ["New"],
                DoingStates = ["Active"],
                DoneStates = ["Closed"],
                StateMappings = [new StateMappingDto { Name = "A", States = ["Y"] }]
            };

            var result = team.WorkItemRelatedSettingsChanged(dto);

            Assert.That(result, Is.False);
        }

        [Test]
        public void WorkItemRelatedSettingsChanged_StateMappingsUnchanged_ReturnsFalse()
        {
            var team = new Team
            {
                DataRetrievalValue = "project = X",
                WorkTrackingSystemConnectionId = 1,
                WorkItemTypes = ["Bug"],
                ToDoStates = ["New"],
                DoingStates = ["Active"],
                DoneStates = ["Closed"]
            };
            team.StateMappings.Add(new StateMapping { Name = "A", States = ["X"] });

            var dto = new TeamSettingDto
            {
                DataRetrievalValue = "project = X",
                WorkTrackingSystemConnectionId = 1,
                WorkItemTypes = ["Bug"],
                ToDoStates = ["New"],
                DoingStates = ["Active"],
                DoneStates = ["Closed"],
                StateMappings = [new StateMappingDto { Name = "A", States = ["X"] }]
            };

            var result = team.WorkItemRelatedSettingsChanged(dto);

            Assert.That(result, Is.False);
        }

        /// <summary>A2: adding the first mapping costs no purge either - the shape of the edit does not change the answer.</summary>
        [Test]
        public void WorkItemRelatedSettingsChanged_StateMappingsAddedWhenNone_ReturnsFalse()
        {
            var team = new Team
            {
                DataRetrievalValue = "project = X",
                WorkTrackingSystemConnectionId = 1,
                WorkItemTypes = ["Bug"],
                ToDoStates = ["New"],
                DoingStates = ["Active"],
                DoneStates = ["Closed"]
            };

            var dto = new TeamSettingDto
            {
                DataRetrievalValue = "project = X",
                WorkTrackingSystemConnectionId = 1,
                WorkItemTypes = ["Bug"],
                ToDoStates = ["New"],
                DoingStates = ["Active"],
                DoneStates = ["Closed"],
                StateMappings = [new StateMappingDto { Name = "A", States = ["X"] }]
            };

            var result = team.WorkItemRelatedSettingsChanged(dto);

            Assert.That(result, Is.False);
        }

        /// <summary>
        /// Naming refinement states says nothing new about the work the Team fetches, so it must never
        /// cost the Team the Work Items it holds - a true answer here deletes them.
        /// </summary>
        [TestCase(new string[0], new[] { "Backlog", "Analysing" })]
        [TestCase(new[] { "Backlog" }, new[] { "Backlog", "Next" })]
        [TestCase(new[] { "Backlog", "Analysing" }, new string[0])]
        public void WorkItemRelatedSettingsChanged_RefinementStatesChanged_ReturnsFalse(string[] storedStates, string[] savedStates)
        {
            var team = new Team
            {
                DataRetrievalValue = "project = X",
                WorkTrackingSystemConnectionId = 1,
                WorkItemTypes = ["Bug"],
                ToDoStates = ["Backlog"],
                DoingStates = ["Analysing", "Next"],
                DoneStates = ["Closed"],
                RefinementSettings = new RefinementSettings
                {
                    States = [.. storedStates.Select(state => new RefinementStateSetting { State = state })],
                },
            };

            var dto = new TeamSettingDto
            {
                DataRetrievalValue = "project = X",
                WorkTrackingSystemConnectionId = 1,
                WorkItemTypes = ["Bug"],
                ToDoStates = ["Backlog"],
                DoingStates = ["Analysing", "Next"],
                DoneStates = ["Closed"],
                Refinement = new RefinementSettingsDto
                {
                    States = [.. savedStates.Select(state => new RefinementStateSettingDto { State = state })],
                },
            };

            var result = team.WorkItemRelatedSettingsChanged(dto);

            Assert.That(result, Is.False);
        }

        /// <summary>
        /// How many votes make a Work Item Ready says nothing about which Work Items the Team fetches either.
        /// </summary>
        [TestCase(3, 3, 1, 2)]
        [TestCase(1, 1, null, 2)]
        [TestCase(2, 5, 4, null)]
        public void WorkItemRelatedSettingsChanged_ReadinessChanged_ReturnsFalse(int minYes, int minVoters, int? discussWhenNo, int? discussWhenYesIf)
        {
            var team = new Team
            {
                DataRetrievalValue = "project = X",
                WorkTrackingSystemConnectionId = 1,
                WorkItemTypes = ["Bug"],
                ToDoStates = ["Backlog"],
                DoingStates = ["Analysing"],
                DoneStates = ["Closed"],
                RefinementSettings = new RefinementSettings
                {
                    States = [new RefinementStateSetting { State = "Backlog" }],
                    Readiness = new ReadinessSetting { MinYes = 2, MinVoters = 2 },
                },
            };

            var dto = new TeamSettingDto
            {
                DataRetrievalValue = "project = X",
                WorkTrackingSystemConnectionId = 1,
                WorkItemTypes = ["Bug"],
                ToDoStates = ["Backlog"],
                DoingStates = ["Analysing"],
                DoneStates = ["Closed"],
                Refinement = new RefinementSettingsDto
                {
                    States = [new RefinementStateSettingDto { State = "Backlog" }],
                    Readiness = new ReadinessSettingDto
                    {
                        MinYes = minYes,
                        MinVoters = minVoters,
                        DiscussWhen = new DiscussionRulesDto { No = discussWhenNo, YesIf = discussWhenYesIf },
                    },
                },
            };

            var result = team.WorkItemRelatedSettingsChanged(dto);

            Assert.That(result, Is.False);
        }

        /// <summary>
        /// Which Work Items in refinement count as Ready or being refined says nothing about which Work Items
        /// the Team fetches.
        /// </summary>
        [TestCase(false, false, true, true)]
        [TestCase(true, true, false, false)]
        [TestCase(true, false, false, true)]
        public void WorkItemRelatedSettingsChanged_StageRulesChanged_ReturnsFalse(bool storedReady, bool storedBeingRefined, bool savedReady, bool savedBeingRefined)
        {
            var team = new Team
            {
                DataRetrievalValue = "project = X",
                WorkTrackingSystemConnectionId = 1,
                WorkItemTypes = ["Bug"],
                ToDoStates = ["Backlog"],
                DoingStates = ["Analysing"],
                DoneStates = ["Closed"],
                RefinementSettings = new RefinementSettings
                {
                    States = [new RefinementStateSetting { State = "Backlog" }],
                    StageRules = new StageRules
                    {
                        Ready = storedReady ? TagsContain("ready") : null,
                        BeingRefined = storedBeingRefined ? TagsContain("analysing") : null,
                    },
                },
            };

            var dto = new TeamSettingDto
            {
                DataRetrievalValue = "project = X",
                WorkTrackingSystemConnectionId = 1,
                WorkItemTypes = ["Bug"],
                ToDoStates = ["Backlog"],
                DoingStates = ["Analysing"],
                DoneStates = ["Closed"],
                Refinement = new RefinementSettingsDto
                {
                    States = [new RefinementStateSettingDto { State = "Backlog" }],
                    StageRules = new StageRulesDto
                    {
                        Ready = savedReady ? new StageRuleDto(TagsContain("ready")) : null,
                        BeingRefined = savedBeingRefined ? new StageRuleDto(TagsContain("analysing")) : null,
                    },
                },
            };

            var result = team.WorkItemRelatedSettingsChanged(dto);

            Assert.That(result, Is.False);
        }

        /// <summary>When the Team refines says nothing about which Work Items the Team fetches.</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void WorkItemRelatedSettingsChanged_CadenceChanged_ReturnsFalse(bool storedCadence)
        {
            var team = new Team
            {
                DataRetrievalValue = "project = X",
                WorkTrackingSystemConnectionId = 1,
                WorkItemTypes = ["Bug"],
                ToDoStates = ["Backlog"],
                DoingStates = ["Analysing"],
                DoneStates = ["Closed"],
                RefinementSettings = new RefinementSettings
                {
                    States = [new RefinementStateSetting { State = "Backlog" }],
                    Cadence = storedCadence ? RefinementCadence.Of([DayOfWeek.Monday], 1, null) : null,
                },
            };

            var dto = new TeamSettingDto
            {
                DataRetrievalValue = "project = X",
                WorkTrackingSystemConnectionId = 1,
                WorkItemTypes = ["Bug"],
                ToDoStates = ["Backlog"],
                DoingStates = ["Analysing"],
                DoneStates = ["Closed"],
                Refinement = new RefinementSettingsDto
                {
                    States = [new RefinementStateSettingDto { State = "Backlog" }],
                    Cadence = new RefinementCadenceDto { Weekdays = [nameof(DayOfWeek.Thursday)], IntervalWeeks = 2, AnchorWeek = new DateOnly(2026, 10, 5) },
                },
            };

            var result = team.WorkItemRelatedSettingsChanged(dto);

            Assert.That(result, Is.False);
        }

        /// <summary>The likelihoods the range is read at say nothing about which Work Items the Team fetches.</summary>
        [Test]
        public void WorkItemRelatedSettingsChanged_BandChanged_ReturnsFalse()
        {
            var team = new Team
            {
                DataRetrievalValue = "project = X",
                WorkTrackingSystemConnectionId = 1,
                WorkItemTypes = ["Bug"],
                ToDoStates = ["Backlog"],
                DoingStates = ["Analysing"],
                DoneStates = ["Closed"],
                RefinementSettings = new RefinementSettings
                {
                    States = [new RefinementStateSetting { State = "Backlog" }],
                },
            };

            var dto = new TeamSettingDto
            {
                DataRetrievalValue = "project = X",
                WorkTrackingSystemConnectionId = 1,
                WorkItemTypes = ["Bug"],
                ToDoStates = ["Backlog"],
                DoingStates = ["Analysing"],
                DoneStates = ["Closed"],
                Refinement = new RefinementSettingsDto
                {
                    States = [new RefinementStateSettingDto { State = "Backlog" }],
                    Band = new RefinementBandDto { LowPercentile = 60, HighPercentile = 95 },
                },
            };

            var result = team.WorkItemRelatedSettingsChanged(dto);

            Assert.That(result, Is.False);
        }

        /// <summary>A cadence naming no weekday is no cadence, so it is stored as none rather than as an empty one.</summary>
        [Test]
        public void SyncTeamWithTeamSettings_CadenceWithoutWeekdays_LeavesTheTeamWithoutACadence()
        {
            var team = new Team
            {
                ToDoStates = ["Backlog"],
                RefinementSettings = new RefinementSettings
                {
                    States = [new RefinementStateSetting { State = "Backlog" }],
                    Cadence = RefinementCadence.Of([DayOfWeek.Thursday], 1, null),
                },
            };
            var dto = new TeamSettingDto
            {
                ToDoStates = ["Backlog"],
                Refinement = new RefinementSettingsDto
                {
                    States = [new RefinementStateSettingDto { State = "Backlog" }],
                    Cadence = new RefinementCadenceDto { Weekdays = [], IntervalWeeks = 1 },
                },
            };

            team.OnAConnectionWithoutDefaults().SyncTeamWithTeamSettings(dto);

            Assert.That(team.RefinementSettings.Cadence, Is.Null);
        }

        /// <summary>The validator refuses such a save; a caller that skips it still never stores a day that does not exist.</summary>
        [Test]
        public void SyncTeamWithTeamSettings_CadenceNamingSomethingOtherThanAWeekday_KeepsOnlyTheWeekdays()
        {
            var team = new Team { ToDoStates = ["Backlog"] };
            var dto = new TeamSettingDto
            {
                ToDoStates = ["Backlog"],
                Refinement = new RefinementSettingsDto
                {
                    States = [new RefinementStateSettingDto { State = "Backlog" }],
                    Cadence = new RefinementCadenceDto { Weekdays = ["Funday", "thursday", "8", " Monday"], IntervalWeeks = 1 },
                },
            };

            team.OnAConnectionWithoutDefaults().SyncTeamWithTeamSettings(dto);

            Assert.That(team.RefinementSettings.Cadence?.Weekdays, Is.EqualTo(OnlyThursday));
        }

        [Test]
        public void SyncTeamWithTeamSettings_StageRuleSentAsNull_RemovesOnlyThatRule()
        {
            var team = new Team
            {
                ToDoStates = ["Backlog"],
                RefinementSettings = new RefinementSettings
                {
                    States = [new RefinementStateSetting { State = "Backlog" }],
                    StageRules = new StageRules { Ready = TagsContain("ready"), BeingRefined = TagsContain("analysing") },
                },
            };
            var stageRules = JsonSerializer.Deserialize<StageRulesDto>("""{ "ready": null }""", WebJson)!;
            var dto = new TeamSettingDto
            {
                ToDoStates = ["Backlog"],
                Refinement = new RefinementSettingsDto { States = [new RefinementStateSettingDto { State = "Backlog" }], StageRules = stageRules },
            };

            team.OnAConnectionWithoutDefaults().SyncTeamWithTeamSettings(dto);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(team.RefinementSettings.StageRules.Ready, Is.Null);
                Assert.That(team.RefinementSettings.StageRules.BeingRefined?.Conditions.Single().Value, Is.EqualTo("analysing"));
            }
        }

        /// <summary>
        /// Settings stored before stage rules existed must read back as a Team with no stages, without a migration.
        /// </summary>
        [Test]
        public void RefinementSettings_StoredWithoutStageRules_ReadsBackWithNone()
        {
            const string storedBeforeStageRules = """{ "States": [{ "State": "Backlog", "Stage": 0 }], "Readiness": { "MinYes": 2, "MinVoters": 2 } }""";

            var settings = JsonSerializer.Deserialize<RefinementSettings>(storedBeforeStageRules, StoredJson)!;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(settings.StageRules.Ready, Is.Null);
                Assert.That(settings.StageRules.BeingRefined, Is.Null);
                Assert.That(settings.Readiness.MinYes, Is.EqualTo(2));
            }
        }

        private static readonly DayOfWeek[] OnlyThursday = [DayOfWeek.Thursday];

        private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);

        private static readonly JsonSerializerOptions StoredJson = new(JsonSerializerDefaults.General);

        private static WorkItemRuleSet TagsContain(string tag) => new()
        {
            Conditions = [new WorkItemRuleCondition { FieldKey = "workitem.tags", Operator = "contains", Value = tag }],
        };

        /// <summary>
        /// The positive control the cases above need: without it they agree only because the method
        /// can no longer say true at all, and an accidentally-empty registry would read as green.
        /// </summary>
        [Test]
        public void WorkItemRelatedSettingsChanged_ConnectionChanged_ReturnsTrue()
        {
            var team = new Team
            {
                DataRetrievalValue = "project = X",
                WorkTrackingSystemConnectionId = 1,
                WorkItemTypes = ["Bug"],
                ToDoStates = ["New"],
                DoingStates = ["Active"],
                DoneStates = ["Closed"]
            };
            team.StateMappings.Add(new StateMapping { Name = "A", States = ["X"] });

            var dto = new TeamSettingDto
            {
                DataRetrievalValue = "project = X",
                WorkTrackingSystemConnectionId = 2,
                WorkItemTypes = ["Bug"],
                ToDoStates = ["New"],
                DoingStates = ["Active"],
                DoneStates = ["Closed"],
                StateMappings = [new StateMappingDto { Name = "A", States = ["X"] }]
            };

            var result = team.WorkItemRelatedSettingsChanged(dto);

            Assert.That(result, Is.True);
        }
    }
}
