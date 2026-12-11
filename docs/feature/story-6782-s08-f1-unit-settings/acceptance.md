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
