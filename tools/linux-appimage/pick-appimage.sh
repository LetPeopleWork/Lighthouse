#!/usr/bin/env bash
# Copies the AppImage that Tauri built, and its updater signature, to OUT and OUT.sig.
# Usage: pick-appimage.sh BUNDLE_DIR OUT
# Tauri keeps its own packaging tools, which are AppImages too, in a folder below BUNDLE_DIR. So only the
# folder itself counts, and only a file named after the product. Exit 1: not exactly one, or no signature.
set -uo pipefail

bundle_dir="${1:-}"
out="${2:-}"

refuse() {
  echo "::error::$1"
  find "$bundle_dir" -maxdepth 2 2>/dev/null || true
  exit 1
}

if [ -z "$out" ] || [ ! -d "$bundle_dir" ]; then
  refuse "usage is pick-appimage.sh BUNDLE_DIR OUT, and '$bundle_dir' has to be a folder"
fi

mapfile -t found < <(find "$bundle_dir" -maxdepth 1 -type f -name 'Lighthouse_*.AppImage')
if [ "${#found[@]}" -ne 1 ]; then
  refuse "expected one Lighthouse AppImage in $bundle_dir, found ${#found[@]}"
fi
if [ ! -f "${found[0]}.sig" ]; then
  refuse "${found[0]} has no updater signature, so the app could not update to it"
fi

cp "${found[0]}" "$out"
cp "${found[0]}.sig" "$out.sig"
echo "Picked ${found[0]}"
