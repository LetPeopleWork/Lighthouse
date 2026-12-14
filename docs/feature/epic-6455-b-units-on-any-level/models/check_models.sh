#!/usr/bin/env bash
# Checks levels_b1.qnt and completion_outlook.qnt by seeded simulation and by bounded model checking
# (quint verify on Apalache), then breaks each rule once to show its invariant can fail under both.
# The endpoint is given as 127.0.0.1 because Node resolves localhost to ::1 while Apalache listens on IPv4 only.
# Usage: check_models.sh <work directory outside the repository>
set -u
here="$(cd "$(dirname "$0")" && pwd)"
work="$1"
mkdir -p "$work" && cp "$here/levels_b1.qnt" "$here/completion_outlook.qnt" "$work/" && cd "$work" || exit 1
levels="--max-samples=20000 --max-steps=12 --seed=0x6851"
outlook="--max-samples=20000 --max-steps=3 --seed=0x6852"
vlevels="--max-steps=6 --server-endpoint 127.0.0.1:8822"
voutlook="--max-steps=1 --server-endpoint 127.0.0.1:8822"
for m in levels_b1 completion_outlook; do echo "== typecheck $m"; quint typecheck "$m.qnt"; echo "rc=$?"; done
echo "== levels_b1 All: expect no violation"; quint run levels_b1.qnt --invariant=All $levels --verbosity=1 | grep -E 'ok|violation|error' | tail -1
echo "== completion_outlook All: expect no violation"; quint run completion_outlook.qnt --invariant=All $outlook --verbosity=1 | grep -E 'ok|violation|error' | tail -1
echo "== verify levels_b1 All, every execution of up to 6 steps: quint verify levels_b1.qnt --invariant=All $vlevels"
timeout 600 quint verify levels_b1.qnt --invariant=All $vlevels --verbosity=1 | grep -E 'ok|violation|error' | tail -1
echo "== verify completion_outlook All, every execution of up to 1 step: quint verify completion_outlook.qnt --invariant=All $voutlook"
timeout 600 quint verify completion_outlook.qnt --invariant=All $voutlook --verbosity=1 | grep -E 'ok|violation|error' | tail -1
mutant() { # id, model, text, replacement, invariant
  local opts="$levels"; [ "$2" = completion_outlook ] && opts="$outlook"
  sed "s#$3#$4#" "$2.qnt" > "m_$1.qnt"
  cmp -s "$2.qnt" "m_$1.qnt" && echo "MUTANT $1 CHANGED NOTHING"
  echo "== mutant $1, expect $5 violated: quint run m_$1.qnt --main=$2 --invariant=$5 $opts"
  quint run "m_$1.qnt" --main="$2" --invariant="$5" $opts --verbosity=1 | grep -E 'ok|violation|error' | tail -1
  local vopts="$vlevels"; [ "$2" = completion_outlook ] && vopts="$voutlook"
  echo "== verify mutant $1: quint verify m_$1.qnt --main=$2 --invariant=$5 $vopts"
  timeout 600 quint verify "m_$1.qnt" --main="$2" --invariant="$5" $vopts --verbosity=1 | grep -E 'ok|violation|error' | tail -1
  rm -f "m_$1.qnt"
}
mutant N1 levels_b1 'val current = adminVersion.get(a) == version' 'val current = true' NoLostAdd
mutant N2 levels_b1 'insertAt(snap, pos, highest(snap) + 1)' 'insertAt(snap, pos, pos + 2)' IdsUnique
mutant N3 levels_b1 'val allowed = premium or snap.length() < 2' 'val allowed = true' FreeAtMostTwo
mutant N4 levels_b1 'if (refreshOnPlaceTwo) true else false' 'if (refreshOnPlaceTwo) true else work' HealedAfterFreshRefresh
mutant N5 levels_b1 "work' = if (unitOnPlaceTwo) work else false," "work' = work," HandlerCleans
mutant N6 levels_b1 'pos >= 1, pos <= snap.length()' 'pos >= 0, pos <= snap.length()' TeamsStayFirst
mutant N7 completion_outlook '| Forecast(rb) => Forecast(ra.union(rb))' '| Forecast(rb) => a' OrderDoesNotMatter
mutant N8 completion_outlook '| NoForecast(xb) => NoForecast(xa.union(xb))' '| NoForecast(xb) => if (xa.size() < xb.size()) b else NoForecast(xa.union(xb))' GroupingDoesNotMatter
mutant N9 completion_outlook '| Forecast(rb) => Forecast(ra.union(rb))' '| Forecast(rb) => Forecast(ra.union(rb).union(Set(0)))' BlendingTwiceChangesNothing
mutant N10 completion_outlook '| NothingLeft => b$' '| NothingLeft => NothingLeft' NothingLeftChangesNothing
mutant N11 completion_outlook '| NoForecast(xb) => NoForecast(xa.union(xb))' '| NoForecast(xb) => a' ReasonsAreNeverLost
mutant N12 completion_outlook '| NoForecast(xb) => b$' '| NoForecast(xb) => a' AnyReasonWins
mutant N13 completion_outlook 'else if (defaultSize) Forecast(Set(it)) else NoForecast(Set(it))' 'else if (defaultSize) Forecast(Set(it)) else NothingLeft' OpenWithoutWorkItemsStops
mutant N14 completion_outlook 'else if (remainingTeams == Set()) NothingLeft' 'else if (teamsWithRows == Set()) NothingLeft' NeverNothingLeftWhileWorkRemains
mutant N15 completion_outlook '(if (done) NothingLeft else NoForecast(Set(it)))' 'NothingLeft' UpperWithoutChildrenHasNoForecast
rm -rf _apalache-out
