#!/usr/bin/env bash
# Lists the names of all backend tests on two git revisions and prints the names that are gone and the names that are new,
# then the production files that differ. It builds each revision in a throwaway worktree and leaves the checkout as it is.
# Usage: test-suite-compare.sh <repository> <base revision> [<candidate revision>]
set -euo pipefail
repo="$1"
base="${2:-}"
candidate="${3:-HEAD}"
if [ -z "$base" ]; then
  echo "No base revision was given, so there is nothing to compare with. Give the commit before the change," >&2
  echo "for example: test-suite-compare \$(git log -1 --format=%h HEAD~1)" >&2
  exit 2
fi

revision_of() {
  git -C "$repo" rev-parse --verify --quiet "$1^{commit}" && return 0
  echo "'$1' is not a commit of this repository. Look one up with 'git log --oneline' and give its id." >&2
  return 2
}
base_sha="$(revision_of "$base")"
candidate_sha="$(revision_of "$candidate")"

# The physical path: a symlink in it makes the compiler miss the .editorconfig sections and the build fails.
work="$(cd "$(mktemp -d)" && pwd -P)"
cleanup() {
  local side
  for side in base candidate; do
    [ ! -d "$work/$side" ] || git -C "$repo" worktree remove --force "$work/$side" >/dev/null 2>&1 || true
  done
  rm -rf "$work"
}
trap cleanup EXIT

# names_of <base|candidate> <commit>: one line per test case, with its class and arguments
names_of() {
  local side=$1 sha=$2 log="$work/$1.log" project
  echo "building and listing the $side ${sha:0:9} ..." >&2
  git -C "$repo" worktree add --detach --quiet "$work/$side" "$sha"
  project="$work/$side/Lighthouse.Backend/Lighthouse.Backend.Tests"
  # The backend references the migration assemblies by path, so they are built first.
  if ! { dotnet build "$work/$side/Lighthouse.Backend/Lighthouse.Migrations.Sqlite" -nologo -v quiet \
    && dotnet build "$work/$side/Lighthouse.Backend/Lighthouse.Migrations.Postgres" -nologo -v quiet \
    && dotnet build "$project" -nologo -v quiet \
    && dotnet test "$project" --no-build --list-tests -- NUnit.DisplayName=FullName; } > "$log" 2>&1; then
    tail -20 "$log" >&2
    echo "The $side ${sha:0:9} did not build, or its tests could not be listed; the last lines are above. Nothing was compared." >&2
    return 1
  fi
  sed -n '/^The following Tests are available:/,$ s/^    //p' "$log" | LC_ALL=C sort > "$work/$side.txt"
  if [ ! -s "$work/$side.txt" ]; then
    tail -20 "$log" >&2
    echo "The $side ${sha:0:9} lists no test at all, which cannot be right; the last lines are above. Nothing was compared." >&2
    return 1
  fi
}

# show <heading> <file>
show() {
  echo "$1: $(wc -l < "$2")"
  sed 's/^/  /' "$2"
}

names_of base "$base_sha"
names_of candidate "$candidate_sha"

echo "base      ${base_sha:0:9}: $(wc -l < "$work/base.txt") tests"
echo "candidate ${candidate_sha:0:9}: $(wc -l < "$work/candidate.txt") tests"
LC_ALL=C comm -23 "$work/base.txt" "$work/candidate.txt" > "$work/removed.txt"
LC_ALL=C comm -13 "$work/base.txt" "$work/candidate.txt" > "$work/added.txt"
show "tests of the base that the candidate no longer has" "$work/removed.txt"
show "tests that only the candidate has" "$work/added.txt"

git -C "$repo" diff --no-renames --name-status "$base_sha" "$candidate_sha" > "$work/files.txt"
not_production='^[A-Z][[:space:]](Lighthouse\.Backend/Lighthouse\.Backend\.Tests/|Lighthouse\.EndToEndTests/|Lighthouse\.Frontend/src/tests/|Lighthouse\.Frontend/.*\.test\.tsx?$|docs/|Scripts/|\.claude/|\.nwave/)'
grep -Ev "$not_production" "$work/files.txt" > "$work/production.txt" || true
grep -E "$not_production" "$work/files.txt" > "$work/other.txt" || true
show "production files that differ" "$work/production.txt"
echo "other files that differ (tests, documentation, scripts and tools), not listed: $(wc -l < "$work/other.txt")"
