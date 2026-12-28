#!/usr/bin/env bash
# Shows which backend tests Lighthouse.Backend/Test-Fast.ps1 -Changed chooses, in a throwaway copy of the committed state
# with this checkout's present version of that script. The checkout stays as it is.
# Usage: changed-tests-show.sh <repository> <ask or paths>...
set -euo pipefail
repo="$1"
shift
ask="${1:?name one or more paths, or one of the asks}"
work="$(cd "$(mktemp -d)" && pwd -P)"
trap 'rm -rf "$work"' EXIT
copy="$work/copy"
tests="Lighthouse.Backend/Lighthouse.Backend.Tests"
first="$tests/StalenessThresholdPersistenceTest.cs"
second="$tests/LighthouseAppContextUtcTest.cs"
added="$tests/Models/ExaminerAddedTest.cs"

git_in_copy() {
  git -C "$copy" -c user.name=examiner -c user.email=examiner@localhost -c commit.gpgsign=false -c core.safecrlf=false -c core.hooksPath=/dev/null "$@"
}

make_the_copy() {
  git clone --quiet --shared "$repo" "$copy"
  cp "$repo/Lighthouse.Backend/Test-Fast.ps1" "$copy/Lighthouse.Backend/"
  cp "$repo"/Scripts/test-selection/* "$copy/Scripts/test-selection/"
  cp "$repo/$tests/lighthouse.runsettings" "$copy/$tests/"
  git_in_copy add --all
  git_in_copy commit --quiet --allow-empty -m "The present scripts"
  echo "In a throwaway copy of commit $(git -C "$repo" rev-parse --short HEAD), with this checkout's present scripts committed in it:"
}

# change <path>...: an empty line at the end of each file, or a new file
change() {
  local path
  for path in "$@"; do
    case "/$path/" in
      *//* | */../*)
        echo "'$path' is not a path inside the repository. Give it as git prints it, from the repository root." >&2
        exit 2
        ;;
    esac
    if [ -e "$copy/$path" ]; then echo "- changed $path"; else echo "- added $path, a new file"; fi
    mkdir -p "$(dirname "$copy/$path")"
    echo >> "$copy/$path"
  done
}

# show <command>...: runs it, leaves its output in $output and its exit code in $code
show() {
  code=0
  output="$("$@" 2>&1)" || code=$?
  printf '%s\nexit code %s\n\n' "$output" "$code"
}

test_fast() {
  printf '\n$ Test-Fast.ps1 %s\n' "$*"
  show pwsh -NoProfile -File "$copy/Lighthouse.Backend/Test-Fast.ps1" "$@"
}

# expect <what> <command>...
failed=0
expect() {
  local what="$1"
  shift
  if "$@"; then echo "as expected: $what"; else echo "NOT AS EXPECTED: $what"; failed=1; fi
}
says() { [[ "$output" == *"$1"* ]]; }
does_not_say() { ! says "$1"; }

case "$ask" in
  mixed)
    make_the_copy
    change "$first"
    git_in_copy add --all
    echo "  and staged it"
    change "$second"
    echo "  and did not stage it"
    printf 'namespace Lighthouse.Backend.Tests.Models\n{\n    public class ExaminerAddedTest\n    {\n        [Test]\n        public void Works() => Assert.Pass();\n    }\n}\n' > "$copy/$added"
    echo "- added $added, which git does not track yet"
    test_fast -Changed -WhatIf
    for path in "$first" "$second" "$added"; do expect "the answer names ${path##*/}" says "${path##*/}"; done
    ;;
  since)
    make_the_copy
    start="$(git_in_copy rev-parse HEAD)"
    change "$first"
    git_in_copy commit --quiet --all -m "On the branch"
    echo "  and committed it on a branch"
    branch="$(git_in_copy rev-parse HEAD)"
    git_in_copy checkout --quiet --detach "$start"
    change "$second"
    git_in_copy commit --quiet --all -m "On the other side"
    git_in_copy tag other-side
    echo "  and committed it on the other side, after the branch had left; back on the branch now"
    git_in_copy checkout --quiet --detach "$branch"
    test_fast -Changed -Since other-side -WhatIf
    expect "the answer names the branch's ${first##*/}" says "${first##*/}"
    expect "the answer does not name the other side's ${second##*/}" does_not_say "${second##*/}"
    ;;
  no-build | since-without-changed)
    make_the_copy
    change "$first"
    if [ "$ask" = no-build ]; then test_fast -Changed -NoBuild; else test_fast -Since HEAD; fi
    expect "the call is refused with exit code 2" test "$code" = 2
    expect "nothing was built" test ! -e "$copy/$tests/obj"
    ;;
  nothing-to-run)
    make_the_copy
    change docs/ci-learnings.md
    test_fast -Changed
    expect "it says that no test ran" says "No test ran"
    expect "it ends with exit code 2" test "$code" = 2
    ;;
  no-match)
    make_the_copy
    echo "- changed nothing, but built it"
    for project in Lighthouse.Migrations.Sqlite Lighthouse.Migrations.Postgres Lighthouse.Backend.Tests; do
      if ! dotnet build "$copy/Lighthouse.Backend/$project" -nologo -v quiet > "$work/build.log" 2>&1; then
        grep error "$work/build.log" | sort -u | head -20
        echo "$project did not build, so nothing was shown."
        exit 1
      fi
    done
    filter="FullyQualifiedName~NoTestHasThisName"
    printf '\n$ dotnet test %s --no-build --filter "%s"\n' "$tests" "$filter"
    show dotnet test "$copy/$tests" --no-build --filter "$filter"
    expect "it says that no test matches the filter" says "No test matches the given testcase filter"
    expect "it does not end with exit code 0" test "$code" != 0
    ;;
  old-scripts)
    old="dev-test"
    echo "Files of this checkout that name $old.sh or $old.ps1, outside docs/feature and docs/evolution:"
    code=0
    git -C "$repo" grep -lE "$old\.(sh|ps1|\{)" -- ':!docs/feature' ':!docs/evolution' || code=$?
    if [ "$code" = 1 ]; then echo "none"; fi
    expect "no file names them" test "$code" = 1
    expect "$old.sh is gone" test ! -e "$repo/Scripts/test-selection/$old.sh"
    expect "$old.ps1 is gone" test ! -e "$repo/Scripts/test-selection/$old.ps1"
    ;;
  documents)
    record="$repo/docs/feature/story-6993-run-the-tests-of-what-changed/evidence/s2-breaks.json"
    echo "Recorded runs, from $record:"
    python3 -I -c '
import json, sys
for name, run in json.load(open(sys.argv[1]))["runs"].items():
    print("\n" + name + ": " + run["broke"])
    print("  " + str(run["choice"]))
    print("  " + str(run["summary"]))
    print("  exit code %(exitCode)s; %(secondsUntilTestsStart)s s until the tests start, %(secondsOfTestRun)s s of test run; load %(loadBefore)s on %(cores)s cores" % run)
' "$record"
    for document in CLAUDE.md .claude/skills/test-writing/SKILL.md ARCHITECTURE.md; do
      printf '\n== %s\n' "$document"
      code=0
      grep -n -B1 -A3 -e '-Changed' "$repo/$document" || code=$?
      expect "$document describes -Changed" test "$code" = 0
    done
    ;;
  *)
    make_the_copy
    change "$@"
    test_fast -Changed -WhatIf
    expect "the choice was printed" test "$code" = 0
    ;;
esac
exit "$failed"
