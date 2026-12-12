using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics.Domain;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Domain;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Services.Implementation.BackgroundServices.Update;
using Lighthouse.Backend.Extensions;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.WorkItems.Application.Dependencies;
using Lighthouse.Backend.Models.Events;
using Lighthouse.Backend.Models.Staleness;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Modules.WorkItems.Domain;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.WorkItems.Application
{
#pragma warning disable S107 // Every parameter is a distinct store or port the refresh drives; bundling them into a parameter object would only hide the arity, not the coupling.
    public class WorkItemService(
        ILogger<WorkItemService> logger,
        IWorkTrackingConnectorFactory workTrackingConnectorFactory,
        IWorkItemRepository workItemRepository,
        IUnitStore unitStore,
        IWorkItemStateTransitionRepository stateTransitionRepository,
        IDomainEventDispatcher domainEventDispatcher,
        IBlockedItemService blockedItemService,
        UpdateCancellationContext cancellationContext,
        ILighthouseClock clock,
        PortfoliosFedByTeam portfoliosFedByTeam,
        IPortfolioFeatureRefresh portfolioFeatureRefresh,
        ParentPlacementPolicy parentPlacement,
        RefreshFindingsReporter refreshFindings,
        FetchShapeStore fetchShapes)
        : IWorkItemService
#pragma warning restore S107
    {
        /// <summary>
        /// Whether the refresh this call belongs to has been told to stop. Read from the ambient context the
        /// update queue sets and handed to the connector explicitly: the pipeline is where the ambient
        /// belongs, and a driven adapter should be told rather than have to go looking.
        /// </summary>
        private CancellationToken Stopping => cancellationContext.Current;

        // A query narrowed by no item type finds nothing, and a refresh would then remove everything the unit held.
        private SyncOutcome KeptBecauseItNeedsItemTypes(Unit unit)
        {
            logger.LogInformation("Not refreshing {UnitName}: it reads no item types, so its data is kept until one is ticked", unit.Name);
            return new SyncOutcome(SyncMode.Delta, 0, 0) { Reason = "needs item types" };
        }

        public Task<SyncOutcome> UpdateFeaturesForPortfolio(PortfolioOnItsConnection portfolioOnItsConnection)
            => portfolioFeatureRefresh.UpdateFeaturesForPortfolio(portfolioOnItsConnection);

        public async Task<SyncOutcome> UpdateWorkItemsForTeam(TeamOnItsConnection teamOnItsConnection)
        {
            var team = teamOnItsConnection.Team;

            if (team.NeedsItemTypes)
            {
                return KeptBecauseItNeedsItemTypes(team);
            }

            logger.LogInformation("Updating Work Items for Team {TeamName}", team.Name);

            var fetchShape = await fetchShapes.ForTeam(teamOnItsConnection);

            var outcome = (await RefreshWorkItems(teamOnItsConnection, fetchShape.Changed)) with { Reason = fetchShape.Reason };

            // What is left under a feature is the sum of its teams' open work, so a team that just
            // refreshed changes that sum for every portfolio it delivers into. A team reaches a portfolio
            // by working on one of its features and by nothing else.
            await portfoliosFedByTeam.UpdateRemainingWork(teamOnItsConnection);

            // The team half has no RefreshUpdateTime on this path, so this write has to save itself.
            await fetchShapes.RecordTeamFetch(team, fetchShape);
            await unitStore.SaveChanges();

            // Stryker disable once all: the team half of the same trace — the summary line, not this one, is what an operator reads.
            logger.LogDebug("Done Updating Work Items for Team {TeamName}", team.Name);

            return outcome;
        }

        private async Task<SyncOutcome> RefreshWorkItems(TeamOnItsConnection team, bool fetchShapeChanged)
        {
            // Stryker disable once all: one of three copies of an announcement the operator only ever sees once; the scenario counts it by level, not by wording.
            logger.LogDebug("Updating Work Items for Team {TeamName}", team.Team.Name);

            var syncTime = clock.Now.UtcDateTime;
            var connector = workTrackingConnectorFactory.GetWorkTrackingConnector(team.Connection.WorkTrackingSystem);

            List<WorkItem> storedWorkItems = [.. workItemRepository.ItemsOfTeam(team.Team.Id)];

            var fetch = await ResolveRemoteFetch(connector, team, storedWorkItems, fetchShapeChanged);

            var itemsWithTransitions = SyncDownloadedItems(connector, team, storedWorkItems, fetch.WorkItems, syncTime);
            var itemsRemovedThisCycle = RemoveItemsThatLeftTheQuery(storedWorkItems, fetch.StillOnTheTracker);

            await workItemRepository.Save();

            var events = new List<IDomainEvent>();
            foreach (var syncedItem in itemsWithTransitions)
            {
                var newTransitions = SyncStateTransitions(syncedItem);
                events.AddRange(CollectDomainEvents(team.Team, syncedItem, newTransitions));
            }

            events.AddRange(CollectStalenessEvents(team.Team, EverythingTheTeamStillHas(storedWorkItems, itemsWithTransitions, itemsRemovedThisCycle)));

            await stateTransitionRepository.Save();
            await workItemRepository.Save();

            await PublishDomainEvents(events);

            return fetch.Outcome;
        }

        /// <summary>
        /// How much this cycle downloads, and the download itself. Every refresh scans first, because the
        /// scan is what lets it skip the records that did not move. That is safe to do unconditionally: a
        /// connector that cannot enumerate its query reliably says so before any request is sent, and a scan
        /// that fails or is refused downloads the whole query, exactly as if no scan had been tried.
        /// </summary>
        private async Task<RemoteFetch> ResolveRemoteFetch(IWorkTrackingConnector connector, TeamOnItsConnection team, List<WorkItem> storedWorkItems, bool fetchShapeChanged)
        {
            var scan = await ScanRemoteIdentities(connector, team);

            var mode = SyncModeResolver.Resolve(
                scan.TrackerCanBeScanned,
                storedWorkItems,
                scan.Succeeded,
                fetchShapeChanged);

            var fetch = mode == SyncMode.Delta && scan.Source is { } source
                ? await FetchOnlyWhatMoved(source, team, storedWorkItems, scan.Stamps)
                : await FetchEverything(connector, team);

            var placements = parentPlacement.PlaceWhatTheLinksLeftOpen(team, ParentPlacementReport.Team(team.Team.Name), ParentNarrowing.Narrow, fetch.WorkItems);
            var findings = refreshFindings.ReportWhatTheSettingsLeftUnread($"Team {team.Team.Name}", fetch.Outcome, fetch.WorkItems, _ => true);

            return fetch with { Outcome = ParentPlacementPolicy.CountingThePlacements(fetch.Outcome, placements) with { Findings = findings } };
        }

        /// <summary>
        /// Downloaded payloads only. SyncWorkItem, WithSyncDeltaTransition and SyncStateTransitions all
        /// write, so an item whose remote stamp did not move must never reach this loop.
        /// </summary>
        private List<SyncedItem> SyncDownloadedItems(IWorkTrackingConnector connector, TeamOnItsConnection team, List<WorkItem> storedWorkItems, List<WorkItem> downloaded, DateTime syncTime)
        {
            var itemsWithTransitions = new List<SyncedItem>();

            foreach (var item in downloaded)
            {
                var existingItem = storedWorkItems.SingleOrDefault(wi => wi.ReferenceId == item.ReferenceId);
                var priorState = existingItem?.State;
                var wasBlocked = WasBlocked(team.Team, existingItem);
                var persistedItem = SyncWorkItem(item, existingItem);

                var syncedTransitions = WithSyncDeltaTransition(connector, team.Connection, persistedItem, item.SyncedTransitions, priorState, syncTime);
                itemsWithTransitions.Add(new SyncedItem(persistedItem, syncedTransitions, item.TransitionsAreItsWholeHistory, wasBlocked));
            }

            return itemsWithTransitions;
        }

        /// <summary>Removal is a set difference against the whole query, never against what was downloaded.</summary>
        private List<WorkItem> RemoveItemsThatLeftTheQuery(List<WorkItem> storedWorkItems, HashSet<string> stillOnTheTracker)
        {
            var itemsRemovedThisCycle = storedWorkItems.FindAll(stored => !stillOnTheTracker.Contains(stored.ReferenceId));

            foreach (var itemToRemove in itemsRemovedThisCycle)
            {
                workItemRepository.Remove(itemToRemove.Id);
                logger.LogDebug("Removed Work Item {WorkItemId}", itemToRemove.ReferenceId);
            }

            return itemsRemovedThisCycle;
        }

        /// <summary>
        /// What one refresh has to work with: the payloads it downloaded, every reference id the query
        /// still returns - removal is a set difference against the whole query, never against what was
        /// downloaded - and what to report to the operator.
        /// </summary>
        private sealed record RemoteFetch(List<WorkItem> WorkItems, HashSet<string> StillOnTheTracker, SyncOutcome Outcome);

        /// <summary>The scan: the same query, asking only for identity plus the remote change stamp.</summary>
        private async Task<FeatureDownload.IdentityScan> ScanRemoteIdentities(IWorkTrackingConnector connector, TeamOnItsConnection team)
        {
            if (connector is not IIncrementalSource source || !source.SupportsIncrementalSync(team.Connection))
            {
                return FeatureDownload.IdentityScan.NotScannable;
            }

            try
            {
                return new FeatureDownload.IdentityScan(source, Succeeded: true, Stamps: [.. await source.SweepWorkItemsForTeam(team, Stopping)]);
            }
            // A half-scanned query is the one answer never allowed, so any scan failure falls back to the
            // whole query - loudly, or nobody learns the cheap path stopped working.
            // A cancel is not a tracker failure. Caught below it is logged as a scan that broke, and the
            // refresh is then escalated to a full download - spending the rate limit the operator cancelled
            // to protect, and telling them the cheap path stopped working when in fact they stopped it.
            catch (OperationCanceledException)
            {
                throw;
            }
#pragma warning disable CA1031
            catch (Exception exception)
#pragma warning restore CA1031
            {
                // The sink renders the exception as ':: <Type>: <Message>', so interpolating exception.Message
                // into the template as well would print the failure text twice on the operator's one line.
                logger.LogWarning(
                    exception,
                    "Identity scan failed for Team {TeamName} - downloading the whole query instead.",
                    team.Team.Name);

                return new FeatureDownload.IdentityScan(source, Succeeded: false, Stamps: []);
            }
        }

        private async Task<RemoteFetch> FetchEverything(IWorkTrackingConnector connector, TeamOnItsConnection team)
        {
            var recordsFromTracker = (await connector.GetWorkItemsForTeam(team, Stopping)).ToList();
            var actualWorkItems = refreshFindings.DeduplicateByReferenceId(recordsFromTracker, team.Team.Name, workItem => workItem.ReferenceId);

            return new RemoteFetch(
                actualWorkItems,
                [.. actualWorkItems.Select(workItem => workItem.ReferenceId)],
                SyncOutcome.FullSync(recordsFromTracker.Count));
        }

        /// <summary>The download: full payloads for the records whose stamp moved, and for nothing else.</summary>
        private async Task<RemoteFetch> FetchOnlyWhatMoved(IIncrementalSource source, TeamOnItsConnection team, List<WorkItem> storedWorkItems, List<RemoteRecordStamp> sweptRecords)
        {
            var sweptOnce = refreshFindings.DeduplicateByReferenceId(sweptRecords, team.Team.Name, record => record.ReferenceId);
            var movedReferenceIds = sweptOnce
                .FindAll(record => FeatureDownload.HasMoved(record, storedWorkItems))
                .ConvertAll(record => record.ReferenceId);

            List<WorkItem> downloaded = movedReferenceIds.Count == 0
                ? []
                : refreshFindings.DeduplicateByReferenceId((await source.GetWorkItemsForTeam(team, movedReferenceIds, Stopping)).ToList(), team.Team.Name, workItem => workItem.ReferenceId);

            return new RemoteFetch(
                downloaded,
                [.. sweptOnce.Select(record => record.ReferenceId)],
                SyncOutcome.DeltaSync(sweptRecords.Count, downloaded.Count));
        }

        private bool WasBlocked(Team team, WorkItem? existingItem)
        {
            if (existingItem == null)
            {
                return false;
            }

            return blockedItemService.IsBlocked(existingItem, team);
        }

        private List<IDomainEvent> CollectDomainEvents(Team team, SyncedItem syncedItem, IReadOnlyList<WorkItemStateTransition> newTransitions)
        {
            var workItem = syncedItem.PersistedItem;

            var events = new List<IDomainEvent>();
            events.AddRange(newTransitions.Select(transition => new WorkItemTransitioned(workItem.Id, transition.FromState, transition.ToState)));

            if (!syncedItem.WasBlockedBeforeSync && blockedItemService.IsBlocked(workItem, team))
            {
                events.Add(new WorkItemBlocked(workItem.Id, ResolveBlockReason(workItem)));
            }

            if (syncedItem.WasBlockedBeforeSync && !blockedItemService.IsBlocked(workItem, team))
            {
                events.Add(new WorkItemUnblocked(workItem.Id));
            }

            return events;
        }

        /// <summary>
        /// Staleness is time-driven, so it is derived for everything the team still has rather than for
        /// what this cycle happened to download. An item that stopped changing is
        /// exactly the item a delta cycle stops fetching, and exactly the item that goes stale.
        /// </summary>
        private List<IDomainEvent> CollectStalenessEvents(Team team, List<WorkItem> workItems)
        {
            var events = new List<IDomainEvent>();
            var policy = StalenessPolicy.For(team);

            foreach (var workItem in workItems)
            {
                AddStalenessEventIfThresholdCrossed(team, policy, workItem, events);
            }

            return events;
        }

        /// <summary>
        /// Everything stored for the team as this cycle leaves it: what was already there, minus what the
        /// tracker no longer returns - raising staleness for a just-deleted item would name a dead id -
        /// plus whatever this cycle added.
        /// </summary>
        private static List<WorkItem> EverythingTheTeamStillHas(List<WorkItem> storedWorkItems, List<SyncedItem> syncedItems, List<WorkItem> itemsRemovedThisCycle)
        {
            var survivors = storedWorkItems.FindAll(stored => !itemsRemovedThisCycle.Contains(stored));
            survivors.AddRange(syncedItems
                .ConvertAll(syncedItem => syncedItem.PersistedItem)
                .FindAll(persistedItem => !survivors.Contains(persistedItem)));

            return survivors;
        }

        private void AddStalenessEventIfThresholdCrossed(Team team, StalenessPolicy policy, WorkItem workItem, List<IDomainEvent> events)
        {
            var verdict = JudgeStaleness(team, policy, workItem);
            var isStaleNow = verdict.IsStale;
            if (isStaleNow && !workItem.WasStaleAtLastSync)
            {
                workItem.WasStaleAtLastSync = true;
                events.Add(new WorkItemBecameStale(workItem.Id, policy.ThresholdCrossedBy(verdict)));
                return;
            }

            if (!isStaleNow)
            {
                workItem.WasStaleAtLastSync = false;
            }
        }

        private static string ResolveBlockReason(WorkItem workItem)
        {
            // The blocked DECISION is owned by IBlockedItemService, which evaluates the rule set; this only
            // supplies human-readable reason text for the WorkItemBlocked event, so the item's current
            // state is the simplest faithful description of "why" without re-deriving the rule match.
            return workItem.State;
        }

        /// <summary>
        /// Judged by the same rule the WIP reads answer with. The cheap checks come first, so an item with
        /// nothing to judge never pays for a blocked evaluation.
        /// </summary>
        private StalenessVerdict JudgeStaleness(Team team, StalenessPolicy policy, WorkItem workItem)
        {
            if (workItem.StateCategory != StateCategories.Doing || !workItem.CurrentStateEnteredAt.HasValue)
            {
                return StalenessVerdict.NotStale;
            }

            var isBlocked = blockedItemService.IsBlocked(workItem, team);
            var candidate = new StalenessCandidate(
                workItem.StateCategory,
                workItem.State,
                workItem.CurrentStateEnteredAt,
                isBlocked,
                isBlocked ? workItem.CurrentStateEnteredAt : null);

            return policy.Evaluate(candidate, clock.Zone, clock.Today);
        }

        private async Task PublishDomainEvents(IReadOnlyList<IDomainEvent> events)
        {
            foreach (var domainEvent in events)
            {
                await PublishDomainEvent(domainEvent);
            }
        }

        private async Task PublishDomainEvent(IDomainEvent domainEvent)
        {
            switch (domainEvent)
            {
                case WorkItemTransitioned transitioned:
                    await domainEventDispatcher.PublishAsync(transitioned, CancellationToken.None);
                    break;
                case WorkItemBlocked blocked:
                    await domainEventDispatcher.PublishAsync(blocked, CancellationToken.None);
                    break;
                case WorkItemUnblocked unblocked:
                    await domainEventDispatcher.PublishAsync(unblocked, CancellationToken.None);
                    break;
                case WorkItemBecameStale becameStale:
                    await domainEventDispatcher.PublishAsync(becameStale, CancellationToken.None);
                    break;
            }
        }

        private sealed record SyncedItem(WorkItem PersistedItem, IReadOnlyList<WorkItemStateTransition> SyncedTransitions, bool TransitionsAreItsWholeHistory, bool WasBlockedBeforeSync);

        private static IReadOnlyList<WorkItemStateTransition> WithSyncDeltaTransition(
            IWorkTrackingConnector connector,
            WorkTrackingSystemConnection connection,
            WorkItem persistedItem,
            IReadOnlyList<WorkItemStateTransition> syncedTransitions,
            string? priorState,
            DateTime syncTime)
        {
            if (connector.SupportsTransitionHistory(connection))
            {
                return syncedTransitions;
            }

            if (string.IsNullOrEmpty(priorState) || string.Equals(priorState, persistedItem.State, StringComparison.Ordinal))
            {
                return syncedTransitions;
            }

            var syntheticTransition = new WorkItemStateTransition
            {
                FromState = priorState,
                ToState = persistedItem.State,
                TransitionedAt = syncTime,
            };

            return [.. syncedTransitions, syntheticTransition];
        }

        private WorkItem SyncWorkItem(WorkItem item, WorkItem? existingItem)
        {
            if (existingItem == null)
            {
                workItemRepository.Add(item);
                logger.LogDebug("Added Work Item {WorkItemId}", item.ReferenceId);
                return item;
            }

            existingItem.Update(item);
            workItemRepository.Update(existingItem);
            logger.LogDebug("Updated Work Item {WorkItemId}", item.ReferenceId);
            return existingItem;
        }

        /// <returns>The transitions that are moves the item made, as opposed to corrections of a stored one.</returns>
        private List<WorkItemStateTransition> SyncStateTransitions(SyncedItem syncedItem)
        {
            var workItem = syncedItem.PersistedItem;
            var syncedTransitions = syncedItem.SyncedTransitions;

            List<WorkItemStateTransition> existingTransitions = [.. stateTransitionRepository.TransitionsOfWorkItems([workItem.Id])];

            var addedTransitions = syncedTransitions
                .Where(transition => !existingTransitions.Exists(stored => FeatureTransitionWriter.IsTheSameMove(stored.ToState, stored.TransitionedAt, transition)))
                .Select(transition => new WorkItemStateTransition
                {
                    WorkItemId = workItem.Id,
                    FromState = transition.FromState,
                    ToState = transition.ToState,
                    TransitionedAt = transition.TransitionedAt,
                })
                .ToList();

            var removedTransitions = FeatureTransitionWriter.MayReplaceTheStoredHistory(syncedTransitions, syncedItem.TransitionsAreItsWholeHistory)
                ? existingTransitions.FindAll(stored => !syncedTransitions.Any(transition => FeatureTransitionWriter.IsTheSameMove(stored.ToState, stored.TransitionedAt, transition)))
                : [];

            addedTransitions.ForEach(stateTransitionRepository.Add);
            removedTransitions.ForEach(stateTransitionRepository.Remove);

            workItem.CurrentStateEnteredAt = DeriveCurrentStateEnteredAt(workItem, existingTransitions.Except(removedTransitions).Concat(addedTransitions));

            return WithoutCorrections(addedTransitions, removedTransitions);
        }

        // A row added in the same refresh that drops a row for the same move is that move with its time
        // corrected, not a move the item made. This also takes a genuine second move between the same two
        // states for a correction when the same reading drops a row for that move; the history cannot tell
        // the two apart.
        private static List<WorkItemStateTransition> WithoutCorrections(List<WorkItemStateTransition> addedTransitions, List<WorkItemStateTransition> removedTransitions)
        {
            var notYetCorrected = new List<WorkItemStateTransition>(removedTransitions);
            var moves = new List<WorkItemStateTransition>();

            foreach (var added in addedTransitions)
            {
                var corrected = notYetCorrected.Find(removed => removed.FromState == added.FromState && removed.ToState == added.ToState);
                if (corrected == null)
                {
                    moves.Add(added);
                }
                else
                {
                    notYetCorrected.Remove(corrected);
                }
            }

            return moves;
        }

        private static DateTime? DeriveCurrentStateEnteredAt(WorkItem workItem, IEnumerable<WorkItemStateTransition> transitions)
        {
            var matchingTransitions = transitions
                .Where(transition => transition.ToState == workItem.State)
                .Select(transition => transition.TransitionedAt)
                .ToList();

            return matchingTransitions.Count == 0
                ? null
                : matchingTransitions.Max();
        }
    }
}
