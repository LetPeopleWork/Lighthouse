# Acceptance brief: story\-6782\-s08\-f1\-unit\-settings

## Slices

### S1

##### Covers

P1

```text
Build a staleness pair with a day count of -1 or 366 in the time-in-state field, in the blocked field, or in both
```

```text
The build is refused; the caller gets 400 with the plain text of the first bad field (time in state wins when both are bad)
```

```text
A save with a bad staleness threshold is told the same words as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/StalenessThresholdsRefusalTest\.cs

RefuseThresholdsOutsideZeroTo365Days\_WithTheWordsOfTheFirstBadField\_WhenTheyAreBuilt

```text
The blocked text wins when both are bad, or the refusal is a plain exception the filter ignores
```

###### Obligations



##### Covers

P1

```text
Build a staleness pair with 0 and 365 days, in both fields, and hand it to a Team and a Portfolio
```

```text
The build is accepted and the unit holds exactly those days
```

```text
Thresholds at the ends of the range are still accepted
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/StalenessThresholdsRefusalTest\.cs

TakeThresholdsAtTheEndsOfTheRange\_WhenTheyAreBuiltAndHandedToAUnit

```text
Taking refuses 0 or 365 (range made exclusive) or the unit drops the value
```

###### Obligations


##### Covers

P4

```text
Read a stored staleness pair of 400 and -3 days
```

```text
Nothing is refused and the unit holds 400 and -3
```

```text
A stored Team or Portfolio that breaks the rule still loads
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/StalenessThresholdsRefusalTest\.cs

KeepAStoredThresholdOutsideTheRange\_WhenItIsReadFromARow

```text
Stored applies the 0 to 365 rule, or clamps the stored days
```

###### Obligations


##### Covers

P1

```text
Look for a public way to build a staleness pair other than taking a sent value or reading a stored row
```

```text
None: the type has no public constructor
```

```text
No code path can create an out-of-range threshold by accident
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/StalenessThresholdsRefusalTest\.cs

OfferNoWayToBuildThresholds\_ExceptByTakingOrByReadingARow

```text
Taking is bypassed by a second public factory (only a public constructor is detected)
```

###### Obligations

None.

##### Covers

P1

```text
A single-text refusal reaches the refusal filter
```

```text
400 with that plain text as body
```

```text
The caller sees the refusal as a plain 400 text
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/StalenessThresholdsRefusalTest\.cs

AnswerBadRequestWithThePlainText\_WhenASingleTextRefusalReachesTheFilter

```text
The filter answers a fixed text or a different status
```

###### Obligations


##### Covers

P1

```text
A refusal with two texts reaches the refusal filter
```

```text
400 with the list of both texts in the given order
```

```text
A list refusal reaches the caller as the same 400 list
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/StalenessThresholdsRefusalTest\.cs

AnswerBadRequestWithTheTextsInOrder\_WhenARefusalWithSeveralTextsReachesTheFilter

```text
The list is sorted or joined into one text
```

###### Obligations


##### Covers

P4

```text
A stored Team and a stored Portfolio hold 400 days; items are judged at 400 and 401 days in state
```

```text
400 days is not stale, 401 days is stale
```

```text
A stored out-of-range threshold is still used to judge items
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/StalenessThresholdsRefusalTest\.cs

JudgeAStoredItemByItsStoredDays\_WhenTheStoredThresholdIsOutsideTheRange

```text
The policy ignores the stored days and uses a default
```

###### Obligations


##### Covers

P4

```text
Save a Team and a Portfolio with a refused state mapping and a bad staleness together, or a bad staleness and a refused owner setting
```

```text
The state mapping refusal answers first; staleness answers before the owner setting
```

```text
With several things wrong the first refusal is unchanged
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamCreateChecksSettingsTest\.cs

AnswerTheFirstRefusalOfTheEditsOrder\_WhenSeveralSettingsAreRefused

```text
Staleness is built before the mapping step (this existing row fails then); portfolio twin lives in PortfolioCreateChecksSettingsTest
```

###### Obligations



##### Covers

P1

```text
An unrelated failure reaches the refusal filter
```

```text
The filter gives no answer and leaves the failure unhandled
```

```text
Real faults still surface as faults
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/StalenessThresholdsRefusalTest\.cs

LeaveAnyOtherFailureUnanswered\_WhenItReachesTheRefusalFilter

```text
The filter answers every exception with 400
```

###### Obligations


##### Covers

P1

```text
The new staleness value and its two refusal carriers are added to the model
```

```text
Each new model type has exactly one catalogue row owned by OrganisationSetup and the baseline list matches both ways
```

```text
The model's ownership list stays complete
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogueArchUnitTest\.cs

EveryModelsType\_HasExactlyOneCatalogueRow\_AndEveryRowNamesAModelsType

```text
A new type is left off the catalogue (this existing rule fails then)
```

###### Obligations


### S2

##### Covers

P2

```text
State mappings are built from a body that breaks every rule at once: a blank name, a mapping with no state, a repeated name, a state in two mappings, a mapping shadowing a listed state, a chain, mixed categories and a wait state naming a mapping.
```

```text
One refusal carries all eight texts, in the order name and duplicates, shadowing, chain, category, wait state; the refusal filter answers 400 with that whole list.
```

```text
The person saving sees every problem of the mappings at once, in the order the save always showed them.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/StateMappingsRefusalTest\.cs

RefuseWithEveryTextInTheOrderOfTheSave\_WhenEveryRuleIsBrokenAtOnce

```text
A build that throws at the first error, or lists the later rules before the earlier ones, would still pass a check on one rule alone.
```

###### Obligations


##### Covers

P2

```text
State mappings are built from a body that repeats a mapping name and has a mapping shadowing a listed Doing state.
```

```text
The refusal carries the repeated-name text and then the shadowing text, answered as a 400 list of two.
```

```text
The person sees both problems, not only the first.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/StateMappingsRefusalTest\.cs

RefuseWithTheRepeatedNameAndTheShadowingTogether\_WhenTheBodyBreaksBoth

```text
A build that stops after the first rule would show one line only.
```

###### Obligations


##### Covers

P4

```text
The same shadowing mapping the stored Team already holds is sent back unchanged with the same lists.
```

```text
The mappings are taken with no refusal.
```

```text
A stored Team that already breaks a rule keeps saving.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/StateMappingsRefusalTest\.cs

TakeTheMappings\_WhenTheStoredUnitHoldsTheSameMappingThatBreaksTheRules

```text
A build that ignores the stored unit would refuse every unrelated save of an old Team.
```

###### Obligations


##### Covers

P4

```text
A mapping of the same name but other states than the stored one is sent, and it shadows a listed state.
```

```text
It is refused with the shadowing text.
```

```text
A mapping the person changed is judged again.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/StateMappingsRefusalTest\.cs

RefuseTheMapping\_WhenTheStoredUnitHoldsADifferentMappingOfTheSameName

```text
A build that forgives by name alone would accept the changed mapping.
```

###### Obligations


##### Covers

P2

```text
The shadowing mapping is sent when creating, with no stored unit.
```

```text
It is refused with the shadowing text.
```

```text
A new Team or Portfolio gets no forgiveness.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/StateMappingsRefusalTest\.cs

RefuseTheMapping\_WhenNoStoredUnitHoldsIt

```text
A build that treats a missing stored unit as forgiving everything would accept it.
```

###### Obligations


##### Covers

P4

```text
A stored Team holds one shadowing mapping; the save sends it back unchanged and adds a second shadowing mapping.
```

```text
Only the added mapping is refused; the unchanged one adds no text.
```

```text
Only what the person just added is judged.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/StateMappingsRefusalTest\.cs

RefuseOnlyTheMappingThisSaveAdds\_WhenTheStoredUnitHoldsAnotherBrokenOne

```text
A build that forgives or refuses everything as a block would show both texts or none.
```

###### Obligations


##### Covers

P4

```text
Stored mappings with a repeated name, a mapping with no state and a blank name are read from a row.
```

```text
They are read and handed to a unit untouched, with no refusal.
```

```text
A stored unit that breaks a rule still loads.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/StateMappingsRefusalTest\.cs

KeepStoredMappingsThatBreakTheRules\_WhenTheyAreReadFromARow

```text
A read that refuses would make an old unit fail to load.
```

###### Obligations


##### Covers

P4

```text
A stored Team or Portfolio holding two mappings of the same name is charted by its Doing states, then read for its mappings and handed to another unit.
```

```text
The Doing states chart as the mapping name and the plain state, in order, and the mappings are handed on unchanged.
```

```text
A stored Team or Portfolio that breaks a rule still loads and charts the same.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/StateMappingsRefusalTest\.cs

LetAUnitHandItsStoredMappingsOnUnchanged\_WhenTheyBreakTheRules

```text
A read member that checks the rules would throw on load; a chart that ignored the mappings would show other states.
```

###### Obligations


##### Covers

P2

```text
A valid mapping body is built for a Team and for a Portfolio and handed to it.
```

```text
The unit then holds exactly the mappings sent.
```

```text
A valid save stores what was sent.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/StateMappingsRefusalTest\.cs

TakeCheckedMappingsIntoAUnit\_WhenTheyAreBuiltFromAValidBody

```text
A unit that drops or alters the mappings it takes would still pass the refusal rows.
```

###### Obligations


##### Covers

P2

```text
The state mappings type is inspected for any other way to build or change it.
```

```text
None exists except the checked build and the lenient read of a stored row.
```

```text
No caller can skip the mapping rules.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/StateMappingsRefusalTest\.cs

OfferNoWayToBuildStateMappings\_ExceptByTakingOrByReadingARow

```text
A public constructor or setter would let a caller skip every rule.
```

###### Obligations


##### Covers

P2

```text
A Team is edited and a Team is created with a body that breaks every mapping rule.
```

```text
Each answers 400 with the whole list of eight texts in today's order.
```

```text
The settings page shows every problem line.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/StateMappingsRefusalTest\.cs

AnswerTheWholeListOfTexts\_WhenATeamIsEditedOrCreatedWithSeveralBrokenMappings

```text
An answer that carries one line would pass a check of the first text alone.
```

###### Obligations


##### Covers

P2

```text
A Portfolio is edited and a Portfolio is created with a body that breaks every mapping rule.
```

```text
Each answers 400 with the whole list of eight texts in today's order.
```

```text
The settings page shows every problem line.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/StateMappingsRefusalTest\.cs

AnswerTheWholeListOfTexts\_WhenAPortfolioIsEditedOrCreatedWithSeveralBrokenMappings

```text
An answer that carries one line would pass a check of the first text alone.
```

###### Obligations


##### Covers

P4

```text
A Team that is not stored is edited with broken mappings.
```

```text
The answer is 400 with the list of texts, not 404.
```

```text
The refusal is shown first, as before.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/StateMappingsRefusalTest\.cs

AnswerTheListOfTextsAndNotNotFound\_WhenATeamThatDoesNotExistIsEditedWithBrokenMappings

```text
A build that looks the Team up first would answer 404.
```

###### Obligations


##### Covers

P4

```text
A Portfolio that is not stored is edited with broken mappings.
```

```text
The answer is 400 with the list of texts, not 404.
```

```text
The refusal is shown first, as before.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/StateMappingsRefusalTest\.cs

AnswerTheListOfTextsAndNotNotFound\_WhenAPortfolioThatDoesNotExistIsEditedWithBrokenMappings

```text
A build that looks the Portfolio up first would answer 404.
```

###### Obligations


##### Covers

P2

```text
Each state mapping rule is broken alone: a blank name, a mapping with no state, a repeated name, a state in two mappings, shadowing, a chain, mixed categories, a wait state naming a mapping.
```

```text
Each is refused with its own text; the craft moves these cases onto the new value with the same lists.
```

```text
Every rule keeps its own wording.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/StateMappingValidatorTest\.cs

Validate\_SourceStateInMultipleMappings\_NamesTheStateAndEachMappingOnce

```text
A rule dropped from the value would still pass until the four existing files are moved onto it.
```

###### Obligations


##### Covers

P4

```text
A Team is edited with bad state mappings and an out-of-range staleness threshold at once.
```

```text
The mappings refusal is answered; the threshold is not reached.
```

```text
The first refusal is the same as before.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamCreateChecksSettingsTest\.cs

AnswerTheEarlierRefusalOfTheEdit\_WhenStateMappingsAndStalenessAreBothRefused

```text
Throwing the staleness refusal first would fail it.
```

###### Obligations


##### Covers

P1

```text
The catalogue of model types is compared with the compiled model types, both ways.
```

```text
State mappings has exactly one catalogue row owned by the organisation setup.
```

```text
The new rules sit in the model, in the catalogue.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogueArchUnitTest\.cs

EveryModelsType\_HasExactlyOneCatalogueRow\_AndEveryRowNamesAModelsType

```text
A catalogue row added with no type, or the type without a row, would fail it.
```

###### Obligations


##### Covers

P4

```text
A stored Team holds a shadowing mapping and an edit sends the same mapping back.
```

```text
The edit is answered as saved and the Team keeps the mapping.
```

```text
A stored Team that breaks a rule keeps saving through the real edit.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/StateMappingsRefusalTest\.cs

SaveTheEditAndKeepTheMappings\_WhenTheStoredTeamHoldsTheBrokenMappingAndItComesBackUnchanged

```text
A 404 or 500 answer, or a refusal, would fail it.
```

###### Obligations


##### Covers

P4

```text
A stored Portfolio holds a shadowing mapping and an edit sends the same mapping back.
```

```text
The edit is answered as saved and the Portfolio keeps the mapping.
```

```text
A stored Portfolio that breaks a rule keeps saving through the real edit.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/StateMappingsRefusalTest\.cs

SaveTheEditAndKeepTheMappings\_WhenTheStoredPortfolioHoldsTheBrokenMappingAndItComesBackUnchanged

```text
A check that gets no stored Portfolio would refuse it.
```

###### Obligations


##### Covers

P4

```text
Team 1 is edited with a shadowing mapping that only Team 2 holds.
```

```text
The edit is refused with the shadowing text.
```

```text
Another Team's old mapping forgives nothing.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/StateMappingsRefusalTest\.cs

RefuseTheMapping\_WhenOnlyAnotherTeamThanTheOneEditedHoldsIt

```text
A check that reads the wrong stored Team would accept it.
```

###### Obligations


##### Covers

P4

```text
Portfolio 1 is edited with a shadowing mapping that only Portfolio 2 holds.
```

```text
The edit is refused with the shadowing text.
```

```text
Another Portfolio's old mapping forgives nothing.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/StateMappingsRefusalTest\.cs

RefuseTheMapping\_WhenOnlyAnotherPortfolioThanTheOneEditedHoldsIt

```text
A check that reads the wrong stored Portfolio would accept it.
```

###### Obligations


## Expectations

### Rows

#### E1

##### Promises

P1

```text
A Team or Portfolio save or create with a staleness threshold below 0 days or above 365 days is refused with the staleness refusal text. A threshold of 0 days and a threshold of 365 days are accepted.
```

```text
Not observed: the HTTP status code on the wire, the stored row read back after an accepted save, and any before-change comparison. That no code path can build an out-of-range threshold except from a stored row is architectural, referred to candidate review, not judged here. Probe output shows refusal text only for the boundary values the named tests exercise.
```

None.

None.

None.

#### E2

##### Promises

P2

```text
A Team or Portfolio save or create whose state mappings the rules refuse is refused, and the refusal lists the same texts in the same fixed order each time the same bad mappings are sent. A valid set of state mappings is accepted.
```

```text
Not observed: the HTTP status code, the stored mapping row read back, and the list order before this change. Probe output shows the list only through named test scenarios, so an order defect in a rule combination no scenario names is not visible.
```

None.

None.

None.

#### E3

##### Promises

P3

```text
On a Premium license, a Team save or create with cycle times the rules refuse is refused with the cycle-time refusal list. Without a Premium license the same cycle times are accepted and not checked. Portfolio is not claimed here.
```

```text
Not observed: the HTTP status code, the before-change comparison, and any Portfolio behaviour. The license state is set by the test fixture, not by a public purchase path, so a live-license probe is not shown here.
```

None.

None.

None.

#### E4

##### Promises

P4

```text
When several settings of one save are wrong at once, the refusal shown is the first one in the rules fixed order, and that order does not change between saves of the same input.
```

```text
Not observed: the HTTP status code, the full order of rules beyond the scenarios named in probe output, and any before-change comparison. The promise does not name the order itself, so this row does not define it.
```

None.

None.

None.

#### E5

##### Promises

P4

```text
A stored Team or Portfolio whose setting breaks a rule still loads, is still listed, and still charts. Saving it keeps the forgiveness it had before this change: a save that was accepted without the rule being checked stays accepted, and a save that was refused stays refused.
```

```text
Not observed: the stored row read back, the HTTP status code, and any before-change comparison. The promise does not say exactly which bad values are forgiven on save, so this row does not define that boundary; it is a question for the maintainer and design, not a probe result.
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
