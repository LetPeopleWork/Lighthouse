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

None.

## Charter

None.

## Examination

None.
