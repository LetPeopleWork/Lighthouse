using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Refinement;
using Lighthouse.Backend.Modules.Forecasting.Contracts;

namespace Lighthouse.Backend.API.Helpers
{
    public static class TeamExtensions
    {
        extension(TeamSettingDto teamSetting)
        {
            /// <summary>The capacity a settings request asks for, with the same values the Team's own columns take from it.</summary>
            public LeafCapacityValues RequestedCapacity()
                => new(teamSetting.FeatureWIP, teamSetting.UseFixedDatesForThroughput, teamSetting.ThroughputHistory,
                    AsUtc(teamSetting.ThroughputHistoryStartDate), AsUtc(teamSetting.ThroughputHistoryEndDate), teamSetting.ForecastFilterRuleSetJson);
        }

        private static DateTime? AsUtc(DateTime? day) => day.HasValue ? DateTime.SpecifyKind(day.Value, DateTimeKind.Utc) : null;

        extension(Team team)
        {
            public TeamDto CreateTeamDto(List<Portfolio> allPortfolios, IReadOnlyDictionary<int, IReadOnlyList<Feature>> featuresByPortfolio, DateOnly today, ISet<int>? readablePortfolioIds = null)
            {
                var teamDto = new TeamDto(team, today);

                var portfolios = allPortfolios.Where(p => Feature.LeafUnitIdsOf(featuresByPortfolio[p.Id]).Contains(team.Id));
                if (readablePortfolioIds is not null)
                {
                    portfolios = portfolios.Where(p => readablePortfolioIds.Contains(p.Id));
                }

                var visiblePortfolios = portfolios.ToList();
                var portfolioReferences = visiblePortfolios.Select(t => new EntityReferenceDto(t.Id, t.Name));
                var features = visiblePortfolios
                    .SelectMany(p => featuresByPortfolio[p.Id])
                    .Where(f => f.FeatureWork.Exists(rw => rw.TeamId == team.Id))
                    .Select(f => new EntityReferenceDto(f.Id, f.Name));

                teamDto.Portfolios.AddRange(portfolioReferences);
                teamDto.Features.AddRange(features);
                return teamDto;
            }
        }

        extension(TeamOnItsConnection teamOnItsConnection)
        {
            public TeamSettingDto ToTeamSettingDto(LeafCapacityView capacity, DateOnly today)
            {
                var window = capacity.ThroughputWindowOn(today);

                return new TeamSettingDto(teamOnItsConnection, today)
                {
                    ThroughputHistory = capacity.ThroughputHistoryDays,
                    UseFixedDatesForThroughput = capacity.UseFixedDatesForThroughput,
                    ThroughputHistoryStartDate = window.StartDate,
                    ThroughputHistoryEndDate = window.EndDate,
                    FeatureWIP = capacity.FeatureWip,
                    ForecastFilterRuleSetJson = capacity.ForecastFilterRuleSetJson,
                };
            }

            /// <summary>For a sync that did not pass the settings checks: the days come from the sent settings as stored.</summary>
            public void SyncTeamWithTeamSettings(TeamSettingDto teamSetting)
                => teamOnItsConnection.SyncTeamWithTeamSettings(teamSetting,
                    new TeamSettingsBuilt(StalenessThresholds.Stored(teamSetting.StalenessThresholdDays, teamSetting.BlockedStalenessThresholdDays), StateMappings.Stored(TrimmedMappings(teamSetting))));

            public void SyncTeamWithTeamSettings(TeamSettingDto teamSetting, TeamSettingsBuilt built)
            {
                var team = teamOnItsConnection.Team;
                team.Name = teamSetting.Name;
                team.DataRetrievalValue = teamSetting.DataRetrievalValue;

                teamOnItsConnection.TakeFollowableSettingsAsSent(teamSetting);

                team.FeatureWIP = teamSetting.FeatureWIP;
                team.UseFixedDatesForThroughput = teamSetting.UseFixedDatesForThroughput;
                team.ThroughputHistory = teamSetting.ThroughputHistory;
                team.ThroughputHistoryStartDate = AsUtc(teamSetting.ThroughputHistoryStartDate);
                team.ThroughputHistoryEndDate = AsUtc(teamSetting.ThroughputHistoryEndDate);
                team.WorkItemTypes = teamSetting.WorkItemTypes;
                team.WorkTrackingSystemConnectionId = teamSetting.WorkTrackingSystemConnectionId;
                team.DoneItemsCutoffDays = teamSetting.DoneItemsCutoffDays;
                team.SystemWIPLimit = teamSetting.SystemWIPLimit;
                team.ProcessBehaviourChartBaselineStartDate = teamSetting.ProcessBehaviourChartBaselineStartDate.HasValue ? DateTime.SpecifyKind(teamSetting.ProcessBehaviourChartBaselineStartDate.Value, DateTimeKind.Utc) : null;
                team.ProcessBehaviourChartBaselineEndDate = teamSetting.ProcessBehaviourChartBaselineEndDate.HasValue ? DateTime.SpecifyKind(teamSetting.ProcessBehaviourChartBaselineEndDate.Value, DateTimeKind.Utc) : null;
                team.ForecastFilterRuleSetJson = teamSetting.ForecastFilterRuleSetJson;
                team.TakeStaleness(built.Staleness);

                SyncStates(team, teamSetting, built.StateMappings);
                SyncServiceLevelExpectation(team, teamSetting);
                SyncBlockedItems(team, teamSetting);
                SyncWaitStates(team, teamSetting);
                SyncCycleTimeDefinitions(team, teamSetting);
                SyncRefinement(team, teamSetting);
            }
        }

        // The mappings go first: a list is read against the groups sent in the same save, and is stored as the
        // tracker's raw states, with any group's name replaced by its states.
        private static void SyncStates(Team team, TeamSettingDto teamSetting, StateMappings stateMappings)
        {
            team.TakeStateMappings(stateMappings);

            team.ToDoStates = team.NormalisedStatesFor(StateListEntries.Trimmed(teamSetting.ToDoStates));
            team.DoingStates = team.NormalisedStatesFor(StateListEntries.Trimmed(teamSetting.DoingStates));
            team.DoneStates = team.NormalisedStatesFor(StateListEntries.Trimmed(teamSetting.DoneStates));
        }

        private static void SyncBlockedItems(Team team, TeamSettingDto teamSetting)
        {
            team.BlockedRuleSetJson = teamSetting.BlockedRuleSetJson;
        }

        private static void SyncWaitStates(Team team, TeamSettingDto teamSetting)
        {
            team.WaitStates = TrimListEntries(teamSetting.WaitStates);
        }

        private static void SyncServiceLevelExpectation(Team team, TeamSettingDto teamSetting)
        {
            team.ServiceLevelExpectationProbability = teamSetting.ServiceLevelExpectationProbability;
            team.ServiceLevelExpectationRange = teamSetting.ServiceLevelExpectationRange;
        }

        private static List<StateMapping> TrimmedMappings(TeamSettingDto teamSetting)
            => [.. teamSetting.StateMappings.Select(dto => new StateMapping
            {
                Name = dto.Name.Trim(),
                States = [.. dto.States.Select(state => state.Trim())],
            })];

        private static void SyncCycleTimeDefinitions(Team team, TeamSettingDto teamSetting)
        {
            var existingIds = team.CycleTimeDefinitions.Select(definition => definition.Id).ToHashSet();
            var nextId = existingIds.Count == 0 ? 1 : existingIds.Max() + 1;

            team.CycleTimeDefinitions = teamSetting.CycleTimeDefinitions
                .Select(dto => new CycleTimeDefinition
                {
                    Id = dto.Id > 0 && existingIds.Contains(dto.Id) ? dto.Id : nextId++,
                    Name = dto.Name.Trim(),
                    StartState = dto.StartState.Trim(),
                    EndState = dto.EndState.Trim(),
                })
                .ToList();
        }

        // Only To Do and Doing states can mean refinement, and the only way a chosen state stops being one is an
        // admin changing those lists in this same save, so it leaves the refinement states right here, in front of
        // them. That includes a form opened before the change that still sends the state as chosen.
        private static void SyncRefinement(Team team, TeamSettingDto teamSetting)
        {
            var chosen = teamSetting.Refinement?.States.Select(dto => dto.State) ?? team.RefinementSettings?.States.Select(setting => setting.State);
            if (chosen is null)
            {
                return;
            }

            var candidates = team.DisplayStatesFor(StateCategories.ToDo).Concat(team.DisplayStatesFor(StateCategories.Doing))
                .GroupBy(state => state, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);

            var settings = team.RefinementSettings ?? new RefinementSettings();
            settings.States = chosen
                .Select(state => candidates.GetValueOrDefault(state.Trim()))
                .OfType<string>()
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Select(state => new RefinementStateSetting { State = state })
                .ToList();
            SyncReadiness(settings, teamSetting.Refinement?.Readiness);
            SyncStageRules(settings, teamSetting.Refinement?.StageRules);
            SyncCadence(settings, teamSetting.Refinement?.Cadence);
            SyncBand(settings, teamSetting.Refinement?.Band);

            team.RefinementSettings = settings;
        }

        private static void SyncReadiness(RefinementSettings settings, ReadinessSettingDto? readiness)
        {
            if (readiness is null)
            {
                return;
            }

            settings.Readiness = readiness.AppliedTo(settings.Readiness);
        }

        private static void SyncStageRules(RefinementSettings settings, StageRulesDto? stageRules)
        {
            if (stageRules is null)
            {
                return;
            }

            settings.StageRules = stageRules.AppliedTo(settings.StageRules);
        }

        private static void SyncCadence(RefinementSettings settings, RefinementCadenceDto? cadence)
        {
            if (cadence is null)
            {
                return;
            }

            settings.Cadence = cadence.ToCadence();
        }

        private static void SyncBand(RefinementSettings settings, RefinementBandDto? band)
        {
            if (band is null)
            {
                return;
            }

            settings.Band = band.AppliedTo(settings.Band);
        }

        private static List<string> TrimListEntries(List<string> list)
        {
            return list.Select(s => s.Trim()).ToList();
        }
    }
}