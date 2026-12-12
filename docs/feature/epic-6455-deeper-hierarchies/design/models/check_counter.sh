#!/usr/bin/env bash
# Checks unit_counter.qnt and breaks each rule once to show its invariant can fail.
# Usage: check_counter.sh <work directory outside the repository>
set -u
here="$(cd "$(dirname "$0")" && pwd)"
work="$1"
mkdir -p "$work" && cp "$here/unit_counter.qnt" "$work/" && cd "$work" || exit 1
run="--max-samples=20000 --max-steps=12 --seed=0x6850 --verbosity=1"
echo "== typecheck"; quint typecheck unit_counter.qnt; echo "rc=$?"
echo "== safe: expect no violation"; quint run unit_counter.qnt --invariant=safe $run | tail -2
mutant() { # name, text, replacement, invariant
  sed "/MUTANT-$1/s|$2|$3|g" unit_counter.qnt > "m_$1.qnt"
  cmp -s unit_counter.qnt "m_$1.qnt" && echo "MUTANT $1 CHANGED NOTHING"
  echo "== mutant $1, expect $4 violated"
  quint run "m_$1.qnt" --main=unit_counter --invariant="$4" $run | grep -E 'ok|violation|error' | tail -2
}
mutant ATOMIC 'counter + 1' 'reads.get(w) + 1' distinctNumbers
mutant START '.union(NAMED_WITHOUT_KEY)' '' freshNumbers
mutant ROLLBACK "counter' = counter," "counter' = counter - 1," counterAbove
echo "== verify (Apalache), all executions of up to 6 steps"
timeout 180 quint verify unit_counter.qnt --invariant=safe --max-steps=6 --verbosity=1 | tail -2
