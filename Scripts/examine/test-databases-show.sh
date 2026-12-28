#!/usr/bin/env bash
# Shows which databases and which Postgres servers the backend tests get. Everything runs in a throwaway worktree of the
# committed revision, with a class of its own that writes down what happens; the checkout stays as it is.
# Usage: test-databases-show.sh <repository>
set -euo pipefail
repo="$1"
here="$repo/Scripts/examine"
source "$here/throwaway-tests.sh"

any_of() {
  local all="" one
  for one in "$@"; do all="$all|FullyQualifiedName~.$one."; done
  echo "${all#|}"
}

fast="$(any_of LevelFreshnessServiceTest AppSettingServiceTest)"
on_sqlite="$(any_of TeamDeletionIntegrationTest DeliveryMetricSnapshotCascadeDeleteIntegrationTest \
  PortfolioConcurrencyTokenIntegrationTest TeamConcurrencyTokenIntegrationTest PortfolioTimeInStateReadApiIntegrationTest \
  ReportsTableConstraintsTest)"
on_postgres="$(any_of TerminologyStoreParityOnBothProvidersTests AppSettingStoreParityOnBothProvidersTests \
  BlackoutStoresParityOnBothProvidersTests LicenseStoreParityOnBothProvidersTests RefreshLogStoreParityOnBothProvidersTests \
  BlockedRuleSetColumnTests)"
migrate_themselves="$(any_of ConcurrentStartupMigrationTests MigrationsAppliedHealthCheckTest \
  UpgradeFromAnOlderReleaseTest UpgradeFromAnOlderReleaseOnPostgresTests)"
probe="FullyQualifiedName~ExaminerLooksAtDatabases"

# watch_docker <label>, then run the tests, then containers_of <label>
watch_docker() {
  docker events --filter type=container --filter event=create --format '{{json .Actor.Attributes}}' > "$work/$1.docker" &
  watcher=$!
  sleep 1
}

# containers_of <label> <what ran>: the containers created meanwhile, those of this run apart from those of others
containers_of() {
  local label=$1 run left=1 waited=0
  sleep 1
  if ! kill "$watcher" 2>/dev/null; then
    echo "Watching Docker stopped early, so the containers were not counted. Run the command again." >&2
    return 1
  fi
  watcher=""
  run="$(awk -F'\t' '$1 == "run" { print $5; exit }' "$work/$label.events")"
  if [ -z "$run" ]; then
    echo "The run did not say its id, so its containers cannot be told from others. The recorder class did not start." >&2
    return 1
  fi
  jq -r --arg run "$run" 'select(.["org.testcontainers.session-id"] == $run or (.name | contains($run))) | .image' \
    "$work/$label.docker" | sort | uniq -c > "$work/$label.created"
  echo "$2: $(result_of "$label")"
  echo "  containers this run created: $(awk '{ n += $1 } END { print n + 0 }' "$work/$label.created"), of which Postgres servers: $(awk '/postgres/ { n += $1 } END { print n + 0 }' "$work/$label.created")"
  sed 's/^ *\([0-9]*\) /    \1 x /' "$work/$label.created"
  echo "  containers that others on this machine created meanwhile: $(($(wc -l < "$work/$label.docker") - $(awk '{ n += $1 } END { print n + 0 }' "$work/$label.created")))"
  # The clean-up container goes by itself some seconds after the run.
  while [ "$waited" -lt 45 ]; do
    left="$(docker ps -a --format '{{.Names}} {{.Label "org.testcontainers.session-id"}}' | grep -c "$run" || true)"
    [ "$left" != 0 ] || break
    sleep 3
    waited=$((waited + 3))
  done
  echo "  containers of this run that are still there $waited seconds after it: $left"
}

needs_docker
make_the_tree test-databases-recorder.cs test-databases-show.cs
build "the tests"

heading "How many Postgres servers a test run starts"
echo "counted from the containers Docker reports as created; each run marks its own"
watch_docker fast
run_tests fast "$fast"
containers_of fast "tests that ask for no Postgres"
watch_docker postgres
run_tests postgres "$on_postgres"
containers_of postgres "six classes of tests that ask for Postgres, at the same time"
watch_docker own
run_tests own "$probe.StartsAServerOfItsOwn"
containers_of own "for comparison, a test written for this examination that also starts a server of its own"

heading "Which database each test gets"
echo "written down whenever Entity Framework opens a connection; classes run at the same time"
run_tests sqlite "$on_sqlite"
echo "tests with a web host or a file of their own: $(result_of sqlite)"
python3 "$here/test-databases-events.py" names "$work/sqlite.events"
echo "tests on both databases: $(result_of postgres)"
python3 "$here/test-databases-events.py" names "$work/postgres.events"
run_tests shared "FullyQualifiedName~ExaminerSharesOneDatabaseOnPurpose"
echo "for comparison, two tests written for this examination that use one database on purpose:"
python3 "$here/test-databases-events.py" names "$work/shared.events"
run_tests writes "$probe.WhatOneWritesAnotherDoesNotSee"
cat "$work/writes.says"

heading "A copy next to a database on which the migrations ran just now"
run_tests copies "$probe.ACopyNextToAFreshDatabase"
cat "$work/copies.says"

heading "Tests that run the migrations themselves"
echo "taken from the migration history that each test wrote; the other classes of the same run got a copy"
for kind in Sqlite Postgres; do
  echo "migrations of the $kind project: $(find "$backend/Lighthouse.Migrations.$kind/Migrations" -name '2*.cs' ! -name '*.Designer.cs' | wc -l)"
done
run_tests migrate "$migrate_themselves|$(any_of BlockedRuleSetColumnTests)"
result_of migrate
python3 "$here/test-databases-events.py" migrations "$work/migrate.events"

heading "After the data that a migration inserts has changed"
number_in_a_copy() {
  run_tests "$1" "$probe.TheFirstUnitNumber"
  sed 's/^/  /' "$work/$1.says"
}
echo "before the change:"
number_in_a_copy before
for file in "$backend"/Lighthouse.Migrations.*/Migrations/*_MoveUnitsIntoOneTable.cs; do
  sed -i '0,/SELECT 0 AS ""Number""/s//SELECT 41 AS ""Number""/' "$file"
done
echo "the change, in the throwaway worktree only; no table, column or model is touched:"
git -C "$tree" diff --unified=0 | grep -E '^[-+]' | sed 's/^/  /'
if [ "$(git -C "$tree" diff --numstat | awk '$1 == 1 && $2 == 1' | wc -l)" != 2 ]; then
  echo "The inserted number was not found in one migration of each database, so the change could not be made. Look for" >&2
  echo "the insert into UnitCounter in *_MoveUnitsIntoOneTable.cs and correct test-databases-show.sh." >&2
  exit 1
fi
old_template="$(ls "$backend"/Lighthouse.Backend.Tests/bin/Debug/*/template_*.db)"
build "the changed migrations"
echo "after a rebuild, with nothing cleaned up:"
number_in_a_copy after
new_template="$(ls -t "$backend"/Lighthouse.Backend.Tests/bin/Debug/*/template_*.db | head -1)"
cp "$old_template" "$new_template"
echo "for comparison, the stored database of the earlier build put in the place of the new one by hand:"
number_in_a_copy stale
