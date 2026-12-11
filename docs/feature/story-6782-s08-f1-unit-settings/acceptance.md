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
A stored Team or Portfolio holding two mappings of the same name is read for its charted Doing states.
```

```text
The Doing states chart as the mapping name and the plain state, in order, and the stored mappings stay as they were.
```

```text
A stored Team or Portfolio that breaks a rule still loads and charts the same.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/StateMappingsRefusalTest\.cs

ChartAStoredUnitByItsMappingsAndKeepThem\_WhenTheyBreakTheRules

```text
A chart that ignored the stored mappings would show the raw states; a read that altered them would change the stored list.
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
Each is refused with its own text, the same lists as before.
```

```text
Every rule keeps its own wording.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/StateMappingsTest\.cs

Validate\_SourceStateInMultipleMappings\_NamesTheStateAndEachMappingOnce

```text
A rule dropped from the value would fail its own case in the moved tests.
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


### S3

##### Covers

P3

```text
A Team's cycle times arrive with a repeated name first in the list, an end before a start, an empty name, an end equal to the start and a boundary naming no state, and are built without a stored Team
```

```text
One refusal carries the end-after-start text, the name text, the end-after-start text and then one text for the repeated name, in that order; the unnamed boundary adds no text
```

```text
The user sees every problem with the cycle times at once, in the order the save always listed them
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/CycleTimeDefinitionsRefusalTest\.cs

RefuseWithEveryTextInTheOrderOfTheSave\_WhenEveryRuleIsBrokenAtOnce

```text
Throwing at the first error, listing repeated names beside the definition they belong to, or refusing the boundary that names no state would still be accepted
```

###### Obligations





##### Covers

P4

```text
The stored Team holds an unordered definition and the save sends it back unchanged, in other case and with spaces
```

```text
The cycle times are taken without a refusal
```

```text
An old Team keeps saving its settings
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/CycleTimeDefinitionsRefusalTest\.cs

TakeTheDefinitions\_WhenTheStoredTeamHoldsTheSameUnorderedDefinitionAndItComesBackUnchanged

```text
Judging every definition, or comparing boundaries with case or spaces, would still be accepted by a test that only sends exact copies
```

###### Obligations


##### Covers

P4

```text
The stored Team holds an ordered definition and the save moves it so its end comes before its start
```

```text
One refusal with the end-after-start text
```

```text
A change that breaks the order is still refused for an old Team
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/CycleTimeDefinitionsRefusalTest\.cs

RefuseTheDefinition\_WhenTheSaveMovesAStoredDefinitionSoItsEndComesBeforeItsStart

```text
Forgiving every definition that has the stored id would still be accepted
```

###### Obligations


##### Covers

P3

```text
The same unordered definition is sent when no stored Team holds it, as on create
```

```text
One refusal with the end-after-start text
```

```text
A new Team cannot start with an unordered cycle time
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/CycleTimeDefinitionsRefusalTest\.cs

RefuseTheDefinition\_WhenNoStoredTeamHoldsIt

```text
Forgiving the definition without a stored Team would still be accepted
```

###### Obligations


##### Covers

P4

```text
The stored Team holds two definitions with one name ignoring case and the save sends both back unchanged
```

```text
One refusal naming the repeated name
```

```text
A repeated name is never forgiven, as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/CycleTimeDefinitionsRefusalTest\.cs

RefuseTheRepeatedName\_WhenTheStoredTeamHoldsBothDefinitionsAndTheyComeBackUnchanged

```text
Forgiving repeated names that the stored Team already held would still be accepted
```

###### Obligations


##### Covers

P4

```text
Definitions with an end before the start, an empty name and a repeated name are read from a stored row
```

```text
The Team holds the definitions exactly as stored and nothing is refused
```

```text
A stored Team that breaks a rule still loads
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/CycleTimeDefinitionsRefusalTest\.cs

KeepStoredDefinitionsThatBreakTheRules\_WhenTheyAreReadFromARow

```text
A reader that refuses the first bad row, or drops or reorders rows, would still be accepted by a test that only reads good rows
```

###### Obligations


##### Covers

P4

```text
A stored Team with an unordered definition is loaded into its settings
```

```text
The definition is listed as stored and marked usable
```

```text
The stored definition still shows and charts
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/CycleTimeDefinitionsRefusalTest\.cs

ListAStoredUnorderedDefinitionAsUsable\_WhenTheTeamIsLoaded

```text
Marking a definition unusable because its end comes before its start would still be accepted
```

###### Obligations


##### Covers

P3

```text
Two valid definitions are built and handed to a Team
```

```text
The Team holds the same names and boundaries
```

```text
A valid save stores the cycle times that were sent
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/CycleTimeDefinitionsRefusalTest\.cs

TakeCheckedDefinitionsIntoATeam\_WhenTheyAreBuiltFromAValidBody

```text
A Team that takes nothing, or only the first definition, would still be accepted
```

###### Obligations

None.

##### Covers

P3

```text
The ways to build the cycle time value are listed
```

```text
Only the checked build and the stored read exist, and the value cannot be changed
```

```text
No caller can store cycle times the rules refuse
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/CycleTimeDefinitionsRefusalTest\.cs

OfferNoWayToBuildCycleTimeDefinitions\_ExceptByTakingOrByReadingARow

```text
A public constructor or a settable list would still be accepted
```

###### Obligations

None.

##### Covers

P3

```text
A Premium license edits and creates a Team with every cycle time rule broken at once
```

```text
Both answer 400 with the whole list of texts in order, the stored definitions stay as they were and no Team is created
```

```text
The settings page shows every problem and nothing is saved
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/CycleTimeDefinitionsRefusalTest\.cs

AnswerTheWholeListOfTexts\_WhenATeamIsEditedOrCreatedWithSeveralBrokenCycleTimesOnAPremiumLicense

```text
Answering only the first text, or a different order, or saving beside the refusal would still be accepted
```

###### Obligations


##### Covers

P4

```text
A Premium license edits and creates a Team whose body also breaks the mappings, the staleness days or the parent source, and whose cycle times are broken
```

```text
Both answer the earlier refusal, not the cycle time list
```

```text
The user fixes the first problem in the order the save always reported
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/CycleTimeDefinitionsRefusalTest\.cs

AnswerTheEarlierRefusalAndNotTheCycleTimes\_WhenASettingBeforeThemIsRefusedToo

```text
Checking the cycle times before the owner setting refusals would still be accepted
```

###### Obligations


##### Covers

P4

```text
A Premium license edits a Team whose stored unordered definition is sent back unchanged
```

```text
The edit is accepted and the stored definition is kept
```

```text
An old Team keeps saving
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/CycleTimeDefinitionsRefusalTest\.cs

SaveTheEditAndKeepTheDefinition\_WhenTheStoredTeamHoldsTheUnorderedDefinitionAndItComesBackUnchanged

```text
Judging with no stored Team in the edit would still be accepted by a create-only test
```

###### Obligations


##### Covers

P3

```text
A free license edits a Team with a broken cycle time list
```

```text
The edit is accepted, the sent list is ignored and the stored definitions are kept
```

```text
Without Premium the cycle times are neither checked nor changed
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/CycleTimeDefinitionsRefusalTest\.cs

IgnoreTheSentListAndKeepTheStoredDefinitions\_WhenATeamIsEditedWithBrokenCycleTimesWithoutAPremiumLicense

```text
Answering 400 on a free license, or storing the sent list, would still be accepted
```

###### Obligations


##### Covers

P3

```text
The Models types of the project are listed with the catalogue rows, once CycleTimeDefinitions exists
```

```text
CycleTimeDefinitions has exactly one catalogue row owned by OrganisationSetup, and the catalogue list agrees with the Models types both ways
```

```text
No cycle time rule lives outside the Models layer unnoticed
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogueArchUnitTest\.cs

EveryModelsType\_HasExactlyOneCatalogueRow\_AndEveryRowNamesAModelsType

```text
A new Models type without a catalogue row would still be accepted by a check that counts only the existing rows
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

#### E5

```text
host, under the maintainer's permission for observation gaps
```

```text
2026-12-11T11:29:23Z
```

```text
The probes show test names and pass counts only; no answer contradicts the row.
```

```text
StalenessThresholdsRefusalTest pins that a stored threshold out of range is read and judged by; StateMappingsRefusalTest.ChartAStoredUnitByItsMappingsAndKeepThem_WhenTheyBreakTheRules and SaveTheEditAndKeepTheMappings_* pin charting and the forgiven save; CycleTimeDefinitionsRefusalTest.ListAStoredUnorderedDefinitionAsUsable_WhenTheTeamIsLoaded and SaveTheEditAndKeepTheDefinition_* pin listing and the forgiven save.
```

## Charter

None.

## Examination

### E1

met

#### Observations

```text
Probe 1 backend-tests RefusalTest: 115 total, 115 passed, run successful. Passed names relevant to rows: RefuseThresholdsOutsideZeroTo365Days_WithTheWordsOfTheFirstBadField_WhenTheyAreBuilt for (-1,0), (366,0), (0,-1), (0,366), (366,-1), (-1,366) with texts 'Staleness threshold must be between 0 and 365 days.' or 'Blocked staleness threshold must be between 0 and 365 days.' per first bad field; TakeThresholdsAtTheEndsOfTheRange_WhenTheyAreBuiltAndHandedToAUnit for (0,365),(365,0) passed; JudgeAStoredItemByItsStoredDays_WhenTheStoredThresholdIsOutsideTheRange passed for Team and Portfolio; KeepAStoredThresholdOutsideTheRange_WhenItIsReadFromARow passed; OfferNoWayToBuildThresholds_ExceptByTakingOrByReadingARow passed; AnswerBadRequestWithThePlainText_WhenASingleTextRefusalReachesTheFilter and AnswerBadRequestWithTheTextsInOrder_WhenARefusalWithSeveralTextsReachesTheFilter passed; AnswerTheWholeListOfTexts_WhenATeamIsEditedOrCreatedWithSeveralBrokenMappings, ...PortfolioIs..., AnswerTheListOfTextsAndNotNotFound_WhenATeamThatDoesNotExistIsEditedWithBrokenMappings, ...Portfolio... passed; AnswerTheEarlierRefusalAndNotTheCycleTimes_WhenASettingBeforeThemIsRefusedToo(StalenessOutsideTheRange, 'Staleness threshold must be between 0 and 365 days.') passed; RefuseWithEveryTextInTheOrderOfTheSave_WhenEveryRuleIsBrokenAtOnce passed; RefuseWithTheRepeatedNameAndTheShadowingTogether_WhenTheBodyBreaksBoth passed; ChartAStoredUnitByItsMappingsAndKeepThem_WhenTheyBreakTheRules Team and Portfolio passed; KeepStoredMappingsThatBreakTheRules_WhenTheyAreReadFromARow and OfferNoWayToBuildStateMappings_ExceptByTakingOrByReadingARow passed; RefuseOnlyTheMappingThisSaveAdds_WhenTheStoredUnitHoldsAnotherBrokenOne, RefuseTheMapping_WhenNoStoredUnitHoldsIt, ..._WhenOnlyAnotherPortfolioThanTheOneEditedHoldsIt, ..._WhenOnlyAnotherTeamThanTheOneEditedHoldsIt, ..._WhenTheStoredUnitHoldsADifferentMappingOfTheSameName passed; TakeTheMappings_WhenTheStoredUnitHoldsTheSameMappingThatBreaksTheRules and SaveTheEditAndKeepTheMappings_WhenTheStoredTeam/PortfolioHoldsTheBrokenMappingAndItComesBackUnchanged passed; AnswerTheWholeListOfTexts_WhenATeamIsEditedOrCreatedWithSeveralBrokenCycleTimesOnAPremiumLicense passed; IgnoreTheSentListAndKeepTheStoredDefinitions_WhenATeamIsEditedWithBrokenCycleTimesWithoutAPremiumLicense passed; KeepStoredDefinitionsThatBreakTheRules_WhenTheyAreReadFromARow, ListAStoredUnorderedDefinitionAsUsable_WhenTheTeamIsLoaded, SaveTheEditAndKeepTheDefinition_WhenTheStoredTeamHoldsTheUnorderedDefinition... passed; RefuseTheDefinition_WhenTheSaveMovesAStoredDefinitionSoItsEndComesBeforeItsStart and RefuseTheRepeatedName_WhenTheStoredTeamHoldsBothDefinitionsAndTheyComeBackUnchanged passed; RefuseWithEveryTextInTheOrderOfTheSave passed. Names carry no HTTP status, no stored-row readback after accepted save, no wire capture. Pass result is name only; no request or response body shown.
```

```text
Probe 3 backend-tests StalenessThresholdSettingsIntegrationTest: 13 total, 13 passed, run successful. Names: PutTeam_ThresholdAboveRange_ReturnsBadRequest; PutTeam_ThresholdBelowRange_ReturnsBadRequest; PutPortfolio_ThresholdAboveRange_ReturnsBadRequest; PutPortfolio_ThresholdBelowRange_ReturnsBadRequest (HTTP BadRequest by name, over the web host); PutTeam_TeamAdminSetsThresholdToFourteen_SettingsRoundTripsTheNewThreshold; PutTeam_TeamAdminSetsThresholdToZero_PersistsZeroToDisableHighlighting; PutPortfolio_PortfolioAdminSetsThresholdToThirty_SettingsRoundTripsTheNewThreshold; PutPortfolio_PortfolioAdminSetsThresholdToZero_PersistsZeroToDisableHighlighting (accepted, read back by name); GetTeamSettings_NewlyCreatedTeam_ExposesDefaultStalenessThresholdOfZero; GetPortfolioSettings_NewlyCreatedPortfolio_ExposesDefaultStalenessThresholdOfZero; PutTeam_NonTeamAdminSetsThreshold_ReturnsForbidden; PutPortfolio_NonPortfolioAdminSetsThreshold_ReturnsForbidden. Not shown by any name: 365 accepted over the wire, CreateTeam/CreatePortfolio over the wire, blocked staleness over the wire, a stored 400 row read back through the host, a stored invalid unit still listed or charted over the wire, state mapping or cycle time status on the wire. Names only; no request body, status code or response text captured by the probe.
```

### E2

met

#### Observations

```text
Probe 1 backend-tests RefusalTest: 115 total, 115 passed, run successful. Passed names relevant to rows: RefuseThresholdsOutsideZeroTo365Days_WithTheWordsOfTheFirstBadField_WhenTheyAreBuilt for (-1,0), (366,0), (0,-1), (0,366), (366,-1), (-1,366) with texts 'Staleness threshold must be between 0 and 365 days.' or 'Blocked staleness threshold must be between 0 and 365 days.' per first bad field; TakeThresholdsAtTheEndsOfTheRange_WhenTheyAreBuiltAndHandedToAUnit for (0,365),(365,0) passed; JudgeAStoredItemByItsStoredDays_WhenTheStoredThresholdIsOutsideTheRange passed for Team and Portfolio; KeepAStoredThresholdOutsideTheRange_WhenItIsReadFromARow passed; OfferNoWayToBuildThresholds_ExceptByTakingOrByReadingARow passed; AnswerBadRequestWithThePlainText_WhenASingleTextRefusalReachesTheFilter and AnswerBadRequestWithTheTextsInOrder_WhenARefusalWithSeveralTextsReachesTheFilter passed; AnswerTheWholeListOfTexts_WhenATeamIsEditedOrCreatedWithSeveralBrokenMappings, ...PortfolioIs..., AnswerTheListOfTextsAndNotNotFound_WhenATeamThatDoesNotExistIsEditedWithBrokenMappings, ...Portfolio... passed; AnswerTheEarlierRefusalAndNotTheCycleTimes_WhenASettingBeforeThemIsRefusedToo(StalenessOutsideTheRange, 'Staleness threshold must be between 0 and 365 days.') passed; RefuseWithEveryTextInTheOrderOfTheSave_WhenEveryRuleIsBrokenAtOnce passed; RefuseWithTheRepeatedNameAndTheShadowingTogether_WhenTheBodyBreaksBoth passed; ChartAStoredUnitByItsMappingsAndKeepThem_WhenTheyBreakTheRules Team and Portfolio passed; KeepStoredMappingsThatBreakTheRules_WhenTheyAreReadFromARow and OfferNoWayToBuildStateMappings_ExceptByTakingOrByReadingARow passed; RefuseOnlyTheMappingThisSaveAdds_WhenTheStoredUnitHoldsAnotherBrokenOne, RefuseTheMapping_WhenNoStoredUnitHoldsIt, ..._WhenOnlyAnotherPortfolioThanTheOneEditedHoldsIt, ..._WhenOnlyAnotherTeamThanTheOneEditedHoldsIt, ..._WhenTheStoredUnitHoldsADifferentMappingOfTheSameName passed; TakeTheMappings_WhenTheStoredUnitHoldsTheSameMappingThatBreaksTheRules and SaveTheEditAndKeepTheMappings_WhenTheStoredTeam/PortfolioHoldsTheBrokenMappingAndItComesBackUnchanged passed; AnswerTheWholeListOfTexts_WhenATeamIsEditedOrCreatedWithSeveralBrokenCycleTimesOnAPremiumLicense passed; IgnoreTheSentListAndKeepTheStoredDefinitions_WhenATeamIsEditedWithBrokenCycleTimesWithoutAPremiumLicense passed; KeepStoredDefinitionsThatBreakTheRules_WhenTheyAreReadFromARow, ListAStoredUnorderedDefinitionAsUsable_WhenTheTeamIsLoaded, SaveTheEditAndKeepTheDefinition_WhenTheStoredTeamHoldsTheUnorderedDefinition... passed; RefuseTheDefinition_WhenTheSaveMovesAStoredDefinitionSoItsEndComesBeforeItsStart and RefuseTheRepeatedName_WhenTheStoredTeamHoldsBothDefinitionsAndTheyComeBackUnchanged passed; RefuseWithEveryTextInTheOrderOfTheSave passed. Names carry no HTTP status, no stored-row readback after accepted save, no wire capture. Pass result is name only; no request or response body shown.
```

### E3

met

#### Observations

```text
Probe 2 backend-tests CycleTimeDefinition: 79 total, 79 passed, run successful. Passed names relevant to E3: Validate_BlankName_IsRejected; Validate_DuplicateNames_AreRejected; Validate_EndStateEqualsStartState_IsRejected; Validate_EndStateAfterStartState_IsAccepted; Validate_StartAndEndOnTheFirstStateOfTheWorkflow_IsRejected; Validate_NewDefinitionInsideOneGroup_IsRejected; Validate_BlankStartState_IsNotRejectedAtSave; Validate_EndStateMissingFromTheWorkflow_IsNotRejectedAtSave; Validate_MissingBoundaryState_IsNotRejectedAtSave_PresenceIsReadTime; CycleTimesConfig_IsPremiumGated_NonPremiumWriteRefused; AnswerTheWholeListOfTexts_WhenATeamIsEditedOrCreatedWithSeveralBrokenCycleTimesOnAPremiumLicense; IgnoreTheSentListAndKeepTheStoredDefinitions_WhenATeamIsEditedWithBrokenCycleTimesWithoutAPremiumLicense; KeepStoredDefinitionsThatBreakTheRules_WhenTheyAreReadFromARow; ListAStoredUnorderedDefinitionAsUsable_WhenTheTeamIsLoaded; SaveTheEditAndKeepTheDefinition_WhenTheStoredTeamHoldsTheUnorderedDefinitionAndItComesBackUnchanged; RefuseTheDefinition_WhenTheSaveMovesAStoredDefinitionSoItsEndComesBeforeItsStart; RefuseTheRepeatedName_WhenTheStoredTeamHoldsBothDefinitionsAndTheyComeBackUnchanged; RefuseWithEveryTextInTheOrderOfTheSave_WhenEveryRuleIsBrokenAtOnce; AnswerTheEarlierRefusalAndNotTheCycleTimes_WhenASettingBeforeThemIsRefusedToo(StalenessOutsideTheRange); SaveEmptyOrDuplicateName_RejectedInline_NothingPersisted; SaveEndStateBeforeStartState_RejectedInline_NothingPersisted (end-to-end integration names); SaveDefinition_RequiresTeamAdmin_ViewerIsForbidden; ChartScopedAroundAMapping and NamedCycleTime* chart names passed. Names only: no HTTP status, no Portfolio cycle time behaviour, no license-purchase path. Name 'Validate_EndStateAfterStartState_IsAccepted' and the non-rejection names show accept at save for some states; the list text order is not shown in any name in this probe beyond RefuseWithEveryTextInTheOrderOfTheSave test name.
```

### E4

met

#### Observations

```text
Probe 1 backend-tests RefusalTest: 115 total, 115 passed, run successful. Passed names relevant to rows: RefuseThresholdsOutsideZeroTo365Days_WithTheWordsOfTheFirstBadField_WhenTheyAreBuilt for (-1,0), (366,0), (0,-1), (0,366), (366,-1), (-1,366) with texts 'Staleness threshold must be between 0 and 365 days.' or 'Blocked staleness threshold must be between 0 and 365 days.' per first bad field; TakeThresholdsAtTheEndsOfTheRange_WhenTheyAreBuiltAndHandedToAUnit for (0,365),(365,0) passed; JudgeAStoredItemByItsStoredDays_WhenTheStoredThresholdIsOutsideTheRange passed for Team and Portfolio; KeepAStoredThresholdOutsideTheRange_WhenItIsReadFromARow passed; OfferNoWayToBuildThresholds_ExceptByTakingOrByReadingARow passed; AnswerBadRequestWithThePlainText_WhenASingleTextRefusalReachesTheFilter and AnswerBadRequestWithTheTextsInOrder_WhenARefusalWithSeveralTextsReachesTheFilter passed; AnswerTheWholeListOfTexts_WhenATeamIsEditedOrCreatedWithSeveralBrokenMappings, ...PortfolioIs..., AnswerTheListOfTextsAndNotNotFound_WhenATeamThatDoesNotExistIsEditedWithBrokenMappings, ...Portfolio... passed; AnswerTheEarlierRefusalAndNotTheCycleTimes_WhenASettingBeforeThemIsRefusedToo(StalenessOutsideTheRange, 'Staleness threshold must be between 0 and 365 days.') passed; RefuseWithEveryTextInTheOrderOfTheSave_WhenEveryRuleIsBrokenAtOnce passed; RefuseWithTheRepeatedNameAndTheShadowingTogether_WhenTheBodyBreaksBoth passed; ChartAStoredUnitByItsMappingsAndKeepThem_WhenTheyBreakTheRules Team and Portfolio passed; KeepStoredMappingsThatBreakTheRules_WhenTheyAreReadFromARow and OfferNoWayToBuildStateMappings_ExceptByTakingOrByReadingARow passed; RefuseOnlyTheMappingThisSaveAdds_WhenTheStoredUnitHoldsAnotherBrokenOne, RefuseTheMapping_WhenNoStoredUnitHoldsIt, ..._WhenOnlyAnotherPortfolioThanTheOneEditedHoldsIt, ..._WhenOnlyAnotherTeamThanTheOneEditedHoldsIt, ..._WhenTheStoredUnitHoldsADifferentMappingOfTheSameName passed; TakeTheMappings_WhenTheStoredUnitHoldsTheSameMappingThatBreaksTheRules and SaveTheEditAndKeepTheMappings_WhenTheStoredTeam/PortfolioHoldsTheBrokenMappingAndItComesBackUnchanged passed; AnswerTheWholeListOfTexts_WhenATeamIsEditedOrCreatedWithSeveralBrokenCycleTimesOnAPremiumLicense passed; IgnoreTheSentListAndKeepTheStoredDefinitions_WhenATeamIsEditedWithBrokenCycleTimesWithoutAPremiumLicense passed; KeepStoredDefinitionsThatBreakTheRules_WhenTheyAreReadFromARow, ListAStoredUnorderedDefinitionAsUsable_WhenTheTeamIsLoaded, SaveTheEditAndKeepTheDefinition_WhenTheStoredTeamHoldsTheUnorderedDefinition... passed; RefuseTheDefinition_WhenTheSaveMovesAStoredDefinitionSoItsEndComesBeforeItsStart and RefuseTheRepeatedName_WhenTheStoredTeamHoldsBothDefinitionsAndTheyComeBackUnchanged passed; RefuseWithEveryTextInTheOrderOfTheSave passed. Names carry no HTTP status, no stored-row readback after accepted save, no wire capture. Pass result is name only; no request or response body shown.
```

```text
Probe 2 backend-tests CycleTimeDefinition: 79 total, 79 passed, run successful. Passed names relevant to E3: Validate_BlankName_IsRejected; Validate_DuplicateNames_AreRejected; Validate_EndStateEqualsStartState_IsRejected; Validate_EndStateAfterStartState_IsAccepted; Validate_StartAndEndOnTheFirstStateOfTheWorkflow_IsRejected; Validate_NewDefinitionInsideOneGroup_IsRejected; Validate_BlankStartState_IsNotRejectedAtSave; Validate_EndStateMissingFromTheWorkflow_IsNotRejectedAtSave; Validate_MissingBoundaryState_IsNotRejectedAtSave_PresenceIsReadTime; CycleTimesConfig_IsPremiumGated_NonPremiumWriteRefused; AnswerTheWholeListOfTexts_WhenATeamIsEditedOrCreatedWithSeveralBrokenCycleTimesOnAPremiumLicense; IgnoreTheSentListAndKeepTheStoredDefinitions_WhenATeamIsEditedWithBrokenCycleTimesWithoutAPremiumLicense; KeepStoredDefinitionsThatBreakTheRules_WhenTheyAreReadFromARow; ListAStoredUnorderedDefinitionAsUsable_WhenTheTeamIsLoaded; SaveTheEditAndKeepTheDefinition_WhenTheStoredTeamHoldsTheUnorderedDefinitionAndItComesBackUnchanged; RefuseTheDefinition_WhenTheSaveMovesAStoredDefinitionSoItsEndComesBeforeItsStart; RefuseTheRepeatedName_WhenTheStoredTeamHoldsBothDefinitionsAndTheyComeBackUnchanged; RefuseWithEveryTextInTheOrderOfTheSave_WhenEveryRuleIsBrokenAtOnce; AnswerTheEarlierRefusalAndNotTheCycleTimes_WhenASettingBeforeThemIsRefusedToo(StalenessOutsideTheRange); SaveEmptyOrDuplicateName_RejectedInline_NothingPersisted; SaveEndStateBeforeStartState_RejectedInline_NothingPersisted (end-to-end integration names); SaveDefinition_RequiresTeamAdmin_ViewerIsForbidden; ChartScopedAroundAMapping and NamedCycleTime* chart names passed. Names only: no HTTP status, no Portfolio cycle time behaviour, no license-purchase path. Name 'Validate_EndStateAfterStartState_IsAccepted' and the non-rejection names show accept at save for some states; the list text order is not shown in any name in this probe beyond RefuseWithEveryTextInTheOrderOfTheSave test name.
```

### E5

unmet

#### Observations

```text
Probe 1 backend-tests RefusalTest: 115 total, 115 passed, run successful. Passed names relevant to rows: RefuseThresholdsOutsideZeroTo365Days_WithTheWordsOfTheFirstBadField_WhenTheyAreBuilt for (-1,0), (366,0), (0,-1), (0,366), (366,-1), (-1,366) with texts 'Staleness threshold must be between 0 and 365 days.' or 'Blocked staleness threshold must be between 0 and 365 days.' per first bad field; TakeThresholdsAtTheEndsOfTheRange_WhenTheyAreBuiltAndHandedToAUnit for (0,365),(365,0) passed; JudgeAStoredItemByItsStoredDays_WhenTheStoredThresholdIsOutsideTheRange passed for Team and Portfolio; KeepAStoredThresholdOutsideTheRange_WhenItIsReadFromARow passed; OfferNoWayToBuildThresholds_ExceptByTakingOrByReadingARow passed; AnswerBadRequestWithThePlainText_WhenASingleTextRefusalReachesTheFilter and AnswerBadRequestWithTheTextsInOrder_WhenARefusalWithSeveralTextsReachesTheFilter passed; AnswerTheWholeListOfTexts_WhenATeamIsEditedOrCreatedWithSeveralBrokenMappings, ...PortfolioIs..., AnswerTheListOfTextsAndNotNotFound_WhenATeamThatDoesNotExistIsEditedWithBrokenMappings, ...Portfolio... passed; AnswerTheEarlierRefusalAndNotTheCycleTimes_WhenASettingBeforeThemIsRefusedToo(StalenessOutsideTheRange, 'Staleness threshold must be between 0 and 365 days.') passed; RefuseWithEveryTextInTheOrderOfTheSave_WhenEveryRuleIsBrokenAtOnce passed; RefuseWithTheRepeatedNameAndTheShadowingTogether_WhenTheBodyBreaksBoth passed; ChartAStoredUnitByItsMappingsAndKeepThem_WhenTheyBreakTheRules Team and Portfolio passed; KeepStoredMappingsThatBreakTheRules_WhenTheyAreReadFromARow and OfferNoWayToBuildStateMappings_ExceptByTakingOrByReadingARow passed; RefuseOnlyTheMappingThisSaveAdds_WhenTheStoredUnitHoldsAnotherBrokenOne, RefuseTheMapping_WhenNoStoredUnitHoldsIt, ..._WhenOnlyAnotherPortfolioThanTheOneEditedHoldsIt, ..._WhenOnlyAnotherTeamThanTheOneEditedHoldsIt, ..._WhenTheStoredUnitHoldsADifferentMappingOfTheSameName passed; TakeTheMappings_WhenTheStoredUnitHoldsTheSameMappingThatBreaksTheRules and SaveTheEditAndKeepTheMappings_WhenTheStoredTeam/PortfolioHoldsTheBrokenMappingAndItComesBackUnchanged passed; AnswerTheWholeListOfTexts_WhenATeamIsEditedOrCreatedWithSeveralBrokenCycleTimesOnAPremiumLicense passed; IgnoreTheSentListAndKeepTheStoredDefinitions_WhenATeamIsEditedWithBrokenCycleTimesWithoutAPremiumLicense passed; KeepStoredDefinitionsThatBreakTheRules_WhenTheyAreReadFromARow, ListAStoredUnorderedDefinitionAsUsable_WhenTheTeamIsLoaded, SaveTheEditAndKeepTheDefinition_WhenTheStoredTeamHoldsTheUnorderedDefinition... passed; RefuseTheDefinition_WhenTheSaveMovesAStoredDefinitionSoItsEndComesBeforeItsStart and RefuseTheRepeatedName_WhenTheStoredTeamHoldsBothDefinitionsAndTheyComeBackUnchanged passed; RefuseWithEveryTextInTheOrderOfTheSave passed. Names carry no HTTP status, no stored-row readback after accepted save, no wire capture. Pass result is name only; no request or response body shown.
```

```text
Probe 2 backend-tests CycleTimeDefinition: 79 total, 79 passed, run successful. Passed names relevant to E3: Validate_BlankName_IsRejected; Validate_DuplicateNames_AreRejected; Validate_EndStateEqualsStartState_IsRejected; Validate_EndStateAfterStartState_IsAccepted; Validate_StartAndEndOnTheFirstStateOfTheWorkflow_IsRejected; Validate_NewDefinitionInsideOneGroup_IsRejected; Validate_BlankStartState_IsNotRejectedAtSave; Validate_EndStateMissingFromTheWorkflow_IsNotRejectedAtSave; Validate_MissingBoundaryState_IsNotRejectedAtSave_PresenceIsReadTime; CycleTimesConfig_IsPremiumGated_NonPremiumWriteRefused; AnswerTheWholeListOfTexts_WhenATeamIsEditedOrCreatedWithSeveralBrokenCycleTimesOnAPremiumLicense; IgnoreTheSentListAndKeepTheStoredDefinitions_WhenATeamIsEditedWithBrokenCycleTimesWithoutAPremiumLicense; KeepStoredDefinitionsThatBreakTheRules_WhenTheyAreReadFromARow; ListAStoredUnorderedDefinitionAsUsable_WhenTheTeamIsLoaded; SaveTheEditAndKeepTheDefinition_WhenTheStoredTeamHoldsTheUnorderedDefinitionAndItComesBackUnchanged; RefuseTheDefinition_WhenTheSaveMovesAStoredDefinitionSoItsEndComesBeforeItsStart; RefuseTheRepeatedName_WhenTheStoredTeamHoldsBothDefinitionsAndTheyComeBackUnchanged; RefuseWithEveryTextInTheOrderOfTheSave_WhenEveryRuleIsBrokenAtOnce; AnswerTheEarlierRefusalAndNotTheCycleTimes_WhenASettingBeforeThemIsRefusedToo(StalenessOutsideTheRange); SaveEmptyOrDuplicateName_RejectedInline_NothingPersisted; SaveEndStateBeforeStartState_RejectedInline_NothingPersisted (end-to-end integration names); SaveDefinition_RequiresTeamAdmin_ViewerIsForbidden; ChartScopedAroundAMapping and NamedCycleTime* chart names passed. Names only: no HTTP status, no Portfolio cycle time behaviour, no license-purchase path. Name 'Validate_EndStateAfterStartState_IsAccepted' and the non-rejection names show accept at save for some states; the list text order is not shown in any name in this probe beyond RefuseWithEveryTextInTheOrderOfTheSave test name.
```

```text
Probe 3 backend-tests StalenessThresholdSettingsIntegrationTest: 13 total, 13 passed, run successful. Names: PutTeam_ThresholdAboveRange_ReturnsBadRequest; PutTeam_ThresholdBelowRange_ReturnsBadRequest; PutPortfolio_ThresholdAboveRange_ReturnsBadRequest; PutPortfolio_ThresholdBelowRange_ReturnsBadRequest (HTTP BadRequest by name, over the web host); PutTeam_TeamAdminSetsThresholdToFourteen_SettingsRoundTripsTheNewThreshold; PutTeam_TeamAdminSetsThresholdToZero_PersistsZeroToDisableHighlighting; PutPortfolio_PortfolioAdminSetsThresholdToThirty_SettingsRoundTripsTheNewThreshold; PutPortfolio_PortfolioAdminSetsThresholdToZero_PersistsZeroToDisableHighlighting (accepted, read back by name); GetTeamSettings_NewlyCreatedTeam_ExposesDefaultStalenessThresholdOfZero; GetPortfolioSettings_NewlyCreatedPortfolio_ExposesDefaultStalenessThresholdOfZero; PutTeam_NonTeamAdminSetsThreshold_ReturnsForbidden; PutPortfolio_NonPortfolioAdminSetsThreshold_ReturnsForbidden. Not shown by any name: 365 accepted over the wire, CreateTeam/CreatePortfolio over the wire, blocked staleness over the wire, a stored 400 row read back through the host, a stored invalid unit still listed or charted over the wire, state mapping or cycle time status on the wire. Names only; no request body, status code or response text captured by the probe.
```

observation_gap

#### Waiver

None.
