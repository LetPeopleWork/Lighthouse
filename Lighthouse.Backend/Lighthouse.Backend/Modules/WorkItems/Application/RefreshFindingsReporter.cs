using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;

namespace Lighthouse.Backend.Modules.WorkItems.Application
{
    public class RefreshFindingsReporter(ILogger<RefreshFindingsReporter> logger)
    {
        private const int MostNamedInOneLogLine = 20;

        /// <summary>
        /// Every record read through a misconfigured setting shows the same misconfiguration, so it is
        /// reported once per kind, setting and name for the whole refresh, never once per record. The name
        /// counts because one setting can list several entries, and each that fails is its own thing to fix.
        /// Only a whole-query refresh judges: a cheap one reads the few records that moved, which says nothing about the setting, and
        /// reporting nothing from it leaves the last whole-query refresh's word standing.
        /// </summary>
        public List<RefreshFinding> ReportWhatTheSettingsLeftUnread(
            string owner, SyncOutcome outcome, IEnumerable<WorkItemBase> records, Func<RefreshFindingSetting, bool> theSettingIsRead)
        {
            if (outcome.Mode != SyncMode.Full)
            {
                return [];
            }

            var findings = records
                .SelectMany(record => record.RefreshFindings)
                .Where(finding => finding.Setting is { } setting && theSettingIsRead(setting))
                .DistinctBy(finding => (finding.Kind, finding.Setting, finding.Named))
                .ToList();

            foreach (var finding in findings)
            {
                WarnAbout(owner, finding);
            }

            return findings;
        }

        /// <summary>
        /// A Portfolio that ignores dependencies never reads its Dependency Field, so what that field matched
        /// or missed is nothing for its administrator to fix.
        /// </summary>
        public static bool TheSettingIsRead(Portfolio portfolio, RefreshFindingSetting setting)
            => !(portfolio.IgnoreDependencies && setting == RefreshFindingSetting.DependencyField);

        // Offset paging over an unordered query, as Jira Data Center does it, can return the same ReferenceId
        // twice in one fetch. Storing both copies breaks the SingleOrDefault lookups on every later sync, and
        // placing both would count and name one record twice. So every download and every identity scan, for
        // a Team and a Portfolio's Features alike, keeps the first copy of each under this one rule and one
        // warning, named after whoever synced.
        public List<T> DeduplicateByReferenceId<T>(List<T> fetchedRecords, string syncedFor, Func<T, string> referenceIdOf)
        {
            var groupedByReferenceId = fetchedRecords.GroupBy(referenceIdOf).ToList();
            var duplicatedGroups = groupedByReferenceId.Where(group => group.Count() > 1).ToList();

            if (duplicatedGroups.Count > 0)
            {
                logger.LogWarning(
                    "Work Tracking System returned {DroppedCopies} duplicate copies for {SyncedFor} - keeping the first copy of each. Affected Reference Ids: {ReferenceIds}",
                    duplicatedGroups.Sum(group => group.Count() - 1),
                    syncedFor,
                    string.Join(",", duplicatedGroups.Select(group => group.Key)));
            }

            return groupedByReferenceId.Select(group => group.First()).ToList();
        }

        /// <summary>Every refresh says it again until it is put right, because what is stored of these items is out of date as long as they cannot be read. The finding holds every one of them, because the screen counts them.</summary>
        public List<RefreshFinding> ReportWhatCouldNotBeRead(string unitName, IReadOnlyList<UnreadableItem> unreadable, IReadOnlyList<string> inDoubt)
        {
            List<string> withTheirReason = [.. unreadable.Select(item => $"{item.Name} ({item.Reason})")];

            if (withTheirReason.Count > 0)
            {
                logger.LogWarning(
                    "{UnitName}: {UnreadableCount} items cannot be read, so what is stored of them stays as it is: {UnreadableItems}",
                    unitName,
                    withTheirReason.Count,
                    Named(withTheirReason));
            }

            if (inDoubt.Count > 0)
            {
                logger.LogWarning(
                    "{UnitName}: no item is removed, because the ID in {DoubtfulCount} files could be wrong: {DoubtfulFiles}",
                    unitName,
                    inDoubt.Count,
                    Named(inDoubt));
            }

            return withTheirReason.Count == 0 ? [] : [new RefreshFinding(RefreshFindingKind.CardsCouldNotBeRead, Setting: null, Named: string.Empty, withTheirReason)];
        }

        private static string Named(IReadOnlyList<string> names)
        {
            var shown = string.Join(", ", names.Take(MostNamedInOneLogLine));
            return names.Count > MostNamedInOneLogLine ? $"{shown} and {names.Count - MostNamedInOneLogLine} more" : shown;
        }

        private void WarnAbout(string owner, RefreshFinding finding)
        {
            var setting = TheNameAnAdministratorKnows(finding.Setting);

            if (finding.Kind == RefreshFindingKind.NamedLinkPointsBothWays)
            {
                logger.LogWarning(
                    "{Owner}: its {Setting} names '{Named}', which points both ways. Name one end: {Ends}.",
                    owner,
                    setting,
                    finding.Named,
                    string.Join(" or ", finding.Seen.Select(seen => $"'{seen}'")));
                return;
            }

            if (finding.Kind == RefreshFindingKind.NamedLinkMatchedNothing)
            {
                logger.LogWarning(
                    "{Owner}: its {Setting} names '{Named}', and no Feature carries that link. Links seen: {LinksSeen}.",
                    owner,
                    setting,
                    finding.Named,
                    string.Join(", ", finding.Seen));
                return;
            }

            if (finding.Kind == RefreshFindingKind.ParentSourceMatchedNothing)
            {
                WarnAboutAParentSourceThatMatchedNothing(owner, finding);
                return;
            }

            if (finding.Kind == RefreshFindingKind.RelationTypeCannotBeReadHere)
            {
                logger.LogWarning(
                    "{Owner}: its {Setting} names '{Named}', an Azure DevOps relation type, which only the Dependency Field reads, so it was skipped.",
                    owner,
                    setting,
                    finding.Named);
                return;
            }

            if (finding.Kind == RefreshFindingKind.RelationTypeHasNoDirection)
            {
                logger.LogWarning(
                    "{Owner}: its {Setting} names '{Named}', which has no direction. Name a relation type with two ends, such as 'System.LinkTypes.Dependency-Reverse'.",
                    owner,
                    setting,
                    finding.Named);
                return;
            }

            if (finding.Kind == RefreshFindingKind.RelationTypeNamedWithoutItsEnd)
            {
                logger.LogWarning(
                    "{Owner}: its {Setting} names '{Named}' without its end. Name one end: '{ForwardEnd}' or '{ReverseEnd}'.",
                    owner,
                    setting,
                    finding.Named,
                    $"{finding.Named}-Forward",
                    $"{finding.Named}-Reverse");
                return;
            }

            logger.LogWarning(
                "{Owner}: its {Setting} names '{Named}', which the refresh could not read as configured. What it saw: {Seen}",
                owner,
                setting,
                finding.Named,
                string.Join(", ", finding.Seen.Select(seen => $"'{seen}'")));
        }

        private void WarnAboutAParentSourceThatMatchedNothing(string owner, RefreshFinding finding)
        {
            if (finding.HadANextSource)
            {
                logger.LogWarning(
                    "{Owner}: parent source '{Named}' matched no field and no link type. The next source in the list was read instead.",
                    owner,
                    finding.Named);
                return;
            }

            logger.LogWarning("{Owner}: parent source '{Named}' matched no field and no link type.", owner, finding.Named);
        }

        // The settings are named after the screen's labels, so spacing the words is the label. The one exception is
        // the parent field, whose wire name is older than its screen label.
        private static string TheNameAnAdministratorKnows(RefreshFindingSetting? setting)
            => setting == RefreshFindingSetting.ParentOverrideField
                ? "Parent sources list"
                : string.Concat($"{setting}".Select((letter, at) => at > 0 && char.IsUpper(letter) ? $" {letter}" : $"{letter}"));
    }
}
