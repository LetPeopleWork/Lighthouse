using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.WriteBack;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Modules.Forecasting.Contracts;

namespace Lighthouse.Backend.Modules.Forecasting.Application.WriteBack
{
    public class WriteBackTriggerService(
        ILicenseService licenseService,
        IWorkItemRepository workItemRepository,
        ISleRisk sleRisk,
        IItemForecastReader itemForecastReader,
        ILogger<WriteBackTriggerService> logger,
        WriteBackValueCalculator valueCalculator,
        IOrganisationStructureQuery? structureQuery = null)
        : IWriteBackTriggerService
    {
        // Both ends of a Feature are answers the simulation produced, so both belong to the pass that
        // runs after a forecast rather than the one that runs after a sync.
        private static readonly HashSet<WriteBackValueSource> ForecastSources =
            [.. WriteBackValueSources.Completion, .. WriteBackValueSources.Start];

        public IReadOnlyList<WriteBackFieldUpdate> ResolveWriteBackForTeam(Team team, WorkTrackingSystemConnection connection)
        {
            try
            {
                var mappings = connection.WriteBackMappingDefinitions
                    .Where(m => m.AppliesTo == WriteBackAppliesTo.Team)
                    .ToList();

                if (mappings.Count == 0 || !licenseService.CanUsePremiumFeatures())
                {
                    return [];
                }

                logger.LogInformation(
                    "Resolving write-back for team {TeamId} ({TeamName}), {MappingCount} mapping(s)",
                    team.Id, team.Name, mappings.Count);

                var workItems = workItemRepository.ItemsOfTeam(team.Id);

                return ResolveTeamUpdates(mappings, workItems, RiskByReferenceIdFor(team, mappings));
            }
            // Resolution reads repositories and the blackout calendar, so it can still fail. Swallowing
            // here keeps one broken mapping from cutting short the rest of the update execution, so the
            // other Teams' writes still go out in the same flush.
#pragma warning disable CA1031
            catch (Exception ex)
#pragma warning restore CA1031
            {
                logger.LogError(ex,
                    "Write-back resolution failed for team {TeamId} ({TeamName}): {ErrorMessage}",
                    team.Id, team.Name, ex.Message);
                return [];
            }
        }

        public async Task<IReadOnlyList<WriteBackFieldUpdate>> ResolveForecastWriteBackForPortfolio(Portfolio portfolio, WorkTrackingSystemConnection connection, IReadOnlyList<Feature> features)
        {
            var forecasts = await itemForecastReader.ForecastsOf([.. features.Select(feature => feature.Id)], ForecastParts.CompletionAndItemStart);

            return await ResolvePortfolioWriteBack(portfolio, connection, features, isForecast: true, forecasts);
        }

        public Task<IReadOnlyList<WriteBackFieldUpdate>> ResolveFeatureWriteBackForPortfolio(Portfolio portfolio, WorkTrackingSystemConnection connection, IReadOnlyList<Feature> features)
        {
            // A Feature's own values ask nothing of its forecast.
            return ResolvePortfolioWriteBack(portfolio, connection, features, isForecast: false, new Dictionary<int, ItemForecast>());
        }

        private async Task<IReadOnlyList<WriteBackFieldUpdate>> ResolvePortfolioWriteBack(Portfolio portfolio, WorkTrackingSystemConnection connection, IReadOnlyList<Feature> features, bool isForecast, IReadOnlyDictionary<int, ItemForecast> forecasts)
        {
            try
            {
                var mappings = connection.WriteBackMappingDefinitions
                    .Where(m => m.AppliesTo == WriteBackAppliesTo.Portfolio)
                    .Where(m => isForecast
                        ? ForecastSources.Contains(m.ValueSource)
                        : !ForecastSources.Contains(m.ValueSource))
                    .ToList();

                if (mappings.Count == 0 || !licenseService.CanUsePremiumFeatures() || !await WritesBack(portfolio))
                {
                    return [];
                }

                logger.LogInformation(
                    "Resolving {WriteBackType} write-back for portfolio {PortfolioId} ({PortfolioName}), {MappingCount} mapping(s)",
                    isForecast ? "forecast" : "feature", portfolio.Id, portfolio.Name, mappings.Count);

                return ResolvePortfolioUpdates(mappings, features, forecasts);
            }
#pragma warning disable CA1031
            catch (Exception ex)
#pragma warning restore CA1031
            {
                logger.LogError(ex,
                    "Write-back resolution failed for portfolio {PortfolioId} ({PortfolioName}): {ErrorMessage}",
                    portfolio.Id, portfolio.Name, ex.Message);
                return [];
            }
        }

        // Write-back is set up for the level right above the leaf units only. A unit on a level further up would
        // overwrite a tracker field with a figure nobody configured for its level.
        private async Task<bool> WritesBack(Portfolio portfolio)
        {
            var structure = await StructureRead.Of(structureQuery, CancellationToken.None);

            return structure.IsRightAboveTheLeaf(LevelId.Of(portfolio));
        }

        /// <summary>
        /// The chance each in-flight item has of missing the team's target, read from the service
        /// the screens read - so a number in someone else's tracker cannot disagree with the number
        /// on the page. Empty unless a mapping actually asks for it: the read walks the team's whole
        /// closed history, and a team that never mapped the field should not pay for it every update.
        ///
        /// The window is no longer chosen here. This used to hand the service a start date from the
        /// team's configured history and an end date of today, which ran the evidence window past the
        /// end date a team on fixed throughput dates had configured - and left the screens, which
        /// passed the browser's range, computing a different number from the same service.
        /// </summary>
        private Dictionary<string, int> RiskByReferenceIdFor(Team team, List<WriteBackMappingDefinition> mappings)
        {
            if (!mappings.Exists(m => m.ValueSource == WriteBackValueSource.SleRisk))
            {
                return [];
            }

            return sleRisk
                .Of(team)
                .ToDictionary(risk => risk.ReferenceId, risk => risk.Risk);
        }

        private List<WriteBackFieldUpdate> ResolveTeamUpdates(
            List<WriteBackMappingDefinition> mappings,
            IReadOnlyList<WorkItem> workItems,
            Dictionary<string, int> riskByReferenceId)
        {
            var updates = new List<WriteBackFieldUpdate>();

            foreach (var mapping in mappings)
            {
                var fieldReference = mapping.AdditionalFieldDefinition?.Reference;
                if (string.IsNullOrEmpty(fieldReference))
                {
                    LogUnresolvedMapping(mapping);
                    continue;
                }

                foreach (var workItem in workItems)
                {
                    var value = valueCalculator.ResolveWorkItemValue(mapping.ValueSource, workItem, riskByReferenceId);
                    if (value != null)
                    {
                        updates.Add(new WriteBackFieldUpdate
                        {
                            WorkItemId = workItem.ReferenceId,
                            TargetFieldReference = fieldReference,
                            Value = value,
                        });
                    }
                }
            }

            return updates;
        }

        private List<WriteBackFieldUpdate> ResolvePortfolioUpdates(
            List<WriteBackMappingDefinition> mappings,
            IReadOnlyList<Feature> features,
            IReadOnlyDictionary<int, ItemForecast> forecasts)
        {
            var updates = new List<WriteBackFieldUpdate>();

            foreach (var mapping in mappings)
            {
                var fieldReference = mapping.AdditionalFieldDefinition?.Reference;
                if (string.IsNullOrEmpty(fieldReference))
                {
                    LogUnresolvedMapping(mapping);
                    continue;
                }

                try
                {
                    updates.AddRange(TheUpdatesFor(mapping, fieldReference, features, forecasts));
                }
#pragma warning disable CA1031 // One bad mapping must not cost the others. The caller catches per
                // portfolio, so without this a single unusable mapping - an invalid DateFormat is the
                // reachable one - returns nothing for the whole portfolio, on every round, and the fields
                // that were working silently stop updating with only a log line to say why.
                catch (Exception ex)
#pragma warning restore CA1031
                {
                    logger.LogError(ex,
                        "Write-back mapping {MappingId} ({ValueSource} -> {FieldReference}) could not be resolved and was skipped: {ErrorMessage}",
                        mapping.Id, mapping.ValueSource, fieldReference, ex.Message);
                }
            }

            return updates;
        }

        /// <summary>
        /// Resolved fully before any of it is kept, so a mapping that fails part way through contributes
        /// nothing rather than the Features it happened to reach first.
        /// </summary>
        private List<WriteBackFieldUpdate> TheUpdatesFor(
            WriteBackMappingDefinition mapping,
            string fieldReference,
            IReadOnlyList<Feature> features,
            IReadOnlyDictionary<int, ItemForecast> forecasts)
        {
            var resolved = new List<WriteBackFieldUpdate>();

            foreach (var feature in features)
            {
                var value = valueCalculator.ResolveFeatureValue(mapping, feature, ItemForecast.Of(forecasts, feature.Id));
                if (value != null)
                {
                    resolved.Add(new WriteBackFieldUpdate
                    {
                        WorkItemId = feature.ReferenceId,
                        TargetFieldReference = fieldReference,
                        Value = value,
                    });
                }
            }

            return resolved;
        }

        private void LogUnresolvedMapping(WriteBackMappingDefinition mapping)
        {
            logger.LogWarning(
                "Skipping write-back mapping {MappingId}: AdditionalFieldDefinition is not resolved (Id: {FieldId})",
                mapping.Id, mapping.AdditionalFieldDefinitionId);
        }
    }
}
