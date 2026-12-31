﻿using Lighthouse.Backend.Models.Forecast;
using System.ComponentModel.DataAnnotations.Schema;

namespace Lighthouse.Backend.Models
{
    public class Feature : WorkItemBase
    {
        private readonly List<FeatureDependencyReference> dependsOnReferences = [];

        public Feature() : this(new List<(Team team, int remainingItems, int totalItems)>())
        {
        }

        public Feature(WorkItemBase workItemBase) : this(workItemBase, [])
        {
        }

        /// <summary>
        /// A Feature a connector builds field by field rather than from a work item it already has, links
        /// and all. Same reason as the constructor below: the links are known before the Feature has a
        /// row, so taking them here keeps the rewrite of what an existing Feature waits on to the
        /// reconciler alone.
        /// </summary>
        public Feature(IEnumerable<FeatureDependencyReference> dependsOn)
        {
            dependsOnReferences.AddRange(dependsOn);
        }

        /// <summary>
        /// A Feature built straight from what a work tracking system just handed over, links and all. A
        /// connector reads those links off a work item that has no row here yet, so it has nowhere to put
        /// them; taking them at construction means it never needs the rewrite that changes what a Feature
        /// already on file waits on, and that rewrite therefore stays the reconciler's alone.
        /// </summary>
        public Feature(WorkItemBase workItemBase, IEnumerable<FeatureDependencyReference> dependsOn) : base(workItemBase)
        {
            dependsOnReferences.AddRange(dependsOn);
        }

        public Feature(Team team, int remainingItems) : this([(team, remainingItems, remainingItems)])
        {
        }

        public Feature(IEnumerable<(Team team, int remainingItems, int totalItems)> remainingWork)
        {
            foreach (var (team, remainingItems, totalItems) in remainingWork)
            {
                FeatureWork.Add(new FeatureWork(team, remainingItems, totalItems, this));
            }
        }

        /// <summary>
        /// Stands in for a parent that nothing holds, or for none at all, so that the work under it is still listed.
        /// It is never stored.
        /// </summary>
        public static Feature NotTracked(string? reference)
        {
            var shown = string.IsNullOrEmpty(reference) ? "Unknown" : reference;

            return new Feature
            {
                Id = -1,
                ReferenceId = shown,
                Name = $"{shown} (Item not tracked by Lighthouse)",
                Type = string.Empty,
                State = string.Empty,
                StateCategory = StateCategories.Unknown,
                Url = string.Empty,
                Order = string.Empty,
            };
        }

        public List<FeatureWork> FeatureWork { get; } = new List<FeatureWork>();

        public List<Portfolio> UpperUnits { get; } = [];

        // Handed out read-only because the sync rewrites this list wholesale on every refresh. A caller
        // that added or removed a reference here would be writing half a graph that the next refresh
        // silently throws away, so only the reconciler that owns the rewrite may change a stored one.
        public IReadOnlyCollection<FeatureDependencyReference> DependsOnReferences => dependsOnReferences;

        /// <summary>
        /// Set by earlier versions on an item they stored only because another item named it as parent. Nothing sets or
        /// reads it any more; it stays so that the column stays.
        /// </summary>
        public bool IsParentFeature { get; set; } = false;

        public bool IsUsingDefaultFeatureSize { get; set; } = false;

        /// <summary>
        /// A Feature that is still open, has no child Work Items and is not counted by a default size. That is
        /// what a Feature looks like while its Portfolio does not infer a size, so a list can say why it shows 0.
        /// </summary>
        public bool HasNoChildWorkItemsYet => IsOpenWithoutChildWorkItems && !IsUsingDefaultFeatureSize;

        /// <summary>
        /// Not finished and without a single child Work Item counted: the Features a Portfolio may give a default size.
        /// </summary>
        public bool IsOpenWithoutChildWorkItems =>
            StateCategory != StateCategories.Done && FeatureWork.Sum(fw => fw.TotalWorkItems) == 0;

        public int Size
        {
            get
            {
                if (IsUsingDefaultFeatureSize)
                {
                    return 0;
                }

                return FeatureWork.Sum(fw => fw.TotalWorkItems);
            }
        }

        /// <summary>
        /// How many of one Team's Work Items sit under this Feature, in any state. A Team's metrics
        /// size a Feature by this, never by the whole Feature, so the number is that Team's own. A
        /// Feature sized by its Portfolio's default is not broken down, so it has no share to count.
        /// </summary>
        public int SizeFor(int teamId)
        {
            if (IsUsingDefaultFeatureSize)
            {
                return 0;
            }

            return FeatureWork.Where(fw => fw.TeamId == teamId).Sum(fw => fw.TotalWorkItems);
        }

        public int EstimatedSize { get; set; } = 0;

        // This instance's own place for the Feature, never the tracker's. Deliberately absent from
        // Update - the sync writes Order and nothing else, so a refresh cannot undo a manual move.
        public int? ManualRank { get; set; }

        public string OwningTeam { get; set; } = string.Empty;

        /// <summary>
        /// The upper unit that holds this Feature: the one unit that lists it and whose refresh writes it. Empty until an
        /// upper unit whose query returns it takes it. Only the holder store changes it, with one conditional update.
        /// </summary>
        public int? HolderUnitId { get; }

        /// <summary>
        /// The level of the unit that holds this item, or none when no unit does. A unit on another level whose query returns the
        /// item too only claims it, so it does not count.
        /// </summary>
        public LevelId? LevelOfItsHolder => UpperUnits.Find(unit => unit.Id == HolderUnitId) is { } holder ? LevelId.Of(holder) : null;

        /// <summary>
        /// Whether every unit that holds this Feature sits above the place right above the leaf units, so the Feature holds no
        /// work of any leaf unit and takes its date and progress from the items below it.
        /// </summary>
        public bool IsAboveTheItemsOfLeafUnits(Func<LevelId, bool> isRightAboveTheLeafUnits)
            => UpperUnits.Count > 0 && UpperUnits.TrueForAll(owner => !isRightAboveTheLeafUnits(LevelId.Of(owner)));

        /// <summary>The levels of the units that hold this Feature, each once, and none when no unit holds it.</summary>
        public IReadOnlyCollection<LevelId> LevelsOfItsUnits() => [.. UpperUnits.Select(LevelId.Of).Distinct()];

        /// <summary>
        /// The units that hold this Feature on the level directly below one of these levels, the levels of the item it names as
        /// parent.
        /// </summary>
        public IReadOnlyCollection<Portfolio> UnitsDirectlyBelow(IReadOnlyCollection<LevelId> levelsOfTheParent, Func<LevelId, LevelId?> levelAbove)
            => [.. UpperUnits.Where(unit => levelAbove(LevelId.Of(unit)) is { } above && levelsOfTheParent.Contains(above))];

        /// <summary>
        /// Whether this Feature sits directly below a parent on these levels. Trackers let people link across any number of
        /// levels, so the link alone does not make it a child. A parent that no unit holds has no level, so nothing says which
        /// level is below it and only the link is left to go by.
        /// </summary>
        public bool IsDirectlyBelow(IReadOnlyCollection<LevelId> levelsOfTheParent, Func<LevelId, LevelId?> levelAbove)
            => levelsOfTheParent.Count == 0 || UnitsDirectlyBelow(levelsOfTheParent, levelAbove).Count > 0;

        /// <summary>The number of the level this Feature sits on, by the first unit that holds it, or nothing when no unit does.</summary>
        public int? LevelNumber => UpperUnits.Count > 0 ? LevelId.Of(UpperUnits[0]).ToNumber() : null;

        /// <summary>The level number of each of these Features by id, leaving out one no unit holds.</summary>
        public static IReadOnlyDictionary<int, int> LevelNumbersOf(IEnumerable<Feature> features)
            => features.Where(feature => feature.LevelNumber.HasValue).DistinctBy(feature => feature.Id).ToDictionary(feature => feature.Id, feature => feature.LevelNumber!.Value);

        /// <summary>How many Work Items of the Teams are in this Feature, in any state.</summary>
        public int WorkItemsTotal => FeatureWork.Sum(work => work.TotalWorkItems);

        /// <summary>How many Work Items of the Teams in this Feature are done.</summary>
        public int WorkItemsDone => WorkItemsTotal - FeatureWork.Sum(work => work.RemainingWorkItems);

        /// <summary>Whether this Feature names a parent, and that parent is among the given references held on the next level up.</summary>
        public bool HasParentIn(IReadOnlyCollection<string> references)
            => ParentReferenceId.Length > 0 && references.Contains(ParentReferenceId);

        /// <summary>Whether another upper unit than this one holds the Feature, so this one may neither list nor write it.</summary>
        public bool IsHeldByAnotherUpperUnitThan(int upperUnitId) => HolderUnitId is { } holder && holder != upperUnitId;

        /// <summary>Writes the join row from this side: the Portfolio no longer holds the Feature.</summary>
        public void IsNoLongerHeldBy(Portfolio portfolio) => UpperUnits.RemoveAll(owner => owner.Id == portfolio.Id);

        /// <summary>Writes the join row from this side: the Portfolio holds the Feature.</summary>
        public void IsHeldBy(Portfolio portfolio)
        {
            if (!UpperUnits.Exists(owner => owner.Id == portfolio.Id))
            {
                UpperUnits.Add(portfolio);
            }
        }

        /// <summary>Each leaf unit that holds work under any of these Features once, for a reader that asks the names of all of them together.</summary>
        public static IReadOnlyCollection<int> LeafUnitIdsOf(IEnumerable<Feature> features)
            => [.. features.SelectMany(feature => feature.FeatureWork).Select(work => work.TeamId).Distinct()];

        /// <summary>
        /// The state settles whether work has begun; the dates only supply the value. A Feature being worked
        /// on, or already finished, has started, and a prediction of when work will start is false about
        /// work that has already begun.
        /// </summary>
        [NotMapped]
        public bool WorkHasBegun => StateCategory is StateCategories.Doing or StateCategories.Done;

        /// <summary>
        /// The day work began on a Feature that has begun: the day it started, or failing that the day it was
        /// created, and nothing only when it has neither.
        ///
        /// The creation day stands in because a start date is routinely missing through no fault of the
        /// data - a work tracking system with an empty started-date column maps every in-progress item to
        /// one - and answering nothing there takes the Feature off the timeline under the untrue heading
        /// that nothing can be forecast for it. It is also the stand-in this Feature's age and cycle time
        /// are already measured from, so the two cannot end up disagreeing about the same Feature.
        /// </summary>
        [NotMapped]
        public FeatureStart ObservedStart
            => (StartedDate ?? CreatedDate) is { } begunOn ? FeatureStart.On(begunOn) : FeatureStart.NotKnown;

        public void AddOrUpdateWorkForTeam(Team team, int remainingWork, int totalItems)
        {
            var existingEntries = FeatureWork.Where(t => t.TeamId == team.Id).ToList();

            if (existingEntries.Count == 0)
            {
                var featureWork = new FeatureWork(team, remainingWork, totalItems, this);
                FeatureWork.Add(featureWork);
            }
            else
            {
                // Remove duplicates if any exist (data corruption recovery)
                for (var i = 1; i < existingEntries.Count; i++)
                {
                    FeatureWork.Remove(existingEntries[i]);
                }

                existingEntries[0].RemainingWorkItems = remainingWork;
                existingEntries[0].TotalWorkItems = totalItems;
            }
        }

        public void RemoveTeamFromFeature(Team team)
        {
            var existingEntries = FeatureWork.Where(t => t.TeamId == team.Id).ToList();
            foreach (var entry in existingEntries)
            {
                FeatureWork.Remove(entry);
            }
        }

        public int GetRemainingWorkForTeam(Team team)
        {
            var existingTeam = FeatureWork.FirstOrDefault(t => t.TeamId == team.Id);
            if (existingTeam != null)
            {
                return existingTeam.RemainingWorkItems;
            }

            return -1;
        }

        /// <summary>Removes the work of every leaf unit, for an item whose unit is no longer right above the leaf units.</summary>
        public void DropWorkOfEveryLeafUnit() => FeatureWork.Clear();

        public void ClearFeatureWork()
        {
            foreach (var featureWork in FeatureWork)
            {
                featureWork.Clear();
            }
        }

        internal void ReplaceDependsOnReferences(IEnumerable<FeatureDependencyReference> references)
        {
            dependsOnReferences.Clear();
            dependsOnReferences.AddRange(references);
        }

        internal void Update(Feature feature)
        {
            base.Update(feature);

            EstimatedSize = feature.EstimatedSize;
            OwningTeam = feature.OwningTeam;
        }
    }
}
