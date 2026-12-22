#!/usr/bin/env bash
# Checks rights_on_answers.qnt by seeded simulation and by bounded model checking (quint verify on Apalache),
# then breaks each rule once to show that its invariant can fail.
# The endpoint is 127.0.0.1 because Node resolves localhost to ::1 while Apalache listens on IPv4 only.
# Usage: check_models.sh <work directory outside the repository>
set -u
here="$(cd "$(dirname "$0")" && pwd)"
work="$1"
mkdir -p "$work" && cp "$here/rights_on_answers.qnt" "$work/" && cd "$work" || exit 1
m=rights_on_answers
sim="--max-samples=20000 --max-steps=3 --seed=0x6349"
ver="--max-steps=0 --server-endpoint 127.0.0.1:8823"
verdict() { grep -E 'ok|violation|error' | tail -1; }
echo "== $(quint --version)"; quint typecheck $m.qnt; echo "typecheck rc=$?"
echo "== simulate All, expect ok"; timeout 180 quint run $m.qnt --invariant=All $sim --verbosity=1 | verdict
echo "== verify All, expect ok"; timeout 180 quint verify $m.qnt --invariant=All $ver --verbosity=1 | verdict
for w in NeverAllHidden NeverPartlyNamed; do
  echo "== witness $w, expect violation"; timeout 180 quint run $m.qnt --invariant=$w $sim --verbosity=1 | verdict
done
mutant() { # id, text, replacement, invariant
  sed "s#$2#$3#" $m.qnt > "m_$1.qnt"
  cmp -s $m.qnt "m_$1.qnt" && echo "MUTANT $1 CHANGED NOTHING"
  echo "== mutant $1, expect $4 violated"
  timeout 180 quint run "m_$1.qnt" --main=$m --invariant="$4" $sim --verbosity=1 | verdict
  rm -f "m_$1.qnt"
}
mutant K1 'kids.filter(c => isReadable(held.get(c), readable, seesAll))' 'kids' ListsOnlyOpenable
mutant K2 'seesAll or units == Set() or units.intersect' 'seesAll or units.intersect' HidesOnlyWhatIsNotOpenable
mutant K3 'hiddenCount: kids.size() - listed.size(),' 'hiddenCount: kids.filter(c => held.get(c).intersect(readable) == Set()).size(),' EveryChildIsListedOrCounted
mutant K4 'showsTeamWorkItems: kids == Set() and' 'showsTeamWorkItems: listed == Set() and' HiddenChildrenNeverBecomeTeamWork
mutant K5 'not(a.showsTeamWorkItems) and a.hiddenCount == 0' 'not(a.showsTeamWorkItems)' NeverSaysNoItemsWhenSomeAreHidden
mutant K6 'names: namesOf(missing, teams, seesAll),' 'names: missing,' NamesOnlyReadableTeams
mutant K7 'bool = a.reasonCount > 0' 'bool = a.names != Set()' StaysNotForecastable
mutant K8 'if (seesAll) missing else' 'if (false) missing else' NothingHiddenWhenEverythingIsReadable
rm -rf _apalache-out
