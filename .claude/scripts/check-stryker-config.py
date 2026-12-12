#!/usr/bin/env python3
"""Refuse a backend Stryker config whose test filter would pull in slow suites.

Usage: python3 .claude/scripts/check-stryker-config.py <stryker.<id>.backend.json>

Stryker runs the selected tests once, then once more per mutant. An acceptance suite or a test that starts
a web host or a container turns a few-minute run into hours, and nothing says so until the initial test
run has taken half an hour. Run this before every backend Stryker run; it exits 1 and names the term to
remove when the filter selects such a suite on purpose or by a word that is too broad.

A config may still include one acceptance class on purpose: list it under "allowed-slow-classes" next to
"stryker-config", with the reason in results.md.
"""
import json
import re
import sys

SLOW = re.compile(r"Acceptance|Integration|TestHost|WireContract|Dogfood|Containers", re.IGNORECASE)


def main(path: str) -> int:
    with open(path, encoding="utf-8") as handle:
        document = json.load(handle)
    config = document.get("stryker-config", {})
    allowed = set(document.get("allowed-slow-classes", []))
    filter_text = config.get("test-case-filter", "")
    if not filter_text:
        print(f"REFUSED: {path} has no test-case-filter, so Stryker would run the whole suite, slow tests included."
              " Add a filter of test class names (FullyQualifiedName~.<ClassName>).")
        return 1

    included = [term for term in re.split(r"[|&()]", filter_text) if term and "!~" not in term and "!=" not in term]
    offending = [term for term in included if SLOW.search(term) and term.split("~")[-1].strip(".") not in allowed]
    if offending:
        print(f"REFUSED: {path} selects slow suites: {', '.join(offending)}.")
        print("WHY: acceptance, integration, host and container tests make the initial run and every mutant run"
              " take minutes instead of milliseconds.")
        print("HOW: remove those terms and close what only they reached with a fast unit test, or list one class"
              " under \"allowed-slow-classes\" with the reason in results.md.")
        return 1

    if config.get("coverage-analysis") != "perTest":
        print(f"NOTE: coverage-analysis is {config.get('coverage-analysis')!r}; perTest is the default"
              " (perTestInIsolation only to re-check one file).")
    print(f"OK: {len(included)} include terms, none selects a slow suite.")
    return 0


if __name__ == "__main__":
    if len(sys.argv) != 2:
        print(__doc__)
        sys.exit(2)
    sys.exit(main(sys.argv[1]))
