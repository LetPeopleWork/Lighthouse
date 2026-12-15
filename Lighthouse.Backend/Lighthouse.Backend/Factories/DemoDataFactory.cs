﻿using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Refinement;
using Lighthouse.Backend.Models.WorkItemRules;
using System.Text.RegularExpressions;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Factories
{
    public class DemoDataFactory : IDemoDataFactory
    {
        private const string Backlog = "Backlog";
        private const string Next = "Next";
        private const string Analysing = "Analysing";
        private const string StoryPoints = "Story Points";

        // Pinned like the connection's own id, so a Team can name its estimation field before anything is saved.
        private const int StoryPointsFieldId = 1886;

        private readonly IWorkTrackingSystemFactory workTrackingSystemFactory;
        private readonly ILighthouseClock clock;

        public DemoDataFactory(IWorkTrackingSystemFactory workTrackingSystemFactory, ILighthouseClock clock)
        {
            this.workTrackingSystemFactory = workTrackingSystemFactory;
            this.clock = clock;
        }

        public Portfolio CreateDemoProject(string name) => CreateDemoUpperUnit(name, "Epic");

        public Portfolio CreateDemoTopLevelUnit(string name, LevelId level)
        {
            var unit = CreateDemoUpperUnit(name, "Objective");
            unit.PlaceOnUpperLevel(level);
            return unit;
        }

        private Portfolio CreateDemoUpperUnit(string name, string itemType)
        {
            var unit = new Portfolio
            {
                Name = name,
                BlockedRuleSetJson = BlockedTagRuleSetJson("feature.tags"),
                BlockedStalenessThresholdDays = 5,
                ToDoStates = new List<string> { Backlog },
                DoingStates = new List<string> { Next, Analysing, "Implementation", "Waiting for Verification", "Verification" },
                DoneStates = new List<string> { "Done" },
                WorkItemTypes = new List<string> { itemType },
                CycleTimeDefinitions = CreateDemoCycleTimeDefinitions(),
                DataRetrievalValue = ParseCsv(name)
            };

            unit.ReadOnly(unit.WorkItemTypes, needsItemTypes: false);
            return unit;
        }

        public Team CreateDemoTeam(string name)
        {
            var demoTeam = new Team
            {
                Name = name,
                BlockedRuleSetJson = BlockedTagRuleSetJson("workitem.tags"),
                BlockedStalenessThresholdDays = 5,
                ToDoStates = new List<string> { Backlog },
                DoingStates = new List<string> { Next, Analysing, "Implementation", "Waiting for Verification", "Verification" },
                DoneStates = new List<string> { "Done" },
                WorkItemTypes = new List<string> { "User Story", "Bug" },
                CycleTimeDefinitions = CreateDemoCycleTimeDefinitions(),
                // A published target, so the demo shows everything that depends on one: the SLE
                // line, the risk column, the at-risk count and the chart's risk background. Without
                // it a whole feature is invisible to anyone evaluating Lighthouse.
                ServiceLevelExpectationProbability = 85,
                ServiceLevelExpectationRange = 7,
                DataRetrievalValue = ParseCsv(name),
            };

            if (name == DemoTeamNames.GoodThroughput)
            {
                demoTeam.OwnEstimation(new EstimationBundle(StoryPointsFieldId, StoryPoints, false, []));
            }

            demoTeam.ReadOnly(demoTeam.WorkItemTypes, needsItemTypes: false);
            return demoTeam;
        }

        // One Team shows the Refinement tab at work while every other Team shows it switched off,
        // so a demo has both sides of it to look at.
        public RefinementSettings? CreateDemoRefinementSettings(string teamName)
        {
            if (teamName != DemoTeamNames.OldItems)
            {
                return null;
            }

            return new RefinementSettings
            {
                States =
                [
                    new RefinementStateSetting { State = Backlog },
                    new RefinementStateSetting { State = Analysing },
                    new RefinementStateSetting { State = Next },
                ],
                Cadence = RefinementCadence.Of([DayOfWeek.Thursday], intervalWeeks: 1, anchorWeek: null),
            };
        }

        public WorkTrackingSystemConnection CreateDemoWorkTrackingSystemConnection()
        {
            var workTrackingSystemConnection = workTrackingSystemFactory.CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.Csv);

            workTrackingSystemConnection.Name = "Demo Data CSV Connector";
            workTrackingSystemConnection.Id = 1886;

            workTrackingSystemConnection.Options.Single(x => x.Key == CsvWorkTrackingOptionNames.DateTimeFormat).Value = "yyyy-MM-dd";
            workTrackingSystemConnection.Options.Single(x => x.Key == CsvWorkTrackingOptionNames.TagSeparator).Value = "|";
            workTrackingSystemConnection.Options.Single(x => x.Key == CsvWorkTrackingOptionNames.ParentReferenceIdHeader).Value = "Parent";
            workTrackingSystemConnection.Options.Single(x => x.Key == CsvWorkTrackingOptionNames.StartedDateHeader).Value = "StartedDate";
            workTrackingSystemConnection.Options.Single(x => x.Key == CsvWorkTrackingOptionNames.ClosedDateHeader).Value = "ClosedDate";
            workTrackingSystemConnection.Options.Single(x => x.Key == CsvWorkTrackingOptionNames.StateEnteredDateHeader).Value = "StateEnteredDate";
            workTrackingSystemConnection.Options.Single(x => x.Key == CsvWorkTrackingOptionNames.DependsOnHeader).Value = "DependsOn";
            workTrackingSystemConnection.Options.Single(x => x.Key == CsvWorkTrackingOptionNames.SynthesizeStateJourneyForDemo).Value = bool.TrueString;

            workTrackingSystemConnection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition
            {
                Id = StoryPointsFieldId,
                DisplayName = StoryPoints,
                Reference = StoryPoints,
            });

            return workTrackingSystemConnection;
        }

        private static List<CycleTimeDefinition> CreateDemoCycleTimeDefinitions()
        {
            return new List<CycleTimeDefinition>
            {
                new CycleTimeDefinition
                {
                    Id = 1,
                    Name = "Lead Time (End to End)",
                    StartState = "Backlog",
                    EndState = "Done",
                },
                new CycleTimeDefinition
                {
                    Id = 2,
                    Name = "Analysis to Done",
                    StartState = "Analysing",
                    EndState = "Done",
                },
            };
        }

        private string ParseCsv(string csvName)
        {
            var csvContent = File.ReadAllText($"Factories/DemoData/{csvName}.csv");

            return ReplaceDatePlaceholders(csvContent);
        }

        private string ReplaceDatePlaceholders(string csvContent)
        {
            var pattern = @"\{(w?)(-?\d+)\}";
            var today = clock.Today;

            return Regex.Replace(csvContent, pattern, match =>
            {
                int daysOffset = int.Parse(match.Groups[2].Value);
                var isBusinessDayOffset = match.Groups[1].Value == "w";

                var targetDate = isBusinessDayOffset
                    ? BusinessDaysBefore(today, Math.Abs(daysOffset))
                    : today.AddDays(daysOffset);

                return targetDate.ToString("yyyy-MM-dd");
            }, RegexOptions.None, TimeSpan.FromSeconds(1));
        }

        private static DateOnly BusinessDaysBefore(DateOnly today, int businessDays)
        {
            var date = today;

            while (IsWeekend(date))
            {
                date = date.AddDays(-1);
            }

            for (var remaining = businessDays; remaining > 0; remaining--)
            {
                do
                {
                    date = date.AddDays(-1);
                }
                while (IsWeekend(date));
            }

            return date;
        }

        private static bool IsWeekend(DateOnly date)
        {
            return date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
        }

        private static string BlockedTagRuleSetJson(string fieldKey)
        {
            var ruleSet = new WorkItemRuleSet
            {
                Mode = WorkItemRuleSet.ModeOr,
                Conditions = [new WorkItemRuleCondition { FieldKey = fieldKey, Operator = RuleOperators.Contains, Value = "Blocked" }],
            };

            return WorkItemRuleSetJson.Serialize(ruleSet);
        }
    }

    public static class DemoTeamNames
    {
        public static string GoodThroughput => "Team Zenith";

        public static string ConstantlyIncreasingWip => "Team Voyager";

        public static string SpikedThroughput => "Team Pulsar";

        public static string OldItems => "Team Gravity";

        public static string PartTimeWork => "Team Lightspeed";

        // Contributes to a shared Epic but has closed nothing, so it has no throughput to forecast from.
        public static string NoThroughput => "Team Meridian";

        // Closed work on only three days, below the five active days a forecast needs to be trusted.
        public static string ThinThroughput => "Team Equinox";
    }

    public static class DemoProjectNames
    {
        public static string EpicForecast => "Project Apollo";

        public static string LaunchAlignment => "Project Orion";

        public static string ProjectWithDependencies => "Project Ocean Explorer";

        public static string QuarterlyPlanning => "Project NeuroLink City";

        public static string NewProductInitiative => "Project Altobelli";
    }

    /// <summary>The upper units a scenario puts on a level above the one right above the Teams.</summary>
    public static class DemoTopLevelUnitNames
    {
        public static string Artemis => "Program Artemis";

        public static string Odyssey => "Program Odyssey";
    }
}
