#!/usr/bin/env bash
# Runs a heavy command (full tests, builds, Stryker, E2E) under the machine-wide lock, one at a time.
# Usage: bash .claude/scripts/heavy-run.sh <command> [args...]
# Checkouts listed under "priority" in this checkout's .nwave/afk.json go first: while one of them runs or queues a
# heavy run, this one steps back. The list is read again on every round, so a change also applies to a run that waits.
#   "priority": [{ "story": "6970", "checkout": "/storage/repos/Lighthouse" }]
# The main checkout as an entry does not cover the worktrees below it. Without a list this is a plain flock.
set -uo pipefail
[ $# -gt 0 ] || { echo "usage: heavy-run.sh <command> [args...]" >&2; exit 2; }
here=$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)
main=$(dirname "$(git -C "$here" rev-parse --path-format=absolute --git-common-dir)")
lock="$main/.nwave/heavy-run.lock"
marker="$here/.nwave/afk.json"

favoured() {
  [ -f "$marker" ] || return 0
  python3 -c 'import json, sys
for entry in json.load(open(sys.argv[1])).get("priority") or []: print(entry["checkout"].rstrip("/"))' "$marker"
}

a_favoured_run_is_there() {
  local checkouts pid dir checkout
  checkouts=$(favoured)
  [ -n "$checkouts" ] || return 1
  for pid in $(pgrep -x flock); do
    tr '\0' ' ' < "/proc/$pid/cmdline" 2>/dev/null | grep -q 'heavy-run\.lock' || continue
    dir=$(readlink "/proc/$pid/cwd") || continue
    while IFS= read -r checkout; do
      case "$dir/" in
        "$checkout"/.claude/worktrees/*) ;;
        "$checkout"/*) return 0 ;;
      esac
    done <<< "$checkouts"
  done
  return 1
}

while :; do
  while a_favoured_run_is_there; do sleep 5; done
  # Only a short wait in the queue, so that a favoured run that joined meanwhile is seen before asking again.
  # -o keeps the compiler server from inheriting the lock.
  flock -o -w 20 -E 97 "$lock" "$@"
  code=$?
  [ "$code" -ne 97 ] && exit "$code"
done
