#!/usr/bin/env bash
# Kind harness for chart/tests/acceptance/backup-restore-across-postgres-major.feature. One function per
# scenario, named after it. It drives the application's own backup and restore over HTTP, through a
# port-forward to the API service, with sign-in off (the chart's default), exactly as Settings > Database
# Management does.
#
# Usage: backup-restore.sh CLUSTER [SCENARIO...]
#   CLUSTER   name of an existing kind cluster (kind create cluster --name CLUSTER)
#   SCENARIO  optional subset of the scenario functions, run in the order given
#
# The run ends with one summary line, "upgrade-path summary: group=backup-restore observed=N
# assertions_failed=A setup_failed=S", in the format of run.sh. A failed check of what backup or restore
# does counts in assertions_failed; a cluster, image, install or port-forward step that could not be done
# counts in setup_failed. Run it from the repository root.
#
# The steps it shares with the upgrade harness (installs, waits, psql, marker tables, summary) come from
# run.sh, which defines them without running anything when it is sourced.
set -euo pipefail

# shellcheck source=chart/tests/upgrade-path/run.sh
source "$(dirname "${BASH_SOURCE[0]}")/run.sh"

readonly BACKUP_PASSWORD="harness-backup-password"
readonly BACKUP_MARKER="LighthouseBackup"
readonly DATABASE_MANAGEMENT="api/latest/database-management"
readonly OPERATION_SECONDS=300
readonly AFTER_BACKUP_TABLE="written_after_backup"

PORT_FORWARD_PID=""
PORT_FORWARD_LOG=""
API_URL=""

# --- the API through a port-forward --------------------------------------------------------------------

open_api() {
  local ns="$1" port deadline=$((SECONDS + 60))
  PORT_FORWARD_LOG="$(mktemp)"
  kubectl -n "$ns" port-forward "svc/$API" :80 >"$PORT_FORWARD_LOG" 2>&1 &
  PORT_FORWARD_PID=$!
  until port="$(sed -n 's/^Forwarding from 127.0.0.1:\([0-9]*\) ->.*/\1/p' "$PORT_FORWARD_LOG" | head -1)" && [[ -n "$port" ]]; do
    [[ $SECONDS -lt $deadline ]] || setup_failed "the port-forward to the API in $ns did not start: $(cat "$PORT_FORWARD_LOG")"
    sleep 1
  done
  API_URL="http://127.0.0.1:$port"
  until curl -fsS "$API_URL/health/ready" >/dev/null 2>&1; do
    [[ $SECONDS -lt $deadline ]] || setup_failed "the API in $ns does not answer through the port-forward"
    sleep 2
  done
  return 0
}

close_api() {
  if [[ -n "$PORT_FORWARD_PID" ]]; then
    kill "$PORT_FORWARD_PID" >/dev/null 2>&1 || true
    wait "$PORT_FORWARD_PID" 2>/dev/null || true
    PORT_FORWARD_PID=""
  fi
  rm -f "$PORT_FORWARD_LOG"
  return 0
}

# The shared summary reads the run's exit status first, so the port-forward is closed without hiding it.
finish_run() {
  local status=$?
  close_api
  set +e
  (exit "$status")
  print_summary
}

# --- one backup or restore, as the operator does it ------------------------------------------------------

# Prints the operation id the API answered with, and fails when the request was not accepted.
the_operation_started_by() {
  local what="$1" response code body
  shift
  response="$(curl -sS -w '\n%{http_code}' "$@")" || setup_failed "$what: the API could not be reached through the port-forward"
  code="${response##*$'\n'}"
  body="${response%$'\n'*}"
  [[ "$code" == "202" ]] || fail "$what was not accepted (HTTP $code): $body"
  jq -er '.operationId' <<<"$body" || fail "$what: the answer names no operation: $body"
  return $?
}

wait_operation_completed() {
  local what="$1" operation="$2" deadline=$((SECONDS + OPERATION_SECONDS)) status state
  while true; do
    status="$(curl -sS "$API_URL/$DATABASE_MANAGEMENT/operations/$operation" || true)"
    state="$(jq -r '.state // empty' <<<"$status" 2>/dev/null || true)"
    case "$state" in
      Completed) return 0 ;;
      Failed) fail "$what failed: $(jq -r '.failureReason // "no reason given"' <<<"$status")" ;;
      *) ;;
    esac
    if [[ $SECONDS -ge $deadline ]]; then
      [[ -n "$state" ]] || setup_failed "$what: the API gave no operation state within ${OPERATION_SECONDS}s"
      fail "$what did not finish within ${OPERATION_SECONDS}s (last state: $state)"
    fi
    sleep 2
  done
}

# Backs up the database behind the open API into file $2.
take_backup() {
  local file="$1" operation
  operation="$(the_operation_started_by "the backup" -X POST -H 'Content-Type: application/json' \
    -d "{\"password\":\"$BACKUP_PASSWORD\"}" "$API_URL/$DATABASE_MANAGEMENT/backup")"
  wait_operation_completed "the backup" "$operation"
  local code
  code="$(curl -sS -o "$file" -w '%{http_code}' "$API_URL/$DATABASE_MANAGEMENT/backup/$operation")" \
    || setup_failed "the backup file could not be downloaded: the API could not be reached"
  [[ "$code" == "200" ]] || fail "the backup file download answered HTTP $code"
  [[ -s "$file" ]] || fail "the downloaded backup file is empty"
  return $?
}

# A backup that can be verified starts with the marker. Lighthouse asks before it restores any other one.
can_be_verified() {
  local file="$1"
  cmp -s -n "${#BACKUP_MARKER}" "$file" <(printf '%s' "$BACKUP_MARKER")
  return $?
}

restore_backup() {
  local file="$1" operation
  local form=(-F "file=@$file;type=application/zip" -F "password=$BACKUP_PASSWORD")
  can_be_verified "$file" || form+=(-F "restoreUnverifiableBackup=true")
  operation="$(the_operation_started_by "the restore" -X POST "${form[@]}" "$API_URL/$DATABASE_MANAGEMENT/restore")"
  wait_operation_completed "the restore" "$operation"
  return $?
}

# --- what the operator sees afterwards -------------------------------------------------------------------

# Runs SQL in the database pod. A pod that cannot be reached is a harness problem, never a finding about
# backup or restore.
query_db() {
  local ns="$1" sql="$2" out
  out="$(psql_in "$ns" "$sql")" || setup_failed "the database pod in $ns could not be queried"
  echo "$out"
  return 0
}

# What the operator's data looks like: the marker, a fingerprint of the content of every bulk row, and the
# row count of every table, as text so two readings compare.
database_state() {
  local ns="$1" counts marker fingerprint
  counts="$(query_db "$ns" "SELECT table_name || '|' || (xpath('/row/c/text()',
                   query_to_xml(format('SELECT count(*) AS c FROM %I.%I', table_schema, table_name), false, true, '')))[1]::text
                 FROM information_schema.tables WHERE table_schema = 'public' AND table_type = 'BASE TABLE'
                 ORDER BY table_name")"
  marker="$(query_db "$ns" "SELECT marker FROM upgrade_path_marker ORDER BY marker")"
  fingerprint="$(query_db "$ns" "SELECT md5(string_agg(id::text || payload, ',' ORDER BY id)) FROM upgrade_path_bulk")"
  printf 'marker=%s\nfingerprint=%s\n%s\n' "$marker" "$fingerprint" "$counts"
  return 0
}

# Changes made after the backup that leave every row count as it was, so only the content differs.
write_after_the_backup() {
  local ns="$1"
  query_db "$ns" "UPDATE upgrade_path_bulk SET payload = 'changed after the backup' WHERE id <= 100;
                 UPDATE upgrade_path_marker SET marker = marker || '-changed'" >/dev/null
  write_marker_table "$ns" "$AFTER_BACKUP_TABLE"
  return 0
}

assert_table_absent() {
  local ns="$1" table="$2" absent
  absent="$(query_db "$ns" "SELECT to_regclass('public.$table') IS NULL")"
  [[ "$absent" == "t" ]] || fail "the restore left $table in $ns, a table written after the backup"
  return 0
}

# The database is what the backup held: marker, content and row counts are as at backup time, and the
# table written after the backup is gone.
assert_database_is_the_backed_up_one() {
  local ns="$1" state_at_backup="$2" state
  state="$(database_state "$ns")"
  [[ "$state" == "$state_at_backup" ]] \
    || fail "the restored database in $ns differs from the backup: $(diff <(echo "$state_at_backup") <(echo "$state") || true)"
  assert_table_absent "$ns" "$AFTER_BACKUP_TABLE"
  return 0
}

wait_database_and_api_ready() {
  local ns="$1"
  wait_postgres_ready "$ns"
  wait_api_ready "$ns"
  return $?
}

# --- scenarios ---------------------------------------------------------------------------------------------

backup_from_the_18_chart_restores_into_the_19_chart_and_replaces_later_writes() {
  local ns="backup-18-into-19" file state_at_backup
  file="$(mktemp)"
  install_before_chart "$ns"
  wait_database_and_api_ready "$ns"
  assert_server_major "$ns" 18
  seed_marker_row "$ns"
  state_at_backup="$(database_state "$ns")"
  open_api "$ns"
  take_backup "$file"
  close_api
  write_after_the_backup "$ns"
  upgrade_to_new_chart "$ns"
  wait_database_and_api_ready "$ns"
  assert_server_major "$ns" 19
  open_api "$ns"
  restore_backup "$file"
  close_api
  assert_database_is_the_backed_up_one "$ns" "$state_at_backup"
  rm -f "$file"
  return $?
}

fresh_backup_and_restore_on_the_19_chart_return_to_the_backup_state() {
  local ns="backup-on-19" file state_at_backup
  file="$(mktemp)"
  install_new_chart "$ns"
  wait_database_and_api_ready "$ns"
  assert_server_major "$ns" 19
  seed_marker_row "$ns"
  state_at_backup="$(database_state "$ns")"
  open_api "$ns"
  take_backup "$file"
  write_after_the_backup "$ns"
  restore_backup "$file"
  close_api
  assert_database_is_the_backed_up_one "$ns" "$state_at_backup"
  rm -f "$file"
  return $?
}

readonly BACKUP_RESTORE=(
  backup_from_the_18_chart_restores_into_the_19_chart_and_replaces_later_writes
  fresh_backup_and_restore_on_the_19_chart_return_to_the_backup_state
)

main() {
  local cluster="${1:-}"
  begin_run "backup-restore"
  trap finish_run EXIT
  [[ -n "$cluster" ]] || setup_failed "usage: backup-restore.sh CLUSTER [SCENARIO...]"
  shift

  kind get clusters | grep -qx "$cluster" || setup_failed "no kind cluster named $cluster"
  [[ -f "$BEFORE_CHART" ]] || setup_failed "$BEFORE_CHART is missing; run from the repository root"
  [[ -d "$NEW_CHART" ]] || setup_failed "$NEW_CHART is missing; run from the repository root"
  kubectl config use-context "kind-$cluster" >/dev/null || setup_failed "could not switch kubectl to kind-$cluster"

  local scenarios=("${BACKUP_RESTORE[@]}")
  if [[ $# -gt 0 ]]; then
    scenarios=("$@")
  fi

  # The postgres 18 and 19 images and the app image are what the two charts run; the group is the
  # harness's own choice of which images to load.
  preload_images "$cluster" chain

  local scenario started
  for scenario in "${scenarios[@]}"; do
    declare -F "$scenario" >/dev/null || setup_failed "unknown scenario $scenario"
  done
  for scenario in "${scenarios[@]}"; do
    started=$SECONDS
    echo "▶ $scenario"
    "$scenario"
    OBSERVED=$((OBSERVED + 1))
    echo "✓ $scenario ($((SECONDS - started)) s)"
  done
  kubectl delete namespace backup-18-into-19 backup-on-19 --ignore-not-found --wait=false >/dev/null
  return 0
}

if [[ "${BASH_SOURCE[0]}" == "$0" ]]; then
  main "$@"
fi
