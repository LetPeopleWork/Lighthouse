#!/usr/bin/env bash
# The next Postgres major arrives as one Renovate pull request.
#
# Renovate (pinned renovate@45.6.4, platform local) runs over a scratch copy of the candidate, once to
# extract and once to look up, with every bundled Postgres pin rewound one major. It reads the repository's own
# renovate.json, so the config and the pin files are judged together, the way the maintainer's Renovate sees them.
#
# Release timestamps are not checked: Renovate 45.6.4 reports none for docker tags, so comparing them could
# never fail. Tag equality, one readiness state and one branch carry the ripening law.
#
# Run it on the host, never in CI: the maintainer chose a Renovate configuration over a CI guard, and this
# script is the check that the configuration keeps working after a Renovate upgrade. The lookup half asks Docker
# Hub for the newest tags, so it needs the network.
#
#   bash tests/platform/renovate-postgres/one-pr-per-major.sh
#
# Every run ends with one summary line:
#   renovate-postgres summary: observed=N assertions_failed=A setup_failed=S
# observed counts the scenarios whose every check passed (there are five). A failed check of what the candidate
# promises counts in assertions_failed. A step that could not be done (no network, no Node, Docker Hub refusing
# the lookup, Renovate printing nothing) counts in setup_failed, so a broken setup is never read as a pass or as
# the candidate failing. Exit code 0 only when observed=5 and both other counts are 0.

# shellcheck disable=SC2016 # the jq programs below are single-quoted on purpose
# shellcheck disable=SC2329 # the then_* and when_* functions are called indirectly through check

set -u

RENOVATE_VERSION="renovate@45.6.4"
SCENARIOS=5
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../../.." && pwd)"

# The closed list of files that carry a Postgres image Renovate must track (the chart upgrade source aside).
PIN_FILES=(
  "chart/values.yaml"
  "chart/values-enterprise.yaml"
  ".github/workflows/ci_verifypostgres.yml"
  "Lighthouse.Backend/Lighthouse.Backend.Tests/Integration/Containers/PostgresContainerFixture.cs"
  "Lighthouse.Backend/Lighthouse.Backend/appsettings.Development.json"
  "Lighthouse.Backend/Create-Migration.ps1"
  "examples/postgres/docker-compose.yml"
  "Lighthouse.EndToEndTests/perf/README.md"
)

OBSERVED=0
ASSERTIONS_FAILED=0
SETUP_FAILED=0
SCENARIO_FAILED=0
SCRATCH=""

# --- reporting ------------------------------------------------------------------------------------------------

fail_check() { # WHAT WHY HOW
  local what="$1" why="$2" how="$3"
  echo "  FAIL: $what"
  echo "        why it matters: $why"
  echo "        to fix: $how"
  ASSERTIONS_FAILED=$((ASSERTIONS_FAILED + 1))
  SCENARIO_FAILED=1
}

setup_failed() { # WHAT
  local what="$1"
  echo "  SETUP FAILED: $what"
  SETUP_FAILED=$((SETUP_FAILED + 1))
  SCENARIO_FAILED=1
}

scenario() { # TITLE
  local title="$1"
  SCENARIO_FAILED=0
  BODY_RAN=0
  echo "scenario: $title"
}

# A scenario counts as observed only when its checks ran and every one passed.
check() { # READY CHECK_FUNCTION
  local ready="$1" check_function="$2"
  [[ $ready -eq 1 ]] || return 0
  BODY_RAN=1
  "$check_function"
}

end_scenario() {
  [[ $BODY_RAN -eq 1 && $SCENARIO_FAILED -eq 0 ]] && OBSERVED=$((OBSERVED + 1))
  return 0
}

finish() {
  [[ -n "$SCRATCH" ]] && rm -rf "$SCRATCH"
  echo "renovate-postgres summary: observed=$OBSERVED assertions_failed=$ASSERTIONS_FAILED setup_failed=$SETUP_FAILED"
  [[ $ASSERTIONS_FAILED -eq 0 && $SETUP_FAILED -eq 0 && $OBSERVED -eq $SCENARIOS ]]
  exit $?
}

# --- the maintainer's world: a scratch copy of the candidate and Renovate over it -----------------------------

need_tools() {
  local tool
  for tool in node npx jq tar sed awk sort comm; do
    command -v "$tool" >/dev/null 2>&1 || { setup_failed "$tool is not installed on the host"; return 1; }
  done
}

copy_candidate_into() { # DIR  (every file of the candidate tree, tracked or new, none ignored)
  local dir="$1"
  (
    cd "$ROOT" || exit 1
    git ls-files --cached --others --exclude-standard -z \
      | while IFS= read -r -d '' file; do [[ -e "$file" ]] && printf '%s\0' "$file"; done \
      | tar --null -T - -cf -
  ) | tar -C "$dir" -xf -
}

copy_candidate_for_lookup_into() { # DIR  (only what the lookup needs: the config, the pin files, the examples)
  local dir="$1" file
  mkdir -p "$dir"
  for file in renovate.json "${PIN_FILES[@]}"; do
    [[ -f "$SCRATCH/candidate/$file" ]] || continue
    mkdir -p "$dir/$(dirname "$file")"
    cp "$SCRATCH/candidate/$file" "$dir/$file"
  done
  if [[ -d "$SCRATCH/candidate/examples" ]]; then
    mkdir -p "$dir/examples"
    cp -R "$SCRATCH/candidate/examples/." "$dir/examples/"
  fi
}

chart_postgres_tag() { # the tag of postgresql.image, the source of the bundled major
  awk '/^  image: postgres:/ { sub(/^  image: postgres:/, ""); print; exit }' "$SCRATCH/candidate/chart/values.yaml"
}

rewind_every_pin_one_major() { # DIR MAJOR  (a pin on the bundled major moves to the major below, its variant kept)
  local dir="$1" major="$2" file
  for file in "${PIN_FILES[@]}"; do
    [[ -f "$dir/$file" ]] && sed -i -E "s/postgres:$major-([a-z]+)/postgres:$((major - 1))-\\1/g" "$dir/$file"
  done
}

run_renovate() { # DIR MODE LOGFILE
  local dir="$1" mode="$2" log="$3" var
  for var in $(env | awk -F= '/^RENOVATE_/ { print $1 }') GITHUB_COM_TOKEN; do unset "$var"; done
  (cd "$dir" && LOG_LEVEL=debug LOG_FORMAT=json npx --yes --package "$RENOVATE_VERSION" -- \
    renovate --platform=local --dry-run="$mode" >"$log" 2>"$log.err")
  # Renovate exits non-zero on a host Node it has not been released for, so the log, not the exit code, is the evidence.
}

# --- what Renovate reported -----------------------------------------------------------------------------------

# One line per Postgres pin Renovate extracted: file, tag. The chart's upgrade source is held to minor updates on
# purpose, and the chart values file is also read by the stock values manager, which a rule switches off, so both
# are left out; the rest of the repository is in scope.
EXTRACTED_PINS='select(.msg=="Extracted dependencies") | .packageFiles | to_entries[]
  | select(.key != "helm-values") | .value[] | .packageFile as $f | .deps[]
  | select(.depName == "postgres" and .datasource == "docker" and .depType != "postgres-upgrade-source")
  | [$f, .currentValue] | @tsv'

# One line per pin Renovate looked up: file, tag now, number of updates, newest tag, release timestamp, whether the
# update waits for its age check, branch name.
LOOKED_UP_PINS='select(.msg=="packageFiles with updates") | .config | to_entries[]
  | select(.key != "helm-values") | .value[] | .packageFile as $f | .deps[]
  | select(.depName == "postgres" and .datasource == "docker" and .depType != "postgres-upgrade-source")
  | [$f, .currentValue, (.updates | length), (.updates[0].newValue // "none"),
     (.updates[0].releaseTimestamp // "none"), (.updates[0].pendingChecks // false | tostring),
     (.updates[0].branchName // "none")] | @tsv'

# Updates Renovate offered for any other image the examples declare.
EXAMPLE_UPDATES_BEYOND_POSTGRES='select(.msg=="packageFiles with updates") | .config | to_entries[]
  | .value[] | select(.packageFile | startswith("examples/")) | .packageFile as $f | .deps[]
  | select(.depName != "postgres" and (.updates | length) > 0) | [$f, .depName] | @tsv'

# The other images the examples declare, which Renovate must read and then leave alone.
EXAMPLE_IMAGES_BEYOND_POSTGRES='select(.msg=="packageFiles with updates") | .config | to_entries[]
  | .value[] | select(.packageFile | startswith("examples/")) | .packageFile as $f | .deps[]
  | select(.depName != "postgres") | [$f, .depName] | @tsv'

pins_in() { local log="$1"; jq -r "$EXTRACTED_PINS" "$log"; }
lookups_in() { local log="$1"; jq -r "$LOOKED_UP_PINS" "$log"; }

lookup_could_not_be_done() { # LOGFILE -> prints the reason, returns 0 when the lookup is not a usable observation
  local log="$1" lines
  if ! grep -q '"msg":"packageFiles with updates"' "$log"; then
    echo "Renovate printed no lookup result"; return 0
  fi
  if ! jq -e 'select(.msg=="Lookup statistics") | .docker.count > 0' "$log" >/dev/null 2>&1; then
    echo "Renovate made no Docker Hub lookup"; return 0
  fi
  if grep -q -i -E '"msg":"[^"]*(external host error|lookup failure|rate limit|ENOTFOUND|ECONNREFUSED|ETIMEDOUT)' "$log"; then
    echo "Docker Hub was unreachable or rate limited"; return 0
  fi
  lines=$(lookups_in "$log" | awk -F'\t' '$3 > 0' | wc -l)
  if [[ "$lines" -eq 0 ]]; then
    echo "the lookup returned no update for any Postgres pin"; return 0
  fi
  return 1
}

# --- given / when ---------------------------------------------------------------------------------------------

given_a_scratch_copy_of_the_candidate() {
  SCRATCH="$(mktemp -d)" || { setup_failed "no scratch directory"; return 1; }
  mkdir -p "$SCRATCH/candidate"
  copy_candidate_into "$SCRATCH/candidate" || { setup_failed "the candidate could not be copied"; return 1; }
  [[ -f "$SCRATCH/candidate/renovate.json" ]] || { setup_failed "the candidate has no renovate.json"; return 1; }
  BUNDLED_TAG="$(chart_postgres_tag)"
  [[ "$BUNDLED_TAG" =~ ^([0-9]+)- ]] || { setup_failed "chart/values.yaml names no 'postgres:<major>-...' under postgresql.image"; return 1; }
  BUNDLED_MAJOR="${BASH_REMATCH[1]}"
}

given_every_pin_is_rewound_one_major() {
  copy_candidate_for_lookup_into "$SCRATCH/rewound" && rewind_every_pin_one_major "$SCRATCH/rewound" "$BUNDLED_MAJOR"
}

when_renovate_extracts_the_candidate() {
  run_renovate "$SCRATCH/candidate" extract "$SCRATCH/extract.log"
  grep -q '"msg":"Extracted dependencies"' "$SCRATCH/extract.log" || { setup_failed "Renovate printed no extraction result"; return 1; }
}

when_renovate_looks_up_the_rewound_pins() {
  local reason
  run_renovate "$SCRATCH/rewound" lookup "$SCRATCH/lookup.log"
  if reason="$(lookup_could_not_be_done "$SCRATCH/lookup.log")"; then
    setup_failed "$reason (see $SCRATCH/lookup.log.err)"
    return 1
  fi
}

# --- then -----------------------------------------------------------------------------------------------------

then_exactly_the_eight_pin_files_yield_a_postgres_image() {
  local expected actual
  expected="$(printf '%s\n' "${PIN_FILES[@]}" | sort)"
  actual="$(pins_in "$SCRATCH/extract.log" | cut -f1 | sort -u)"
  [[ "$actual" == "$expected" ]] && return 0
  fail_check "Renovate extracts a Postgres image from these files: [$(echo "$actual" | xargs)]; the eight pin files are [$(echo "$expected" | xargs)]; missing: [$(comm -13 <(echo "$actual") <(echo "$expected") | xargs)]; unexpected: [$(comm -23 <(echo "$actual") <(echo "$expected") | xargs)]" \
    "a pin Renovate does not read stays behind when the next Postgres major arrives, and the maintainer gets a split update" \
    "make renovate.json track every pin file (the examples compose and the perf README included), and nothing else"
}

then_every_pin_carries_the_chart_tag() {
  local odd
  odd="$(pins_in "$SCRATCH/extract.log" | awk -F'\t' -v tag="$BUNDLED_TAG" '$2 != tag { print $1 " is on " $2 }')"
  [[ -z "$odd" ]] && return 0
  fail_check "pins not on the chart tag $BUNDLED_TAG: $(echo "$odd" | paste -sd ';')" \
    "pins on different tags ripen at different times, so the next major opens as several pull requests" \
    "write $BUNDLED_TAG in every pin, the exact <major>-trixie string with no minor and no alpine"
}

then_only_postgres_is_tracked_in_the_examples() {
  local extra others
  others="$(jq -r "$EXAMPLE_IMAGES_BEYOND_POSTGRES" "$SCRATCH/lookup.log" | wc -l)"
  if [[ "$others" -eq 0 ]]; then
    fail_check "Renovate read no other example image, so it cannot show those images are switched off" \
      "an examples folder Renovate ignores also hides the Postgres pin there, and a rule that switches off the other images is only proven when they are read" \
      "let Renovate read the examples (drop **/examples/** from ignorePaths) and switch off every dependency there except postgres"
    return 0
  fi
  extra="$(jq -r "$EXAMPLE_UPDATES_BEYOND_POSTGRES" "$SCRATCH/lookup.log")"
  [[ -z "$extra" ]] && return 0
  fail_check "Renovate offers updates for other example images: $(echo "$extra" | tr '\t' ' ' | paste -sd ';')" \
    "tracking the examples must not open reviewed-by-nobody update pull requests for images other than Postgres" \
    "disable every dependency under examples/ except postgres in renovate.json"
}

then_every_rewound_pin_gets_one_update_to_the_chart_tag() {
  local seen files wrong
  seen="$(lookups_in "$SCRATCH/lookup.log")"
  files="$(echo "$seen" | cut -f1 | sort)"
  if [[ "$files" != "$(printf '%s\n' "${PIN_FILES[@]}" | sort)" ]]; then
    fail_check "the lookup covered these pin files: [$(echo "$files" | xargs)]" \
      "a pin missing from the lookup stays behind when the next major arrives" \
      "track all eight pin files in renovate.json"
  fi
  wrong="$(echo "$seen" | awk -F'\t' -v tag="$BUNDLED_TAG" '$3 != 1 || $4 != tag { print $1 " now " $2 ": " $3 " update(s), newest " $4 }')"
  [[ -z "$wrong" ]] && return 0
  fail_check "pins that do not get exactly one update to $BUNDLED_TAG: $(echo "$wrong" | paste -sd ';')" \
    "a pin that moves to another tag than the rest makes the next major arrive as a split update" \
    "put every pin on $BUNDLED_TAG so one lookup gives all of them the same new tag"
}

then_all_updates_open_as_one_branch() {
  local seen pendings branches opened
  seen="$(lookups_in "$SCRATCH/lookup.log")"
  pendings="$(echo "$seen" | cut -f6 | sort -u | wc -l)"
  branches="$(echo "$seen" | cut -f7 | sort -u | wc -l)"
  opened="$(jq -r 'select(.msg|test("^Returning [0-9]+ branch")) | .msg' "$SCRATCH/lookup.log" | grep -o '[0-9]*' | head -1)"
  if [[ "$pendings" -ne 1 ]]; then
    fail_check "the pins carry $pendings readiness states: $(echo "$seen" | cut -f1,6 | tr '\t' ' ' | paste -sd ';')" \
      "pins that become ready at different times open their pull requests at different times" \
      "move every pin to the same tag, so they ripen together"
  fi
  if [[ "$branches" -ne 1 || "${opened:-none}" != "1" ]]; then
    fail_check "the pins carry $branches branch names and Renovate opens ${opened:-no number of} branch(es)" \
      "the maintainer should merge one Postgres pull request, not several" \
      "keep the Postgres group rule matching every pin, with every pin on the same tag"
  fi
  return 0
}

# --- scenarios ------------------------------------------------------------------------------------------------

main() {
  need_tools || finish
  given_a_scratch_copy_of_the_candidate || finish

  if when_renovate_extracts_the_candidate; then EXTRACT_OK=1; else EXTRACT_OK=0; fi

  scenario "Renovate reads Postgres images from exactly the eight pin files"
  check $EXTRACT_OK then_exactly_the_eight_pin_files_yield_a_postgres_image
  end_scenario

  scenario "Every pin Renovate reads carries the tag the chart ships"
  check $EXTRACT_OK then_every_pin_carries_the_chart_tag
  end_scenario

  given_every_pin_is_rewound_one_major || { setup_failed "the rewound copy could not be built"; finish; }
  if when_renovate_looks_up_the_rewound_pins; then LOOKUP_OK=1; else LOOKUP_OK=0; fi

  scenario "Renovate offers updates for no other image in the examples"
  check $LOOKUP_OK then_only_postgres_is_tracked_in_the_examples
  end_scenario

  scenario "With the pins one major behind, every pin gets one update to the chart tag"
  check $LOOKUP_OK then_every_rewound_pin_gets_one_update_to_the_chart_tag
  end_scenario

  scenario "The updates open as one branch"
  check $LOOKUP_OK then_all_updates_open_as_one_branch
  end_scenario

  finish
}

main "$@"
