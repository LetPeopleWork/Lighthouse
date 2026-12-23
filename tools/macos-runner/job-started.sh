#!/bin/bash
# Runs on the Mac before every job. Only the main pipeline on main may use this Mac: any workflow on any branch of the
# repository can ask for the runner by its label, so the check has to be here.
set -u

runner_dir="${LIGHTHOUSE_RUNNER_DIR:?}"
allowed_workflow="LetPeopleWork/Lighthouse/.github/workflows/ci.yml@refs/heads/main"

is_allowed() {
  if [ "${GITHUB_REPOSITORY:-}" != "LetPeopleWork/Lighthouse" ]; then return 1; fi
  if [ "${GITHUB_REF:-}" != "refs/heads/main" ]; then return 1; fi
  if [ "${GITHUB_WORKFLOW_REF:-}" != "$allowed_workflow" ]; then return 1; fi
  case "${GITHUB_EVENT_NAME:-}" in
    push | workflow_dispatch) return 0 ;;
    *) return 1 ;;
  esac
}

if ! is_allowed; then
  echo "REFUSED: ${GITHUB_EVENT_NAME:-unknown event} on ${GITHUB_REF:-unknown ref} may not use this Mac."
  # A failed start hook does not stop steps marked "if: always()", so the job's process has to go.
  pkill -KILL -U "$(id -u)" -f "$runner_dir/.*Runner.Worker"
  exit 1
fi

# A job that was cut off, by a restart for example, never cleaned up after itself.
if [ -f "$runner_dir/keychains" ]; then bash "$runner_dir/job-ended.sh"; fi
security list-keychains -d user > "$runner_dir/keychains"

# No sleep while a job runs. The time limit is longer than any job.
nohup caffeinate -is -t 7201 >/dev/null 2>&1 </dev/null &
exit 0
