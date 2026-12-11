using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.API.Helpers
{
    public static class PortfolioExtensions
    {
        public static PortfolioSettingDto ToPortfolioSettingDto(this PortfolioOnItsConnection portfolio, DefaultSizeGuessValues sizeGuess, IEnumerable<int> leafUnitIds, UnitNames unitNames, ISet<int>? readableTeamIds = null)
            => new(portfolio, leafUnitIds, unitNames, readableTeamIds)
            {
                DefaultAmountOfWorkItemsPerFeature = sizeGuess.DefaultAmountOfWorkItemsPerFeature,
                UsePercentileToCalculateDefaultAmountOfWorkItems = sizeGuess.UsePercentileToCalculateDefaultAmountOfWorkItems,
                PercentileHistoryInDays = sizeGuess.PercentileHistoryInDays,
                DefaultWorkItemPercentile = sizeGuess.DefaultWorkItemPercentile,
                OverrideRealChildCountStates = [.. sizeGuess.OverrideRealChildCountStates],
            };

        public static DefaultSizeGuessValues ToDefaultSizeGuess(this PortfolioSettingDto portfolioSetting)
            => new(portfolioSetting.DefaultAmountOfWorkItemsPerFeature, portfolioSetting.UsePercentileToCalculateDefaultAmountOfWorkItems,
                portfolioSetting.PercentileHistoryInDays, portfolioSetting.DefaultWorkItemPercentile, [.. portfolioSetting.OverrideRealChildCountStates]);

        /// <summary>For a sync that did not pass the settings checks: the days come from the sent settings as stored.</summary>
        public static void SyncWithPortfolioSettings(this PortfolioOnItsConnection portfolioOnItsConnection, PortfolioSettingDto portfolioSetting, IUnitReader units)
            => portfolioOnItsConnection.SyncWithPortfolioSettings(portfolioSetting, units,
                new PortfolioSettingsBuilt(StalenessThresholds.Stored(portfolioSetting.StalenessThresholdDays, portfolioSetting.BlockedStalenessThresholdDays), StateMappings.Stored(TrimmedMappings(portfolioSetting))));

        public static void SyncWithPortfolioSettings(this PortfolioOnItsConnection portfolioOnItsConnection, PortfolioSettingDto portfolioSetting, IUnitReader units, PortfolioSettingsBuilt built)
        {
            var project = portfolioOnItsConnection.Portfolio;
            project.Name = portfolioSetting.Name;
            project.WorkItemTypes = portfolioSetting.WorkItemTypes;
            project.DataRetrievalValue = portfolioSetting.DataRetrievalValue;

            project.UsePercentileToCalculateDefaultAmountOfWorkItems = portfolioSetting.UsePercentileToCalculateDefaultAmountOfWorkItems;
            project.DefaultAmountOfWorkItemsPerFeature = portfolioSetting.DefaultAmountOfWorkItemsPerFeature;
            project.DefaultWorkItemPercentile = portfolioSetting.DefaultWorkItemPercentile;
            project.PercentileHistoryInDays = portfolioSetting.PercentileHistoryInDays;
            project.TakeStaleness(built.Staleness);
            project.OverrideRealChildCountStates = portfolioSetting.OverrideRealChildCountStates;
            project.DoneItemsCutoffDays = portfolioSetting.DoneItemsCutoffDays;

            portfolioOnItsConnection.TakeFollowableSettingsAsSent(portfolioSetting);
            portfolioOnItsConnection.TakeDependencyFieldAsSent(portfolioSetting.DependencyFieldSource, portfolioSetting.DependencyOverrideAdditionalFieldDefinitionId);
            portfolioOnItsConnection.TakeSizeEstimateFieldAsSent(portfolioSetting.SizeEstimateSource, portfolioSetting.SizeEstimateAdditionalFieldDefinitionId);
            portfolioOnItsConnection.TakeFeatureOwnerFieldAsSent(portfolioSetting.FeatureOwnerSource, portfolioSetting.FeatureOwnerAdditionalFieldDefinitionId);

            project.WorkTrackingSystemConnectionId = portfolioSetting.WorkTrackingSystemConnectionId;
            project.IgnoreDependencies = portfolioSetting.IgnoreDependencies ?? project.IgnoreDependencies;
            project.InfersDefaultFeatureSize = portfolioSetting.InfersDefaultFeatureSize ?? project.InfersDefaultFeatureSize;
            project.SystemWIPLimit = portfolioSetting.SystemWIPLimit;
            project.ProcessBehaviourChartBaselineStartDate = portfolioSetting.ProcessBehaviourChartBaselineStartDate.HasValue ? DateTime.SpecifyKind(portfolioSetting.ProcessBehaviourChartBaselineStartDate.Value, DateTimeKind.Utc) : null;
            project.ProcessBehaviourChartBaselineEndDate = portfolioSetting.ProcessBehaviourChartBaselineEndDate.HasValue ? DateTime.SpecifyKind(portfolioSetting.ProcessBehaviourChartBaselineEndDate.Value, DateTimeKind.Utc) : null;

            SyncStates(project, portfolioSetting, built.StateMappings);
            SyncCycleTimeDefinitions(project, portfolioSetting);
            SyncTeams(project, portfolioSetting, units);
            SyncServiceLevelExpectation(project, portfolioSetting);
            SyncBlockedItems(project, portfolioSetting);
            SyncWaitStates(project, portfolioSetting);
        }

        // The mappings go first: a list is read against the groups sent in the same save, and is stored as the
        // tracker's raw states, with any group's name replaced by its states.
        private static void SyncStates(Portfolio project, PortfolioSettingDto portfolioSetting, StateMappings stateMappings)
        {
            project.TakeStateMappings(stateMappings);

            project.ToDoStates = project.NormalisedStatesFor(StateListEntries.Trimmed(portfolioSetting.ToDoStates));
            project.DoingStates = project.NormalisedStatesFor(StateListEntries.Trimmed(portfolioSetting.DoingStates));
            project.DoneStates = project.NormalisedStatesFor(StateListEntries.Trimmed(portfolioSetting.DoneStates));
        }

        private static void SyncBlockedItems(Portfolio project, PortfolioSettingDto portfolioSetting)
        {
            project.BlockedRuleSetJson = portfolioSetting.BlockedRuleSetJson;
        }

        private static void SyncWaitStates(Portfolio project, PortfolioSettingDto portfolioSetting)
        {
            project.WaitStates = TrimListEntries(portfolioSetting.WaitStates);
        }

        private static List<string> TrimListEntries(List<string> list)
        {
            return list.Select(s => s.Trim()).ToList();
        }

        private static List<StateMapping> TrimmedMappings(PortfolioSettingDto portfolioSetting)
            => [.. portfolioSetting.StateMappings.Select(dto => new StateMapping
            {
                Name = dto.Name.Trim(),
                States = [.. dto.States.Select(state => state.Trim())],
            })];

        private static void SyncCycleTimeDefinitions(Portfolio project, PortfolioSettingDto portfolioSetting)
        {
            var existingIds = project.CycleTimeDefinitions.Select(definition => definition.Id).ToHashSet();
            var nextId = existingIds.Count == 0 ? 1 : existingIds.Max() + 1;

            project.CycleTimeDefinitions = portfolioSetting.CycleTimeDefinitions
                .Select(dto => new CycleTimeDefinition
                {
                    Id = dto.Id > 0 && existingIds.Contains(dto.Id) ? dto.Id : nextId++,
                    Name = dto.Name.Trim(),
                    StartState = dto.StartState.Trim(),
                    EndState = dto.EndState.Trim(),
                })
                .ToList();
        }

        private static void SyncTeams(Portfolio project, PortfolioSettingDto portfolioSetting, IUnitReader units)
        {
            var owningTeam = portfolioSetting.OwningTeam == null ? null : units.FindTeam(portfolioSetting.OwningTeam.Id);
            project.OwningTeam = owningTeam;
            project.OwningTeamId = owningTeam?.Id;
        }

        private static void SyncServiceLevelExpectation(Portfolio project, PortfolioSettingDto portfolioSetting)
        {
            project.ServiceLevelExpectationProbability = portfolioSetting.ServiceLevelExpectationProbability;
            project.ServiceLevelExpectationRange = portfolioSetting.ServiceLevelExpectationRange;
        }
    }
}