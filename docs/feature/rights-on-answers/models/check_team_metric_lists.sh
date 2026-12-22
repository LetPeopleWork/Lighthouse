#!/usr/bin/env bash
# Checks team_metric_lists.qnt by seeded simulation and by bounded model checking (quint verify on Apalache),
# then breaks each rule once to show that its invariant can fail.
# The endpoint is 127.0.0.1 because Node resolves localhost to ::1 while Apalache listens on IPv4 only.
# Usage: check_team_metric_lists.sh <work directory outside the repository>
set -u
here="$(cd "$(dirname "$0")" && pwd)"
work="$1"
mkdir -p "$work" && cp "$here/team_metric_lists.qnt" "$work/" && cd "$work" || exit 1
m=team_metric_lists
sim="--max-samples=20000 --max-steps=3 --seed=0x6349"
verdict() { grep -E 'ok|violation|error' | tail -1; }
echo "== quint $(quint --version)"; quint typecheck $m.qnt; echo "typecheck rc=$?"
echo "== simulate All, expect ok"; quint run $m.qnt --invariant=All $sim --verbosity=1 2>&1 | verdict
echo "== verify All, expect ok"; quint verify $m.qnt --invariant=All --max-steps=0 --server-endpoint 127.0.0.1:8824 --verbosity=1 2>&1 | verdict
echo "== witness NeverOnlyHidden, expect violation"; quint run $m.qnt --invariant=NeverOnlyHidden $sim --verbosity=1 2>&1 | verdict
mutant() { # id, text, replacement, invariant
  sed "s#$2#$3#" $m.qnt > "m_$1.qnt"
  cmp -s $m.qnt "m_$1.qnt" && echo "MUTANT $1 CHANGED NOTHING"
  echo "== mutant $1, expect $4 violated"
  quint run "m_$1.qnt" --main=$m --invariant="$4" $sim --verbosity=1 2>&1 | verdict
  rm -f "m_$1.qnt"
}
mutant T1 "sent' = open.map" "sent' = its.map" NothingAboutAHiddenItemIsSent
mutant T2 'int = sent.size() + hiddenCount' 'int = sent.size()' TheTeamNumberCountsEveryItem
mutant T3 'if (page == Ready) hiddenCount else 0' 'hiddenCount' NoCountWhileLoadingOrFailed
mutant T4 'page == Ready and shownTotal > 0' 'page == Ready and sent != Set()' TheListIsOfferedWheneverThereIsAnItem
mutant T5 'page == Ready and shownTotal == 0' 'page == Ready and sent == Set()' NeverSaysNothingToShowWhenSomeAreHidden
mutant T6 'all_ or units == Set()' 'units == Set()' AsTodayWhenEverythingIsReadable
rm -rf _apalache-out
