#!/usr/bin/env python3
"""Refuse a StrykerJS run whose Vitest include list misses tests that belong to it.

Usage: check-stryker-frontend-config.py <stryker.<id>.frontend.json> --base <commit> [--leave-out <test file> ...]

A test file left out of the list never runs, so everything it proves counts as "no coverage" and the score
drops for no reason. The Vitest config is looked for beside the Stryker config. Reported are:
  - test files added or changed since <commit>, committed or not;
  - test files that stand beside a mutated file and carry its name;
  - listed files that do not exist;
  - listed west-of-UTC tests: they need a time zone of their own, which a Stryker run does not give them.
"""
import argparse
import json
import re
import subprocess
import sys
from pathlib import Path

FRONTEND = "Lighthouse.Frontend/"
WEST_OF_UTC = ".westOfUtc.test."
TEST_FILE = re.compile(r"(?<!\.westOfUtc)\.test\.tsx?$")
LINE_RANGE = re.compile(r":\d+(:\d+)?-\d+(:\d+)?$")


def git(root, *args):
    result = subprocess.run(["git", "-C", str(root), *args], capture_output=True, text=True, check=True)
    return result.stdout.splitlines()


def included_tests(vitest_config):
    text = vitest_config.read_text(encoding="utf-8")
    block = re.search(r"\binclude:\s*\[(.*?)\]", text, re.S)
    if not block:
        sys.exit(f"REFUSED: {vitest_config} has no include list")
    without_comments = re.sub(r"^\s*//.*$", "", block.group(1), flags=re.M)
    return set(re.findall(r"""["'`]([^"'`]+)["'`]""", without_comments))


def changed_tests(root, base):
    paths = git(root, "diff", "--name-only", "--diff-filter=d", base, "--", FRONTEND)
    paths += git(root, "ls-files", "--others", "--exclude-standard", "--", FRONTEND)
    return {path.removeprefix(FRONTEND) for path in paths if TEST_FILE.search(path)}


def tests_beside(frontend, mutated):
    source = frontend / LINE_RANGE.sub("", mutated)
    if not source.is_file():
        return set()
    name = source.name.split(".")[0]
    return {
        str(test.relative_to(frontend))
        for test in source.parent.iterdir()
        if TEST_FILE.search(test.name) and test.name.split(".")[0] == name
    }


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("config", type=Path)
    parser.add_argument("--base", required=True)
    parser.add_argument("--leave-out", action="append", default=[])
    options = parser.parse_args()

    config_path = options.config.resolve()
    config = json.loads(config_path.read_text(encoding="utf-8"))
    root = Path(git(config_path.parent, "rev-parse", "--show-toplevel")[0])
    frontend = root / FRONTEND
    included = included_tests(config_path.parent / config["vitest"]["configFile"])
    known = included | set(options.leave_out)

    beside = set().union(*(tests_beside(frontend, mutated) for mutated in config["mutate"]))
    missing_files = {path for path in included if "*" not in path and not (frontend / path).is_file()}
    problems = [
        ("changed since the base, not in the list", changed_tests(root, options.base) - known),
        ("beside a mutated file, not in the list", beside - known),
        ("in the list, but no such file", missing_files),
        ("in the list, but it needs a clock behind UTC", {path for path in included if WEST_OF_UTC in path}),
    ]
    for reason, paths in problems:
        for path in sorted(paths):
            print(f"REFUSED: {path} ({reason})")
    if any(paths for _, paths in problems):
        sys.exit(1)
    print(f"OK: {len(included)} test files, none missing")


main()
