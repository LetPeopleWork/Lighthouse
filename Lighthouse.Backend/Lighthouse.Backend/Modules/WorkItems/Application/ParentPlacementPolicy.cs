using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Domain;
using Lighthouse.Backend.Modules.WorkItems.Domain;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.WorkItems.Application
{
    public class ParentPlacementPolicy(ILogger<ParentPlacementPolicy> logger, IFeatureRepository featureRepository)
    {
        public static SyncOutcome CountingThePlacements(SyncOutcome outcome, (int Placed, int NotPlaced) placements)
            => outcome with
            {
                RecordsPlacedFromLinksNamingMoreThanOneParent = placements.Placed,
                RecordsWhoseLinksNamedMoreThanOneParent = placements.NotPlaced,
            };

        /// <summary>
        /// Settles, before anything is saved, the parent of each downloaded record whose choice hangs on the
        /// stored Features, which the connector cannot see. Links that leave nothing hand over to the next
        /// source, taking back the key the connector hung the record under at face value. The stored Features
        /// are read once for the whole fetch, and not at all when no record needs them; every other record
        /// keeps what the connector gave it. Only links naming several issues are written as a warning and
        /// counted, because a parent picked among them on the administrator's behalf, or not picked at all, is
        /// something they are asked to check; a lone link has nothing to pick.
        /// </summary>
        public (int Placed, int NotPlaced) PlaceWhatTheLinksLeftOpen<TRecord>(UnitOnItsConnection owner, string ownerInTheLog, ParentNarrowing narrowing, List<TRecord> downloaded)
            where TRecord : WorkItemBase
        {
            var provisional = downloaded
                .Where(record => record.ParentReadings.Positions.Count > 0)
                .Select(record => (Record: record, Choice: ParentSourceSelector.ChooseProvisionally(record.ParentReadings, narrowing)))
                .ToList();
            var undecided = provisional.FindAll(reading => reading.Choice.NeedsStoredFeatures).ConvertAll(reading => reading.Record);

            var settled = PlaceByTheirReadings(narrowing, undecided);

            if (provisional.Count > 0)
            {
                var alreadyDecided = provisional.Where(reading => !reading.Choice.NeedsStoredFeatures).Select(reading => reading.Choice);
                WriteWhereTheParentsCameFrom(owner, ownerInTheLog, [.. alreadyDecided, .. settled.Choices], undecided.Count);
            }

            foreach (var line in ParentPlacementReport.Lines(ownerInTheLog, settled.Placements))
            {
                logger.LogWarning("{ParentPlacementLine}", line);
            }

            var placed = settled.Placements.Count(record => record.Placement.Outcome == ParentPlacementOutcome.Placed);

            return (placed, settled.Placements.Count - placed);
        }

        private void WriteWhereTheParentsCameFrom(UnitOnItsConnection owner, string ownerInTheLog, IReadOnlyList<ParentChoice> choices, int sentToPlacement)
        {
            var list = owner.TheEffectiveParentSources();

            logger.LogDebug(
                "{ParentSourcesLine}",
                ParentPlacementReport.WhereTheParentsCameFrom(ownerInTheLog, FetchFingerprint.RenderParentSources(list), list.Entries.Count, choices, sentToPlacement));
        }

        private SettledParents PlaceByTheirReadings<TRecord>(ParentNarrowing narrowing, List<TRecord> undecided)
            where TRecord : WorkItemBase
        {
            if (undecided.Count == 0)
            {
                return new SettledParents([], []);
            }

            var storedFeatures = featureRepository.GetStoredFeatureCreatedDates();
            var choices = new List<ParentChoice>();
            var placements = new List<RecordPlacement>();

            foreach (var record in undecided)
            {
                var choice = ParentSourceSelector.Choose(record.ParentReadings, storedFeatures, narrowing);
                ParentSourceSelector.HangUnder(record, record.ParentReadings, choice);
                choices.Add(choice);

                var links = ParentSourceSelector.TheLinksNamingSeveral(record.ParentReadings, choice);

                if (links.IsAmbiguous)
                {
                    placements.Add(new RecordPlacement(record.ReferenceId, links, links.Place(storedFeatures, narrowing)));
                }
            }

            return new SettledParents(choices, placements);
        }

        /// <summary>
        /// What the second look at a fetch decided: a choice for each record it settled, and the placement of
        /// those whose links named several issues, which are the only ones anybody is told about.
        /// </summary>
        private sealed record SettledParents(List<ParentChoice> Choices, List<RecordPlacement> Placements);
    }
}
