#!/bin/bash
# Turns a Mac into the macOS runner of the Lighthouse pipeline. Run by the owner of the Mac in their own account:
#   /bin/bash -c "$(curl -fsSL <this file>)"
# It asks for a code that GitHub shows to administrators of the repository. Running it again replaces the installation.
# Without a terminal to ask in (Claude Code, for example), put the code at the end:  ... setup CODE
# Must work with the bash 3.2 that macOS ships.
set -uo pipefail

repository=LetPeopleWork/Lighthouse
source_url="https://raw.githubusercontent.com/$repository/main/tools/macos-runner"
runner_dir="$HOME/lighthouse-runner"
free_gb_needed=25
code_page="https://github.com/$repository/settings/actions/runners/new?arch=arm64&os=osx"
code="${1:-}"

stop() {
  local reason="$1"
  printf '\nSTOPPED: %s\nPlease send a screenshot of this window.\n' "$reason" >&2
  exit 1
}

download() {
  local url="$1" target="$2"
  curl --proto '=https' -fsSL -o "$target" "$url" || stop "a download from GitHub failed. Check the internet connection."
}

check_mac() {
  if [ -z "$code" ] && [ ! -t 0 ]; then stop "there is no terminal to ask for the code in. Put it at the end: setup CODE"; fi
  if [ "$(uname -s)-$(uname -m)" != "Darwin-arm64" ]; then stop "this needs a Mac with Apple Silicon."; fi
  if [ "$(id -u)" = 0 ]; then stop "please run this without sudo."; fi
  local tool free_gb
  for tool in notarytool stapler codesign lipo install_name_tool; do
    xcrun --find "$tool" >/dev/null 2>&1 || stop "Apple's '$tool' is missing."
  done
  command -v jq >/dev/null || stop "the tool 'jq' is missing."
  free_gb="$(df -g "$HOME" | awk 'NR == 2 { print $4 }')"
  if [ "$free_gb" -lt "$free_gb_needed" ]; then stop "only $free_gb GB are free, a build needs $free_gb_needed GB."; fi
}

remove_earlier_installation() {
  if [ ! -d "$runner_dir" ]; then return; fi
  if [ ! -f "$runner_dir/.lighthouse-runner" ]; then stop "$runner_dir exists already, and this setup did not create it."; fi
  if pgrep -U "$(id -u)" -f "$runner_dir/.*Runner.Worker" >/dev/null; then
    stop "the Mac is building Lighthouse right now. Try again in an hour."
  fi
  if [ -f "$runner_dir/.service" ]; then (cd "$runner_dir" && ./svc.sh uninstall) >/dev/null 2>&1; fi
  rm -rf "$runner_dir"
}

install_runner() {
  local release asset url digest
  release="$(curl --proto '=https' -fsSL https://api.github.com/repos/actions/runner/releases/latest)" \
    || stop "GitHub did not answer. Check the internet connection."
  asset='.assets[] | select(.name | test("^actions-runner-osx-arm64-[0-9.]+tar.gz$"))'
  url="$(jq -r "$asset | .browser_download_url" <<< "$release")"
  digest="$(jq -r "$asset | .digest" <<< "$release")"

  mkdir -p "$runner_dir"
  touch "$runner_dir/.lighthouse-runner"
  download "$url" "$runner_dir/runner.tar.gz"
  echo "${digest#sha256:}  $runner_dir/runner.tar.gz" | shasum -a 256 -c - >/dev/null || stop "the download is damaged."
  tar -xzf "$runner_dir/runner.tar.gz" -C "$runner_dir" || stop "the download could not be unpacked."
  rm "$runner_dir/runner.tar.gz"
  download "$source_url/job-started.sh" "$runner_dir/job-started.sh"
  download "$source_url/job-ended.sh" "$runner_dir/job-ended.sh"
}

# Takes the code alone or the whole line GitHub shows it in.
read_code() {
  local line
  printf '\nPaste the line here and press Enter: '
  IFS= read -r line || stop "no code was entered."
  case "$line" in *--token*) line="${line##*--token}" ;; esac
  code="$(tr -d '[:space:]' <<< "$line")"
}

register() {
  "$runner_dir/config.sh" --unattended --replace --url "https://github.com/$repository" --token "$code" \
    --name macos-runner --labels lighthouse-macos </dev/null
}

ask_and_register() {
  cat <<TEXT

Your browser now opens a GitHub page. Log in if it asks you to.
Ignore the download steps. Under "Configure", copy the line that starts with ./config.sh and contains --token.
If the page says 404, your GitHub account is not an administrator of the repository.
$code_page
TEXT
  open "$code_page"
  while true; do
    read_code
    if [ -z "$code" ]; then continue; fi
    if register; then return; fi
    echo "GitHub did not accept that. Reload the page in the browser, copy the line again and try once more."
  done
}

connect() {
  if [ -n "$code" ]; then
    register || stop "GitHub did not accept the code. It works for one hour, so a new one is needed."
  else
    ask_and_register
  fi

  # The toolchains go next to the runner, not between the owner's own.
  cat >> "$runner_dir/.env" <<ENVIRONMENT
ACTIONS_RUNNER_HOOK_JOB_STARTED=$runner_dir/job-started.sh
ACTIONS_RUNNER_HOOK_JOB_COMPLETED=$runner_dir/job-ended.sh
LIGHTHOUSE_RUNNER_DIR=$runner_dir
DOTNET_INSTALL_DIR=$runner_dir/tools/dotnet
NUGET_PACKAGES=$runner_dir/tools/nuget
CARGO_HOME=$runner_dir/tools/cargo
RUSTUP_HOME=$runner_dir/tools/rustup
ENVIRONMENT
}

# GitHub's own service script. From now on macOS starts the runner whenever the owner logs in.
start_service() {
  local label
  (cd "$runner_dir" && ./svc.sh install && ./svc.sh start) >/dev/null || stop "the automatic start could not be set up."
  label="$(basename "$(cat "$runner_dir/.service")" .plist)"
  sleep 3
  launchctl list "$label" >/dev/null 2>&1 || stop "the runner did not start."
}

echo "=== Lighthouse Runner ==="
check_mac
remove_earlier_installation
echo "Downloading, this takes a minute ..."
install_runner
connect
start_service
printf '\nDONE. Your Mac is connected. You can close this window.\n'
