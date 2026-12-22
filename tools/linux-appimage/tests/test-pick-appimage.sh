#!/usr/bin/env bash
# The Linux package holds the app that was built, never one of the packaging tools beside it.
set -uo pipefail

pick="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd -P)/pick-appimage.sh"
work_dir="$(mktemp -d)"
trap 'rm -rf "$work_dir"' EXIT
failed=0

# expect NAME WANTED_EXIT WANTED_CONTENT: runs the script on $work_dir/bundle
expect() {
  rm -f "$work_dir/out" "$work_dir/out.sig"
  bash "$pick" "$work_dir/bundle" "$work_dir/out" >"$work_dir/log" 2>&1
  local status=$?
  local content=""
  [ -f "$work_dir/out" ] && content="$(cat "$work_dir/out")+$(cat "$work_dir/out.sig")"
  if [ "$status" -eq "$2" ] && [ "$content" = "$3" ]; then
    echo "PASS: $1"
  else
    failed=$((failed + 1))
    echo "FAIL: $1 (exit $status, picked '$content')"
    cat "$work_dir/log"
  fi
}

mkdir -p "$work_dir/bundle/tools"
echo tool >"$work_dir/bundle/tools/linuxdeploy-plugin-appimage.AppImage"
expect "only packaging tools are there: refused" 1 ""

echo app >"$work_dir/bundle/Lighthouse_26.12.2212_amd64.AppImage"
expect "the app has no signature: refused" 1 ""

echo signature >"$work_dir/bundle/Lighthouse_26.12.2212_amd64.AppImage.sig"
expect "the app is picked, not a tool" 0 "app+signature"

echo tool >"$work_dir/bundle/linuxdeploy.AppImage"
expect "a tool in the same folder is not picked" 0 "app+signature"

echo older >"$work_dir/bundle/Lighthouse_26.11.287_amd64.AppImage"
expect "two versions of the app: refused" 1 ""

exit "$((failed > 0))"
