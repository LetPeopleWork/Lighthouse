#!/usr/bin/env bash
# Changes the published GraphQL schema in throwaway copies of the frontend, runs the frontend build on each, and prints the
# change and what the build said. The first copy is unchanged, for comparison.
# Usage: graphql-schema-break-show.sh <repository>
set -euo pipefail
repo="$1"
frontend="$repo/Lighthouse.Frontend"
work="$(mktemp -d "${TMPDIR:-/tmp}/graphql-schema-break-show.XXXXXX")"
trap 'rm -rf "$work"' EXIT
if [ ! -d "$frontend/node_modules" ]; then
  echo "The packages of the frontend are not installed: $frontend/node_modules is missing. Run 'pnpm install' in $frontend first." >&2
  exit 1
fi

# show <what> <sed command that changes the schema, or nothing>
show() {
  local copy="$work/copy/Lighthouse.Frontend"
  rm -rf "$work/copy"
  mkdir -p "$copy/node_modules"
  tar -C "$repo" --exclude=./Lighthouse.Frontend/node_modules --exclude=./Lighthouse.Frontend/src-tauri \
    --exclude=./Lighthouse.Frontend/src/generated -cf - ./Lighthouse.Frontend ./docs | tar -C "$work/copy" -xf -
  # The copy has a packages folder of its own with links in it, so the build writes there and not into the checkout.
  find "$frontend/node_modules" -mindepth 1 -maxdepth 1 \( -name .bin -o ! -name '.*' \) -exec ln -s -t "$copy/node_modules" {} +
  [ -z "$2" ] || sed -i "$2" "$copy/schema.graphql"
  echo "== $1"
  if cmp -s "$frontend/schema.graphql" "$copy/schema.graphql"; then
    echo "(the schema is unchanged)"
  else
    diff -U0 "$frontend/schema.graphql" "$copy/schema.graphql" | grep '^[-+][^-+]' || true
  fi
  local code=0 lines=25
  # Without this setting pnpm would first install the packages again, because the copy's folder is new to it.
  (cd "$copy" && pnpm_config_verify_deps_before_run=false pnpm build) > "$work/build.log" 2>&1 || code=$?
  # A build that worked ends with a long list of files.
  [ "$code" -ne 0 ] || lines=1
  echo "-- pnpm build ended with exit code $code; the last lines it printed:"
  sed 's/\x1b\[[0-9;]*m//g' "$work/build.log" | grep -v '^[[:space:]]*$' | tail "-$lines"
  echo
}

show "Unchanged" ""
show "The field 'name' of a report is removed" '/^type ReportSummary {/,/^}/{/^  name:/d}'
show "The field 'createdOn' of a report is renamed to 'createdDay'" '/^type ReportSummary {/,/^}/s/^  createdOn:/  createdDay:/'
show "The field 'communityCap' of the list is removed" '/^type UnitReports {/,/^}/{/^  communityCap:/d}'
show "The field 'reports' of a unit is renamed to 'reportList'" '/^type Unit {/,/^}/s/^  reports:/  reportList:/'
