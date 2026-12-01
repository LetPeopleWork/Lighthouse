# Architecture brief: story\-6739\-chart\-postgres\-19

## Paradigm

procedural

## Shared records

### Decisions

#### D1

```text
Paradigm procedural for this Request: every target is a shell script, Helm template, YAML or JSON config, Markdown or a one-literal C# fixture string; the project stays object_oriented and no C# behaviour changes unless S3 observes a failing restore, where the host stops and asks before scope grows.
```

#### D2

```text
Confirm no formal model (product Proposed decision confirmed): No model for the chart default pair: no shared state, protocol or crash window changes, only two constants and two values, checked by helm unittest. No model for the 18 to 19 upgrade state machine: its transitions are major-generic (upgrade.sh reads MAJOR and PG_MAJOR at run time) and unchanged since Story 6131; this Request re-executes all five harness legs at the shifted majors. No model for same tag means one Renovate PR: a function from config and tag timestamps, no concurrency or retry owned here; observed through Renovate itself. No model for backup across majors: external tool compatibility (pg_dump 19 client, PG18 and PG19 servers), observed empirically. Checker: none needed; quint 0.33.1 present, TLC and Apalache absent and not required.
```

#### D3

```text
No liveness claim: no step of this design must eventually happen under a scheduler it owns. Renovate scheduling belongs to the Renovate app; the chart upgrade is one bounded init-container run per pod start whose refusals are safety, already covered.
```

#### D4

```text
No ADR change: ADR-213 decides one major per chart release with an official-image pair on one Debian release; its 17 and 18 names are dated context and its known-limitation section already allows moving past 18 one major per release. 19-trixie with 18-trixie fits it unchanged.
```

#### D5

```text
No type or constructor change: the carriers are Helm values (postgresql.image, postgresql.upgrade.image), two Helm template constants (lighthouse.postgres.defaultMajor, lighthouse.postgres.upgradeImage in chart/templates/_helpers.tpl), Renovate config objects and bash harness functions; errors stay the existing one-line refusals of chart/files/postgres-upgrade/upgrade.sh and the database operation status of DatabaseOperationTracker.
```

#### D6

```text
Each slice owns its own oracle file: an approval covers oracle and support bytes, so no slice edits another slice oracle or supports. S1 adds a source guard to chart/tests/upgrade-path/run.sh so S3 can source its helpers from a new file.
```

#### D7

```text
Context map confirmed unchanged: no bounded context, term, domain event or UI surface; ADR-270 and ARCHITECTURE.md section 4 stay. No UI, so the loading and failure look rule and the visualization skill do not apply. The continuous-improvement-before-Epic check does not apply: Story without a parent Epic.
```

#### D9

```text
Hand edits stay in the one Renovate PR (Confirmed by the maintainer 2026-12-01): the upgrade-source image, the two _helpers.tpl constants, the harness majors and the kubernetes.md samples stay manual edits inside the one Renovate Postgres PR, which stays red on the optional ci_chart.yml until they are done; this counts as one PR.
```
Governed slices: S2

#### D10

```text
S2 oracle may run Renovate on the host (Confirmed by the maintainer 2026-12-01): renovate --platform=local with Docker Hub lookups is allowed; the oracle stays as designed.
```
Governed slices: S2

#### D11

```text
Kind harness stays optional (Confirmed by the maintainer 2026-12-01): it stays in the optional ci_chart.yml with no test-time budget change; S3 scenarios extend it under that arrangement.
```
Governed slices: S1, S3

### Constraints

#### K1

```text
Every Renovate-tracked Postgres pin other than the chart upgrade source carries the exact tag string <bundled major>-trixie (bare major, no minor, no alpine).
```
Governed slices: S2

#### K2

```text
No CI guard on Postgres pin agreement (product scope out): the S2 oracle runs on the host only, outside every CI workflow and outside .github/scripts/*.test.mjs, which ci_workflow-scripts.yml runs.
```
Governed slices: S2

#### K3

```text
No change to the in-app backup and restore code unless the S3 oracle shows a restore failing; then the host stops and asks the maintainer first.
```
Governed slices: S3

#### K4

```text
Restore upload limit stays 512 MiB (RequestSizeLimit on DatabaseManagementController.RestoreBackup); harness backups are far below it. No bound changed.
```
Governed slices: S3

#### K5

```text
Chart version number is bumped by /release, not here; this Request adds the history comment for the next chart version in chart/Chart.yaml. version-guard.sh therefore runs at publish, not in slice verification.
```
Governed slices: S1

#### K6

```text
Bundled Postgres default is major 19 (postgres:19-trixie) and the upgrade source default is major 18 (postgres:18-trixie): exactly one major apart, same Debian release, per ADR-213.
```
Governed slices: S1, S3

#### K7

```text
No REINDEX or collation note in the example docs; ci_chart.yml stays an optional check and the host runs the upgrade harness locally before the push.
```
Governed slices: S1, S2

#### K8

```text
The kind harness is existing infrastructure outside the default CI suite (ci_chart.yml optional, run locally); S3 adds scenarios to it, not to any default suite.
```
Governed slices: S1, S3

#### K9

```text
D1 Chart moves to postgres:19-trixie, upgrade source postgres:18-trixie, via the Story 6131 mechanism (ADR-213).
```

#### K10

```text
D2 No CI guard; Renovate config change so all pins use the <major>-trixie tag and arrive in one PR.
```

#### K11

```text
D3 Renovate also tracks examples/postgres/docker-compose.yml and the perf README (alpine to trixie tag).
```

#### K12

```text
D4 DISCOVER and DIVERGE skipped by the maintainer; Size M; host-led nwdes route; Story 6739, no parent Epic.
```

#### K14

```text
Checklist RBAC impact: N/A, because no new action, page or data; backup/restore keeps its existing permission.
```

#### K15

```text
Checklist Lighthouse-Clients CLI/MCP: N/A, because no API route or DTO changes; no client bump.
```

#### K16

```text
Checklist website marketing surface: N/A, because an infrastructure major bump has no marketing line; no hot-linked asset changes.
```

#### K17

```text
Checklist context map (ADR-270/271): touches no bounded context, adds no term, publishes or reacts to no domain event, has no UI surface; ADR-270 and ARCHITECTURE.md section 4 unchanged. Docs touched: docs/Installation/kubernetes.md, configuration.md.
```

#### K18

```text
If a backup from the 18 chart does not restore into 19, the restore fix is done inside this Story; the host stops and tells the maintainer before scope grows.
```

#### K19

```text
No REINDEX or collation note in the example docs: the example is for new setups. The scope-out line about no REINDEX tooling stays.
```

#### K20

```text
ci_chart.yml stays an optional check; the host runs the upgrade harness locally before the push.
```

#### K21

```text
Slicing: 3 slices, within the limit of 5; S1 is the walking skeleton (chart upgrade 18 to 19), S2 Renovate is independent of the chart, S3 backup/restore extends S1.
```

### Reuse

None.

### Impact

None.

### Agreement

None.

### Not applicable

None.

### Boundaries

None.

### Observations

None.

### Equality

None.

### Constructors

None.

### Laws

None.

### Refuted

None.

### Claims

None.

### States

None.

### Models

None.

### Closure

None.

### Risks

None.

### Architectural tests

None.

### Contract tests

None.

## Slices

### S1

#### Targets

chart\/values\.yaml

Extend

None.

chart\/values\-enterprise\.yaml

Extend

None.

chart\/templates\/\_helpers\.tpl

Extend

None.

chart\/Chart\.yaml

Extend

None.

chart\/README\.md

Extend

None.

docs\/Installation\/kubernetes\.md

Extend

None.

chart\/tests\/upgrade\-path\/run\.sh

#### Verification

```text
helm unittest -f 'tests/unit/*.yaml' ./chart
helm lint ./chart
bash -c 'kind get clusters | grep -qx upgrade-path-happy || kind create cluster --name upgrade-path-happy; chart/tests/upgrade-path/run.sh upgrade-path-happy happy'
bash -c 'kind get clusters | grep -qx upgrade-path-refusals || kind create cluster --name upgrade-path-refusals; chart/tests/upgrade-path/run.sh upgrade-path-refusals refusals'
bash -c 'kind get clusters | grep -qx upgrade-path-chain || kind create cluster --name upgrade-path-chain; chart/tests/upgrade-path/run.sh upgrade-path-chain chain'
bash -c 'kind get clusters | grep -qx upgrade-path-chain-refusals || kind create cluster --name upgrade-path-chain-refusals; chart/tests/upgrade-path/run.sh upgrade-path-chain-refusals chain-refusals'
bash -c 'kind get clusters | grep -qx upgrade-path-chain-cleanup || kind create cluster --name upgrade-path-chain-cleanup; chart/tests/upgrade-path/run.sh upgrade-path-chain-cleanup chain-cleanup'
```

#### Supports

chart\/tests\/acceptance\/upgrade\-bundled\-postgres\.feature

chart\/tests\/unit\/postgres\-upgrade\_test\.yaml

chart\/tests\/unit\/render\_test\.yaml

None.

None.

#### Public oracle

```text
Operator runs a plain helm upgrade from chart 0.1.26 (Postgres 18, with Lighthouse data and a marker row) to ./chart with the same values
```

```text
Bundled pod Ready with server_version_num 19xxxx on pgdata-19, every Lighthouse table row count and the marker as recorded before, Lighthouse /health/ready answers, pgdata 18 copy kept
```

```text
Defaults left at 18 (server stays 18) or upgrade source left at 17 (pg-upgrade refuses, pod never Ready) turns it red
```

##### Promises

P1

#### Prefactoring

None.

#### Records

##### Decisions

```text
Move only defaults and constants: chart/values.yaml postgresql.image postgres:19-trixie and postgresql.upgrade.image postgres:18-trixie, chart/values-enterprise.yaml postgres:19-trixie, _helpers.tpl defaultMajor 19 and upgradeImage fallback postgres:18-trixie, chart/README.md regenerated with helm-docs, Chart.yaml history line, docs/Installation/kubernetes.md examples and refusal samples one major up.
```

```text
Before chart is docs/charts/lighthouse-0.1.26.tgz: it is the newest published chart, runs postgres:18-trixie with the 6131 upgrade step, and its app image 26.11.28.7 ships pg_dump 19.0, which both charts run in the harness.
```

```text
Every harness major moves up by one: scenarios on the chart default become 18 to 19; chain scenarios become 17 to 18 to 19 (CHAIN pins one up); refusal scenarios keep their shape (two majors behind, foreign OS source, too little room) at majors shifted by one; preload lists move accordingly. Rollback one chart back now lands on 0.1.26, which has the upgrade step, so the rollback scenario expects PG18 starting on its copy with the newer-copy warning, not the 0.1.17 placeholder failure.
```

```text
Harness prints one summary line per run with observed, assertions_failed and setup_failed counts, so a cluster, pull or port setup failure is told apart from a failed assertion; exit code alone is never the RED evidence.
```

```text
One-line backup note in the Kubernetes docs (Confirmed by the maintainer 2026-12-01): docs/Installation/kubernetes.md gets one line saying an image.tag pinned to a Lighthouse release built before Postgres 19 clients cannot back up a Postgres 19 database.
```

##### Constraints

None.

##### Reuse

lighthouse\.postgres\.defaultMajor

chart\/templates\/\_helpers\.tpl\:46

Extend

```text
Owns the default major used by NOTES and the upgrade step under --reuse-values; value moves 18 to 19.
```

lighthouse\.postgres\.upgradeImage

chart\/templates\/\_helpers\.tpl\:50

Extend

```text
Owns the fallback upgrade-source image when values lack the key; moves to postgres:18-trixie.
```

postgresql\.image

chart\/values\.yaml\:56

Extend

```text
Single source of the bundled image; Renovate postgres-bundled manager reads it.
```

version\-guard\.sh

chart\/scripts\/version\-guard\.sh\:76

Reuse

```text
Already refuses a publish moving 18 to 19 without pg-upgrade, a skipped major or an upgrade source that is not 18. No edit.
```

postgres

chart\/values\.yaml\:64

Extend

```text
postgresql.upgrade.image: single source of the upgrade-source image; moves to postgres:18-trixie, the previous bundled major.
```

PG\_MAJOR

chart\/files\/postgres\-upgrade\/upgrade\.sh\:50

Reuse

```text
Upgrade step is major-generic: reads the image major from PG_MAJOR and the data major from PG_VERSION; refuses mismatched source, foreign OS and gaps before writing. No edit.
```

BEFORE\_CHART

chart\/tests\/upgrade\-path\/run\.sh\:17

Extend

```text
Existing kind harness of Story 6131 (acceptance designer owned): before chart becomes 0.1.26, majors move up one, source guard added.
```

postgres

chart\/values\-enterprise\.yaml\:44

Extend

```text
Enterprise values pin the bundled image too; moves to 19-trixie with values.yaml.
```

postgresql\.image

chart\/README\.md\:124

Extend

```text
Generated by helm-docs from values comments; regenerate, never hand-edit.
```

postgres\:18\-trixie

docs\/Installation\/kubernetes\.md\:329

Extend

```text
Existing Upgrading the bundled PostgreSQL section; names and samples move one major up, no new section.
```

version

chart\/Chart\.yaml\:54

Extend

```text
Chart history comments live here; add the next-version line for the Postgres move, the version number is left to /release.
```

##### Impact

config

chart\/values\.yaml\:56

Changed

```text
Postgres default pair moves 18/17 to 19/18.
```

config

chart\/values\-enterprise\.yaml\:44

Changed

```text
Postgres default pair moves 18/17 to 19/18.
```

config

chart\/templates\/\_helpers\.tpl\:46

Changed

```text
Postgres default pair moves 18/17 to 19/18.
```

config

chart\/Chart\.yaml\:60

Changed

```text
Postgres default pair moves 18/17 to 19/18.
```

config

chart\/README\.md\:124

Changed

```text
Postgres default pair moves 18/17 to 19/18.
```

config

docs\/Installation\/kubernetes\.md\:329

Changed

```text
Postgres default pair moves 18/17 to 19/18.
```

template\-consumer

chart\/templates\/NOTES\.txt\:17

UnchangedCompatible

```text
Reads defaultMajor; warns behind for an 18 image after the move.
```

template\-consumer

chart\/templates\/postgres\-statefulset\.yaml\:1

UnchangedCompatible

```text
Renders images from values and the fallback constant.
```

ci\-check

\.github\/workflows\/ci\_chart\.yml\:60

UnchangedCompatible

```text
Defaults-agree step passes when values and constants move together.
```

publish\-guard

chart\/scripts\/version\-guard\.sh\:76

UnchangedCompatible

```text
Published 0.1.26 is 18; new default 19 with upgrade source 18 passes its checks.
```

renovate\-manager

renovate\.json\:96

UnchangedCompatible

```text
Regex managers still match values.yaml keys.
```

##### Agreement

Chart default Postgres pair \(postgresql\.image\, postgresql\.upgrade\.image\, defaultMajor\, upgradeImage fallback\)

chart\/values\.yaml\:56

Producer

Migrated

```text
Moves to 19-trixie / 18-trixie.
```

Chart default Postgres pair \(postgresql\.image\, postgresql\.upgrade\.image\, defaultMajor\, upgradeImage fallback\)

chart\/templates\/\_helpers\.tpl\:46

Producer

Migrated

```text
Constants move with values in the same commit.
```

Chart default Postgres pair \(postgresql\.image\, postgresql\.upgrade\.image\, defaultMajor\, upgradeImage fallback\)

chart\/templates\/postgres\-statefulset\.yaml\:1

Consumer

UnchangedCompatible

```text
Renders whatever the pair says.
```

Chart default Postgres pair \(postgresql\.image\, postgresql\.upgrade\.image\, defaultMajor\, upgradeImage fallback\)

chart\/scripts\/version\-guard\.sh\:76

Consumer

UnchangedCompatible

```text
Compares the pair with the last published chart.
```

Chart default Postgres pair \(postgresql\.image\, postgresql\.upgrade\.image\, defaultMajor\, upgradeImage fallback\)

docs\/charts\/lighthouse\-0\.1\.26\.tgz\:1

Consumer

UnchangedCompatible

```text
Values reused from 0.1.26 carry upgrade.image 17-trixie: plain --reuse-values stays on 18 with the behind notice; --reuse-values plus image 19 is refused before writing (upgrade.sh line 181).
```

Bundled volume layout \(pgdata\, pgdata\-\<major\>\, source stamp\)

chart\/files\/postgres\-upgrade\/upgrade\.sh\:1

Producer

UnchangedCompatible

```text
Writes pgdata-19 beside the 18 copy, same layout as 6131.
```

Bundled volume layout \(pgdata\, pgdata\-\<major\>\, source stamp\)

docs\/charts\/lighthouse\-0\.1\.26\.tgz\:1

Consumer

UnchangedCompatible

```text
On rollback 0.1.26 reads the chain, starts 18 on its copy and warns about the newer copy (6131 slice 03).
```

##### Not applicable

prefactoring

```text
Per file: chart/values.yaml, chart/values-enterprise.yaml, chart/Chart.yaml (YAML), chart/templates/_helpers.tpl (Helm defines, no types), chart/README.md (generated by helm-docs from README.md.gotmpl), docs/Installation/kubernetes.md (prose): none holds a type, so no split-now move applies.
```

##### Boundaries

```text
helm upgrade of the Lighthouse release (Helm CLI or rendered manifests) against the kind cluster
```

###### Driven ports

None.

```text
Chart values and template constants -> StatefulSet init containers (pg-old-binaries, pg-upgrade) -> official postgres images -> volume; Lighthouse API depends on the database, never the reverse
```

###### Failures

####### B4

```text
Upgrade source image is not the data major (stale reused 17-trixie)
```

Refusal

```text
pg-upgrade one-line refusal naming postgresql.upgrade.image, pod not Ready, volume listing unchanged
```

####### B5

```text
Postgres 19 cannot run the copied 18 programs (Debian release drift)
```

Refusal

```text
foreign-OS refusal line, nothing written
```

##### Observations

```text
Server major of the bundled pod after the upgrade (SHOW server_version_num)
```

integer

```text
minor releases within 19
```

```text
Per-table row counts of the Lighthouse database plus presence of the marker row
```

count\-map

```text
changed row contents with unchanged counts
```

```text
Which copy is live and which kept on the volume (pgdata, pgdata-19)
```

folder\-set

```text
byte contents of a kept copy beyond its row counts
```

##### Equality

database\-state

```text
Two databases are equal when every Lighthouse table has the same row count and the marker row is present in both.
```

##### Constructors

None.

##### Laws

###### L5

```text
A plain helm upgrade from chart 0.1.26 with Postgres 18 data brings the bundled database Ready on Postgres 19 with every Lighthouse table row count and the marker row unchanged, Lighthouse ready, and the 18 copy kept.
```

Invariant

Infrastructure

chart\/files\/postgres\-upgrade\/upgrade\.sh

###### Treatment

Finite

###### Cases

```text
helm upgrade
```

```text
helm upgrade --reset-then-reuse-values
```

```text
rendered manifests applied (GitOps)
```

```text
Finite real-cluster cases: the observation is a real kind cluster, volume and Postgres images, not a broad generated domain.
```

###### Evidence

None.

###### L6

```text
The chart defaults name an upgrade source exactly one major below the bundled image on the same Debian release, and the template fallbacks equal them.
```

Invariant

Infrastructure

chart\/templates\/\_helpers\.tpl

###### Treatment

Finite

###### Cases

```text
default render: pg-old-binaries postgres:18-trixie, pg-upgrade postgres:19-trixie
```

```text
postgresql.upgrade null: fallback postgres:18-trixie
```

```text
Two constants and two values: a closed finite domain checked by render examples.
```

###### Evidence

None.

###### L7

```text
helm rollback to chart 0.1.26 after the upgrade starts Postgres 18 on its kept copy with the pre-upgrade rows.
```

Refinement

Infrastructure

chart\/files\/postgres\-upgrade\/upgrade\.sh

###### Treatment

Finite

###### Cases

```text
rollback one chart back
```

```text
Finite real-cluster cases: the observation is a real kind cluster, volume and Postgres images, not a broad generated domain.
```

###### Evidence

None.

###### L8

```text
helm upgrade --reuse-values --set postgresql.image=postgres:19-trixie, keeping 0.1.26 upgrade.image postgres:17-trixie, is refused before anything is written and the volume is byte-for-byte unchanged.
```

Invariant

Infrastructure

chart\/files\/postgres\-upgrade\/upgrade\.sh

###### Treatment

Finite

###### Cases

```text
reused 17-trixie source with image 19
```

```text
Finite real-cluster cases: the observation is a real kind cluster, volume and Postgres images, not a broad generated domain.
```

###### Evidence

None.

##### Refuted

None.

##### Claims

None.

##### States

Admitted

```text
Volume with Postgres 18 live in pgdata (fresh 0.1.18+ install) or pgdata-18 (upgraded from 17), or an empty volume
```

chart\/files\/postgres\-upgrade\/upgrade\.sh

Excluded

```text
Live copy two or more majors behind 19, or newer than 19 without a 19 copy: refused before writing
```

chart\/files\/postgres\-upgrade\/upgrade\.sh

Unknown

```text
Volume first created with a custom non-trixie 18 image (for example alpine): expected refusal by the foreign-OS check, unobserved
```

maintainer

##### Models

None.

##### Closure

```text
Upgrade 18 to 19 keeps data
```

Safety

Pass

DesignedNotBuilt

```text
Refusals before writing reused from 6131 and re-run in the refusals and chain-refusals legs at shifted majors
```

###### Evidence

None.

```text
Upgrade 18 to 19 keeps data
```

Inhabitation

Pass

DesignedNotBuilt

```text
Defaults 19-trixie/18-trixie drive pg_upgrade --copy into pgdata-19; harness happy leg builds it
```

###### Evidence

None.

```text
Upgrade 18 to 19 keeps data
```

PublicReachability

Pass

DesignedNotBuilt

```text
helm upgrade -> StatefulSet init containers -> postgres pod -> API /health/ready
```

###### Evidence

None.

##### Risks

###### Y5

Stressor

```text
Negates: upgrade scripts are major-generic. Postgres 19 changes initdb or pg_upgrade defaults
```

```text
Data in the 18 copy
```

```text
Refusal or failed upgrade with the 18 copy untouched
```

```text
Started 19 with missing rows
```

```text
Happy leg row-count comparison catches it before push
```

nw\-software\-crafter

###### Y6

Bypass

```text
Hand-moved pins outside Renovate: upgrade-source image, _helpers.tpl constants, harness majors, kubernetes.md examples, upgrade.sh message examples
```

```text
Defaults-agree step and version-guard at publish
```

```text
Group PR red until the maintainer moves them
```

```text
Publishing 20 with upgrade source not 19
```

```text
version-guard refuses the publish; ci_chart is optional so the merge itself is not blocked
```

maintainer

###### Y7

Stressor

```text
Second stressor set (walkthrough, not executed): GitOps values file pinning upgrade.image 17; nearly full volume; 0.1.26 volume still holding pgdata 17 plus pgdata-18; Renovate PR merged with optional ci_chart red
```

```text
Data and one-step rollback
```

```text
Loud refusals with remedy
```

```text
Silent data loss or skipped major
```

```text
Each maps to an existing refusal (line 181, space check), chain cleanup of the copy before last, or version-guard at publish; no new residue found
```

nw\-solution\-architect

##### Architectural tests

###### T2

```text
Chart default pair law: upgrade source exactly one major below the bundled image, same Debian suffix, and the template fallback constants equal the values defaults
```

chart\/tests\/unit\/postgres\-upgrade\_test\.yaml

```text
helm unittest -f 'tests/unit/*.yaml' ./chart
```

##### Contract tests

###### T3

```text
Rollback one chart back reads the volume the new chart wrote
```

Bundled volume layout \(pgdata\, pgdata\-\<major\>\, source stamp\)

new chart upgrade step writing pgdata\-19

published chart 0\.1\.26 upgrade step on helm rollback

```text
After helm rollback to 0.1.26 the pod is Ready on server 18, the marker and pre-upgrade row counts are present, and the newer-copy warning is logged
```

chart\/tests\/upgrade\-path\/run\.sh

```text
chart/tests/upgrade-path/run.sh upgrade-path-happy happy
```

### S2

#### Targets

renovate\.json

Extend

None.

\.github\/workflows\/ci\_verifypostgres\.yml

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/PostgresContainerFixture\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/appsettings\.Development\.json

Extend

None.

Lighthouse\.Backend\/Create\-Migration\.ps1

Extend

None.

examples\/postgres\/docker\-compose\.yml

Extend

None.

Lighthouse\.EndToEndTests\/perf\/README\.md

Extend

None.

docs\/Installation\/configuration\.md

Extend

None.

tests\/platform\/renovate\-postgres\/one\-pr\-per\-major\.sh

#### Verification

```text
npx --yes --package renovate@45.6.4 -- renovate-config-validator --strict renovate.json
bash tests/platform/renovate-postgres/one-pr-per-major.sh
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Renovate (renovate@45.6.4, platform local) runs over a scratch copy of the candidate, once as extract and once as lookup with every bundled pin rewound one major
```

```text
Extract: the eight files each yield postgres with the chart tag; lookup: one update per pin to the chart tag, all on one branchName, and Renovate returns one branch
```

```text
Leaving any pin on -alpine, or the examples compose ignored, or the perf README untracked, turns it red
```

##### Promises

P3

#### Prefactoring

None.

#### Records

##### Decisions

```text
Same tag, same readiness: minimumReleaseAge is judged on the tag timestamp, so every pin on the one string <major>-trixie ripens at the same instant and lands in the one Postgres group PR; this replaces the -alpine pins whose tag aged apart.
```

```text
Track the examples compose by un-ignoring examples only for Postgres: set ignorePaths to the config:recommended list without **/examples/**, plus a packageRule disabling every dep in examples/** except postgres, so other example images get no automerged PRs.
```

```text
Track the perf README and values-enterprise.yaml with the existing regex managers: the pin regex matches -trixie and adds Lighthouse.EndToEndTests/perf/README.md; the postgres-bundled manager adds chart/values-enterprise.yaml.
```

```text
Oracle runs Renovate itself (pinned renovate@45.6.4 via npx) on a scratch copy of the candidate: extract mode proves every expected file yields depName postgres, datasource docker, tag equal to the chart tag; lookup mode with pins rewound one major proves one update per pin to the same tag on one branchName, with one branch returned. Lives in tests/platform (no CI workflow runs it, and Renovate ignores **/tests/**). Rejected: a .github/scripts test, which ci_workflow-scripts.yml runs and so would be the CI guard the maintainer declined.
```

```text
Upgrade source and template constants stay maintainer edits inside the same group PR: Renovate cannot set a value to the previous value of another dep, and the existing defaults-agree step and version-guard keep them honest.
```

```text
Apply the dependencyDashboard config migration (Confirmed by the maintainer 2026-12-01): renovate.json writes dependencyDashboard as an object with enabled false instead of the boolean, with the same behaviour, so renovate-config-validator --strict passes; the strict validator is the S2 verification.
```

##### Constraints

```text
Local-observation limit: release age is not observable in the host oracle. Renovate 45.6.4 with --platform=local and no registry token logs for the postgres pins check minimumReleaseAge, Marking 1 release(s) as pending, as they do not have a releaseTimestamp and we are running with minimumReleaseAgeBehaviour=timestamp-required (host lookup log, 2026-12-01T07:59:33Z). The hosted Renovate app does see ages (it held 19-trixie back on 2026-11-30). The oracle therefore checks same tag, one branch name and one branch returned, and states this limit in its header.
```

##### Reuse

groupName

renovate\.json\:48

Reuse

```text
Postgres group rule already groups datasource docker depName postgres with automerge false.
```

matchStrings

renovate\.json\:83

Extend

```text
Pin regex manager: -alpine becomes -trixie, perf README added to its file patterns.
```

postgres\-bundled

renovate\.json\:93

Extend

```text
Bundled chart manager: add chart/values-enterprise.yaml, which the helm-values manager does not match.
```

config\:recommended

renovate\.json\:3

Extend

```text
Its ignorePaths include **/examples/**; override with the same list minus examples plus a rule disabling non-postgres example deps, so its docker-compose manager tracks the example.
```

postgres

\.github\/workflows\/ci\_verifypostgres\.yml\:73

Extend

```text
CI database pin moves to 19-trixie.
```

postgres

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/PostgresContainerFixture\.cs\:9

Extend

```text
Testcontainers pin moves to 19-trixie; one string literal.
```

postgres

Lighthouse\.Backend\/Lighthouse\.Backend\/appsettings\.Development\.json\:28

Extend

```text
Local development command pin moves to 19-trixie.
```

postgres

Lighthouse\.Backend\/Create\-Migration\.ps1\:55

Extend

```text
Migration script pin moves to 19-trixie.
```

postgres

examples\/postgres\/docker\-compose\.yml\:5

Extend

```text
Example moves to 19-trixie for new setups; volume path already /var/lib/postgresql.
```

postgres

Lighthouse\.EndToEndTests\/perf\/README\.md\:47

Extend

```text
Perf README pin moves to 19-trixie and becomes Renovate-tracked.
```

PostgreSQL

docs\/Installation\/configuration\.md\:175

Extend

```text
Example paragraph names the example major; moves to 19, no REINDEX note.
```

##### Impact

pin

renovate\.json\:1

Changed

```text
Pin or its tracking moves to <major>-trixie, major 19.
```

pin

\.github\/workflows\/ci\_verifypostgres\.yml\:73

Changed

```text
Pin or its tracking moves to <major>-trixie, major 19.
```

pin

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/PostgresContainerFixture\.cs\:9

Changed

```text
Pin or its tracking moves to <major>-trixie, major 19.
```

pin

Lighthouse\.Backend\/Lighthouse\.Backend\/appsettings\.Development\.json\:28

Changed

```text
Pin or its tracking moves to <major>-trixie, major 19.
```

pin

Lighthouse\.Backend\/Create\-Migration\.ps1\:55

Changed

```text
Pin or its tracking moves to <major>-trixie, major 19.
```

pin

examples\/postgres\/docker\-compose\.yml\:5

Changed

```text
Pin or its tracking moves to <major>-trixie, major 19.
```

pin

Lighthouse\.EndToEndTests\/perf\/README\.md\:47

Changed

```text
Pin or its tracking moves to <major>-trixie, major 19.
```

pin

docs\/Installation\/configuration\.md\:176

Changed

```text
Pin or its tracking moves to <major>-trixie, major 19.
```

##### Agreement

Renovate Postgres dep identity\: depName postgres\, datasource docker\, tag \<major\>\-trixie

renovate\.json\:47

Consumer

Migrated

```text
Group rule and managers read the new tag form and files.
```

Renovate Postgres dep identity\: depName postgres\, datasource docker\, tag \<major\>\-trixie

chart\/values\.yaml\:56

Producer

Migrated

```text
Pin written as 19-trixie.
```

Renovate Postgres dep identity\: depName postgres\, datasource docker\, tag \<major\>\-trixie

chart\/values\-enterprise\.yaml\:44

Producer

Migrated

```text
Pin written as 19-trixie.
```

Renovate Postgres dep identity\: depName postgres\, datasource docker\, tag \<major\>\-trixie

\.github\/workflows\/ci\_verifypostgres\.yml\:73

Producer

Migrated

```text
Pin written as 19-trixie.
```

Renovate Postgres dep identity\: depName postgres\, datasource docker\, tag \<major\>\-trixie

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/PostgresContainerFixture\.cs\:9

Producer

Migrated

```text
Pin written as 19-trixie.
```

Renovate Postgres dep identity\: depName postgres\, datasource docker\, tag \<major\>\-trixie

Lighthouse\.Backend\/Lighthouse\.Backend\/appsettings\.Development\.json\:28

Producer

Migrated

```text
Pin written as 19-trixie.
```

Renovate Postgres dep identity\: depName postgres\, datasource docker\, tag \<major\>\-trixie

Lighthouse\.Backend\/Create\-Migration\.ps1\:55

Producer

Migrated

```text
Pin written as 19-trixie.
```

Renovate Postgres dep identity\: depName postgres\, datasource docker\, tag \<major\>\-trixie

examples\/postgres\/docker\-compose\.yml\:5

Producer

Migrated

```text
Pin written as 19-trixie.
```

Renovate Postgres dep identity\: depName postgres\, datasource docker\, tag \<major\>\-trixie

Lighthouse\.EndToEndTests\/perf\/README\.md\:47

Producer

Migrated

```text
Pin written as 19-trixie.
```

##### Not applicable

architectural_tests

```text
No dependency, boundary or ownership law of the code is reachable: config pins and Renovate rules only.
```

contract_tests

```text
Producer pins and the Renovate config change in the same commit of one repository; the slice oracle feeds the real files to the real Renovate.
```

prefactoring

```text
Per file: renovate.json, appsettings.Development.json (JSON), ci_verifypostgres.yml, docker-compose.yml (YAML), Create-Migration.ps1 (script, no types), perf/README.md and configuration.md (prose) hold no type; PostgresContainerFixture.cs holds one type (static class PostgresContainerFixture). No split-now move.
```

##### Boundaries

```text
Renovate run over the repository files (the maintainer receives its PR)
```

###### Driven ports

None.

```text
renovate.json rules and managers read the pin files; pin files depend on nothing; the chart values stay the source of the major
```

###### Failures

####### B1

```text
Docker Hub unreachable or rate limited, or lookup returns no update
```

Indeterminate

```text
Oracle reports setup_failed, never a pass
```

##### Observations

```text
Renovate extract: per file, the postgres deps with currentValue, datasource, depType
```

dep\-list

```text
future Renovate behaviour changes
```

```text
Renovate lookup with pins rewound one major: per dep newValue and branchName, and the number of branches returned
```

update\-list

```text
release age: a local run without a registry token sees no releaseTimestamp; Docker Hub retagging after the run
```

##### Equality

None.

##### Constructors

None.

##### Laws

###### L1

```text
Every Renovate-extracted postgres dep except the chart upgrade source has the tag of chart postgresql.image, and the set of files yielding one is exactly: chart/values.yaml, chart/values-enterprise.yaml, ci_verifypostgres.yml, PostgresContainerFixture.cs, appsettings.Development.json, Create-Migration.ps1, examples/postgres/docker-compose.yml, perf/README.md.
```

Invariant

Infrastructure

renovate\.json

###### Treatment

Finite

###### Cases

```text
candidate tree, extract mode
```

```text
The pin set is a closed list of eight files.
```

###### Evidence

None.

###### L2

```text
When the newest Postgres major is one above the pins, every bundled-major pin gets one update to the same tag and all land on one branch (one PR). One tag has one release age by construction, so the age is shared without being compared.
```

Algebraic

Infrastructure

renovate\.json

###### Treatment

Finite

###### Cases

```text
pins rewound to 18-trixie, lookup mode
```

```text
falsifier: one pin left on -alpine gives a different tag
```

```text
One real registry lookup; the domain is the closed pin list against the real Docker Hub tags.
```

###### Evidence

None.

##### Refuted

None.

##### Claims

None.

##### States

None.

##### Models

None.

##### Closure

```text
Next major as one Renovate PR
```

Safety

Pass

DesignedNotBuilt

```text
No pin outside the one tag; extract oracle
```

###### Evidence

None.

```text
Next major as one Renovate PR
```

Inhabitation

Pass

DesignedNotBuilt

```text
Rewound lookup builds the grouped update set
```

###### Evidence

None.

```text
Next major as one Renovate PR
```

PublicReachability

Pass

DesignedNotBuilt

```text
Renovate run on the repository files is the maintainer-facing producer of the PR
```

###### Evidence

None.

##### Risks

###### Y1

Stressor

```text
Negates: Renovate judges age per tag timestamp. Renovate changes age or grouping semantics
```

```text
One tag string across pins
```

```text
A split PR the maintainer merges together
```

```text
A pin silently left behind
```

```text
Oracle rerun on a Renovate upgrade shows it
```

maintainer

###### Y2

SinglePointOfFailure

```text
Docker Hub availability for the lookup oracle
```

```text
Extract-mode half is offline
```

```text
Lookup half indeterminate
```

```text
Reporting pass without a lookup
```

```text
Host reruns later
```

host

###### Y3

Stressor

```text
Negates: only postgres in examples gets tracked. The examples disable rule misses a dep
```

```text
Postgres tracked
```

```text
Extra example PR
```

```text
Automerged change to an example image nobody reviewed
```

```text
Extract output lists every examples dep; oracle asserts only postgres is enabled there
```

nw\-acceptance\-designer

##### Architectural tests

None.

##### Contract tests

None.

### S3

#### Targets

None.

chart\/tests\/upgrade\-path\/backup\-restore\.sh

#### Verification

```text
bash -c 'kind get clusters | grep -qx upgrade-path-backup || kind create cluster --name upgrade-path-backup; chart/tests/upgrade-path/backup-restore.sh upgrade-path-backup'
```

#### Supports

chart\/tests\/acceptance\/backup\-restore\-across\-postgres\-major\.feature

None.

None.

#### Public oracle

```text
On chart 0.1.26 with data and marker A, POST backup and download it; write marker B; helm upgrade to the new chart; POST restore with that file; then on 19 POST backup, write marker C, POST restore
```

```text
Both restores Completed; after the first, marker A and backup-time row counts present and marker B absent; after the second, marker C absent and the 19 backup state present
```

```text
A restore that fails, or does not replace data (marker B or C still present), turns it red
```

##### Promises

P2

#### Prefactoring

None.

#### Records

##### Decisions

```text
Observation slice: drive the real HTTP API (api/latest/database-management backup, backup/{id}, restore, operations/{id}) through kubectl port-forward to the API service and curl, chart auth off (oidc.enabled false), same encryption key on both charts. Scenarios live in a new chart/tests/upgrade-path/backup-restore.sh that sources run.sh helpers, with its scenario text in a new feature file; run.sh and the 6131 feature stay S1-owned.
```

```text
Restore must be shown to replace data: a marker written after the backup must be gone after the restore, and the backup-time marker present.
```

##### Constraints

None.

##### Reuse

None.

##### Impact

None.

##### Agreement

Backup artifact\: zip holding a pg\_dump custom\-format dump

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DatabaseManagement\/PostgresDatabaseManagementProvider\.cs\:103

Producer

UnchangedCompatible

```text
pg_dump 19 client against a Postgres 18 server on the 0.1.26 chart.
```

Backup artifact\: zip holding a pg\_dump custom\-format dump

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DatabaseManagement\/PostgresDatabaseManagementProvider\.cs\:159

Consumer

UnchangedCompatible

```text
pg_restore 19 into Postgres 19 after drop and create; expected compatible, observed by the oracle.
```

##### Not applicable

reuse

```text
No production target: the existing backup and restore (PostgresDatabaseManagementProvider) is observed, not changed; a failure stops the host before any target is added.
```

impact

```text
No production target.
```

prefactoring

```text
No production file touched.
```

architectural_tests

```text
No code changes, so no layering or ownership law is reachable.
```

##### Boundaries

```text
Lighthouse HTTP API api/latest/database-management (backup, backup/{id}, restore, operations/{id})
```

###### Driven ports

None.

```text
DatabaseManagementController -> DatabaseManagementService -> PostgresDatabaseManagementProvider -> pg_dump, pg_restore, psql -> bundled Postgres
```

###### Failures

####### B2

```text
pg_dump client older than the server (image.tag pinned to a release built before Postgres 19 clients)
```

Refusal

```text
Backup operation Failed with the pg_dump server version mismatch message; no artifact
```

####### B3

```text
pg_restore fails on the 18-chart dump
```

Refusal

```text
Restore operation Failed; host stops and asks the maintainer before any fix
```

##### Observations

```text
Database operation status from operations/{id} (Completed or Failed with message)
```

operation\-status

```text
partial restore that still reports Completed, hence the row checks
```

##### Equality

None.

##### Constructors

None.

##### Laws

###### L3

```text
Restoring on the 19 chart a backup taken on the 18 chart yields the backup-time database state (equality by row counts and marker) and removes rows written after the backup.
```

RoundTrip

Adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DatabaseManagement\/PostgresDatabaseManagementProvider\.cs

###### Treatment

Finite

###### Cases

```text
18 backup restored into 19
```

```text
Finite real-cluster cases: the observation is a real kind cluster, volume and Postgres images, not a broad generated domain.
```

###### Evidence

None.

###### L4

```text
On the 19 chart, backup then change then restore returns to the backup-time state.
```

RoundTrip

Adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DatabaseManagement\/PostgresDatabaseManagementProvider\.cs

###### Treatment

Finite

###### Cases

```text
fresh 19 backup and restore
```

```text
Finite real-cluster cases: the observation is a real kind cluster, volume and Postgres images, not a broad generated domain.
```

###### Evidence

None.

##### Refuted

None.

##### Claims

None.

##### States

Unknown

```text
Backups from app releases whose image carried pg_dump 18, restored into 19: expected to work (newer pg_restore reads older dumps), unobserved
```

maintainer

##### Models

None.

##### Closure

```text
Backup and restore across 18 to 19
```

Inhabitation

Pass

Indeterminate

```text
Code exists (pg_dump 19 in app image 26.11.28.7 probed; E2E passed on PG19) but the 18-chart backup into the 19 chart is not yet observed
```

###### Evidence

None.

```text
Backup and restore across 18 to 19
```

PublicReachability

Pass

Indeterminate

```text
HTTP API through port-forward on both charts
```

###### Evidence

None.

##### Risks

###### Y4

Stressor

```text
Negates: the app pg_dump is at least the server major. Operator pins image.tag to an older release with the chart on 19
```

```text
Database untouched
```

```text
Backup refused loudly
```

```text
Silent or partial backup
```

```text
Unobserved for old app tags; candidate for a kubernetes.md note
```

maintainer

##### Architectural tests

None.

##### Contract tests

###### T1

```text
A backup written on the 18 chart restores on the 19 chart
```

Backup artifact\: zip holding a pg\_dump custom\-format dump

POST backup on chart 0\.1\.26 \(Postgres 18\)

POST restore on the new chart \(Postgres 19\)

```text
Restore operation Completed; backup-time marker and row counts present; post-backup marker absent
```

chart\/tests\/upgrade\-path\/backup\-restore\.sh

```text
bash -c 'kind get clusters | grep -qx upgrade-path-backup || kind create cluster --name upgrade-path-backup; chart/tests/upgrade-path/backup-restore.sh upgrade-path-backup'
```

## ADRs

None.
