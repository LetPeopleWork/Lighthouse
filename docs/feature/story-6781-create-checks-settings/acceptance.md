# Acceptance brief: story\-6781\-create\-checks\-settings

## Slices

### S1

##### Covers

P1

```text
A new Team is created with otherwise valid settings and one spoiled setting: a forecast filter the rule service refuses, a blocked rule set it refuses, a stage rule it refuses, or a cycle time ending before it starts on a Premium license; the same settings are also saved on a stored Team
```

```text
Create answers 400 with exactly the text and shape the edit answers (the literal rule-set texts, or the end-state-after-start-state text) and the lifecycle never creates a Team
```

```text
The person creating a Team reads the same refusal they would read when editing it, and no Team appears
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamCreateChecksSettingsTest\.cs

RefuseANewTeamInTheWordsOfTheEdit\_WhenOneSettingIsOneTheEditRefuses

```text
Create refuses with a differently worded or differently shaped message, or refuses but still stores the Team
```

###### Obligations





##### Covers

P1

```text
A new Team is created with a staleness threshold of -1 or 366 days, or a blocked staleness threshold of -1 or 366 days, everything else valid
```

```text
Create answers 400 with the edit's text naming the field that is outside 0 to 365 days, and no Team is created
```

```text
The person sees which staleness field is out of range and no Team is created
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamCreateChecksSettingsTest\.cs

RefuseANewTeamInTheWordsOfTheEdit\_WhenAStalenessThresholdIsOutsideZeroTo365Days

```text
Create refuses only one of the two staleness fields, shortens the range on one side only, or names the wrong field
```

###### Obligations





##### Covers

P1

```text
A new Team is created with two spoiled settings at once: both staleness fields, blocked staleness with a forecast filter, a blocked rule set with a forecast filter, a cycle time with a blocked rule set, a refused stage rule with a parent field its stored connection lacks, a refused stage rule with a refused forecast filter, a too-short baseline with a staleness defect, or a refinement day that is no weekday with a staleness defect
```

```text
Create answers the refusal the edit answers first for the same settings (baseline, state mapping, refinement, staleness, owner-setting refusal, forecast filter, blocked rule set, stage rules, cycle time, in that order), with the edit's text and shape, and no Team is created
```

```text
The person gets the same first message in create as in edit, so fixing problems in order works in both
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamCreateChecksSettingsTest\.cs

AnswerTheFirstRefusalOfTheEditsOrder\_WhenSeveralSettingsAreRefused

```text
Create runs the same checks in another order, for example keeps the stage rule check before the owner-setting refusal, and names a different first problem than the edit
```

###### Obligations




##### Covers

P4

```text
A new Team is created with a repeated state mapping name and an out-of-range staleness threshold
```

```text
Create answers the duplicate state mapping refusal, as the edit does, and no Team is created
```

```text
Earlier checks of the edit still come first in create
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamCreateChecksSettingsTest\.cs

AnswerTheEarlierRefusalOfTheEdit\_WhenStateMappingsAndStalenessAreBothRefused

```text
The staleness check is placed before the state mapping check
```

###### Obligations


##### Covers

P4

```text
A new Team is created with staleness 0 and blocked staleness 365, or staleness 365 and blocked staleness 0
```

```text
The Team is created: 200 and the lifecycle creates it once
```

```text
A Team using the allowed ends of the range is created as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamCreateChecksSettingsTest\.cs

CreateTheTeam\_WhenAStalenessThresholdIsAtAnEndOfTheRange

```text
The range is shortened by one day at either end for either field
```

###### Obligations



##### Covers

P4

```text
A new Team is created with a forecast filter rule set and a blocked rule set that the rule services accept
```

```text
The Team is created and the lifecycle creates it once
```

```text
A Team with valid rule sets is created as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamCreateChecksSettingsTest\.cs

CreateTheTeam\_WhenTheRuleSetsAreOnesTheRuleServicesAccept

```text
Any non-empty rule set is refused
```

###### Obligations


##### Covers

P4

```text
A new Team is created on a free license with a cycle time ending before it starts
```

```text
The Team is created and the lifecycle creates it once
```

```text
A free-license create still skips the cycle time check as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamCreateChecksSettingsTest\.cs

CreateTheTeam\_WhenACycleTimeEndsBeforeItStartsWithoutAPremiumLicense

```text
The cycle time check also runs without a Premium license
```

###### Obligations


##### Covers

P4

```text
A new Team is created for a connection id that is not stored, naming an additional field as its own parent source
```

```text
The Team is created without failing, as today
```

```text
Create for an unknown connection answers as it does today
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamCreateChecksSettingsTest\.cs

CreateTheTeam\_WhenItsConnectionIsNotStoredAndItOwnsAFieldNoStoredConnectionHolds

```text
The new checks give the unknown connection a stand-in that lacks the field, so the owner-setting refusal now refuses
```

###### Obligations


##### Covers

P1

```text
A new Team is created for a connection id that is not stored, with a blocked rule set the service refuses
```

```text
Create answers 400 with the blocked rule set text, does not throw, and creates no Team
```

```text
A refused setting is shown even when the connection is unknown, instead of an error page
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamCreateChecksSettingsTest\.cs

RefuseANewTeamWithoutFailing\_WhenItsConnectionIsNotStoredAndItsBlockedRuleSetIsRefused

```text
Create throws on the missing connection, or ignores the rule set when the connection is unknown
```

###### Obligations


### S2

##### Covers

P2

```text
A Portfolio is created with a blocked rule set the blocked service refuses, and the same settings are sent as an edit
```

```text
Create answers 400 with the edit's text (Blocked rule set is invalid: ...), the same shape as the edit, and no Portfolio is stored; also when the connection id is not stored, without failing
```

```text
The user creating a Portfolio sees the same refusal an edit would show, and nothing is saved
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioCreateChecksSettingsTest\.cs

RefuseANewPortfolioInTheWordsOfTheEdit\_WhenItsBlockedRuleSetIsOneTheEditRefuses

```text
Create refuses with other words, or refuses but still stores the Portfolio, or throws for an unknown connection
```

###### Obligations



##### Covers

P2

```text
A Portfolio is created with staleness or blocked staleness of -1 or 366 days, and the same settings are sent as an edit
```

```text
Create answers 400 with the edit's staleness text, same shape as the edit, nothing stored
```

```text
The user sees the edit's range message when creating, and no Portfolio appears
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioCreateChecksSettingsTest\.cs

RefuseANewPortfolioInTheWordsOfTheEdit\_WhenAStalenessThresholdIsOutsideZeroTo365Days

```text
Only one of the two thresholds is checked, or a range off by one at 366 or -1 is let through, or the text drifts from the edit
```

###### Obligations



##### Covers

P4

```text
A Portfolio is created with two refused settings (staleness, blocked staleness, blocked rule set, parent field, baseline, state mappings in pairs)
```

```text
Create answers the first refusal in the edit's order, same text as the edit
```

```text
The user is told about the same problem first on create as on edit
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioCreateChecksSettingsTest\.cs

AnswerTheFirstRefusalOfTheEditsOrder\_WhenSeveralSettingsAreRefused

```text
Create runs the same checks in another order, e.g. the parent field refusal before the blocked rule set
```

###### Obligations


##### Covers

P4

```text
A Portfolio is created with staleness 0 or 365 and no rule set, a blocked rule set the service accepts, or an unstored connection id owning a field
```

```text
Create succeeds as today and stores the Portfolio once; an unknown connection id does not throw
```

```text
Valid settings still create the Portfolio
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioCreateChecksSettingsTest\.cs

CreateThePortfolio\_WhenAStalenessThresholdIsAtAnEndOfTheRange

```text
The check refuses at the range ends 0 or 365, refuses an omitted or valid rule set, or refuses where today nothing refuses for an unknown connection
```

###### Obligations




### S3

##### Covers

P3

```text
A Team create is refused with a plain sentence, a list of sentences, a problem description with a detail, an object with a message, or an empty list
```

```text
The message the caller receives is the sentence, the entries joined with a new line, the detail, the message, and for an empty list the plain request-failed text
```

```text
The words the server sent are the words the screen can show
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/RefusedCreateShowsServerWords\.test\.tsx

A refused create of a Team in the words the server sent reaches the caller

```text
A list body that still reads as the generic request-failed text, or entries joined with a space or a comma
```

###### Obligations







##### Covers

P3

```text
In the create wizard on Name and Create, the person presses Create and the server refuses with a plain sentence; then presses Create again
```

```text
The error box shows the sentence, the person stays on Name and Create with the name kept, and the box is gone while the second try runs
```

```text
The person reads why the create was refused, loses nothing typed, and the old refusal does not linger during the retry
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/RefusedCreateShowsServerWords\.test\.tsx

A refused create of a Team in the create wizard shows the sentence in the error box\, keeps the name and clears the box on the next try

```text
The box showing on the Configure step only; the name reset; a box that is not cleared when Create is pressed again
```

###### Obligations




##### Covers

P3

```text
In the create form of a new Team the autosave is refused with a problem description, then an input changes
```

```text
The error box shows the detail, the typed name stays, and the box is empty once an input changes
```

```text
The person sees why the new Team was not created and keeps what they typed
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/RefusedCreateShowsServerWords\.test\.tsx

A refused create of a Team in the create form shows the detail of a refused new Team\, keeps the fields and clears the box when an input changes

```text
No text shown, the fields reset, or the box left showing after an edit
```

###### Obligations



##### Covers

P3

```text
In the create form of a new Team a refused save is followed by a Retry that is still running
```

```text
The words of the refused save are gone while the next save runs
```

```text
The old refusal does not linger once the person tries again
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/RefusedCreateShowsServerWords\.test\.tsx

A refused create of a Team in the create form clears the words of a refused save when the next save starts

```text
A box that stays until an input changes
```

###### Obligations


##### Covers

P3

```text
A Team is cloned and the create is refused with a sentence
```

```text
The sentence shows in the form error box and the typed name stays
```

```text
A person cloning a Team sees why the copy was refused
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/RefusedCreateShowsServerWords\.test\.tsx

A refused create of a Team in the create form shows the words of a refused clone

```text
The refusal shown for a brand new Team only, with a clone treated as an edit
```

###### Obligations



##### Covers

P3

```text
An existing Team is edited and the update is refused with a 400
```

```text
No new refusal text appears in the form
```

```text
Editing behaves as it did before
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/RefusedCreateShowsServerWords\.test\.tsx

A refused create of a Team in the create form shows no new words when an existing Team is refused on an edit

```text
Refusal text shown on every refused save, edits included
```

###### Obligations



##### Covers

P3

```text
The create is refused by something other than the server, such as a lost connection
```

```text
No refusal text is made from it and the failure still reaches the caller
```

```text
A failure that is not the server's answer is not dressed up as one
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/RefusedCreateShowsServerWords\.test\.tsx

A refused create of a Team when something other than the server refused is not turned into words and reaches the caller

```text
The failure swallowed or shown as refusal text
```

###### Obligations



##### Covers

P3

```text
In the create wizard the server refuses the create with a list of two sentences
```

```text
Both sentences show in the error box, on separate lines, unchanged
```

```text
The person reads every reason the server gave
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/RefusedCreateShowsServerWords\.test\.tsx

A refused create of a Team in the create wizard shows each entry of a list on its own line

```text
Only the first entry shown, entries run together, or the generic request-failed text
```

###### Obligations



##### Covers

P3

```text
In the create wizard the server refuses the create with a problem description that has a detail
```

```text
The detail shows in the error box
```

```text
The person reads the server's reason, not a generic text
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/RefusedCreateShowsServerWords\.test\.tsx

A refused create of a Team in the create wizard shows the detail of a problem description

```text
The title or generic text shown instead of the detail
```

###### Obligations



##### Covers

P3

```text
The existing architecture rules over the API run against the candidate
```

```text
No controller reads a Team or Portfolio through a repository; no new dependency or boundary law is broken
```

```text
None directly; the create screens are unaffected by backend layering
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ApiReadsUnitsThroughThePortsArchUnitTest\.cs

No\_team\_portfolio\_demo\_forecast\_suggestion\_or\_metrics\_controller\_reads\_a\_team\_or\_portfolio\_through\_a\_repository

```text
A helper outside API/Helpers or a new module reading it (existing rule only, not authored here)
```

###### Obligations


##### Covers

P3

```text
A Portfolio is cloned on the edit Portfolio page and the create is refused with a Portfolio sentence
```

```text
The sentence shows in the form error box and the typed name stays
```

```text
A person cloning a Portfolio sees why the copy was refused
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/RefusedCreateShowsServerWords\.test\.tsx

A refused create of a Portfolio shows the sentence in the form of a refused clone and keeps the name

```text
Refusal shown for Team clones only, with the Portfolio page not passing isNew
```

###### Obligations



##### Covers

P3

```text
A new Portfolio is created through the create wizard on the edit Portfolio page and the server refuses with a sentence
```

```text
The sentence shows in the wizard error box and the typed name stays
```

```text
A person creating a Portfolio sees why it was refused and loses nothing
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/RefusedCreateShowsServerWords\.test\.tsx

A refused create of a Portfolio shows the sentence in the create wizard and keeps the name

```text
Wizard fix wired for the Team save callback only, or the box shown only on the Configure step
```

###### Obligations



##### Covers

P3

```text
An existing Portfolio is edited and the update is refused with a 400
```

```text
No new refusal text appears in the form
```

```text
Editing a Portfolio behaves as it did before
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/RefusedCreateShowsServerWords\.test\.tsx

A refused create of a Portfolio shows no new words when an existing Portfolio is refused on an edit

```text
Refusal text shown on every refused Portfolio save, edits included
```

###### Obligations



## Expectations

### Rows

#### E1

##### Promises

P1

```text
Creating a Team with staleness outside 0 to 365 days is refused with the same status and same text that editing that Team gives for the same value, and no Team appears afterwards.
```

```text
Covers only the staleness setting; does not show the other refused settings, nor the exact status or text of the edit side beyond what one probe pair captures.
```

None.

None.

None.

#### E2

##### Promises

P1

```text
Creating a Team with an invalid forecast filter or an invalid blocked rule set is refused with the same status and same text as editing that Team, and no Team appears afterwards.
```

```text
Covers one invalid example per setting; does not show every invalid shape of the filter or rule set, nor the list view after refusal in a separate session.
```

None.

None.

None.

#### E3

##### Promises

P1

```text
On a Premium license, creating a Team with an invalid cycle time is refused with the same status and same text as editing that Team, and no Team appears afterwards.
```

```text
Only the Premium licence is observed; a non-Premium licence, where the setting is not checked on edit either, is not shown to match.
```

None.

None.

None.

#### E4

##### Promises

P2

```text
Creating a Portfolio with staleness outside 0 to 365 days is refused with the same status and same text that editing that Portfolio gives for the same value, and no Portfolio appears afterwards.
```

```text
Covers only the staleness setting; does not show an invalid blocked rule set on Portfolio create in the same observation.
```

None.

None.

None.

#### E5

##### Promises

P2

```text
Creating a Portfolio with an invalid blocked rule set is refused with the same status and same text that editing that Portfolio gives, and no Portfolio appears afterwards.
```

```text
Covers one invalid rule set example; does not show every invalid shape of the blocked rule set or the Portfolio list after refusal.
```

None.

None.

None.

#### E6

##### Promises

P3

```text
A refused Team or Portfolio create, in the create wizard or the create form including clone, shows the server's own words in the error box that screen already has, keeps the user on that screen with the entered values, and clears the box when the user tries again.
```

```text
Observes the wizard and form paths only through the probes that exist; clone path, error clearing on retry and value retention are not all seen on each path.
```

None.

None.

None.

#### E7

##### Promises

P4

```text
A Team or Portfolio create that leaves the settings out, or uses valid settings, succeeds as it does today.
```

```text
Shows success for a sample of valid and omitted-settings creates; does not show every valid combination of settings or the stored values read back.
```

None.

None.

None.

#### E8

##### Promises

P4

```text
Editing a Team or Portfolio still refuses the same values, in the same order, with the same text as before this change.
```

```text
Compares only the edit messages captured in the named probes; the order of multiple simultaneous refusals is not observed.
```

None.

None.

None.

### Waivers

#### E1

```text
host, under the maintainer's permission for observation gaps
```

```text
2026-12-11T08:27:56Z
```

```text
The probes print test names, not status codes or stored data, and cannot run the code from before the Story.
```

```text
The host ran the app at this commit on a scratch database with a Premium license, 2026-12-11, and sent the same bad settings to create and to edit: staleness -1 and 366 and blocked staleness 366 on a Team give 400 and the identical text on both, and no Team is stored.
```

#### E2

```text
host, under the maintainer's permission for observation gaps
```

```text
2026-12-11T08:27:56Z
```

```text
The probes print test names, not status codes or stored data, and cannot run the code from before the Story.
```

```text
The host ran the app at this commit on a scratch database with a Premium license, 2026-12-11, and sent the same bad settings to create and to edit: an invalid forecast filter and an invalid blocked rule set on a Team give 400 and the identical text on both, and no Team is stored.
```

#### E3

```text
host, under the maintainer's permission for observation gaps
```

```text
2026-12-11T08:27:57Z
```

```text
The probes print test names, not status codes or stored data, and cannot run the code from before the Story.
```

```text
The host ran the app at this commit on a scratch database with a Premium license, 2026-12-11, and sent the same bad settings to create and to edit: a cycle time that ends before it starts gives 400 and the identical text on both, and no Team is stored.
```

#### E4

```text
host, under the maintainer's permission for observation gaps
```

```text
2026-12-11T08:27:57Z
```

```text
The probes print test names, not status codes or stored data, and cannot run the code from before the Story.
```

```text
The host ran the app at this commit on a scratch database with a Premium license, 2026-12-11, and sent the same bad settings to create and to edit: staleness -1 and 366 and blocked staleness 366 on a Portfolio give 400 and the identical text on both, and no Portfolio is stored.
```

#### E5

```text
host, under the maintainer's permission for observation gaps
```

```text
2026-12-11T08:27:57Z
```

```text
The probes print test names, not status codes or stored data, and cannot run the code from before the Story.
```

```text
The host ran the app at this commit on a scratch database with a Premium license, 2026-12-11, and sent the same bad settings to create and to edit: an invalid blocked rule set on a Portfolio gives 400 and the identical text on both, and no Portfolio is stored.
```

#### E6

```text
host, under the maintainer's permission for observation gaps
```

```text
2026-12-11T08:27:57Z
```

```text
The probes print test names, not status codes or stored data, and cannot run the code from before the Story.
```

```text
The examiner saw the words, the kept input and the clearing for the Team's wizard, form and clone, and the words for the Portfolio's wizard and clone. Both kinds share the hook and the wizard shell, whose clearing is tested; a new Portfolio without a clone always uses the wizard. Nobody opened a browser.
```

#### E7

```text
host, under the maintainer's permission for observation gaps
```

```text
2026-12-11T08:27:57Z
```

```text
The probes print test names, not status codes or stored data, and cannot run the code from before the Story.
```

```text
The host ran the app at this commit on a scratch database with a Premium license, 2026-12-11, and sent the same bad settings to create and to edit: with valid settings, and with the rule sets and cycle times left out, a Team and a Portfolio are created (200) and listed afterwards.
```

#### E8

```text
host, under the maintainer's permission for observation gaps
```

```text
2026-12-11T08:27:58Z
```

```text
The probes print test names, not status codes or stored data, and cannot run the code from before the Story.
```

```text
The whole-Story review compared the edit's checks with the code before the Story: same order, same texts. The existing tests of the edit pass unchanged.
```

## Charter

None.

## Examination

### E1

unmet

#### Observations

```text
Probe backend-tests CreateChecksSettingsTest exit 0, 41 of 41 Passed, mocked ports, no host. Team create passes edit text for: staleness -1 (Staleness threshold must be between 0 and 365 days.), 366, blocked staleness -1 and 366 (Blocked staleness threshold must be between 0 and 365 days.). Named RefuseANewTeamInTheWordsOfTheEdit_WhenAStalenessThresholdIsOutsideZeroTo365Days rows Passed.
```

```text
Same probe: 17 AnswerTheFirstRefusalOfTheEditsOrder_WhenSeveralSettingsAreRefused rows Passed, e.g. [StalenessOutsideTheRange, BlockedStalenessOutsideTheRange] gives Staleness threshold message; [BlockedStalenessOutsideTheRange, ForecastFilterRefused] gives Blocked staleness message; [StateMappingsRepeatingAName, StalenessOutsideTheRange] gives Duplicate state mapping name 'Group A'.; [RefinementCadenceRefused, StalenessOutsideTheRange] gives 'Funday' cannot be a Refinement day message. Name does not say create or edit; probe names do not show HTTP status, and names do not show that no Team or Portfolio was stored.
```

```text
Not observed in probes O5-O11: HTTP status of any create refusal; whether a refused Team or Portfolio is stored afterwards (lifecycle calls not named); premium licence condition for the cycle time row (name omits it); creates that leave settings out, and stored values read back; a pre-change edit baseline for order and text; Portfolio non-clone create form; Portfolio box clearing on retry; wizard Back or Next clearing; real browser rendering (Vitest with mocked service only).
```

observation_gap

#### Waiver

None.

### E2

unmet

#### Observations

```text
Same probe: RefuseANewTeamInTheWordsOfTheEdit_WhenOneSettingIsOneTheEditRefuses rows Passed for ForecastFilterRefused (Forecast filter rule set is invalid: ...), BlockedRuleSetRefused (Blocked rule set is invalid: ...), ReadyStageRuleRefused ('Ready when' rule is invalid: ...), CycleTimeEndingBeforeItStarts (End state must come after the start state in the workflow).
```

```text
Same probe: 17 AnswerTheFirstRefusalOfTheEditsOrder_WhenSeveralSettingsAreRefused rows Passed, e.g. [StalenessOutsideTheRange, BlockedStalenessOutsideTheRange] gives Staleness threshold message; [BlockedStalenessOutsideTheRange, ForecastFilterRefused] gives Blocked staleness message; [StateMappingsRepeatingAName, StalenessOutsideTheRange] gives Duplicate state mapping name 'Group A'.; [RefinementCadenceRefused, StalenessOutsideTheRange] gives 'Funday' cannot be a Refinement day message. Name does not say create or edit; probe names do not show HTTP status, and names do not show that no Team or Portfolio was stored.
```

```text
Not observed in probes O5-O11: HTTP status of any create refusal; whether a refused Team or Portfolio is stored afterwards (lifecycle calls not named); premium licence condition for the cycle time row (name omits it); creates that leave settings out, and stored values read back; a pre-change edit baseline for order and text; Portfolio non-clone create form; Portfolio box clearing on retry; wizard Back or Next clearing; real browser rendering (Vitest with mocked service only).
```

observation_gap

#### Waiver

None.

### E3

unmet

#### Observations

```text
Same probe: RefuseANewTeamInTheWordsOfTheEdit_WhenOneSettingIsOneTheEditRefuses rows Passed for ForecastFilterRefused (Forecast filter rule set is invalid: ...), BlockedRuleSetRefused (Blocked rule set is invalid: ...), ReadyStageRuleRefused ('Ready when' rule is invalid: ...), CycleTimeEndingBeforeItStarts (End state must come after the start state in the workflow).
```

```text
Same probe accepted rows Passed: CreateTheTeam and CreateThePortfolio staleness 0 and 365 (at range ends); CreateTheTeam_WhenACycleTimeEndsBeforeItStartsWithoutAPremiumLicense; CreateTheTeam_WhenTheRuleSetsAreOnesTheRuleServicesAccept; CreateThePortfolio_WhenItsBlockedRuleSetIsOneTheBlockedServiceAccepts; unknown-connection create rows for Team and Portfolio.
```

```text
Not observed in probes O5-O11: HTTP status of any create refusal; whether a refused Team or Portfolio is stored afterwards (lifecycle calls not named); premium licence condition for the cycle time row (name omits it); creates that leave settings out, and stored values read back; a pre-change edit baseline for order and text; Portfolio non-clone create form; Portfolio box clearing on retry; wizard Back or Next clearing; real browser rendering (Vitest with mocked service only).
```

observation_gap

#### Waiver

None.

### E4

unmet

#### Observations

```text
Same probe: Portfolio create passes edit text, Passed: staleness -1 and 366 (Staleness threshold must be between 0 and 365 days.), blocked staleness -1 and 366 (Blocked staleness threshold must be between 0 and 365 days.), and RefuseANewPortfolioInTheWordsOfTheEdit_WhenItsBlockedRuleSetIsOneTheEditRefuses Passed. Portfolio create with unknown connection and refused blocked rule set: RefuseANewPortfolioWithoutFailing ... Passed (no exception).
```

```text
Same probe: 17 AnswerTheFirstRefusalOfTheEditsOrder_WhenSeveralSettingsAreRefused rows Passed, e.g. [StalenessOutsideTheRange, BlockedStalenessOutsideTheRange] gives Staleness threshold message; [BlockedStalenessOutsideTheRange, ForecastFilterRefused] gives Blocked staleness message; [StateMappingsRepeatingAName, StalenessOutsideTheRange] gives Duplicate state mapping name 'Group A'.; [RefinementCadenceRefused, StalenessOutsideTheRange] gives 'Funday' cannot be a Refinement day message. Name does not say create or edit; probe names do not show HTTP status, and names do not show that no Team or Portfolio was stored.
```

```text
Not observed in probes O5-O11: HTTP status of any create refusal; whether a refused Team or Portfolio is stored afterwards (lifecycle calls not named); premium licence condition for the cycle time row (name omits it); creates that leave settings out, and stored values read back; a pre-change edit baseline for order and text; Portfolio non-clone create form; Portfolio box clearing on retry; wizard Back or Next clearing; real browser rendering (Vitest with mocked service only).
```

observation_gap

#### Waiver

None.

### E5

unmet

#### Observations

```text
Same probe: Portfolio create passes edit text, Passed: staleness -1 and 366 (Staleness threshold must be between 0 and 365 days.), blocked staleness -1 and 366 (Blocked staleness threshold must be between 0 and 365 days.), and RefuseANewPortfolioInTheWordsOfTheEdit_WhenItsBlockedRuleSetIsOneTheEditRefuses Passed. Portfolio create with unknown connection and refused blocked rule set: RefuseANewPortfolioWithoutFailing ... Passed (no exception).
```

```text
Same probe: 17 AnswerTheFirstRefusalOfTheEditsOrder_WhenSeveralSettingsAreRefused rows Passed, e.g. [StalenessOutsideTheRange, BlockedStalenessOutsideTheRange] gives Staleness threshold message; [BlockedStalenessOutsideTheRange, ForecastFilterRefused] gives Blocked staleness message; [StateMappingsRepeatingAName, StalenessOutsideTheRange] gives Duplicate state mapping name 'Group A'.; [RefinementCadenceRefused, StalenessOutsideTheRange] gives 'Funday' cannot be a Refinement day message. Name does not say create or edit; probe names do not show HTTP status, and names do not show that no Team or Portfolio was stored.
```

```text
Not observed in probes O5-O11: HTTP status of any create refusal; whether a refused Team or Portfolio is stored afterwards (lifecycle calls not named); premium licence condition for the cycle time row (name omits it); creates that leave settings out, and stored values read back; a pre-change edit baseline for order and text; Portfolio non-clone create form; Portfolio box clearing on retry; wizard Back or Next clearing; real browser rendering (Vitest with mocked service only).
```

observation_gap

#### Waiver

None.

### E6

unmet

#### Observations

```text
Probe frontend-tests RefusedCreateShowsServerWords exit 0, 16 of 16 passed, Vitest with mocked service, not a browser. Team words: plain sentence, list of sentences one per line, problem detail, object with message, empty list says nothing, non-server refusal not turned into words and reaches caller: all passed. Team create wizard: sentence shown in error box, name kept, box cleared on next try, list entries on own lines, problem detail shown: passed. Team create form: detail shown, fields kept, box cleared when input changes; clear when next save starts; clone shows words: passed. Existing Team edit refused shows no new words: passed.
```

```text
Same probe: Portfolio create wizard shows sentence and keeps name; Portfolio clone form shows sentence and keeps name; Portfolio edit refused shows no new words: passed. Names do not show a Portfolio non-clone create form, nor Back or Next clearing the box in the wizard, nor the real browser rendering. Names do not show the autosave path by name.
```

```text
Not observed in probes O5-O11: HTTP status of any create refusal; whether a refused Team or Portfolio is stored afterwards (lifecycle calls not named); premium licence condition for the cycle time row (name omits it); creates that leave settings out, and stored values read back; a pre-change edit baseline for order and text; Portfolio non-clone create form; Portfolio box clearing on retry; wizard Back or Next clearing; real browser rendering (Vitest with mocked service only).
```

observation_gap

#### Waiver

None.

### E7

unmet

#### Observations

```text
Same probe accepted rows Passed: CreateTheTeam and CreateThePortfolio staleness 0 and 365 (at range ends); CreateTheTeam_WhenACycleTimeEndsBeforeItStartsWithoutAPremiumLicense; CreateTheTeam_WhenTheRuleSetsAreOnesTheRuleServicesAccept; CreateThePortfolio_WhenItsBlockedRuleSetIsOneTheBlockedServiceAccepts; unknown-connection create rows for Team and Portfolio.
```

```text
Same probe: 17 AnswerTheFirstRefusalOfTheEditsOrder_WhenSeveralSettingsAreRefused rows Passed, e.g. [StalenessOutsideTheRange, BlockedStalenessOutsideTheRange] gives Staleness threshold message; [BlockedStalenessOutsideTheRange, ForecastFilterRefused] gives Blocked staleness message; [StateMappingsRepeatingAName, StalenessOutsideTheRange] gives Duplicate state mapping name 'Group A'.; [RefinementCadenceRefused, StalenessOutsideTheRange] gives 'Funday' cannot be a Refinement day message. Name does not say create or edit; probe names do not show HTTP status, and names do not show that no Team or Portfolio was stored.
```

```text
Not observed in probes O5-O11: HTTP status of any create refusal; whether a refused Team or Portfolio is stored afterwards (lifecycle calls not named); premium licence condition for the cycle time row (name omits it); creates that leave settings out, and stored values read back; a pre-change edit baseline for order and text; Portfolio non-clone create form; Portfolio box clearing on retry; wizard Back or Next clearing; real browser rendering (Vitest with mocked service only).
```

observation_gap

#### Waiver

None.

### E8

unmet

#### Observations

```text
Same probe: RefuseANewTeamInTheWordsOfTheEdit_WhenOneSettingIsOneTheEditRefuses rows Passed for ForecastFilterRefused (Forecast filter rule set is invalid: ...), BlockedRuleSetRefused (Blocked rule set is invalid: ...), ReadyStageRuleRefused ('Ready when' rule is invalid: ...), CycleTimeEndingBeforeItStarts (End state must come after the start state in the workflow).
```

```text
Same probe: Portfolio create passes edit text, Passed: staleness -1 and 366 (Staleness threshold must be between 0 and 365 days.), blocked staleness -1 and 366 (Blocked staleness threshold must be between 0 and 365 days.), and RefuseANewPortfolioInTheWordsOfTheEdit_WhenItsBlockedRuleSetIsOneTheEditRefuses Passed. Portfolio create with unknown connection and refused blocked rule set: RefuseANewPortfolioWithoutFailing ... Passed (no exception).
```

```text
Same probe: 17 AnswerTheFirstRefusalOfTheEditsOrder_WhenSeveralSettingsAreRefused rows Passed, e.g. [StalenessOutsideTheRange, BlockedStalenessOutsideTheRange] gives Staleness threshold message; [BlockedStalenessOutsideTheRange, ForecastFilterRefused] gives Blocked staleness message; [StateMappingsRepeatingAName, StalenessOutsideTheRange] gives Duplicate state mapping name 'Group A'.; [RefinementCadenceRefused, StalenessOutsideTheRange] gives 'Funday' cannot be a Refinement day message. Name does not say create or edit; probe names do not show HTTP status, and names do not show that no Team or Portfolio was stored.
```

```text
Not observed in probes O5-O11: HTTP status of any create refusal; whether a refused Team or Portfolio is stored afterwards (lifecycle calls not named); premium licence condition for the cycle time row (name omits it); creates that leave settings out, and stored values read back; a pre-change edit baseline for order and text; Portfolio non-clone create form; Portfolio box clearing on retry; wizard Back or Next clearing; real browser rendering (Vitest with mocked service only).
```

observation_gap

#### Waiver

None.
