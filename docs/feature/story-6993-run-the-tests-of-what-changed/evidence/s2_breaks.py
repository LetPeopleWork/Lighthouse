#!/usr/bin/env python3
"""Deliberate breaks that "Test-Fast.ps1 -Changed" has to find.

Usage: s2_breaks.py <id>...   the ids are listed below

Each run happens in a throwaway clone of the committed state: build it, break one file, run the command there, and
remove the clone at the end. The checkout stays as it is. The first run of an id is recorded in s2-breaks.json next
to this file; later runs of the same id only print. Delete that file to record anew.
"""
import json
import os
import re
import shutil
import subprocess
import sys
import tempfile
import time
from pathlib import Path

ROOT = Path(__file__).resolve().parents[4]
RECORD = Path(__file__).with_name("s2-breaks.json")
TESTS = "Lighthouse.Backend/Lighthouse.Backend.Tests"
LICENCE = f"{TESTS}/Modules/Licensing/valid_not_expired_license.json"

# (id and what is broken, file under the test project, text, broken text, test that has to go red)
BREAKS = [
    ("BaseClass the base class of the connection health scenarios no longer hands the stored connection to the reader",
     "Modules/TrackerIntegration/Application/ConnectionHealth/ConnectionHealthScenario.cs",
     "stored.Add(connection);", "",
     "TheHealthReadListsEveryConnectionTheReaderReturnsAsUnknownUntilOneIsRecorded"),
    ("PartialClass the set-up in one part of a partial class takes the premium licence away",
     "Modules/Forecasting/Application/WriteBack/WriteBackTriggerServiceTest.cs",
     "l.CanUsePremiumFeatures()).Returns(true);", "l.CanUsePremiumFeatures()).Returns(false);",
     "ResolveForecastWriteBackForPortfolio_StartPercentile_WritesTheDayWorkIsExpectedToBegin"),
    ("Helper a helper that another folder uses counts the forecasts of every other unit",
     "Acceptance/WriteBackOnMapping/RefreshesThatWriteBack.cs",
     "drawn.Id == unit.Id", "drawn.Id != unit.Id",
     "Refreshing_everything_draws_one_forecast_for_an_upper_unit_and_not_one_per_leaf_unit"),
    ("Csv a csv file that tests read gets another name for one item",
     "Modules/TrackerIntegration/Adapters/Connectors/Csv/team-valid-required-only.csv",
     "Bug Title", "Defect Title",
     "GetWorkItemsForTeam_NoOptionalRows_LoadsCorrect"),
    ("Plain one changed test class and no break, for the time it takes",
     "Acceptance/TimeInState/NamedMeasureByLevelTest.cs",
     None, None, None),
]


def run_quietly(*command):
    done = subprocess.run(command, capture_output=True, text=True)
    if done.returncode:
        errors = sorted({line for line in done.stdout.splitlines() if "error" in line.lower()})
        sys.exit("\n".join([*errors[:20], done.stderr, f"failed, so nothing was run: {' '.join(command)}"]))


def make_the_copy(copy):
    run_quietly("git", "clone", "--quiet", "--shared", str(ROOT), str(copy))
    shutil.copy(ROOT / LICENCE, copy / LICENCE)
    for project in ("Lighthouse.Migrations.Sqlite", "Lighthouse.Migrations.Postgres", "Lighthouse.Backend.Tests"):
        run_quietly("dotnet", "build", str(copy / "Lighthouse.Backend" / project), "-nologo", "-v", "quiet")


def run_the_command(copy):
    started = time.monotonic()
    tests_started = None
    lines = []
    command = ["pwsh", "-NoProfile", "-File", str(copy / "Lighthouse.Backend/Test-Fast.ps1"), "-Changed"]
    with subprocess.Popen(command, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, errors="replace") as process:
        for line in process.stdout:
            if tests_started is None and line.startswith("Test run for "):
                tests_started = time.monotonic()
            lines.append(line.rstrip("\n"))
    ended = time.monotonic()
    tests_started = tests_started or ended
    return process.returncode, lines, round(tests_started - started), round(ended - tests_started)


def red_tests(copy, lines):
    red = []
    text = "\n".join(lines)
    for block in re.split(r"^  Failed (?=\S)", text, flags=re.M)[1:]:
        name = re.sub(r" \[[^\]]*\]$", "", block.split("\n", 1)[0])
        method = re.escape(name.split("(")[0])
        frame = re.search(rf"at (\S+)\.{method}\(.*\) in (.+?):line \d+", block)
        red.append({
            "test": f"{frame.group(1)}.{name}" if frame else name,
            "file": os.path.relpath(frame.group(2), copy) if frame else None,
        })
    return red


def run_one(copy, entry):
    title, relative, text, broken, must_turn_red = entry
    name, what = title.split(" ", 1)
    path = f"{TESTS}/{relative}"
    content = (copy / path).read_bytes()
    if text is None:
        (copy / path).write_bytes(content + b"\n")
    else:
        if content.count(text.encode()) != 1:
            sys.exit(f"{name}: '{text}' is not exactly once in {path}. Give the break another text to replace.")
        (copy / path).write_bytes(content.replace(text.encode(), broken.encode()))

    load = round(os.getloadavg()[0], 1)
    code, lines, build_seconds, test_seconds = run_the_command(copy)
    run_quietly("git", "-C", str(copy), "checkout", "--quiet", "--", ".")

    start = next((i for i, line in enumerate(lines) if line.startswith("Changed since")), 0)
    end = next((i for i, line in enumerate(lines) if line.startswith("Runs:")), start) + 1
    while end < len(lines) and lines[end].startswith("Not run:"):
        end += 1
    record = {
        "broke": what,
        "file": path,
        "printed": lines[start:end],
        "choice": next((line for line in lines if line.startswith("Runs:")), None),
        "exitCode": code,
        "mustTurnRed": must_turn_red,
        "red": red_tests(copy, lines),
        "summary": next((line for line in reversed(lines) if line.startswith(("Passed!", "Failed!"))), None),
        "secondsUntilTestsStart": build_seconds,
        "secondsOfTestRun": test_seconds,
        "loadBefore": load,
        "cores": os.cpu_count(),
    }

    recorded = json.loads(RECORD.read_text()) if RECORD.exists() else {"runs": {}}
    is_new = name not in recorded["runs"]
    if is_new:
        recorded["runs"][name] = record
        RECORD.write_text(json.dumps(recorded, indent=2) + "\n")

    print(f"=== {name}: {what}")
    print("\n".join(record["printed"]))
    for red in record["red"]:
        print(f"red  {red['test']}  ({red['file']})")
    print(record["summary"] or "\n".join(lines[-15:]))
    print(f"exit code {code}; {build_seconds} s until the tests start (choosing and build), {test_seconds} s of test run; load {load}")
    print("recorded in s2-breaks.json" if is_new else "already recorded, s2-breaks.json unchanged")

    if must_turn_red is None:
        return code == 0
    return code != 0 and any(must_turn_red in red["test"] and red["file"] not in (None, path) for red in record["red"])


def main(names):
    entries = {entry[0].split(" ", 1)[0]: entry for entry in BREAKS}
    if not names or any(name not in entries for name in names):
        sys.exit(f"Name one or more of: {', '.join(entries)}")
    os.environ["DOTNET_CLI_UI_LANGUAGE"] = "en"
    with tempfile.TemporaryDirectory() as work:
        copy = Path(os.path.realpath(work)) / "copy"
        make_the_copy(copy)
        found = [run_one(copy, entries[name]) for name in names]
    sys.exit(0 if all(found) else 1)


if __name__ == "__main__":
    main(sys.argv[1:])
