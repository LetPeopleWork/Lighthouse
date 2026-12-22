#!/usr/bin/env bash
# Points git at the repo's committed hooks (.githooks). Run once per clone.
set -euo pipefail

repo_root="$(git rev-parse --show-toplevel)"
git -C "$repo_root" config core.hooksPath .githooks
chmod +x "$repo_root/.githooks/pre-push"

echo "core.hooksPath -> .githooks (pre-push SonarQube scan active)."
if ! command -v sonar >/dev/null 2>&1 && [ ! -x "$HOME/.local/share/sonarqube-cli/bin/sonar" ]; then
  echo "Note: SonarQube CLI not detected. Install it so the hook can run: https://cli.sonarqube.com" >&2
fi

# The pre-push hook compares the API document with the oasdiff version CI uses, so both give the same answer.
workflow="$repo_root/.github/workflows/ci_checks.yml"
version="$(sed -n "s/^ *OASDIFF_VERSION: '\(.*\)'$/\1/p" "$workflow" | head -1)"
checksum="$(sed -n "s/^ *OASDIFF_SHA256: \([0-9a-f]*\)$/\1/p" "$workflow" | head -1)"
installed="$HOME/.local/share/oasdiff/$version/oasdiff"
if [ -x "$installed" ]; then
  echo "oasdiff $version is installed."
elif [ "$(uname -s)-$(uname -m)" != "Linux-x86_64" ]; then
  echo "Note: install oasdiff $version yourself and put it on the PATH: https://github.com/oasdiff/oasdiff#install" >&2
else
  download="$(mktemp -d)"
  trap 'rm -rf "$download"' EXIT
  archive="oasdiff_${version}_linux_amd64.tar.gz"
  curl --fail --silent --show-error --location --retry 3 --output "$download/$archive" \
    "https://github.com/oasdiff/oasdiff/releases/download/v${version}/${archive}"
  echo "${checksum}  $download/$archive" | sha256sum --check --quiet -
  mkdir -p "$(dirname "$installed")"
  tar -xzf "$download/$archive" -C "$(dirname "$installed")" oasdiff
  echo "oasdiff $version installed to $installed."
fi
