#!/usr/bin/env bash
# Checks item_ownership.qnt and shows that each invariant can fail, by breaking the one rule it guards.
# Usage: check.sh <work directory outside the repository>
set -u
here="$(cd "$(dirname "$0")" && pwd)"
work="$1"
mkdir -p "$work" && cp "$here/item_ownership.qnt" "$work/" && cd "$work" || exit 1
run="--max-samples=20000 --max-steps=30 --seed=0x6455 --verbosity=1"

echo "== typecheck"; quint typecheck item_ownership.qnt; echo "rc=$?"
echo "== safe: expect no violation"; quint run item_ownership.qnt --invariant=safe $run | tail -3
echo "== neverHandedOver: expect a violation, a hand-over is reachable"; quint run item_ownership.qnt --invariant=neverHandedOver $run | tail -3

mutant() { # name, text, replacement, invariant
  sed "/MUTANT-$1/s|$2|$3|" item_ownership.qnt > "m_$1.qnt"
  cmp -s item_ownership.qnt "m_$1.qnt" && echo "MUTANT $1 CHANGED NOTHING"
  echo "== mutant $1, expect $4 violated"
  quint run "m_$1.qnt" --main=item_ownership --invariant="$4" $run | grep -E 'ok|violation|error' | tail -2
}
mutant CAS     'owner == 0 ' 'seesOwner.get(u) == 0 ' holderKeepsIt
mutant WRITE   'claiming and (newOwner == u)' 'claiming' onlyTheHolderWrites
mutant RELEASE 'not(seesReturned.get(u)) and owner == u' 'not(seesReturned.get(u))' holderKeepsIt
mutant ALIVE   'alive.contains(u)' 'true' holderIsALiveClaimant
mutant INSERT  'if (claiming and rows == 0) 1 else rows' 'if (claiming and not(seesRow.get(u))) rows + 1 else rows' oneRow
mutant CLEANUP 'claims == Set(), owner == 0' 'owner == 0' claimedItemIsKept

echo "== verify (Apalache), all executions of up to 8 steps"
timeout 900 quint verify item_ownership.qnt --invariant=safe --max-steps=8 --verbosity=1 | tail -3
