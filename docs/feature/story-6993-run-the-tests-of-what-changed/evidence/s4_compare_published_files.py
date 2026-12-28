#!/usr/bin/env python3
"""Publishes the app with build-backend as it was and as it is now, and compares the published files.

Usage: s4_compare_published_files.py <commit before the change>

Every copy is a clone of HEAD at the same path, one after the other, so neither the path nor the commit id can cause a
difference. The commands come from build-backend/action.yml itself. Writes s4-published-files.json beside this script
and ends with 1 when any file differs.
"""

import datetime
import hashlib
import json
import os
import re
import shutil
import struct
import subprocess
import sys
import textwrap
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
WORK = ROOT / "artifacts" / "published-files"
COPY = WORK / "copy"
ACTION = ".github/actions/build-backend/action.yml"
FILTER = "Lighthouse.Backend/Lighthouse.Shipped.slnf"
CALLERS = {
    "package-app": ".github/actions/package-app/action.yml",
    "macos": ".github/workflows/ci_package-macos-standalone.yml",
}
FILE_VERSION = "26.12.28.1"
# Marks the place in a .NET app host that says where its bundled files begin.
BUNDLE_SIGNATURE = bytes.fromhex("8b1202b96a612038727b930214d7a03213f5b9e6efae3318ee3b2dce24b36aae")


def git(*arguments, cwd=ROOT):
    return subprocess.run(["git", *arguments], cwd=cwd, check=True, capture_output=True, text=True).stdout


def fill(text, values):
    return re.sub(r"\$\{\{\s*(.*?)\s*\}\}", lambda match: values[match[1]], str(text))


def applies(condition, publish):
    if condition is None:
        return True
    operator, value = re.fullmatch(r"(?:\$\{\{ )?inputs\.publish (==|!=) '(.*)'(?: \}\})?", condition).groups()
    return (publish == value) == (operator == "==")


def steps_of(action):
    """The steps of a composite action, as far as build-backend needs YAML."""
    steps = []
    for text in re.split(r"^    - ", action, flags=re.M)[1:]:
        step = dict(re.findall(r"^(?:      )?(\w+): (?!\|)(.+)$", text, re.M))
        block = re.search(r"^      run: \|\n((?: {8}.*\n|\n)+)", text + "\n", re.M)
        if block:
            step["run"] = textwrap.dedent(block[1])
        block = re.search(r"^      env:\n((?: {8}.*\n)+)", text, re.M)
        step["env"] = dict(re.findall(r"^ {8}(\w+): (.+)$", block[1], re.M)) if block else {}
        steps.append(step)
    return steps


def new_copy(commit, action, solution_filter):
    shutil.rmtree(COPY, ignore_errors=True)
    git("clone", "--quiet", "--shared", "--no-checkout", str(ROOT), str(COPY))
    git("remote", "set-url", "origin", git("remote", "get-url", "origin").strip(), cwd=COPY)
    git("checkout", "--quiet", "--detach", commit, cwd=COPY)
    (COPY / ACTION).write_text(action)
    (COPY / FILTER).unlink(missing_ok=True)
    if solution_filter:
        (COPY / FILTER).write_text(solution_filter)


def run_action(publish, log):
    """Runs the shell steps of the copy's build-backend. A dotnet in front of the real one notes each command's time."""
    tools = WORK / "tools"
    shutil.rmtree(tools, ignore_errors=True)
    tools.mkdir()
    times = tools / "times"
    shim = tools / "dotnet"
    shim.write_text(
        "#!/bin/bash\nstart=$EPOCHREALTIME\n"
        f"'{shutil.which('dotnet')}' \"$@\"\ncode=$?\n"
        f"echo \"$start $EPOCHREALTIME $*\" >> '{times}'\nexit $code\n"
    )
    shim.chmod(0o755)
    values = {"inputs.publish": publish, "inputs.fileversion": FILE_VERSION}
    for step in steps_of((COPY / ACTION).read_text()):
        if "run" not in step or not applies(step.get("if"), publish):
            continue
        output = tools / "output"
        output.write_text("")
        environment = {
            **os.environ,
            "PATH": f"{tools}:{os.environ['PATH']}",
            "CI": "true",
            "GITHUB_OUTPUT": str(output),
            **{name: fill(value, values) for name, value in step["env"].items()},
        }
        command = ["bash", "--noprofile", "--norc", "-eo", "pipefail", "-c", fill(step["run"], values)]
        subprocess.run(command, cwd=COPY, env=environment, stdout=log, stderr=log, check=True)
        for line in output.read_text().splitlines():
            name, value = line.split("=", 1)
            values[f"steps.{step['id']}.outputs.{name}"] = value
    commands = []
    for line in times.read_text().splitlines():
        start, end, arguments = line.split(" ", 2)
        commands.append({"command": f"dotnet {arguments}", "seconds": round(float(end) - float(start), 1)})
    return commands


def describe(content):
    return {"bytes": len(content), "sha256": hashlib.sha256(content).hexdigest()}


def files_in_bundle(content):
    """The files inside a single-file app, or None for any other file."""
    signature = content.find(BUNDLE_SIGNATURE)
    if signature < 8:
        return None
    at = struct.unpack_from("<q", content, signature - 8)[0]
    if at == 0:
        return None

    def read(layout):
        nonlocal at
        found = struct.unpack_from("<" + layout, content, at)
        at += struct.calcsize("<" + layout)
        return found

    def read_text():
        nonlocal at
        length = shift = 0
        while True:
            (part,) = read("B")
            length |= (part & 0x7F) << shift
            shift += 7
            if part < 0x80:
                break
        at += length
        return content[at - length : at].decode()

    _, _, count = read("IIi")
    read_text()
    read("qqqqQ")
    files = {}
    for _ in range(count):
        offset, size, compressed, _ = read("qqqB")
        files[read_text()] = describe(content[offset : offset + (compressed or size)])
    return files


def published(target):
    folder = COPY / "artifacts" / "publish" / target
    found = {}
    for path in sorted(folder.rglob("*")):
        if path.is_file():
            content = path.read_bytes()
            found[path.relative_to(folder).as_posix()] = {**describe(content), "bundle": files_in_bundle(content)}
    return found


def differences(old, new):
    changed = []
    for name in sorted(old.keys() & new.keys()):
        if old[name]["sha256"] == new[name]["sha256"]:
            continue
        entry = {"file": name}
        for side, files in (("old", old), ("new", new)):
            entry[side] = {key: files[name][key] for key in ("bytes", "sha256")}
        if old[name].get("bundle") and new[name].get("bundle"):
            entry["inside"] = differences(old[name]["bundle"], new[name]["bundle"])
        changed.append(entry)
    return {"only_old": sorted(old.keys() - new.keys()), "only_new": sorted(new.keys() - old.keys()), "changed": changed}


def main():
    before = git("rev-parse", "--verify", f"{sys.argv[1]}^{{commit}}").strip()
    head = git("rev-parse", "HEAD").strip()

    def callers(read):
        return {name: re.search(r"^\s+publish: '(.*)'$", read(path), re.M)[1] for name, path in CALLERS.items()}

    old_requests = callers(lambda path: git("show", f"{before}:{path}"))
    new_requests = callers(lambda path: (ROOT / path).read_text())
    copies = [("old", " and ".join(CALLERS), request, git("show", f"{before}:{ACTION}"), None) for request in sorted(set(old_requests.values()))]
    copies += [("new", name, request, (ROOT / ACTION).read_text(), (ROOT / FILTER).read_text()) for name, request in new_requests.items()]

    shutil.rmtree(WORK, ignore_errors=True)
    WORK.mkdir(parents=True)
    outputs = {"old": {}, "new": {}}
    runs = []
    with open(WORK / "build.log", "w") as log:
        for way, caller, request, action, solution_filter in copies:
            print(f"{way}: {caller}, publish '{request}'", flush=True)
            new_copy(head, action, solution_filter)
            runs.append({"way": way, "caller": caller, "publish": request, "commands": run_action(request, log)})
            for folder in sorted((COPY / "artifacts" / "publish").iterdir()):
                outputs[way][folder.name] = published(folder.name)
                kept = WORK / way / folder.name
                kept.parent.mkdir(exist_ok=True)
                shutil.move(folder, kept)

    targets = {}
    for target in sorted(outputs["old"].keys() | outputs["new"].keys()):
        old, new = (outputs[way].get(target, {}) for way in ("old", "new"))
        inside = {name: len(file["bundle"]) for name, file in old.items() if file["bundle"]}
        targets[target] = {"files": {"old": len(old), "new": len(new)}, "files_inside_bundles": inside, **differences(old, new)}
    equal = all(not (found["only_old"] or found["only_new"] or found["changed"]) for found in targets.values())
    record = {
        "recorded": datetime.datetime.now().astimezone().isoformat(timespec="seconds"),
        "commit": head,
        "old_action_from": before,
        "sdk": subprocess.run(["dotnet", "--version"], check=True, capture_output=True, text=True).stdout.strip(),
        "machine": f"{os.uname().sysname} {os.uname().machine}",
        "frontend": "Not built. Its files (wwwroot) are missing in every copy, so this says nothing about them.",
        "equal": equal,
        "targets": targets,
        "runs": runs,
    }
    (HERE / "s4-published-files.json").write_text(json.dumps(record, indent=2) + "\n")
    print("equal" if equal else "DIFFERENT", {name: found["files"] for name, found in targets.items()})
    return 0 if equal else 1


if __name__ == "__main__":
    sys.exit(main())
