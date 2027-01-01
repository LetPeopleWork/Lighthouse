#!/usr/bin/env bash
# Brings the Kanban as Code cards of Azure DevOps items up to date in lighthouse-backlog, and pushes them.
# Usage: bash .claude/scripts/update-card.sh <item number> [more numbers...]
# Azure DevOps stays the source of truth: change the item there first, then run this. An item brings its parents and
# everything below it along. Takes about 75 seconds per number, so run it as a background job.
# It expects the checkouts lighthouse-backlog and kanban-as-code next to the main checkout of Lighthouse. Without
# them it says so and ends well, because not everybody who works on Lighthouse has access to the cards.
set -uo pipefail
[ $# -gt 0 ] || { echo "usage: update-card.sh <item number> [more numbers...]" >&2; exit 2; }
here=$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)
main=$(dirname "$(git -C "$here" rev-parse --path-format=absolute --git-common-dir)")
cards="$(dirname "$main")/lighthouse-backlog"
tools="$(dirname "$main")/kanban-as-code/tools"

if [ ! -d "$cards/.git" ] || [ ! -f "$tools/backfill-from-ado.py" ]; then
  echo "cards not updated: lighthouse-backlog or kanban-as-code is not checked out next to $main"
  exit 0
fi

fail() { echo "CARDS NOT UPDATED ($*). Azure DevOps is right; run this again later." >&2; exit 1; }

cd "$cards" || fail "cannot open $cards"
exec 9> .git/update-card.lock
flock 9

[ "$(git branch --show-current)" = main ] || fail "$cards is not on main"
[ -z "$(git status --porcelain)" ] || fail "$cards has changes that are not committed"
git pull --quiet --rebase || { git rebase --abort 2>/dev/null; fail "the newest cards could not be fetched"; }

for item in "$@"; do
  uv run --quiet --script "$tools/backfill-from-ado.py" --mapping mapping.yaml --item "$item" 9>&- || fail "item $item"
done
uv run --quiet --script "$tools/check-cards.py" . 9>&- || fail "the checker found errors, nothing was pushed"

if ! git push --quiet; then
  git pull --quiet --rebase || { git rebase --abort 2>/dev/null; fail "somebody else changed the same card"; }
  git push --quiet || fail "the push was refused twice"
fi
echo "cards updated: $* ($(git rev-parse --short HEAD))"
