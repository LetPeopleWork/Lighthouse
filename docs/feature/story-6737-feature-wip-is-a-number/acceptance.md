# Acceptance brief: story\-6737\-feature\-wip\-is\-a\-number

## Slices

### S1

##### Covers

P1

```text
A Team holding a Feature WIP of 2 is saved asking for 0, and again asking for -1
```

```text
The save is refused for its Feature WIP; the Team and its forecasting inputs still hold 2
```

```text
A Feature WIP below 1 is never stored; the Team keeps the number it had
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Forecasting\/FeatureWipIsANumberTest\.cs

FeatureWipIsANumberTest\.A\_save\_asking\_for\_a\_Feature\_WIP\_below\_1\_is\_refused\_and\_changes\_nothing

```text
a refusal that still writes the Team column through the controller; the wire save row reads the settings back
```

###### Obligations





##### Covers

P1

```text
A Team holding a Feature WIP of 2 is saved asking for 1, 2, 3 and the largest whole number
```

```text
Each save is accepted and the Team's forecasting inputs hold the number asked for
```

```text
Any whole number of at least 1 is kept as given
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Forecasting\/FeatureWipIsANumberTest\.cs

FeatureWipIsANumberTest\.A\_save\_asking\_for\_a\_Feature\_WIP\_of\_at\_least\_1\_keeps\_it

```text
a rule refusing only values above a ceiling; none is promised
```

###### Obligations





##### Covers

P1

```text
A new Team is created asking for a Feature WIP of 0
```

```text
The create is refused for its Feature WIP and no Team is created
```

```text
A Team cannot be created with a Feature WIP below 1
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Forecasting\/FeatureWipIsANumberTest\.cs

FeatureWipIsANumberTest\.Creating\_a\_Team\_with\_a\_Feature\_WIP\_of\_0\_is\_refused\_and\_creates\_no\_Team

```text
a controller that creates the Team despite the refused staging; the wire create row covers it
```

###### Obligations


##### Covers

P1

```text
The Team settings are saved over the API with featureWIP 0 for a Team holding 2
```

```text
Answered 400 with code team-feature-wip-refused; the settings still read featureWIP 2
```

```text
The settings page shows the save error and nothing was saved
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Forecasting\/FeatureWipWireContractTest\.cs

FeatureWipWireContractTest\.Saving\_a\_Feature\_WIP\_of\_0\_is\_answered\_400\_with\_its\_code\_and\_saves\_nothing

```text
any detail wording; the message text is deliberately not pinned
```

###### Obligations


##### Covers

P1

```text
A Team is created over the API with featureWIP 0
```

```text
Answered 400 with code team-feature-wip-refused; the Teams list still holds only the existing Team
```

```text
The create wizard shows the error and no Team appears
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Forecasting\/FeatureWipWireContractTest\.cs

FeatureWipWireContractTest\.Creating\_a\_Team\_with\_a\_Feature\_WIP\_of\_0\_is\_answered\_400\_with\_its\_code\_and\_creates\_no\_Team

```text
any detail wording; the message text is deliberately not pinned
```

###### Obligations


##### Covers

P2

```text
A Team's metrics are refreshed: Feature WIP 1 set to adjust itself with 3 Features in progress, Feature WIP 2 set to adjust itself with none in progress, Feature WIP 2 not set to adjust with 3 in progress
```

```text
The Team and its forecasting inputs keep 1, 2 and 2
```

```text
A refresh never changes the Feature WIP a person set
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Forecasting\/FeatureWipIsANumberTest\.cs

FeatureWipIsANumberTest\.A\_refresh\_keeps\_the\_Feature\_WIP\_whatever\_the\_old\_auto\_adjust\_setting\_and\_the\_Features\_in\_progress

```text
an adjust that only lowers the value; 3 above 1 makes the current adjust visible
```

###### Obligations




##### Covers

P2

```text
The Team settings are saved over the API still sending automaticallyAdjustFeatureWIP true
```

```text
Answered 200; the settings then read automaticallyAdjustFeatureWIP false
```

```text
Existing CLI and MCP clients keep saving, and no Team adjusts itself
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Forecasting\/FeatureWipWireContractTest\.cs

FeatureWipWireContractTest\.A\_save\_still\_sending\_the\_old\_auto\_adjust\_field\_as\_true\_is\_saved\_and\_reads\_it\_as\_false

```text
the column stored true while the GET answers false; the refresh and upgrade rows cover the column
```

###### Obligations



##### Covers

P2

```text
The Team settings are saved over the API leaving out automaticallyAdjustFeatureWIP, with featureWIP 3
```

```text
Answered 200; the settings then read featureWIP 3
```

```text
New clients need not send the old field
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Forecasting\/FeatureWipWireContractTest\.cs

FeatureWipWireContractTest\.A\_save\_leaving\_out\_the\_old\_auto\_adjust\_field\_is\_saved

```text
none known
```

###### Obligations



##### Covers

P3

```text
A SQLite database of the previous release holds Teams and forecasting inputs with Feature WIP 0, 1 and an auto-adjusted 4, then this release upgrades it
```

```text
Both tables read 1, 1, 4 and the auto-adjust false for every Team; the columns are still there
```

```text
After the upgrade no Team has a Feature WIP below 1, the auto-adjusted Team keeps 4, and forecasts do not change
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/FeatureWipUpgradeMigrationTests\.cs

FeatureWipUpgradeMigrationTests\.On\_Sqlite\_the\_upgrade\_makes\_every\_Feature\_WIP\_at\_least\_1\_and\_switches\_the\_auto\_adjust\_off

```text
a migration that also changes other capacity columns; not observed
```

###### Obligations





##### Covers

P3

```text
The same previous-release rows on Postgres, then this release upgrades it
```

```text
Both tables read 1, 1, 4 and the auto-adjust false for every Team; the columns are still there
```

```text
The upgrade behaves the same on Postgres
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/FeatureWipUpgradeMigrationTests\.cs

FeatureWipUpgradeMigrationTests\.On\_Postgres\_the\_upgrade\_makes\_every\_Feature\_WIP\_at\_least\_1\_and\_switches\_the\_auto\_adjust\_off

```text
a migration that also changes other capacity columns; not observed
```

###### Obligations





##### Covers

P4

```text
A Team's Flow Metrics settings with Feature WIP 2 are shown on an instance that calls Features Outcome and WIP Load
```

```text
One number field labelled Outcome Load showing 2 with a least value of 1, and no checkbox naming Outcome or adjusting
```

```text
The settings show only the Feature WIP number, in the instance's own words
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/BaseSettings\/FlowMetricsConfigurationComponent\.test\.tsx

FlowMetricsConfigurationComponent \> Feature WIP Configuration \> shows a Team\'s Feature WIP as one whole number of at least 1 in the instance\'s own terms\, with no checkbox for it

```text
a checkbox labelled with neither term nor adjusting; the design has none
```

###### Obligations

None.

##### Covers

P4

```text
A Team's settings show Feature WIP 2 and 5 is typed into it
```

```text
The change is passed on as featureWIP 5
```

```text
Typing a number changes the Team's Feature WIP
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/BaseSettings\/FlowMetricsConfigurationComponent\.test\.tsx

FlowMetricsConfigurationComponent \> Feature WIP Configuration \> passes a typed Feature WIP on as a whole number

```text
none known
```

###### Obligations

None.

##### Covers

P4

```text
Flow Metrics settings that are not a Team's are shown
```

```text
No Feature WIP field is shown
```

```text
Portfolio settings carry no Feature WIP
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/BaseSettings\/FlowMetricsConfigurationComponent\.test\.tsx

FlowMetricsConfigurationComponent \> Feature WIP Configuration \> shows no Feature WIP when the settings are not a Team\'s

```text
a field under another label; the label is what the user reads
```

###### Obligations

None.

##### Covers

P3

```text
A Team the previous release stored with Feature WIP -1, 0, 1 or 3 in its own column and no forecasting inputs; this release starts
```

```text
Its forecasting inputs read 1, 1, 1 and 3
```

```text
A Team's forecast never takes on fewer than 1 Feature at once, and a valid number is kept
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Forecasting\/FeatureWipIsANumberTest\.cs

FeatureWipIsANumberTest\.A\_Team\_whose\_own\_column\_holds\_a\_Feature\_WIP\_below\_1\_forecasts\_with\_1\_after\_the\_next\_start

```text
a carry-over that maps only 0 and keeps negatives; -1 rules it out
```

###### Obligations





##### Covers

P3

```text
A Team holding Feature WIP 2 whose own column a rolled-back release then wrote as 0; this release starts
```

```text
Its forecasting inputs read 1
```

```text
Rolling back and forward again never leaves a Team with a Feature WIP below 1
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Forecasting\/FeatureWipIsANumberTest\.cs

FeatureWipIsANumberTest\.A\_Feature\_WIP\_of\_0\_written\_by\_a\_rolled\_back\_release\_reads\_1\_after\_the\_next\_start

```text
a start that ignores the column and keeps 2; the expected 1 rules it out
```

###### Obligations


##### Covers

P3

```text
Every migration of both providers is checked for dropped or altered columns
```

```text
No FeatureWIP or AutomaticallyAdjustFeatureWIP column is dropped or altered
```

```text
The previous release still runs on an upgraded database
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ExpandOnlyMigrationGuardTest\.cs

ExpandOnlyMigrationGuardTest

```text
a data update that changes values beyond max(1, v); the upgrade rows observe the values
```

###### Obligations


##### Covers

P1

```text
The Forecasting, FlowMetrics and context-contract architecture checks run over every module
```

```text
Forecasting's Domain takes no Contracts, the API reaches Forecasting only through its Contracts, FlowMetrics does not reach Forecasting
```

```text
The rule has one owner, so save, create and forecast cannot disagree
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastingModuleBoundariesArchUnitTest\.cs

ForecastingModuleBoundariesArchUnitTest\, ForecastingDomainLayoutArchUnitTest\, FlowMetricsDoesNotReachForecastingArchUnitTest\, ContextContractsArchUnitTest

```text
a second owner of the least value inside Forecasting itself; left to review
```

###### Obligations


##### Covers

P1

```text
A Team is created through the wizard without touching Feature WIP
```

```text
The saved Team carries Feature WIP 1 and no auto-adjust field
```

```text
A new Team starts with a Feature WIP of 1
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateTeamWizard\.test\.tsx

CreateTeamWizard \> Step 4\: Name \& Create \> calls saveTeamSettings with assembled DTO on Create click

```text
a wizard default of 1 while the backend default stays 0; the defaults row names the shared value
```

###### Obligations

None.

##### Covers

P1

```text
The Team defaults the wizard uses are read
```

```text
The default Feature WIP is 1
```

```text
The wizard starts a new Team at a Feature WIP of 1
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateTeamWizard\.test\.tsx

CreateTeamWizard \> keeps the Team defaults the backend uses

```text
a wizard that ignores the default; the create row reads the saved value
```

###### Obligations

None.

##### Covers

P4

```text
A Team's metrics view is shown for a Team with Feature WIP 5, and for one with 1, while its stored settings still say it adjusts itself
```

```text
The view shows Feature WIP 5, and 1
```

```text
The metrics page always shows the Team's Feature WIP number
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamMetricsView\.test\.tsx

TeamMetricsView component \> shows a Team\'s Feature WIP of \%i whatever its stored settings still say about adjusting it

```text
a view that still hides a Feature WIP of 0; the design stores none below 1
```

###### Obligations

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
Every Team shows a Feature WIP that is a whole number of at least 1, 1 by default, and no control exists to switch Feature WIP off.
```

```text
Oracle does not see a Team created without stating a Feature WIP, or the value a user reads back on a fresh Team.
```

None.

None.

None.

#### E2

##### Promises

P1

```text
Creating or saving a Team with a Feature WIP of 0 or a negative number is refused with a 400 and the Team keeps its previous stored values (nothing is saved).
```

```text
Oracle may check the refusal alone and not that the stored Team is unchanged afterwards, nor the create path versus the save path.
```

None.

None.

None.

#### E3

##### Promises

P2

```text
After a refresh, a Team's Feature WIP is exactly what the user set; Lighthouse never changes it, even when the Team has automaticallyAdjustFeatureWIP true on the API.
```

```text
Oracle does not see a refresh against real work-item load where the old auto-adjust would have changed the number.
```

None.

None.

None.

#### E4

##### Promises

P2

```text
An existing client that sends or reads automaticallyAdjustFeatureWIP still gets accepted requests, and the value has no effect on the Team's Feature WIP.
```

```text
Oracle does not see older clients sending the field with both true and false values, nor whether the field still appears in responses.
```

None.

None.

None.

#### E5

##### Promises

P3

```text
After upgrade, a Team that auto-adjusted keeps the Feature WIP it was last given, and a Team stored with Feature WIP 0 (Use Feature WIP off) reads 1.
```

```text
Oracle does not see real pre-upgrade stored data of both kinds, only freshly created Teams.
```

None.

None.

None.

#### E6

##### Promises

P3

```text
After upgrade, forecasts for every existing Team give the same results as before.
```

```text
Oracle does not see a before/after forecast comparison on pre-upgrade data, especially for a Team that had Use Feature WIP off.
```

None.

None.

None.

#### E7

##### Promises

P4

```text
Team settings and the create wizard show Feature WIP as one number field labelled in the instance's own words for Feature and WIP, with no Use checkbox and no auto-adjust checkbox.
```

```text
Oracle does not see a renamed terminology setting or both screens together.
```

None.

None.

None.

#### E8

##### Promises

P4

```text
The Team metrics view and docs/teams/edit.md say nothing about auto-adjusting Feature WIP.
```

```text
Oracle does not see every visible mention across view states and docs, only a sampled phrase.
```

None.

None.

None.

### Waivers

#### E1

```text
Benjamin Huser-Berta (maintainer; recorded by Claude on his authorization of 2026-11-29)
```

```text
2026-11-29T15:34:32Z
```

```text
A fresh Team's default and the absence of an off-switch show only in the UI and on create, which the declared probes cannot reach.
```

```text
CreateTeamWizard.test.tsx pins the saved featureWIP to the literal 1 and no auto-adjust field; FlowMetricsConfigurationComponent.test.tsx shows one number field with min 1 and no checkbox; TeamTest pins a new Team's Feature WIP of 1.
```

#### E3

```text
Benjamin Huser-Berta (maintainer; recorded by Claude on his authorization of 2026-11-29)
```

```text
2026-11-29T15:34:32Z
```

```text
A refresh with real work in progress needs tracker data the examiner's fixture could not load.
```

```text
FeatureWipIsANumberTest refresh rows: auto-adjust true with 3 and with 0 Features in progress keep Feature WIP 1 and 2; auto-adjust false keeps 2.
```

#### E5

```text
Benjamin Huser-Berta (maintainer; recorded by Claude on his authorization of 2026-11-29)
```

```text
2026-11-29T15:34:33Z
```

```text
Pre-upgrade stored data is not reachable from the public surface.
```

```text
FeatureWipUpgradeMigrationTests runs the real upgrade on SQLite and Postgres over stored 0, 1 and an auto-adjusted 4 and reads 1, 1, 4 with the flag false in Teams and LeafCapacities.
```

#### E6

```text
Benjamin Huser-Berta (maintainer; recorded by Claude on his authorization of 2026-11-29)
```

```text
2026-11-29T15:34:33Z
```

```text
A before/after forecast comparison on pre-upgrade data is not reachable from the public surface.
```

```text
The forecast already read a stored 0 as 1 before this change, so lifting 0 to 1 changes no input; NumbersStayTheSame and the leaf-capacity forecast oracle stay green, and the full backend gate passed 16035/0.
```

#### E7

```text
Benjamin Huser-Berta (maintainer; recorded by Claude on his authorization of 2026-11-29)
```

```text
2026-11-29T15:34:33Z
```

```text
The rendered settings and wizard screens are not reachable through the declared probes.
```

```text
FlowMetricsConfigurationComponent.test.tsx renders the settings in custom terms (one number field, value, min 1, no checkbox); CreateTeamWizard.test.tsx covers the wizard's saved values; the examiner saw 52 and 594 of these tests pass.
```

#### E8

```text
Benjamin Huser-Berta (maintainer; recorded by Claude on his authorization of 2026-11-29)
```

```text
2026-11-29T15:34:34Z
```

```text
The Team metrics view text across states is not reachable through the declared probes.
```

```text
TeamMetricsView.test.tsx shows a Team's Feature WIP whatever the stored flag says; the whole-candidate review checked docs/teams/edit.md, portfolios/detail.md and concepts/howlighthouseforecasts.md carry no auto-adjust text, and the examiner saw no such wording in docs/teams/edit.md.
```

## Charter

None.

## Examination

### E1

unmet

#### Observations

```text
E1: no UI rendered and no Team created without stating a Feature WIP (featureWIP is a required wire field, create without it is a 400 deserialisation error); the fresh-Team default of 1 and the absence of an off-switch in the UI were not seen. Declared frontend-tests probe reports test names only.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer; recorded by Claude on his authorization of 2026-11-29)
```

```text
2026-11-29T15:34:32Z
```

```text
A fresh Team's default and the absence of an off-switch show only in the UI and on create, which the declared probes cannot reach.
```

```text
CreateTeamWizard.test.tsx pins the saved featureWIP to the literal 1 and no auto-adjust field; FlowMetricsConfigurationComponent.test.tsx shows one number field with min 1 and no checkbox; TeamTest pins a new Team's Feature WIP of 1.
```

### E2

met

#### Observations

```text
Own live backend on b5eb28704 (SQLite, Csv connection): POST and PUT with featureWIP 0 and -1 -> 400 'The Feature WIP cannot be saved'; Team list empty after refused creates; Team kept featureWIP 1 after refused PUTs; create with wip 1 -> 200.
```

### E3

unmet

#### Observations

```text
E3: restart refresh on my own backend ran, but my Csv fixture loaded 0 items (scanned=0), so no refresh under real Features-in-progress load was observed; POST /Teams/update-all answered 403. backend-tests probe reports test names, not stored values.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer; recorded by Claude on his authorization of 2026-11-29)
```

```text
2026-11-29T15:34:32Z
```

```text
A refresh with real work in progress needs tracker data the examiner's fixture could not load.
```

```text
FeatureWipIsANumberTest refresh rows: auto-adjust true with 3 and with 0 Features in progress keep Feature WIP 1 and 2; auto-adjust false keeps 2.
```

### E4

met

#### Observations

```text
Own live backend on b5eb28704: PUT featureWIP 3 with automaticallyAdjustFeatureWIP true -> 200 reads (3,false); with false -> 200 (3,false); field omitted wip 2 -> 200 (2,false); create sending flag true -> 200 reads false. Field still returned, no effect.
```

### E5

unmet

#### Observations

```text
E5/E6: no pre-upgrade stored data (Teams with 0 or an auto-adjusted value) and no before/after forecast comparison was reachable; backend-tests probe prints upgrade test names (SQLite/Postgres) but not stored values or forecast results; forecast-answers-compare needs a base revision.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer; recorded by Claude on his authorization of 2026-11-29)
```

```text
2026-11-29T15:34:33Z
```

```text
Pre-upgrade stored data is not reachable from the public surface.
```

```text
FeatureWipUpgradeMigrationTests runs the real upgrade on SQLite and Postgres over stored 0, 1 and an auto-adjusted 4 and reads 1, 1, 4 with the flag false in Teams and LeafCapacities.
```

### E6

unmet

#### Observations

```text
E5/E6: no pre-upgrade stored data (Teams with 0 or an auto-adjusted value) and no before/after forecast comparison was reachable; backend-tests probe prints upgrade test names (SQLite/Postgres) but not stored values or forecast results; forecast-answers-compare needs a base revision.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer; recorded by Claude on his authorization of 2026-11-29)
```

```text
2026-11-29T15:34:33Z
```

```text
A before/after forecast comparison on pre-upgrade data is not reachable from the public surface.
```

```text
The forecast already read a stored 0 as 1 before this change, so lifting 0 to 1 changes no input; NumbersStayTheSame and the leaf-capacity forecast oracle stay green, and the full backend gate passed 16035/0.
```

### E7

unmet

#### Observations

```text
E7/E8: frontend-tests probe printed passing test names for the settings component, wizard area and TeamMetricsView (594 tests) but no rendered text, wizard with renamed terms or metrics view states; docs/teams/edit.md read earlier has no auto-adjust wording but the metrics view text was not seen.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer; recorded by Claude on his authorization of 2026-11-29)
```

```text
2026-11-29T15:34:33Z
```

```text
The rendered settings and wizard screens are not reachable through the declared probes.
```

```text
FlowMetricsConfigurationComponent.test.tsx renders the settings in custom terms (one number field, value, min 1, no checkbox); CreateTeamWizard.test.tsx covers the wizard's saved values; the examiner saw 52 and 594 of these tests pass.
```

### E8

unmet

#### Observations

```text
E7/E8: frontend-tests probe printed passing test names for the settings component, wizard area and TeamMetricsView (594 tests) but no rendered text, wizard with renamed terms or metrics view states; docs/teams/edit.md read earlier has no auto-adjust wording but the metrics view text was not seen.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer; recorded by Claude on his authorization of 2026-11-29)
```

```text
2026-11-29T15:34:34Z
```

```text
The Team metrics view text across states is not reachable through the declared probes.
```

```text
TeamMetricsView.test.tsx shows a Team's Feature WIP whatever the stored flag says; the whole-candidate review checked docs/teams/edit.md, portfolios/detail.md and concepts/howlighthouseforecasts.md carry no auto-adjust text, and the examiner saw no such wording in docs/teams/edit.md.
```
