#!/bin/bash
# Runs on the Mac after every job: removes the signing certificate and the build, and puts the owner's list of keychains
# back. It deletes only keychains that were not there before the job.
set -u

runner_dir="${LIGHTHOUSE_RUNNER_DIR:?}"
before="$runner_dir/keychains"

# One path per line, without the quotes and the indentation.
paths() {
  sed -e 's/^ *"//' -e 's/" *$//'
}

if [ -s "$before" ]; then
  owned="$(paths < "$before")"
  security list-keychains -d user | paths | while IFS= read -r keychain; do
    if ! grep -qxF -- "$keychain" <<< "$owned"; then security delete-keychain "$keychain"; fi
  done

  keychains=()
  while IFS= read -r keychain; do keychains+=("$keychain"); done <<< "$owned"
  security list-keychains -d user -s "${keychains[@]}"
fi
rm -f "$before"

# The import step's keychain can exist without being on the list.
if [ -e "$HOME/Library/Keychains/signing_temp.keychain-db" ]; then security delete-keychain signing_temp.keychain; fi

case "${GITHUB_WORKSPACE:-}" in
  "$runner_dir"/_work/*) find "$GITHUB_WORKSPACE" -mindepth 1 -maxdepth 1 -exec rm -rf {} + ;;
esac

pkill -U "$(id -u)" -f 'caffeinate -is -t 7201'
exit 0
