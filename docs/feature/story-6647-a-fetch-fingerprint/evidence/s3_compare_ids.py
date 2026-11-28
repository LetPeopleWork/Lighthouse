#!/usr/bin/env python3
"""Runs the host class Slice05FetchFingerprintTest (Debug, tokens removed) and compares the ids this slice owns with
s3-expected-ids.txt: the two seam rows must be present and pass, and no case of the two host rows that leave (the team
and the portfolio table of fetch-shaping edits, 18 cases) may be observed any more (each one still observed is EXTRA).
Other host rows belong to other slices or stay on the host, so they are not compared. It also checks that no production
or budget file changed and that the host-user guard list lost and gained no line, prints every difference and exits
non-zero on any difference or failed test. With --write-expected it writes the observed ids instead."""
import glob
import os
import re
import subprocess
import sys
import tempfile
import xml.etree.ElementTree as ET

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", "..", ".."))
HERE = os.path.dirname(os.path.abspath(__file__))
EXPECTED = os.path.join(HERE, "s3-expected-ids.txt")
TOKENS = [
    "AzureDevOpsLighthouseIntegrationTestToken", "JiraLighthouseIntegrationTestToken",
    "JiraLighthouseRestrictedIntegrationTestToken", "JiraScopedTokenIntegrationTestToken",
    "ServiceNowLighthouseIntegrationTestToken", "LinearAPIKey", "AzureDevOpsLighthouseE2ETestToken",
]
HOST_CLASS = "Lighthouse.Backend.Tests.API.Integration.FasterUpdates.Slice05FetchFingerprintTest"
UNIT_CLASS = "Lighthouse.Backend.Tests.Modules.WorkItems.Domain.FetchFingerprintTest"
LOG_CLASS = "Lighthouse.Backend.Tests.Services.Implementation.BackgroundServices.Update.RefreshLogKeepsTheSyncModeTest"
UNIT_ROWS_PREFIXES = (
    LOG_CLASS + ".",
    UNIT_CLASS + ".For_AStateMovedFromTheDoingToTheDoneColumn_",
    UNIT_CLASS + ".For_ATeamSettingThatChangesNothingAboutWhatIsFetchedChanges_",
    UNIT_CLASS + ".For_APortfolioSettingThatChangesNothingAboutWhatIsFetchedChanges_",
    UNIT_CLASS + ".For_ATeamQueryEdit_LeavesThePortfolioOnTheSameConnection",
    UNIT_CLASS + ".For_APortfolioQueryEdit_LeavesTheTeamOnTheSameConnection",
)
HOST_ROWS_THAT_LEAVE = (
    HOST_CLASS + ".Reading_a_tracker_state_as_a_different_state_",
    HOST_CLASS + ".Moving_a_state_to_a_different_column_",
    HOST_CLASS + ".Adding_a_field_to_the_connection_",
    HOST_CLASS + ".Re_saving_the_same_states_in_a_different_order_",
    HOST_CLASS + ".An_edit_that_changes_nothing_about_what_is_fetched_costs_no_download",
    HOST_CLASS + ".A_portfolio_edit_that_changes_nothing_about_what_is_fetched_costs_no_download",
    HOST_CLASS + ".A_team_edit_does_not_cost_its_portfolio_a_full_download",
    HOST_CLASS + ".A_portfolio_edit_does_not_cost_its_team_a_full_download",
)
FILTER = "FullyQualifiedName~Slice05FetchFingerprintTest.|FullyQualifiedName~Domain.FetchFingerprintTest.|FullyQualifiedName~RefreshLogKeepsTheSyncModeTest."
SLICE_BASE = "37487de707ad09805dcd8e1fd636ef496e7b3fb7"
GUARD = "Lighthouse.Backend/Lighthouse.Backend.Tests/Architecture/TestHostUseGuardTest.HostUsersStillToMove.cs"
UNTOUCHED = [
    "Lighthouse.Backend/Lighthouse.Backend/",
    "Scripts/test-timings/test-time-budget.json",
]


def compare_base():
    """The commit the production and guard checks compare with: where HEAD leaves origin/main.

    A rebase rewrites the slice base and slides trunk commits under it, so a diff from the fixed sha would charge other
    people's production changes to this slice. The point where HEAD leaves origin/main covers exactly the commits not yet
    pushed. Without an origin/main ref it falls back to the recorded slice base."""
    done = subprocess.run(["git", "merge-base", "origin/main", "HEAD"], cwd=ROOT, capture_output=True, text=True)
    if done.returncode != 0 or not done.stdout.strip():
        return SLICE_BASE
    return done.stdout.strip()


def guard_problems():
    """The class keeps a host, so the guard list neither gains nor loses a line."""
    problems = []
    done = subprocess.run(["git", "diff", "-U0", compare_base(), "--", GUARD], cwd=ROOT, capture_output=True, text=True)
    if done.returncode != 0:
        print("BROKEN: git failed: " + done.stderr.strip())
        sys.exit(2)
    for line in done.stdout.splitlines():
        if line.startswith(("+++", "---", "@@", "diff", "index")):
            continue
        if line.startswith("+"):
            problems.append(f"GUARD    a line was added to the host-user guard list: {line[1:].strip()}")
        elif line.startswith("-"):
            problems.append(f"GUARD    a line of a class that still starts a host left the guard list: {line[1:].strip()}")
    return problems


def touched_paths():
    """Production files and the time budget list that differ from the compare base, committed or in the working tree."""
    paths = set()
    for args in (["git", "diff", "--name-only", compare_base(), "HEAD", "--"] + UNTOUCHED,
                 ["git", "diff", "--name-only", "HEAD", "--"] + UNTOUCHED,
                 ["git", "ls-files", "--others", "--exclude-standard", "--", UNTOUCHED[0]]):
        done = subprocess.run(args, cwd=ROOT, capture_output=True, text=True)
        if done.returncode != 0:
            print("BROKEN: git failed: " + done.stderr.strip())
            sys.exit(2)
        paths.update(line for line in done.stdout.splitlines() if line.strip())
    return sorted(paths)


def run_ids():
    results = tempfile.mkdtemp(prefix="s3-trx-")
    cmd = ["env"]
    for token in TOKENS:
        cmd += ["-u", token]
    cmd += ["dotnet", "test", "Lighthouse.Backend/Lighthouse.Backend.Tests", "-c", "Debug",
            "--filter", FILTER, "--logger", "trx", "--results-directory", results]
    done = subprocess.run(cmd, cwd=ROOT, capture_output=True, text=True)
    trx = glob.glob(os.path.join(results, "*.trx"))
    if not trx:
        print("BROKEN: no trx produced (build or setup failure), not a semantic result")
        print(done.stdout[-3000:])
        print(done.stderr[-2000:])
        sys.exit(2)
    ns = {"t": "http://microsoft.com/schemas/VisualStudio/TeamTest/2010"}
    root = ET.parse(trx[0]).getroot()
    classes = {}
    for unit in root.iterfind(".//t:UnitTest", ns):
        method = unit.find("t:TestMethod", ns)
        classes[unit.get("id")] = method.get("className").split(",")[0] + "." + unit.get("name")
    outcomes = {}
    for result in root.iterfind(".//t:UnitTestResult", ns):
        outcomes[classes[result.get("testId")]] = result.get("outcome")
    return {test_id: outcome for test_id, outcome in outcomes.items()
            if test_id.startswith(UNIT_ROWS_PREFIXES + HOST_ROWS_THAT_LEAVE)}


def main():
    observed = run_ids()
    if "--write-expected" in sys.argv:
        with open(EXPECTED, "w", encoding="utf-8") as handle:
            for test_id in sorted(observed):
                handle.write(f"{test_id}\t{observed[test_id]}\n")
        print(f"wrote {len(observed)} ids")
        return
    with open(EXPECTED, encoding="utf-8") as handle:
        expected = dict(line.rstrip("\n").split("\t") for line in handle if line.strip())
    failed = 0
    for path in touched_paths():
        print(f"CHANGED  {path} (no production file or budget list may change)")
        failed += 1
    for problem in guard_problems():
        print(problem)
        failed += 1
    for test_id in sorted(set(expected) | set(observed)):
        want, got = expected.get(test_id), observed.get(test_id)
        if want is None:
            print(f"EXTRA    {test_id} ({got})")
            failed += 1
        elif got is None:
            print(f"MISSING  {test_id}")
            failed += 1
        elif got != want:
            print(f"OUTCOME  {test_id}: expected {want}, observed {got}")
            failed += 1
    print(f"observed={len(observed)} expected={len(expected)} differences={failed}")
    sys.exit(1 if failed else 0)


if __name__ == "__main__":
    main()
