# Building macOS on our own Mac

GitHub's macOS runners sometimes never pick up a job. Then a team member's Mac (Apple Silicon) builds the macOS app. It
runs GitHub's own runner as a macOS service, not in Docker: a container on a Mac runs Linux, and Apple's signing tools
exist only on macOS.

## The switch

The repository variable `MACOS_RUNNER` decides for both macOS jobs. No code change is needed.

| Value | Effect |
|---|---|
| not set | GitHub's `macos-latest` (the default) |
| `self-hosted` | our own Mac |
| `skip` | release without macOS |

```bash
gh variable set MACOS_RUNNER -R LetPeopleWork/Lighthouse --body self-hosted
gh variable delete MACOS_RUNNER -R LetPeopleWork/Lighthouse     # back to GitHub's runners
```

A job reads the variable when it starts. A macOS job that is already queued needs a new run on `main`.

## Connecting the Mac

The setup needs a registration code, which GitHub shows only to administrators of the repository (Settings > Actions >
Runners > New self-hosted runner). The owner of the Mac pastes this into Terminal and follows what it says:

```bash
/bin/bash -c "$(curl -fsSL https://raw.githubusercontent.com/LetPeopleWork/Lighthouse/main/tools/macos-runner/setup.sh)"
```

An administrator can also send them the code, and it can go straight into the command as `setup CODE` at the end. That is
the way to run it from Claude Code, which has no terminal to answer in.

Then they allow the runner to pack the app: System Settings > Privacy & Security > App Management, turn on `node`. If it
is not in the list, add `~/lighthouse-runner/externals/node24/bin/node` with + and Cmd+Shift+G. Afterwards restart the
runner: `cd ~/lighthouse-runner && ./svc.sh stop && ./svc.sh start`. Without this, the build fails with `hdiutil: create
failed - Operation not permitted`. A new version of the runner can make macOS ask for it again.

After that the runner starts whenever the owner logs in, and reconnects after sleep. `gh api
repos/LetPeopleWork/Lighthouse/actions/runners` shows whether it is online. A job for a sleeping Mac waits up to 24 hours.

GitHub forgets a runner that has not connected for more than 14 days. Then the owner runs the line again, which
replaces the installation. The same goes for a change to the scripts in this folder: the Mac keeps the copies it was set
up with.

## What protects the owner's account

The jobs run in the owner's normal account, so they could read the owner's files. These rules keep them apart:

- `job-started.sh` runs before every job. Anything but `ci.yml` on `main`, from a push or a manual start, is refused.
- The verify job starts Lighthouse with a home folder of its own, and macOS denies it the owner's Lighthouse data.
- `job-ended.sh` deletes the signing keychain and the build after every job, and puts the owner's list of keychains back.
- Runner, toolchains and builds live in `~/lighthouse-runner`.

The job logs are public and show the name of the Mac and of the account.

## Removing it

```bash
cd ~/lighthouse-runner && ./svc.sh uninstall && cd ~ && rm -rf lighthouse-runner
```

Then remove `macos-runner` under Settings > Actions > Runners of the repository.
