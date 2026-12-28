using System.Text.Json;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Tests.StoredData
{
    /// <summary>
    /// What has to be true once <see cref="InstallationOfAnOlderRelease"/> has been upgraded, each check under the name the
    /// tests show. Both databases run every one of them, so a new check goes into the list here and nowhere else.
    ///
    /// The first five hold for any migration. The others look at what a migration fills in or changes on purpose, which the
    /// first five cannot judge: add one for each new column or table a migration fills.
    /// </summary>
    internal static class ChecksAfterTheUpgrade
    {
        private const string Units = InstallationOfAnOlderRelease.Units;

        private const int DifferencesShown = 25;

        private const string HowToKeepTheListRight =
            "HOW: if the migration does this on purpose, add a line with the upgrade, the table, the column (or StoredDifference.RowsGone or RowsAdded for whole rows) and the reason to ChangedOnPurpose in " +
            "Data/InstallationOfAnOlderRelease.cs, and a check for the new value or row in Data/ChecksAfterTheUpgrade.cs. If not, correct the migration, in both " +
            "migration projects, before it ships.";

        private static readonly Dictionary<string, Func<InstallationOfAnOlderRelease, Task>> Checks = new()
        {
            ["every table of the older release holds a row to compare"] = Now(EveryTableHeldARow),
            ["no stored row is gone or new and no stored value is different, except on purpose"] = Now(NothingIsLostOrDifferent),
            ["every line of the list of changes on purpose is needed"] = Now(EveryLineOfTheListIsNeeded),
            ["every reference still names the row it named"] = Now(EveryReferenceNamesTheSameRow),
            ["the Lighthouse of today reads every table"] = TodaysLighthouseReadsEveryTable,
            ["blocked states and tags are blocked rules with the same meaning"] = Now(BlockedStatesAndTagsAreRules),
            ["conditions without a value are gone and complete ones stay"] = Now(OnlyCompleteConditionsStay),
            ["each Delivery snapshot has the day it was recorded on"] = Now(SnapshotsHaveTheirDay),
            ["a unit that named a field of its connection keeps it and the others follow the connection"] = Now(UnitsOwnTheFieldsTheyNamed),
            ["Feature WIP is at least 1 and nothing adjusts itself"] = Now(FeatureWipIsAtLeastOne),
            ["refresh state and refinement settings are kept under their unit"] = Now(UnitsKeepTheirOwnRecords),
            ["a new unit gets a number no row ever named"] = Now(NewNumbersAreUnused),
            ["roles, history and refresh logs say the level of their unit"] = Now(RowsSayTheirLevel),
            ["a report names its owner by level and number"] = Now(ReportsNameTheirOwner),
            ["a Feature two units claimed belongs to the lower number and left the active Delivery of the other"] = Now(EachFeatureHasOneHolder),
            ["the start refuses two snapshots of one Delivery on one day and changes nothing"] = Now(TheStartRefusedTwoSnapshotsOnOneDay),
        };

        public static IEnumerable<string> Names => Checks.Keys;

        public static Task Verify(string name, InstallationOfAnOlderRelease installation) => Checks[name](installation);

        private static Func<InstallationOfAnOlderRelease, Task> Now(Action<InstallationOfAnOlderRelease> check) => installation =>
        {
            check(installation);
            return Task.CompletedTask;
        };

        // --- What holds for any migration ---

        private static void EveryTableHeldARow(InstallationOfAnOlderRelease installation)
        {
            var empty = installation.Upgrades
                .SelectMany(upgrade => upgrade.Before.Tables.Where(table => table.Value.Rows.Count == 0).Select(table => $"{table.Key} before the upgrade to {upgrade.To}"))
                .ToList();

            Assert.That(empty, Is.Empty,
                $"WHAT: these tables hold no row: {string.Join(", ", empty)}. WHY: a migration that loses the rows of an empty table is not noticed. HOW: insert a row for each of them in Data/InstallationOfAnOlderRelease.cs.");
        }

        private static void NothingIsLostOrDifferent(InstallationOfAnOlderRelease installation)
        {
            var unexpected = installation.Upgrades
                .SelectMany(upgrade => upgrade.Differences()
                    .Where(difference => !InstallationOfAnOlderRelease.ChangedOnPurpose.Any(change => change.Covers(upgrade.To, difference)))
                    .Select(difference => $"in the upgrade to {upgrade.To}, {difference.Description}"))
                .ToList();

            Assert.That(unexpected, Is.Empty,
                $"WHAT: {unexpected.Count} stored rows or values are gone, new or different:{Listed(unexpected)}\nWHY: an upgrade keeps what an installation has stored; a lost value cannot be brought back without a backup, and a row that is stored twice counts twice. {HowToKeepTheListRight}");
        }

        private static void EveryLineOfTheListIsNeeded(InstallationOfAnOlderRelease installation)
        {
            var unused = InstallationOfAnOlderRelease.ChangedOnPurpose
                .Where(change => !change.Tables.All(table => installation.Upgrades.Any(upgrade => upgrade.Differences().Any(difference => difference.Table == table && change.Covers(upgrade.To, difference)))))
                .Select(change => change.ToString())
                .ToList();

            Assert.That(unused, Is.Empty,
                $"WHAT: nothing in the stored data changes the way these lines of ChangedOnPurpose say, for at least one of their tables:{Listed(unused)}\nWHY: a line that is not needed hides a loss later. HOW: insert a row that the migration changes in Data/InstallationOfAnOlderRelease.cs, or take the table or the line off the list.");
        }

        private static void EveryReferenceNamesTheSameRow(InstallationOfAnOlderRelease installation)
        {
            var broken = installation.Upgrades
                .SelectMany(upgrade => upgrade.BrokenReferences().Select(reference => $"after the upgrade to {upgrade.To}, {reference}"))
                .ToList();

            Assert.That(broken, Is.Empty,
                $"WHAT: {broken.Count} references are broken:{Listed(broken)}\nWHY: a row that names nothing, or a unit on another level, shows up under the wrong unit or not at all. HOW: correct the migration that rebuilt or moved the table, in both migration projects.");
        }

        private static async Task TodaysLighthouseReadsEveryTable(InstallationOfAnOlderRelease installation)
        {
            var unreadable = await installation.TablesTodaysLighthouseCannotRead();

            Assert.That(unreadable, Is.Empty,
                $"WHAT: Lighthouse cannot read {unreadable.Count} tables after the upgrade:{Listed(unreadable)}\nWHY: an installation that was upgraded fails wherever it reads them. HOW: write the value in the migration the way today's code reads it. If the row in Data/InstallationOfAnOlderRelease.cs holds a value the older release never wrote, correct the row.");
        }

        private static string Listed(IReadOnlyCollection<string> lines)
        {
            var more = lines.Count > DifferencesShown ? $"\n  and {lines.Count - DifferencesShown} more" : string.Empty;
            return string.Concat(lines.Take(DifferencesShown).Select(line => $"\n  {line}")) + more;
        }

        // --- What single migrations fill in or change on purpose ---

        private static void BlockedStatesAndTagsAreRules(InstallationOfAnOlderRelease installation)
        {
            Assert.That(RulesOf(installation, "BlockedRuleSetJson", 1, 4), Is.EqualTo(Lines(
                "unit 1/1: or: workitem.state equals On Hold, workitem.state equals Waiting, workitem.tags contains blocked",
                "unit 1/4: or: workitem.tags contains impeded",
                "unit 2/1: or: feature.state equals On Hold, feature.state equals Waiting, feature.tags contains blocked",
                "unit 2/4: or: feature.tags contains impeded")), "WHAT: the blocked states and tags of the older release are other blocked rules after the upgrade. WHY: items stop or start to count as blocked although nobody changed a setting. HOW: write one condition for each state (equals) and each tag (contains), of which any may match.");
        }

        private static void OnlyCompleteConditionsStay(InstallationOfAnOlderRelease installation)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(RulesOf(installation, "BlockedRuleSetJson", 2, 3), Is.EqualTo(Lines(
                    "unit 1/2: and: workitem.state equals Stopped",
                    "unit 1/3: none",
                    "unit 2/2: and: feature.state equals Stopped",
                    "unit 2/3: none")), "WHAT: the blocked rules are not the complete conditions of before. WHY: a condition without a value makes every later save of the settings fail, and a lost complete one changes what counts as blocked. HOW: remove only the conditions without a value, and the whole rule set when none is left.");
                Assert.That(RulesOf(installation, "ForecastFilterRuleSetJson", 1, 2, 3, 4).Where(rules => rules.StartsWith("unit 1/", StringComparison.Ordinal)), Is.EqualTo(Lines(
                    "unit 1/1: and: workitem.type equals Bug",
                    "unit 1/2: and: workitem.tags equals spike",
                    "unit 1/3: none",
                    "unit 1/4: none")), "WHAT: the forecast filters are not the complete conditions of before. WHY: a condition without a value makes every later save of the settings fail, and a lost complete one changes the forecast. HOW: remove only the conditions without a value, and the whole filter when none is left.");
            }
        }

        private static List<string> RulesOf(InstallationOfAnOlderRelease installation, string column, params int[] numbers)
            => [.. UnitsNow(installation).Where(unit => numbers.Contains(int.Parse(unit["Id"]!))).Select(unit => $"{NameOf(unit)}: {Described(unit[column])}")];

        private static string Described(string? ruleSet)
        {
            if (ruleSet is null)
            {
                return "none";
            }

            using var rules = JsonDocument.Parse(ruleSet);
            var conditions = rules.RootElement.GetProperty("conditions").EnumerateArray()
                .Select(condition => $"{condition.GetProperty("fieldKey").GetString()} {condition.GetProperty("operator").GetString()} {condition.GetProperty("value").GetString()}")
                .Order(StringComparer.Ordinal);
            return $"{rules.RootElement.GetProperty("mode").GetString()}: {string.Join(", ", conditions)}";
        }

        private static void SnapshotsHaveTheirDay(InstallationOfAnOlderRelease installation)
        {
            Assert.That(installation.Now.Rows("DeliveryMetricSnapshots").Select(row => $"{row["RecordedAt"]} on {row["RecordedDay"]}").Order(StringComparer.Ordinal), Is.EqualTo(Lines(
                "2026-07-01 00:00:00 on 2026-07-01",
                "2026-07-02 23:30:00 on 2026-07-02",
                "2026-07-03 06:15:00 on 2026-07-03")), "WHAT: a Delivery snapshot has another day than the one it was recorded on. WHY: the history of the Delivery shows it on the wrong day, and the next snapshot replaces the wrong row. HOW: take the day from the recorded moment in UTC.");
        }

        private static void UnitsOwnTheFieldsTheyNamed(InstallationOfAnOlderRelease installation)
        {
            const string ownParent = """[{"Kind":1,"AdditionalFieldDefinitionId":1},{"Kind":0,"AdditionalFieldDefinitionId":null}]""";
            const string follows = "parent follows, from the connection; estimate follows  0 []";
            var units = UnitsNow(installation).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(units.Select(unit =>
                    $"{NameOf(unit)}: parent {Source(unit, "ParentOverrideSource", "ParentOverrideAdditionalFieldDefinitionId")}, from {unit["ParentSources"] ?? "the connection"}; " +
                    $"estimate {Source(unit, "EstimationSource", "EstimationAdditionalFieldDefinitionId")} {unit["EstimationUnit"]} {unit["UseNonNumericEstimation"]} {unit["EstimationCategoryValues"]}"), Is.EqualTo(Lines(
                    $"unit 1/1: parent owns 1, from {ownParent}; estimate owns 1 T-shirts 1 [\"S\",\"M\"]",
                    $"unit 1/2: {follows}",
                    $"unit 1/3: {follows}",
                    $"unit 1/4: {follows}",
                    $"unit 2/1: parent owns 1, from {ownParent}; estimate owns 1 T-shirts 1 [\"S\",\"M\"]",
                    $"unit 2/2: {follows}",
                    $"unit 2/3: {follows}",
                    $"unit 2/4: {follows}")), WhyFieldsAreOwned);
                Assert.That(units.Where(unit => unit["LevelId"] == "2").Select(unit =>
                    $"{NameOf(unit)}: size {Source(unit, "SizeEstimateFieldSource", "SizeEstimateAdditionalFieldDefinitionId")}, owner {Source(unit, "FeatureOwnerFieldSource", "FeatureOwnerAdditionalFieldDefinitionId")}"), Is.EqualTo(Lines(
                    "unit 2/1: size owns 1, owner owns 1",
                    "unit 2/2: size follows, owner follows",
                    "unit 2/3: size follows, owner follows",
                    "unit 2/4: size follows, owner follows")), WhyFieldsAreOwned);
                Assert.That(ParentSources.FromStoredText(ownParent).ToStoredText(), Is.EqualTo(ownParent),
                    "WHAT: today's code writes the list of parent sources in another form than the migration did. WHY: a unit from the upgrade and one saved later would then differ although they say the same. HOW: keep the stored form, or convert the stored lists in a migration.");
            }
        }

        private const string WhyFieldsAreOwned =
            "WHAT: a unit owns or follows another field setting after the upgrade. WHY: a unit that named a field of its own connection must keep reading it; one that named nothing, a deleted field or a field of another connection reads nothing until the connection has a default. HOW: compare the field with the fields of the unit's own connection.";

        private static string Source(StoredRow unit, string source, string field) => (unit[source], unit[field]) switch
        {
            ("1", { } own) => $"owns {own}",
            ("0", null) => "follows",
            var (from, named) => $"has source {from ?? "none"} and field {named ?? "none"}",
        };

        private static void FeatureWipIsAtLeastOne(InstallationOfAnOlderRelease installation)
        {
            Assert.That(UnitsNow(installation).Where(unit => unit["LevelId"] == "1").Select(unit => $"{NameOf(unit)}: {unit["FeatureWIP"]}, adjusts itself {unit["AutomaticallyAdjustFeatureWIP"]}"), Is.EqualTo(Lines(
                "unit 1/1: 1, adjusts itself 0",
                "unit 1/2: 1, adjusts itself 0",
                "unit 1/3: 4, adjusts itself 0",
                "unit 1/4: 2, adjusts itself 0")), "WHAT: Feature WIP is not the number of before, raised to at least 1, with nothing that adjusts itself. WHY: the forecast counts with it, and a value below 1 was already read as 1. HOW: raise only the values below 1.");
        }

        private static void UnitsKeepTheirOwnRecords(InstallationOfAnOlderRelease installation)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(installation.Now.Rows("UnitFetchStates").Select(row => $"{row["LevelId"]}/{row["UnitId"]} {row["Fingerprint"]}").Order(StringComparer.Ordinal), Is.EqualTo(Lines("1/1 fetched-payments", "2/1 fetched-checkout")),
                    "WHAT: the refresh state is not stored under the unit it belongs to. WHY: without it, a unit downloads all its items again at the next refresh. HOW: copy each unit's fingerprint with the level and the number of the unit.");
                Assert.That(installation.Now.Rows("UnitRefinementSettings").Select(row => $"{row["TeamLevelId"]}/{row["TeamId"]} {row["RefinementSettings"]}"), Is.EqualTo(Lines("""1/1 {"Band":{"LowPercentile":40,"HighPercentile":80}}""")),
                    "WHAT: the refinement settings are not stored under the unit they belong to. WHY: the unit falls back to the default settings. HOW: copy them as they are, with the number of the unit.");
            }
        }

        private static void NewNumbersAreUnused(InstallationOfAnOlderRelease installation)
        {
            Assert.That(installation.Now.Rows("UnitCounter").Select(row => row["Next"]), Is.EqualTo(Lines("10")),
                "WHAT: the next new unit does not get the number after 9, the highest one any row names. WHY: unit 9 was deleted, but a role and a history row still name it, and a new unit with that number would inherit both. HOW: start the counter above the numbers in the roles, the history and every other table that names a unit, not only above the units that are left.");
        }

        private static void RowsSayTheirLevel(InstallationOfAnOlderRelease installation)
        {
            string[] roles = ["kind 0 unit : none", "kind 1 unit 2: 1", "kind 1 unit 9: 1", "kind 2 unit 2: 2", "kind 3 unit : none"];
            string[] history = ["kind 0 unit 2: 1", "kind 1 unit 3: 2"];

            using (Assert.EnterMultipleScope())
            {
                foreach (var (table, kind, unit, expected) in new[]
                {
                    ("UserPermissions", "ScopeType", "ScopeId", roles),
                    ("RbacGroupMappings", "ScopeType", "ScopeId", roles),
                    ("ApiKeyPermissions", "ScopeType", "ScopeId", roles),
                    ("BlockedCountSnapshots", "OwnerType", "OwnerId", ["kind 0 unit 1: 1", "kind 0 unit 9: 1", "kind 1 unit 1: 2"]),
                    ("PercentilesOverTimeSnapshots", "OwnerType", "OwnerId", history),
                    ("ProcessBehaviorSnapshots", "OwnerType", "OwnerId", history),
                    ("WithinSleSnapshots", "OwnerType", "OwnerId", history),
                    ("RefreshLogs", "Type", "EntityId", ["kind 0 unit 3: 1", "kind 1 unit 3: 2", "kind 2 unit 1: 2"]),
                })
                {
                    Assert.That(installation.Now.Rows(table).Select(row => $"kind {row[kind]} unit {row[unit]}: {row["LevelId"] ?? "none"}").Order(StringComparer.Ordinal), Is.EqualTo(expected),
                        $"WHAT: a row of {table} says another level than the one of its unit. WHY: units on two levels can have the same number, so the row then belongs to the wrong unit. HOW: fill the level from the kind of the row: 1 for a leaf unit, 2 for the level above, none for the whole system.");
                }
            }
        }

        private static void ReportsNameTheirOwner(InstallationOfAnOlderRelease installation)
        {
            Assert.That(installation.Now.Rows("Reports").Select(row => $"{row["Name"]}: {row["OwnerLevelId"]}/{row["OwnerUnitId"]}").Order(StringComparer.Ordinal), Is.EqualTo(Lines("Flow of Growth: 2/3", "Flow of Platform: 1/2")),
                "WHAT: a report names another owner after the upgrade. WHY: it is then listed under the wrong unit, for people who may not see it. HOW: take the owner from the old column that is filled, and its level from which column that is.");
        }

        private static void EachFeatureHasOneHolder(InstallationOfAnOlderRelease installation)
        {
            var now = installation.Now;
            using (Assert.EnterMultipleScope())
            {
                Assert.That(now.Rows("Features").Select(row => $"{row["ReferenceId"]}: {row["HolderLevelId"]}/{row["HolderUnitId"]}").Order(StringComparer.Ordinal), Is.EqualTo(Lines("CHK-1: 2/1", "CHK-2: 2/3", "CHK-3: 2/1", "CHK-4: 2/2")),
                    "WHAT: a Feature does not belong to the lowest number that claimed it. WHY: each Feature counts for one unit, and which one must not depend on the database or on what was stored first. HOW: take the lowest number of the claims.");
                Assert.That(now.Rows("DeliveryFeature").Select(row => $"Delivery {row["DeliveryId"]} holds {row["FeaturesId"]}").Order(StringComparer.Ordinal), Is.EqualTo(Lines("Delivery 1 holds 2", "Delivery 2 holds 1", "Delivery 3 holds 4", "Delivery 4 holds 1")),
                    "WHAT: the Deliveries hold other Features than expected. WHY: only the active Delivery of the unit that lost a Feature gives it up; an archived one keeps what it held when it was closed. HOW: take the Feature out of active Deliveries of units that do not hold it, and out of no other.");
                Assert.That(now.Rows("ItemsMovedAtUpgrade").Select(row => $"{row["ItemReferenceId"]} {row["ItemName"]}: lost by {row["LostByUnitId"]} {row["LostByName"]}, held by {row["HolderUnitId"]} {row["HolderName"]}, left {row["LeftDeliveryId"]} {row["LeftDeliveryName"]}").Order(StringComparer.Ordinal), Is.EqualTo(Lines(
                    "CHK-1 One-click checkout: lost by 3 Growth, held by 1 Checkout, left 1 Spring release",
                    "CHK-3 Search suggestions: lost by 3 Growth, held by 1 Checkout, left  ")), "WHAT: the upgrade notes do not say what moved. WHY: people have to be told which unit lost a Feature and which Delivery it left. HOW: write one note for each unit that lost a Feature, with the active Delivery it left, if any.");
            }
        }

        private static void TheStartRefusedTwoSnapshotsOnOneDay(InstallationOfAnOlderRelease installation)
        {
            var refused = installation.RefusedStart;
            using (Assert.EnterMultipleScope())
            {
                Assert.That(refused.Message, Does.Contain("DeliveryId 1 on 2026-07-03 (2 rows)"),
                    "WHAT: the start on two snapshots of one Delivery on one day did not name the Delivery and the day. WHY: somebody has to decide which of the two is right, and needs to know where to look. HOW: check for such rows before the first migration runs, and name them.");
                Assert.That(new Upgrade("the refused start", refused.Before, refused.After).Differences().Select(difference => difference.Description), Is.Empty,
                    "WHAT: the refused start changed stored data. WHY: a start that refuses must leave everything as it was, so nothing is lost before somebody has decided. HOW: check before the first migration runs.");
                Assert.That(refused.After.Tables.Keys, Is.EquivalentTo(refused.Before.Tables.Keys),
                    "WHAT: the refused start added or removed tables. WHY: a start that refuses must leave everything as it was. HOW: check before the first migration runs.");
            }
        }

        private static string[] Lines(params string[] lines) => lines;

        private static IEnumerable<StoredRow> UnitsNow(InstallationOfAnOlderRelease installation)
            => installation.Now.Rows(Units).OrderBy(unit => int.Parse(unit["LevelId"]!)).ThenBy(unit => int.Parse(unit["Id"]!));

        private static string NameOf(StoredRow unit) => $"unit {unit["LevelId"]}/{unit["Id"]}";
    }
}
