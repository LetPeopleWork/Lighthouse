import os
import re
import subprocess
import sys

R = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", "..", ".."))
B = "Lighthouse.Backend/Lighthouse.Backend/"
SERVICE = B + "Modules/WorkItems/Application/WorkItemService.cs"
OUTCOME = B + "Models/SyncOutcome.cs"

UNITS = "FullyQualifiedName~WorkItemServiceFetchDecisionTest."
LINE = B + "Platform/UpdateQueue/RefreshRoundSummaryLine.cs"
LINE_ROWS = "FullyQualifiedName~RefreshRoundSummaryLineReasonTest."
TEAM_UPDATER = B + "Services/Implementation/BackgroundServices/Update/TeamUpdater.cs"
SKELETON = "FullyQualifiedName~Slice05FetchFingerprintTest.A_query_edit_makes_the_next_refresh_download_everything_again"

BREAKS = [
    ("A1 a changed fingerprint is read as unchanged and an unchanged one as changed (Team and Portfolio)", SERVICE,
     "var changed = queryOwner.FetchFingerprint != fingerprint;", "var changed = queryOwner.FetchFingerprint == fingerprint;"),
    ("A2 a missing fingerprint is blamed on a configuration change (Team and Portfolio)", SERVICE,
     "var reason = changed && queryOwner.FetchFingerprint != null ?", "var reason = changed ?"),
    ("A3 the reason goes to the missing fingerprint instead of the changed one (Team and Portfolio)", SERVICE,
     "var reason = changed && queryOwner.FetchFingerprint != null ?", "var reason = changed && queryOwner.FetchFingerprint == null ?"),
    ("A4 the configuration-changed reason carries another word (Team and Portfolio)", OUTCOME,
     'ConfigurationChanged = "configuration-changed";', 'ConfigurationChanged = "config-changed";'),
    ("T1 a Team always downloads the whole query even when nothing changed", SERVICE,
     "RefreshWorkItems(team, fetchShape.Changed)", "RefreshWorkItems(team, true)"),
    ("T2 a Team never downloads the whole query because the fingerprint changed", SERVICE,
     "RefreshWorkItems(team, fetchShape.Changed)", "RefreshWorkItems(team, false)"),
    ("T3 a Team's refresh outcome drops the reason", SERVICE,
     "(await RefreshWorkItems(team, fetchShape.Changed)) with { Reason = fetchShape.Reason }",
     "(await RefreshWorkItems(team, fetchShape.Changed)) with { Reason = null }"),
    ("T4 a Team does not store the new fingerprint after the refresh", SERVICE,
     "team.FetchFingerprint = fetchShape.Fingerprint;", "_ = fetchShape.Fingerprint;"),
    ("P1 a Portfolio always downloads every Feature even when nothing changed", SERVICE,
     "RefreshFeatures(portfolio, fetchShape.Changed)", "RefreshFeatures(portfolio, true)"),
    ("P2 a Portfolio never downloads every Feature because the fingerprint changed", SERVICE,
     "RefreshFeatures(portfolio, fetchShape.Changed)", "RefreshFeatures(portfolio, false)"),
    ("P3 a Portfolio's refresh outcome drops the reason", SERVICE,
     "featureHalf.Outcome with { Reason = fetchShape.Reason }", "featureHalf.Outcome with { Reason = null }"),
    ("P4 a Portfolio does not store the new fingerprint after the refresh", SERVICE,
     "portfolio.FetchFingerprint = fetchShape.Fingerprint;", "_ = fetchShape.Fingerprint;"),
    ("L1 the summary line never prints the reason", LINE,
     'var reason = outcome.Reason == null ? string.Empty : $" | reason={outcome.Reason}";', 'var reason = string.Empty;',
     [LINE_ROWS]),
    ("L2 the summary line always prints a reason, empty when there is none", LINE,
     'var reason = outcome.Reason == null ? string.Empty : $" | reason={outcome.Reason}";', 'var reason = $" | reason={outcome.Reason}";',
     [LINE_ROWS]),
    ("L3 the summary line names the reason under another key", LINE,
     '$" | reason={outcome.Reason}"', '$" | why={outcome.Reason}"',
     [LINE_ROWS]),
    ("H1 the summary line of a full download prints no scanned count (kept host row: the refresh skeleton)", LINE,
     "outcome.Mode, outcome.RecordsScanned, outcome.RecordsFetched, summary.DurationMs", "outcome.Mode, 0, outcome.RecordsFetched, summary.DurationMs",
     [SKELETON]),
    ("H2 the stored refresh record of a full download keeps no scanned count (kept host row: the refresh skeleton)", TEAM_UPDATER,
     "RecordsScanned = outcome.RecordsScanned,", "RecordsScanned = 0,",
     [SKELETON]),
    ("H3 the stored refresh record of a full download is marked failed (kept host row: the refresh skeleton)", TEAM_UPDATER,
     "Success = success,", "Success = false,",
     [SKELETON]),
]

only = sys.argv[1:]
for name, path, old, new, *own in BREAKS:
    if only and name.split()[0] not in only:
        continue
    full = os.path.join(R, path)
    src = open(full, encoding="utf-8").read()
    if src.count(old) != 1:
        print(f"=== {name}\nSKIPPED: the line occurs {src.count(old)} times in {path}")
        continue
    open(full, "w", encoding="utf-8").write(src.replace(old, new))
    try:
        p = subprocess.run(["env", "-u", "LinearAPIKey", "dotnet", "test", "Lighthouse.Backend/Lighthouse.Backend.Tests",
                            "-c", "Debug", "--filter", "|".join(own[0]) if own else UNITS], cwd=R, capture_output=True, text=True,
                           timeout=900)
        out = p.stdout + p.stderr
        print("=== " + name, flush=True)
        for line in out.splitlines():
            if re.match(r"\s*(Failed [A-Za-z]|.*error [A-Z]+[0-9]+)", line):
                print(line.strip()[:200])
        found = re.findall(r"(?:Failed!|Passed!).*", out)
        print(found[-1] if found else "NO SUMMARY (the edit did not compile)", flush=True)
    finally:
        subprocess.run(["git", "checkout", "--", path], cwd=R, check=True)

clean = subprocess.run(["git", "diff", "--stat", "--", B], cwd=R, capture_output=True, text=True).stdout.strip()
print("=== production files after the breaks: " + ("git diff is clean" if not clean else "NOT CLEAN\n" + clean))
