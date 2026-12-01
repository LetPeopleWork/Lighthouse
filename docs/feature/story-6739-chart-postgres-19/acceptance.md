# Acceptance brief: story\-6739\-chart\-postgres\-19

## Slices

### S1

##### Covers

P1

```text
Operator with Lighthouse data and a marker row on the previous chart release (PostgreSQL 18) runs a plain helm upgrade to the new chart with the same values
```

```text
Bundled database Ready on PostgreSQL 19 on the new 19 copy, every Lighthouse table row count and the marker as before, Lighthouse ready, the 18 copy kept beside it and nothing else on the volume, database credentials unchanged
```

```text
Operator finds Lighthouse back on PostgreSQL 19 with all their data
```

##### Disposition

Tested

chart\/tests\/upgrade\-path\/run\.sh

upgrade\_plain\_helm\_upgrade\_keeps\_every\_row

```text
A 19 copy whose row contents changed while every table count stayed the same
```

###### Obligations



##### Covers

P1

```text
Operator upgrades from the previous chart release with helm upgrade --reset-then-reuse-values
```

```text
Bundled database Ready on PostgreSQL 19 with every row count and the marker as before, and the 19 copy noted as upgraded from 18
```

```text
Operators who reuse their values the recommended way get their data on PostgreSQL 19
```

##### Disposition

Tested

chart\/tests\/upgrade\-path\/run\.sh

upgrade\_with\_reset\_then\_reuse\_values\_keeps\_every\_row

```text
Data carried across while a stray extra copy is left on the volume, which this case does not list
```

###### Obligations


##### Covers

P1

```text
The chart is rendered with its defaults, with the enterprise values file, with the upgrade setting missing as in values of older charts, and its install notes with database images of major 18 and 19
```

```text
Database and upgrade step run postgres:19-trixie, upgrade source postgres:18-trixie, the missing setting falls back to postgres:18-trixie, the notes say behind for 18 and stay quiet for 19
```

```text
Operator gets a matched PostgreSQL 19 and 18 image pair whichever values they render with, and is told when their database is still behind
```

##### Disposition

Tested

chart\/tests\/unit\/postgres\-upgrade\_test\.yaml

by default the upgrade source is Postgres 18 and the upgrade runs the Postgres 19 image the database runs

```text
A mirrored upgrade-source image on another Debian release that the operator sets themselves
```

###### Obligations




##### Covers

P1

```text
After the upgrade and a row written on PostgreSQL 19, operator runs helm rollback to the previous chart release
```

```text
Database Ready on PostgreSQL 18 on the kept 18 copy, marker present, the row written on 19 absent, one warning line naming the newer 19 copy and that its writes are not in this database
```

```text
Operator can roll back one chart release and gets their pre-upgrade data, told what is missing
```

##### Disposition

Tested

chart\/tests\/upgrade\-path\/run\.sh

rollback\_starts\_18\_on\_pre\_upgrade\_data

```text
A warning line that names the newer copy but words the remedy differently
```

###### Obligations



##### Covers

P1

```text
Operator runs helm upgrade --reuse-values to the new chart and sets only the database image to PostgreSQL 19, keeping the previous release's PostgreSQL 17 upgrade source
```

```text
Database not Ready and retrying, one refusal line saying the upgrade source did not provide the PostgreSQL 18 programs and to set postgresql.upgrade.image to an 18 image, every file on the volume unchanged
```

```text
Operator is told exactly which value to fix and loses nothing
```

##### Disposition

Tested

chart\/tests\/upgrade\-path\/run\.sh

reused\_older\_upgrade\_source\_refuses\_and\_touches\_nothing

```text
The same refusal reached for another cause that also lacks the 18 programs, such as an 18 source image without its server program
```

###### Obligations


##### Covers

P1

```text
Operator upgrades to the new chart with an upgrade-source image built on another operating system than the PostgreSQL 19 image
```

```text
Database not Ready, one refusal line saying the PostgreSQL 18 programs cannot run beside the PostgreSQL 19 image, every file on the volume unchanged
```

```text
Operator is told the image pair does not match before any data is touched
```

##### Disposition

Tested

chart\/tests\/upgrade\-path\/run\.sh

foreign\_upgrade\_source\_refuses\_and\_touches\_nothing

```text
A refusal naming the right majors but suggesting an image tag on the wrong Debian release
```

###### Obligations

None.

##### Covers

P1

```text
Operator installs the new chart on an empty cluster
```

```text
Database Ready on PostgreSQL 19, Lighthouse ready, log says nothing to upgrade, volume holds a single copy
```

```text
New operators start directly on PostgreSQL 19
```

##### Disposition

Tested

chart\/tests\/upgrade\-path\/run\.sh

fresh\_install\_starts\_19\_without\_upgrading

```text
A fresh install that still pulls the unused 18 upgrade-source image on every start
```

###### Obligations

None.

##### Covers

P1

```text
A GitOps tool renders the new chart and applies the manifests over an install of the previous chart release holding data
```

```text
Bundled database Ready on PostgreSQL 19 with every row count and the marker as before, and the 19 copy noted as upgraded from 18
```

```text
Operators who deploy through GitOps get their data on PostgreSQL 19
```

##### Disposition

Tested

chart\/tests\/upgrade\-path\/run\.sh

upgrade\_by\_rendered\_manifests\_keeps\_every\_row

```text
Data carried across while a stray extra copy is left on the volume, which this case does not list
```

###### Obligations


### S2

##### Covers

P3

```text
Renovate (renovate@45.6.4, platform local) extracts the candidate tree
```

```text
Postgres images are extracted from exactly chart/values.yaml, chart/values-enterprise.yaml, ci_verifypostgres.yml, PostgresContainerFixture.cs, appsettings.Development.json, Create-Migration.ps1, examples/postgres/docker-compose.yml and the perf README
```

```text
No Postgres pin is invisible to Renovate, so none stays behind when the next major arrives
```

##### Disposition

Tested

tests\/platform\/renovate\-postgres\/one\-pr\-per\-major\.sh

Renovate reads Postgres images from exactly the eight pin files

```text
a ninth stray file also yields a pin is refused, but a pin file whose image is read twice by two managers would still pass
```

###### Obligations


##### Covers

P3

```text
Renovate extracts the candidate tree
```

```text
Every extracted Postgres pin except the chart upgrade source has exactly the chart's postgresql.image tag (<major>-trixie)
```

```text
All pins ripen together because they share one tag string
```

##### Disposition

Tested

tests\/platform\/renovate\-postgres\/one\-pr\-per\-major\.sh

Every pin Renovate reads carries the tag the chart ships

```text
a pin on the right major but another variant such as -alpine is refused; a pin with a minor like 19.0-trixie is refused too, but a pin file Renovate does not read at all would still pass here
```

###### Obligations


##### Covers

P3

```text
Renovate looks up the candidate with every pin on the bundled major rewound one major, against real Docker Hub tags
```

```text
Each of the eight pins gets exactly one update, to the chart tag; a pin left on -alpine gets another tag and is refused
```

```text
The next major moves every pin to the same new tag
```

##### Disposition

Tested

tests\/platform\/renovate\-postgres\/one\-pr\-per\-major\.sh

With the pins one major behind\, every pin gets one update to the chart tag

```text
a pin whose tracking was lost is refused by the file check instead; an upgrade-source pin offered a major update is not judged here
```

###### Obligations



##### Covers

P3

```text
Renovate looks up the rewound pins
```

```text
All pin updates carry one readiness state and one branch name, and Renovate opens one branch
```

```text
The maintainer reviews one Postgres pull request, opened once every pin is ready
```

##### Disposition

Tested

tests\/platform\/renovate\-postgres\/one\-pr\-per\-major\.sh

The updates open as one branch

```text
pins missing from the lookup (the file check owns that); release timestamps are not compared because Renovate 45.6.4 reports none for docker tags, so tag equality carries ripening
```

###### Obligations


##### Covers

P3

```text
Renovate looks up the rewound pins over the candidate examples folder
```

```text
Renovate reads the other example images and offers no update for any of them
```

```text
Tracking the example Postgres opens no unreviewed update for other example images
```

##### Disposition

Tested

tests\/platform\/renovate\-postgres\/one\-pr\-per\-major\.sh

Renovate offers updates for no other image in the examples

```text
an example image Renovate reads but updates only after a later config change; a lookup that returns nothing is setup_failed, not this
```

###### Obligations


### S3

##### Covers

P2

```text
On the previous chart release with data and a marker, the operator takes a backup in Settings > Database Management and downloads it, changes some row contents and writes one more table, upgrades the chart to Postgres 19 and restores the downloaded backup
```

```text
The restore completes; the marker, a fingerprint of every bulk row's content and every table's row count are as at backup time; the table written after the backup is gone
```

```text
The operator keeps their data when restoring a pre-upgrade backup into the upgraded database
```

##### Disposition

Tested

chart\/tests\/upgrade\-path\/backup\-restore\.sh

backup\_from\_the\_18\_chart\_restores\_into\_the\_19\_chart\_and\_replaces\_later\_writes

```text
A skipped or partial restore is caught by the content fingerprint, marker, counts and the absent table (a no-op restore turned it red on the fingerprint). Not caught: damage to data outside the bulk and marker tables
```

###### Obligations



##### Covers

P2

```text
On the upgraded chart with data and a marker, the operator takes a fresh backup, changes some row contents, writes one more table and restores the backup
```

```text
The restore completes; the marker, the content fingerprint and every table's row count are as at backup time; the table written after the backup is gone
```

```text
Backup and restore keep working on the Postgres 19 database
```

##### Disposition

Tested

chart\/tests\/upgrade\-path\/backup\-restore\.sh

fresh\_backup\_and\_restore\_on\_the\_19\_chart\_return\_to\_the\_backup\_state

```text
A skipped or partial restore is caught by the fingerprint, marker, counts and absent table. Not caught: damage to data outside the bulk and marker tables
```

###### Obligations


##### Covers

P2

```text
The operator pins an app image older than Postgres 19 clients on the 19 chart and takes a backup
```

```text
The backup is refused loudly and the database is untouched
```

```text
The operator is told the backup cannot run instead of getting a partial backup
```

##### Disposition

NotTested

```text
Needs an older released app image pinned on the chart; the design names this risk as unobserved and a candidate for a Kubernetes docs note
```

maintainer

## Expectations

### Rows

#### E1

##### Promises

P1

```text
After helm upgrade to the new chart release, the bundled database runs PostgreSQL major 19 (postgres:19-trixie), the rows and settings the operator had on 18 are still there, and the application starts and serves normally.
```

```text
An oracle on a fixture or rendered chart does not show a real 18 volume being carried onto 19, nor the app starting against it; data survival depends on the upgrade mechanism the operator actually runs.
```

None.

None.

None.

#### E2

##### Promises

P2

```text
An operator can take a backup on the 18 chart and restore it into the 19 chart database with the data intact, and backup and restore keep working on a database already running 19.
```

```text
Version-string or manifest checks do not show a dump from 18 actually restoring, nor a fresh backup/restore round trip on 19 with real data.
```

None.

None.

None.

#### E3

##### Promises

P3

```text
When the next PostgreSQL major is released, the maintainer sees one single Renovate pull request that moves every pin together (chart, CI, test fixture, development config, examples, perf README), and no new CI guard check appears.
```

```text
Renovate grouping behaviour and its timing (opened only once all pins are ready) cannot be seen from the current files; a static pin list cannot show a pin missed or a split into several PRs, and absence of a guard is only partly observable.
```

None.

None.

None.

### Waivers

#### E3

```text
Maintainer (Benjamin Huser-Berta), 2026-12-01, in chat: 'waive e3, go on'
```

```text
2026-12-01T09:49:52Z
```

```text
The examiner's sandbox has no Renovate and refuses to fetch it, so it could not observe the one-update grouping; an observation gap, not a failed promise.
```

```text
Host run of the approved S2 oracle tests/platform/renovate-postgres/one-pr-per-major.sh (renovate@45.6.4, platform local, Docker Hub lookups) at 59dfed0f0: exit 0, 'renovate-postgres summary: observed=5 assertions_failed=0 setup_failed=0'; renovate-config-validator --strict exit 0; the examiner itself observed the 19-trixie pins and no new CI guard (O1).
```

## Charter

None.

## Examination

### E1

met

#### Observations

```text
Static scan of candidate: chart/values.yaml postgresql.image=postgres:19-trixie (upgrade.image 18-trixie); helm template renders it. PostgresContainerFixture.cs, ci_verifypostgres.yml, appsettings.Development.json, Create-Migration.ps1, perf README, examples/postgres/docker-compose.yml all pin postgres:19-trixie; no -alpine pin in these. renovate.json: Postgres group, regex manager matches -trixie, covers perf README and values-enterprise.yaml, examples/** disabled except postgres. Only one workflow line changed under .github (ci_verifypostgres.yml); no new guard workflow seen. Renovate not installed here, so grouping/lookup/one-branch/timing NOT observed by me.
```

```text
I ran the committed kind harnesses on a fresh kind cluster myself. backup-restore.sh: both scenarios passed (18-chart backup restored into 19 chart replacing later writes, 86 s; fresh backup/restore on 19 chart, 39 s); summary observed=2 assertions_failed=0 setup_failed=0. run.sh happy upgrade_plain_helm_upgrade_keeps_every_row and kept_copy_holds_pre_upgrade_rows: both passed, observed=2 assertions_failed=0 setup_failed=0. Real 0.1.26 volume with marker, plain helm upgrade, 19 server, rows kept, kept pgdata-18 copy. Falsifier not independently tried.
```

### E2

met

#### Observations

```text
I ran the committed kind harnesses on a fresh kind cluster myself. backup-restore.sh: both scenarios passed (18-chart backup restored into 19 chart replacing later writes, 86 s; fresh backup/restore on 19 chart, 39 s); summary observed=2 assertions_failed=0 setup_failed=0. run.sh happy upgrade_plain_helm_upgrade_keeps_every_row and kept_copy_holds_pre_upgrade_rows: both passed, observed=2 assertions_failed=0 setup_failed=0. Real 0.1.26 volume with marker, plain helm upgrade, 19 server, rows kept, kept pgdata-18 copy. Falsifier not independently tried.
```

### E3

unmet

#### Observations

```text
Static scan of candidate: chart/values.yaml postgresql.image=postgres:19-trixie (upgrade.image 18-trixie); helm template renders it. PostgresContainerFixture.cs, ci_verifypostgres.yml, appsettings.Development.json, Create-Migration.ps1, perf README, examples/postgres/docker-compose.yml all pin postgres:19-trixie; no -alpine pin in these. renovate.json: Postgres group, regex manager matches -trixie, covers perf README and values-enterprise.yaml, examples/** disabled except postgres. Only one workflow line changed under .github (ci_verifypostgres.yml); no new guard workflow seen. Renovate not installed here, so grouping/lookup/one-branch/timing NOT observed by me.
```

observation_gap

#### Waiver

None.
