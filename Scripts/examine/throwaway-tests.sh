# Sourced by the commands that run backend tests in a throwaway worktree, so that a class or a migration they need for an
# observation never reaches the checkout. The caller sets $repo; this sets $work, $tree and $sha, and cleans up on exit.

not_a_tracker="TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"

sha="$(git -C "$repo" rev-parse HEAD)"
# The physical path: a symlink in it makes the compiler miss the .editorconfig sections and the build fails.
work="$(cd "$(mktemp -d)" && pwd -P)"
tree="$work/tree"
backend="$tree/Lighthouse.Backend"
watcher=""

cleanup() {
  [ -z "$watcher" ] || kill "$watcher" 2>/dev/null || true
  [ ! -d "$tree" ] || git -C "$repo" worktree remove --force "$tree" >/dev/null 2>&1 || true
  rm -rf "$work"
}
trap cleanup EXIT
trap 'exit 130' INT
trap 'exit 143' TERM

heading() {
  printf '\n== %s ==\n' "$1"
}

needs_docker() {
  docker info >/dev/null 2>&1 && return 0
  echo "Docker does not answer, so nothing about Postgres can be shown and nothing was run. Start Docker, check it with" >&2
  echo "'docker info', and run this command again." >&2
  return 2
}

# make_the_tree <file of Scripts/examine>...: the committed revision, plus these classes in its test project
make_the_tree() {
  local file
  echo "revision ${sha:0:9}, in a throwaway worktree that is removed at the end; uncommitted changes are not in it"
  git -C "$repo" worktree add --detach --quiet "$tree" "$sha"
  mkdir -p "$backend/Lighthouse.Backend.Tests/Examination"
  for file in "$@"; do
    cp "$repo/Scripts/examine/$file" "$backend/Lighthouse.Backend.Tests/Examination/"
  done
}

# build <what for>
build() {
  local project
  echo "building $1 ..." >&2
  # The backend references the migration assemblies by path, so they are built first.
  for project in Lighthouse.Migrations.Sqlite Lighthouse.Migrations.Postgres Lighthouse.Backend.Tests; do
    if ! dotnet build "$backend/$project" -nologo -v quiet > "$work/build.log" 2>&1; then
      grep -E "error|FAILED" "$work/build.log" | sort -u | head -20 >&2 || true
      echo "$project did not build in the throwaway worktree ($1); the errors are above. Nothing after this was observed." >&2
      echo "Build the solution in the checkout first. If that works, a class of Scripts/examine no longer fits the tests." >&2
      return 1
    fi
  done
}

# run_tests <label> <filter> [may fail]: leaves $work/<label>.log, .events and .says; a failing test stops the command
# unless the third argument allows it. No test at all always stops it.
run_tests() {
  local label=$1 filter=$2 may_fail=${3:-} result=0
  : > "$work/$label.events"
  : > "$work/$label.says"
  EXAMINE_EVENTS="$work/$label.events" EXAMINE_SAYS="$work/$label.says" dotnet test "$backend/Lighthouse.Backend.Tests" \
    --no-build --filter "($filter)&$not_a_tracker" --logger "console;verbosity=normal" > "$work/$label.log" 2>&1 || result=$?
  if ! grep -qE '^ +(Passed|Failed): [0-9]' "$work/$label.log"; then
    tail -20 "$work/$label.log" >&2
    echo "No test ran for '$filter'; the last lines are above. A class may have a new name: correct it in Scripts/examine." >&2
    return 1
  fi
  if [ "$result" != 0 ] && [ -z "$may_fail" ]; then
    grep -E '^  Failed |^ +Error Message' -A4 "$work/$label.log" | head -40 >&2
    echo "Tests failed, so what they show cannot be trusted; the first ones are above. Run them in the checkout:" >&2
    echo "dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter \"($filter)&$not_a_tracker\"" >&2
    return 1
  fi
}

# result_of <label>
result_of() {
  local passed failed
  passed="$(sed -n 's/^ *Passed: \([0-9]*\).*/\1/p' "$work/$1.log" | tail -1)"
  failed="$(sed -n 's/^ *Failed: \([0-9]*\).*/\1/p' "$work/$1.log" | tail -1)"
  echo "${passed:-0} tests passed, ${failed:-0} failed"
}
