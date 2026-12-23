#!/usr/bin/env bash
# job-started.sh lets only the main pipeline on main use the Mac. job-ended.sh deletes the keychains a job made and
# never one of the owner's.
set -euo pipefail

hooks="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd -P)"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
runner="$work/runner"
login="$work/home/Library/Keychains/login.keychain-db"
own="$work/home/Library/Keychains/my company.keychain-db"
signing="$work/home/Library/Keychains/signing_temp.keychain-db"
workspace="$runner/_work/Lighthouse/Lighthouse"
mkdir -p "$work/bin" "$workspace" "$work/home/Library/Keychains"
cp "$hooks/job-ended.sh" "$runner/"
failures=0

# Stand-ins that act only inside the test's folder.
cat > "$work/bin/pkill" <<STANDIN
#!/bin/bash
echo "\$*" >> "$work/killed"
STANDIN
cat > "$work/bin/caffeinate" <<'STANDIN'
#!/bin/bash
exit 0
STANDIN
cat > "$work/bin/security" <<STANDIN
#!/bin/bash
list="$work/list"
if [ "\$1" = delete-keychain ]; then
  echo "\$2" >> "$work/deleted"
  grep -vF "\$2" "\$list" > "\$list.new"; mv "\$list.new" "\$list"
  rm -f "\$2"
elif [ "\${4:-}" = -s ]; then
  shift 4; printf '    "%s"\n' "\$@" > "\$list"
else
  cat "\$list"
fi
STANDIN
chmod +x "$work/bin/"*

expect() {
  local name="$1" expected="$2" actual="$3"
  if [ "$actual" = "$expected" ]; then
    echo "ok: $name"
  else
    echo "FAIL: $name: expected '$expected', got '$actual'"
    failures=$((failures + 1))
  fi
}

run_hook() {
  local hook="$1"
  shift
  env PATH="$work/bin:$PATH" HOME="$work/home" LIGHTHOUSE_RUNNER_DIR="$runner" GITHUB_WORKSPACE="$workspace" "$@" \
    bash "$hooks/$hook" >/dev/null
}

check() {
  local expected="$1" name="$2" event="$3" ref="$4" workflow="$5" repository="${6:-LetPeopleWork/Lighthouse}"
  local actual=allowed
  rm -f "$work/killed" "$runner/keychains"
  run_hook job-started.sh GITHUB_REPOSITORY="$repository" GITHUB_EVENT_NAME="$event" GITHUB_REF="$ref" \
    GITHUB_WORKFLOW_REF="$workflow" || actual=refused
  if [ "$actual" = refused ] && ! grep -q Runner.Worker "$work/killed"; then actual="refused, job still alive"; fi
  expect "$name" "$expected" "$actual"
}

ci=LetPeopleWork/Lighthouse/.github/workflows/ci.yml
printf '    "%s"\n' "$login" "$own" > "$work/list"
cp "$work/list" "$work/original"
check refused "pull request" pull_request refs/pull/7/merge "$ci@refs/pull/7/merge"
check refused "pull_request_target, which runs on main" pull_request_target refs/heads/main "$ci@refs/heads/main"
check refused "another branch" push refs/heads/features/x "$ci@refs/heads/main"
check refused "another workflow on main" push refs/heads/main "LetPeopleWork/Lighthouse/.github/workflows/other.yml@refs/heads/main"
check refused "another repository" push refs/heads/main "$ci@refs/heads/main" someone/Lighthouse
check allowed "manual run on main" workflow_dispatch refs/heads/main "$ci@refs/heads/main"
check allowed "push to main" push refs/heads/main "$ci@refs/heads/main"

# What the certificate import does during a job: its own keychain first, the owner's extra one dropped from the list.
import_certificate() {
  touch "$signing" "$workspace/build"
  printf '    "%s"\n' "$signing" "$login" > "$work/list"
  rm -f "$work/deleted"
}

import_certificate
run_hook job-ended.sh
expect "the job's keychain is deleted, and only that" "$signing" "$(cat "$work/deleted")"
expect "the owner's list of keychains is back" "$(cat "$work/original")" "$(cat "$work/list")"
expect "the build is removed" "" "$(ls -A "$workspace")"

run_hook job-started.sh GITHUB_REPOSITORY=LetPeopleWork/Lighthouse GITHUB_EVENT_NAME=push GITHUB_REF=refs/heads/main \
  GITHUB_WORKFLOW_REF="$ci@refs/heads/main"
import_certificate
run_hook job-started.sh GITHUB_REPOSITORY=LetPeopleWork/Lighthouse GITHUB_EVENT_NAME=push GITHUB_REF=refs/heads/main \
  GITHUB_WORKFLOW_REF="$ci@refs/heads/main"
expect "the next job cleans up after one that was cut off" "$signing" "$(cat "$work/deleted")"
expect "and the owner's list is back" "$(cat "$work/original")" "$(cat "$work/list")"

exit "$((failures > 0))"
