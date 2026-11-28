import os
import re
import subprocess
import sys

TOKENS = [
    "AzureDevOpsLighthouseIntegrationTestToken", "JiraLighthouseIntegrationTestToken",
    "JiraLighthouseRestrictedIntegrationTestToken", "JiraScopedTokenIntegrationTestToken",
    "ServiceNowLighthouseIntegrationTestToken", "LinearAPIKey", "AzureDevOpsLighthouseE2ETestToken",
]
R = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", "..", ".."))
B = "Lighthouse.Backend/Lighthouse.Backend/"
DIGEST = B + "Modules/WorkItems/Domain/FetchFingerprint.cs"
TEAM_UPDATER = B + "Services/Implementation/BackgroundServices/Update/TeamUpdater.cs"
SUMMARY_LINE = B + "Platform/UpdateQueue/RefreshRoundSummaryLine.cs"
PORTFOLIO_UPDATER = B + "Services/Implementation/BackgroundServices/Update/PortfolioUpdater.cs"

TEAM_LOG = "FullyQualifiedName~RefreshLogKeepsTheSyncModeTest.ARefreshOfATeamThatDownloadedNothingNew"
PORTFOLIO_LOG = "FullyQualifiedName~RefreshLogKeepsTheSyncModeTest.ARefreshOfAPortfolioThatDownloadedNothingNew"
LINE_ROWS = ("FullyQualifiedName~RefreshRoundSummaryLineSkippedForecastTest.A_Team_round_whose_forecast_was_skipped"
             "|FullyQualifiedName~RefreshRoundSummaryLineSkippedForecastTest.A_computed_forecast_still_reads_as_its_time_alone")
UNIT = "FullyQualifiedName~Domain.FetchFingerprintTest."
TEAM_ROWS = UNIT + "For_ATeamSettingThatChangesNothingAboutWhatIsFetchedChanges_"
PORTFOLIO_ROWS = UNIT + "For_APortfolioSettingThatChangesNothingAboutWhatIsFetchedChanges_"
EXCLUDED_ROWS = UNIT + "For_AnExcludedPropertyChanges_ProducesTheSameFingerprint"
MOVE_ROW = UNIT + "For_AStateMovedFromTheDoingToTheDoneColumn_"
TEAM_EDIT_ROW = UNIT + "For_ATeamQueryEdit_LeavesThePortfolioOnTheSameConnection"
PORTFOLIO_EDIT_ROW = UNIT + "For_APortfolioQueryEdit_LeavesTheTeamOnTheSameConnection"
RESORT_ROW = UNIT + "For_EveryCollectionReversed_ProducesTheSameFingerprint"
STATE_MAPPING_ROW = UNIT + "For_ARegisteredPropertyChanges_ProducesADifferentFingerprint"
CONNECTION_ROW = UNIT + "For_AFieldDefinitionAddedToTheConnection_"

LAST = "                Render(queryOwner.WorkTrackingSystemConnectionId),"
OWN = "((WorkTrackingSystemOptionsOwner)queryOwner)"


def adds(expression):
    return LAST + "\n                " + expression + ","


def either(*rows):
    return list(rows)


BREAKS = [
    ('M1 the three state columns are digested as one set, so a state moved between columns is unseen', DIGEST,
     '                Unordered(queryOwner.DoingStates, BetweenItems),\n                Unordered(queryOwner.DoneStates, BetweenItems),',
     '                Unordered(queryOwner.AllStates, BetweenItems),\n                string.Empty,',
     [MOVE_ROW]),
    ('R1 collections keep their stored order in the digest (work item types)', DIGEST,
     'Unordered(queryOwner.WorkItemTypes, BetweenItems),', 'string.Join(BetweenItems, queryOwner.WorkItemTypes),',
     [RESORT_ROW]),
    ('C1 the connection fields leave the digest', DIGEST,
     '                ForConnection(queryOwner.WorkTrackingSystemConnection),', '                string.Empty,',
     [CONNECTION_ROW]),
    ('N1 the state mapping leaves the digest', DIGEST,
     'Render(queryOwner.StateMappings),', 'Render(queryOwner.StateMappings.Take(0).ToList()),',
     [STATE_MAPPING_ROW]),
    ('X1 a team wait state is added to the digest', DIGEST, LAST, adds('string.Join(",", ' + OWN + '.WaitStates)'), [TEAM_ROWS, EXCLUDED_ROWS]),
    ('X2 a team blocked rule is added to the digest', DIGEST, LAST, adds(OWN + '.BlockedRuleSetJson ?? string.Empty'), [TEAM_ROWS]),
    ('X3 the staleness threshold is added to the digest', DIGEST, LAST, adds('Render(' + OWN + '.StalenessThresholdDays)'), [TEAM_ROWS, EXCLUDED_ROWS]),
    ('X4 the blocked staleness threshold is added to the digest', DIGEST, LAST, adds('Render(' + OWN + '.BlockedStalenessThresholdDays)'), [TEAM_ROWS]),
    ('X5 the named cycle times are added to the digest', DIGEST, LAST, adds('Render(' + OWN + '.CycleTimeDefinitions.Count)'), [TEAM_ROWS]),
    ('X6 the service level expectation is added to the digest', DIGEST, LAST,
     adds('Render(' + OWN + '.ServiceLevelExpectationProbability + ' + OWN + '.ServiceLevelExpectationRange)'), [TEAM_ROWS, PORTFOLIO_ROWS]),
    ('X7 the system WIP limit is added to the digest', DIGEST, LAST, adds('Render(' + OWN + '.SystemWIPLimit)'), [TEAM_ROWS]),
    ('X8 the throughput window is added to the digest', DIGEST, LAST, adds('Render((queryOwner as Team)?.ThroughputHistory)'), [TEAM_ROWS]),
    ('X9 the team feature WIP is added to the digest', DIGEST, LAST, adds('Render((queryOwner as Team)?.FeatureWIP)'), [TEAM_ROWS]),
    ('X10 how estimates are read is added to the digest', DIGEST, LAST, adds('Render(' + OWN + '.EstimationAdditionalFieldDefinitionId)'), [TEAM_ROWS, EXCLUDED_ROWS]),
    ('X11 the default amount of work per feature is added to the digest', DIGEST, LAST,
     adds('Render((queryOwner as Portfolio)?.DefaultAmountOfWorkItemsPerFeature)'), [EXCLUDED_ROWS]),
    ('X12 the states sized by the default amount are added to the digest', DIGEST, LAST,
     adds('string.Join(",", (queryOwner as Portfolio)?.OverrideRealChildCountStates ?? new List<string>())'), [PORTFOLIO_ROWS]),
    ('X13 the percentile switch is added to the digest', DIGEST, LAST,
     adds('(queryOwner as Portfolio)?.UsePercentileToCalculateDefaultAmountOfWorkItems.ToString() ?? string.Empty'), [PORTFOLIO_ROWS]),
    ('X14 the default percentile is added to the digest', DIGEST, LAST,
     adds('Render((queryOwner as Portfolio)?.DefaultWorkItemPercentile)'), [PORTFOLIO_ROWS]),
    ('I1 a portfolio digests the query of the team on its connection', DIGEST,
     '                queryOwner.DataRetrievalValue,',
     '#pragma warning disable S1121\n                queryOwner is Portfolio ? queryOwner.WorkTrackingSystemConnection.Name : (queryOwner.WorkTrackingSystemConnection.Name = queryOwner.DataRetrievalValue),\n#pragma warning restore S1121',
     [TEAM_EDIT_ROW]),
    ('I2 a team digests the query of the portfolio on its connection', DIGEST,
     '                queryOwner.DataRetrievalValue,',
     '#pragma warning disable S1121\n                queryOwner is Portfolio ? (queryOwner.WorkTrackingSystemConnection.Name = queryOwner.DataRetrievalValue) : queryOwner.WorkTrackingSystemConnection.Name,\n#pragma warning restore S1121',
     [PORTFOLIO_EDIT_ROW]),
    ('K8 every fetch-shaping edit purges a Team'+"'"+'s stored work and history (kept host row: a team whose query changed keeps its history)', B + "API/Helpers/WorkTrackingSystemOptionsOwnerExtensions.cs",
     'FetchFingerprint.PropertiesThatAlsoCostAFreshStart.Any(', 'FetchFingerprint.RegisteredProperties.Any(',
     ["FullyQualifiedName~Slice05FetchFingerprintTest.A_team_whose_query_changed_keeps_the_history_it_already_recorded"]),
    ('R2 the stored refresh record of a Team keeps the full mode for a cheaper refresh', TEAM_UPDATER, 'Mode = outcome.Mode,', 'Mode = SyncMode.Full,', [TEAM_LOG]),
    ('R3 the stored refresh record of a Portfolio keeps the full mode for a cheaper refresh', PORTFOLIO_UPDATER, 'Mode = outcome.Mode,', 'Mode = SyncMode.Full,', [PORTFOLIO_LOG]),
    ('R4 the stored refresh record of a Team keeps a fetched count of one for a refresh that fetched none', TEAM_UPDATER, 'RecordsFetched = outcome.RecordsFetched,', 'RecordsFetched = 1,', [TEAM_LOG]),
    ('R5 the stored refresh record of a Portfolio keeps a fetched count of one for a refresh that fetched none', PORTFOLIO_UPDATER, 'RecordsFetched = outcome.RecordsFetched,', 'RecordsFetched = 1,', [PORTFOLIO_LOG]),
    ('R6 the stored refresh record of a Team keeps no scanned count for a cheaper refresh', TEAM_UPDATER, 'RecordsScanned = outcome.RecordsScanned,', 'RecordsScanned = 0,', [TEAM_LOG]),
    ('R7 the stored refresh record of a Portfolio keeps no scanned count for a cheaper refresh', PORTFOLIO_UPDATER, 'RecordsScanned = outcome.RecordsScanned,', 'RecordsScanned = 0,', [PORTFOLIO_LOG]),
    ('L1 the summary line of a cheaper refresh prints the full mode', SUMMARY_LINE, 'outcome.Mode, outcome.RecordsScanned', 'Lighthouse.Backend.Models.SyncMode.Full, outcome.RecordsScanned', [LINE_ROWS]),
    ('L2 the summary line prints a fetched count of one for a refresh that fetched none', SUMMARY_LINE, 'outcome.RecordsFetched, summary.DurationMs', '1, summary.DurationMs', [LINE_ROWS]),
    ('L3 the summary line prints no scanned count', SUMMARY_LINE, 'outcome.RecordsScanned, outcome.RecordsFetched', '0, outcome.RecordsFetched', [LINE_ROWS]),
]

only = sys.argv[1:]
for name, path, old, new, own in BREAKS:
    if only and name.split()[0] not in only:
        continue
    full = os.path.join(R, path)
    src = open(full, encoding="utf-8").read()
    if src.count(old) != 1:
        print(f"=== {name}\nSKIPPED: the line occurs {src.count(old)} times in {path}")
        continue
    open(full, "w", encoding="utf-8").write(src.replace(old, new))
    try:
        p = subprocess.run(["env"] + [flag for token in TOKENS for flag in ("-u", token)] + ["dotnet", "test", "Lighthouse.Backend/Lighthouse.Backend.Tests",
                            "-c", "Debug", "--filter", "|".join(own)], cwd=R, capture_output=True, text=True,
                           timeout=900)
        out = p.stdout + p.stderr
        print("=== " + name, flush=True)
        for line in out.splitlines():
            if re.match(r"\s*(Failed [A-Za-z]|.*error [A-Z]+[0-9]+|These saved)", line):
                print(line.strip()[:260])
        found = re.findall(r"(?:Failed!|Passed!).*", out)
        print(found[-1] if found else "NO SUMMARY (the edit did not compile)", flush=True)
    finally:
        subprocess.run(["git", "checkout", "--", path], cwd=R, check=True)

clean = subprocess.run(["git", "diff", "--stat", "--", B], cwd=R, capture_output=True, text=True).stdout.strip()
print("=== production files after the breaks: " + ("git diff is clean" if not clean else "NOT CLEAN\n" + clean))
