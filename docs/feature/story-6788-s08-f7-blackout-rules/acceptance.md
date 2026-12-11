# Acceptance brief: story\-6788\-s08\-f7\-blackout\-rules

## Slices

### S1

##### Covers

P1

```text
Build a blackout period whose start is one day after its end, and one whose start is the latest day and end the earliest day
```

```text
Both builds are refused with the text: Start date must be on or before end date.
```

```text
A period that ends before it starts is never accepted, and the person sees the same text as today
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/BlackoutPeriodRefusesInvalidRangeTest\.cs

BuildingAPeriodWithItsStartOneDayAfterItsEnd\_IsRefusedWithTheRangeText

```text
The refusal text is changed, or a refusal comes only for the widest gap, or a same-day period is refused too
```

###### Obligations



##### Covers

P3

```text
Build periods with the same day, a multi-day range, the earliest day, the latest day, and an empty description
```

```text
Each build returns a period holding the given start, end and description
```

```text
Valid blackout periods, including single-day ones, are still accepted unchanged
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/BlackoutPeriodRefusesInvalidRangeTest\.cs

BuildingAPeriodWhoseStartIsOnOrBeforeItsEnd\_KeepsTheStartTheEndAndTheDescription

```text
A same-day period is refused (start >= end), or a value is dropped or swapped
```

###### Obligations



##### Covers

P3

```text
Change an existing period with id 7 to a replacement period
```

```text
The existing period holds the replacement start, end and description and keeps id 7
```

```text
Changing a blackout period updates its dates and description in place
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/BlackoutPeriodRefusesInvalidRangeTest\.cs

ChangingAPeriodToAReplacement\_TakesOverStartEndAndDescriptionAndKeepsItsId

```text
Only some of the three values are copied, or the id is overwritten
```

###### Obligations

None.

##### Covers

P1

```text
Create a blackout period with start after end
```

```text
ArgumentException with the exact range text; nothing added, saved or announced
```

```text
Creating an inverted period answers 400 with the same text and stores nothing
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/BlackoutPeriodRefusesInvalidRangeTest\.cs

CreatingAPeriodWithItsStartAfterItsEnd\_IsRefusedWithTheRangeTextAndNothingIsSavedOrAnnounced

```text
The period is saved before the refusal, or the text changes
```

###### Obligations



##### Covers

P1

```text
Change a stored period to a start after its end
```

```text
ArgumentException with the exact range text; stored dates and description unchanged; nothing saved or announced
```

```text
A rejected change leaves the stored blackout period as it was
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/BlackoutPeriodRefusesInvalidRangeTest\.cs

ChangingAnExistingPeriodToAStartAfterItsEnd\_IsRefusedWithTheRangeTextAndTheStoredPeriodStaysAsItWas

```text
The stored values are overwritten before the refusal
```

###### Obligations



##### Covers

P1

```text
Change a period with an id no store holds, with a start after its end
```

```text
ArgumentException with the exact range text; the store is never asked for the id or saved
```

```text
A bad range answers 400 even for an unknown id, not 404
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/BlackoutPeriodRefusesInvalidRangeTest\.cs

ChangingAPeriodNoStoreHoldsToAStartAfterItsEnd\_IsRefusedForTheRangeAndNotAsNotFound

```text
The id is looked up first and a not-found refusal wins
```

###### Obligations



##### Covers

P3

```text
Expand a recurring blackout rule into its one-day periods
```

```text
One period per matching day, each with start equal to end equal to that day and the rule description, as before
```

```text
Recurring blackout days still appear in the calendar exactly as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Domain\/RecurringBlackoutRuleExtensionsTest\.cs

ExpandToBlackoutDays\_EveryFourthFriday\_MatchesAnchoredFridaysAndSkipsOffWeekFridays

```text
The one-day periods are built with a start after the end or lose the description
```

###### Obligations



## Expectations

### Rows

#### E1

##### Promises

P1

```text
Creating a blackout period whose start day is after its end day is refused and nothing is saved.
```

```text
backend-tests shows scenario names only, so the refusal status and message text are not seen; no check that a later listing lacks the period.
```

None.

None.

None.

#### E2

##### Promises

P1

```text
Updating an existing blackout period so its start day is after its end day is refused and the period keeps its previous dates.
```

```text
backend-tests shows scenario names only, so the refusal status and message text are not seen; the period's dates are seen only if a scenario name states them.
```

None.

None.

None.

#### E3

##### Promises

P2

```text
Creating or updating a recurring blackout rule that has no weekday is refused and nothing is saved.
```

```text
backend-tests shows scenario names only, so the refusal status and message text are not seen; no check of the rule as shown to a user afterwards.
```

None.

None.

None.

#### E4

##### Promises

P2

```text
Creating or updating a recurring blackout rule whose repeat interval is below one week, or whose end is before its start, is refused and nothing is saved.
```

```text
backend-tests shows scenario names only, so the refusal status and message text are not seen; each sub-case is seen only if its own scenario runs.
```

None.

None.

None.

#### E5

##### Promises

P3

```text
A valid blackout period and a valid recurring blackout rule can be created, read back with the same dates, and take effect on the days they cover.
```

```text
backend-tests shows scenario names only, so response bodies and stored values are not seen; the effect on covered days is seen only if a scenario names it.
```

None.

None.

None.

#### E6

##### Promises

P3

```text
Blackout data stored before this change still loads, and the database model matches the last migration so no schema change is pending.
```

```text
ef-model-unchanged compares the model with the last migration only; it does not show that earlier stored rows load, and routes and response shapes are not visible to any probe.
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
