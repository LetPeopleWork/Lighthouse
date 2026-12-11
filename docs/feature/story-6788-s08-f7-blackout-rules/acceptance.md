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



### S2

##### Covers

P2

```text
Build a recurring blackout rule with no weekday, with an interval of zero or below, or with an end before its start, alone and in combinations (all three together too)
```

```text
The build is refused with the text of the first failing check in the order weekday, interval, end: the weekday text, else the interval text, else the end text
```

```text
A rule that can never repeat, or never advance, is refused with the same message the API gives today
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/RecurringBlackoutRuleRefusesInvalidRecurrenceTest\.cs

BuildingAnInvalidRule\_IsRefusedWithTheTextOfTheFirstFailingCheck

```text
The checks run in another order, so a combination gives a later check's text
```

###### Obligations




##### Covers

P3

```text
Build a recurring blackout rule with an interval of one, an end equal to its start, a later end, or no end, and change the caller's weekday list afterwards
```

```text
The rule is built holding the weekdays, interval, start, end and description given; the rule keeps its own copy of the weekdays
```

```text
Valid recurring rules are accepted as before and keep what the user entered
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/RecurringBlackoutRuleRefusesInvalidRecurrenceTest\.cs

BuildingAValidRule\_KeepsTheWeekdaysTheIntervalTheStartTheEndAndTheDescription

```text
The end check uses a strict comparison, or the caller's list is kept by reference
```

###### Obligations


##### Covers

P3

```text
Change a stored rule to a replacement rule, then change the replacement's weekday list
```

```text
The stored rule takes over weekdays, interval, start, end and description, keeps its id, and does not share the list with the replacement
```

```text
Updating a rule changes everything the user edited and nothing else
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/RecurringBlackoutRuleRefusesInvalidRecurrenceTest\.cs

ChangingARuleToAReplacement\_TakesOverEveryValueKeepsItsIdAndDoesNotShareTheWeekdayList

```text
Become copies all but one field, resets the id, or shares the weekday list
```

###### Obligations


##### Covers

P2

```text
Update a rule for an id no store holds, once with an end before its start and once with an interval of zero
```

```text
Each update is refused with its own text (end text, interval text) before the id is looked up: the id is never looked up, nothing is saved and no change is announced
```

```text
A bad update answers 400 with the right text, not 404
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/RecurringBlackoutRuleRefusesInvalidRecurrenceTest\.cs

ChangingARule\_IsRefusedBeforeTheRuleIsLookedUp

```text
The end or the interval check runs after the id lookup, giving not found
```

###### Obligations



##### Covers

P2

```text
Create a recurring blackout rule with no weekday, with an interval of zero, or with an end before its start
```

```text
Each is refused with its own text; nothing is added or saved and no change is announced
```

```text
A bad new rule answers 400 with the same text as today and is not stored
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/RecurringBlackoutRuleServiceTest\.cs

Create\_InvalidDto\_ThrowsArgumentExceptionAndDoesNotPersist

```text
The refusal is dropped from create, or the store is written before the check
```

###### Obligations


##### Covers

P3

```text
Turn a recurring blackout rule into its transfer form and back
```

```text
Every field survives the round trip
```

```text
Rules shown and saved through the API keep all their fields
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/RecurringBlackoutRuleDtoTest\.cs

ToEntity\_GivenDtoWithBoundedEnd\_PreservesAllFields

```text
A field is dropped when the transfer form builds the rule
```

###### Obligations


### S3

##### Covers

P1

```text
Read the public setters and public constructors of a blackout period
```

```text
No public setter for start, end or description
```

```text
No caller can set a blackout period to a start after its end once it has passed the check
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/BlackoutEntitiesAreClosedTest\.cs

ABlackoutPeriod\_OffersNoPublicWayToSetItsStartItsEndOrItsDescription

```text
Start or End keeps a public setter, or init
```

###### Obligations



##### Covers

P1

```text
Read the public constructors of a blackout period
```

```text
Only the constructor taking start, end and description is public; no parameterless one
```

```text
A blackout period cannot be built without the range check
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/BlackoutEntitiesAreClosedTest\.cs

ABlackoutPeriod\_CanOnlyBeBuiltByGivingItsStartItsEndAndItsDescription

```text
A public parameterless constructor stays but the setters are closed
```

###### Obligations



##### Covers

P2

```text
Read the public setters of a recurring blackout rule
```

```text
No public setter for weekdays, interval, start, end or description
```

```text
No caller can set a rule to no weekday, an interval below one or an end before its start after the check
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/BlackoutEntitiesAreClosedTest\.cs

ARecurringBlackoutRule\_OffersNoPublicWayToSetItsWeekdaysItsIntervalItsStartItsEndOrItsDescription

```text
One property, such as the interval, keeps a public setter
```

###### Obligations



##### Covers

P2

```text
Read the public constructors of a recurring blackout rule
```

```text
Only the constructor taking weekdays, interval, start, end and description is public
```

```text
A recurring blackout rule cannot be built without the recurrence check
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/BlackoutEntitiesAreClosedTest\.cs

ARecurringBlackoutRule\_CanOnlyBeBuiltByGivingItsWeekdaysItsIntervalItsStartItsEndAndItsDescription

```text
A public parameterless constructor stays but the setters are closed
```

###### Obligations



##### Covers

P3

```text
Read the setter of the id on both blackout types
```

```text
Id keeps a public setter on both
```

```text
Stores still save and update blackouts
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/BlackoutEntitiesAreClosedTest\.cs

ABlackoutEntity\_StillLetsTheStoreSetItsId

```text
Id is closed together with the other setters
```

###### Obligations


##### Covers

P1

P2

```text
Run the closed check on a made-up open type
```

```text
The open type is reported by type and member name for each open setter and constructor
```

```text
The closed check can fail and names what is open
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/BlackoutEntitiesAreClosedTest\.cs

TheClosedCheck\_NamesTheTypeAndTheMemberOfAMadeUpTypeThatStaysOpen

```text
The check ignores init setters or public constructors
```

###### Obligations


##### Covers

P1

P2

```text
Run the closed check on a made-up closed type
```

```text
Nothing reported
```

```text
The check does not flag a closed type
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/BlackoutEntitiesAreClosedTest\.cs

TheClosedCheck\_FindsNothingToReportOnAMadeUpTypeThatIsClosed

```text
The check reports every type
```

###### Obligations


##### Covers

P3

```text
Store a period with start after end in the database, then load it in a new scope
```

```text
It loads with the start, end and description as stored
```

```text
Stored rows from before the check still load
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/BlackoutEntitiesAreClosedTest\.cs

AStoredPeriodThatStartsAfterItsEnd\_StillLoadsWithTheStartAndEndAsStored

```text
Loading refuses the row or repairs it
```

###### Obligations


##### Covers

P3

```text
Store a rule with no weekday, interval 0 and end before start, then load it in a new scope
```

```text
It loads with every value as stored
```

```text
Stored rules from before the check still load
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/BlackoutEntitiesAreClosedTest\.cs

AStoredRuleWithNoWeekdayAnIntervalOfZeroAndAnEndBeforeItsStart\_StillLoadsWithEveryValueAsStored

```text
Loading repairs the interval or refuses the row
```

###### Obligations


##### Covers

P2

```text
Read the declared type of every public property of a blackout period and of a recurring blackout rule
```

```text
No property hands out a collection its caller can change
```

```text
Clearing the weekdays of a rule cannot leave a rule without a weekday
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/BlackoutEntitiesAreClosedTest\.cs

ABlackoutEntity\_HandsOutNoCollectionItsCallerCanChange

```text
Weekdays is exposed as a live List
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

#### E1

```text
host, under the maintainer's permission for observation gaps
```

```text
2026-12-11T09:46:07Z
```

```text
The probes show test names and pass counts only; no answer contradicts the row.
```

```text
BlackoutPeriodRefusesInvalidRangeTest.CreatingAPeriodWithItsStartAfterItsEnd_IsRefusedWithTheRangeTextAndNothingIsSavedOrAnnounced and BlackoutPeriodsControllerTest.Create_InvalidDates_ReturnsBadRequest pin the text, the status and that nothing is saved.
```

#### E2

```text
host, under the maintainer's permission for observation gaps
```

```text
2026-12-11T09:46:07Z
```

```text
The probes show test names and pass counts only; no answer contradicts the row.
```

```text
BlackoutPeriodRefusesInvalidRangeTest.ChangingAnExistingPeriodToAStartAfterItsEnd_IsRefusedWithTheRangeTextAndTheStoredPeriodStaysAsItWas and BlackoutPeriodsControllerTest.Update_InvalidDates_ReturnsBadRequest pin the text, the status and the dates that stay.
```

#### E3

```text
host, under the maintainer's permission for observation gaps
```

```text
2026-12-11T09:46:08Z
```

```text
The probes show test names and pass counts only; no answer contradicts the row.
```

```text
RecurringBlackoutRulesLifecycleIntegrationTest.CreateRule_WithNoWeekdays_RejectedWithWeekdayRequiredMessage pins status and text over HTTP; RecurringBlackoutRuleServiceTest.Create_InvalidDto_ThrowsArgumentExceptionAndDoesNotPersist and Update_InvalidDto_ThrowsBeforeTouchingRepository pin that nothing is saved.
```

#### E4

```text
host, under the maintainer's permission for observation gaps
```

```text
2026-12-11T09:46:08Z
```

```text
The probes show test names and pass counts only; no answer contradicts the row.
```

```text
RecurringBlackoutRulesLifecycleIntegrationTest.CreateRule_WithIntervalBelowOne_RejectedWithIntervalMessage and CreateRule_WithEndBeforeStart_RejectedWithDateRangeMessage pin status and text over HTTP; RecurringBlackoutRuleRefusesInvalidRecurrenceTest.ChangingARule_IsRefusedBeforeTheRuleIsLookedUp pins the update.
```

#### E5

```text
host, under the maintainer's permission for observation gaps
```

```text
2026-12-11T09:46:08Z
```

```text
The probes show test names and pass counts only; no answer contradicts the row.
```

```text
RecurringBlackoutRulesWeekendsForeverIntegrationTest and RecurringBlackoutRulesIntervalRuleIntegrationTest create a rule over HTTP, list it and show that no forecast date lands on a covered day; BlackoutPeriodServiceTest.GetEffectiveBlackoutDays_* and BlackoutStoresParityOnBothProvidersTests cover the periods.
```

#### E6

```text
host, under the maintainer's permission for observation gaps
```

```text
2026-12-11T09:46:08Z
```

```text
The probes show test names and pass counts only; no answer contradicts the row.
```

```text
BlackoutEntitiesAreClosedTest.AStoredPeriodThatStartsAfterItsEnd_StillLoadsWithTheStartAndEndAsStored and AStoredRuleWithNoWeekdayAnIntervalOfZeroAndAnEndBeforeItsStart_StillLoadsWithEveryValueAsStored load written rows; the examiner saw that both models match their last migration.
```

## Charter

None.

## Examination

### E1

unmet

#### Observations

```text
Probe backend-tests BlackoutPeriod: 95 run, 95 passed, 0 failed (names only, no assertion text or response bodies shown). Names ran incl: CreatingAPeriodWithItsStartAfterItsEnd_IsRefusedWithTheRangeTextAndNothingIsSavedOrAnnounced; ChangingAnExistingPeriodToAStartAfterItsEnd_IsRefusedWithTheRangeTextAndTheStoredPeriodStaysAsItWas; ChangingAPeriodNoStoreHoldsToAStartAfterItsEnd_IsRefusedForTheRangeAndNotAsNotFound; BuildingAPeriodWithItsStartOneDayAfterItsEnd_IsRefusedWithTheRangeText; BuildingAPeriodWithTheLatestDayAsStartAndTheEarliestDayAsEnd_IsRefusedWithTheRangeText; BuildingAPeriodWhoseStartIsOnOrBeforeItsEnd_KeepsTheStartTheEndAndTheDescription (5 rows incl same-day, extremes); Create_StartAfterEnd_ThrowsArgumentException; Update_StartAfterEnd_ThrowsArgumentException; Create_InvalidDates_ReturnsBadRequest; Update_InvalidDates_ReturnsBadRequest; Update_NonExistingId_ReturnsNotFound; Update_NonExistingId_ThrowsKeyNotFoundException; Update_AsNonPremiumUser_Returns403; ABlackoutPeriod_OffersNoPublicWayToSetItsStartItsEndOrItsDescription; ABlackoutPeriod_CanOnlyBeBuiltByGivingItsStartItsEndAndItsDescription; GetAll_WithPeriods_ReturnsOrderedByStartThenEnd; Update_ValidDto_UpdatesExistingPeriod; Create_ValidDto_ReturnsCreatedWithPeriod; Sqlite and Postgres rows of BlackoutPeriods store tests (lookup, existence, reading all, removing) passed. Not shown: refusal HTTP status and message text on routes; stored values; effect on covered days.
```

observation_gap

#### Waiver

None.

### E2

unmet

#### Observations

```text
Probe backend-tests BlackoutPeriod: 95 run, 95 passed, 0 failed (names only, no assertion text or response bodies shown). Names ran incl: CreatingAPeriodWithItsStartAfterItsEnd_IsRefusedWithTheRangeTextAndNothingIsSavedOrAnnounced; ChangingAnExistingPeriodToAStartAfterItsEnd_IsRefusedWithTheRangeTextAndTheStoredPeriodStaysAsItWas; ChangingAPeriodNoStoreHoldsToAStartAfterItsEnd_IsRefusedForTheRangeAndNotAsNotFound; BuildingAPeriodWithItsStartOneDayAfterItsEnd_IsRefusedWithTheRangeText; BuildingAPeriodWithTheLatestDayAsStartAndTheEarliestDayAsEnd_IsRefusedWithTheRangeText; BuildingAPeriodWhoseStartIsOnOrBeforeItsEnd_KeepsTheStartTheEndAndTheDescription (5 rows incl same-day, extremes); Create_StartAfterEnd_ThrowsArgumentException; Update_StartAfterEnd_ThrowsArgumentException; Create_InvalidDates_ReturnsBadRequest; Update_InvalidDates_ReturnsBadRequest; Update_NonExistingId_ReturnsNotFound; Update_NonExistingId_ThrowsKeyNotFoundException; Update_AsNonPremiumUser_Returns403; ABlackoutPeriod_OffersNoPublicWayToSetItsStartItsEndOrItsDescription; ABlackoutPeriod_CanOnlyBeBuiltByGivingItsStartItsEndAndItsDescription; GetAll_WithPeriods_ReturnsOrderedByStartThenEnd; Update_ValidDto_UpdatesExistingPeriod; Create_ValidDto_ReturnsCreatedWithPeriod; Sqlite and Postgres rows of BlackoutPeriods store tests (lookup, existence, reading all, removing) passed. Not shown: refusal HTTP status and message text on routes; stored values; effect on covered days.
```

observation_gap

#### Waiver

None.

### E3

unmet

#### Observations

```text
Probe backend-tests RecurringBlackoutRule: 116 run, 116 passed, 0 failed (names only, no assertion text or bodies). Names ran incl: CreateRule_WithNoWeekdays_RejectedWithWeekdayRequiredMessage; CreateRule_WithIntervalBelowOne_RejectedWithIntervalMessage; CreateRule_WithEndBeforeStart_RejectedWithDateRangeMessage; Create_ServiceThrowsArgumentException_ReturnsBadRequestWithMessage; Update_ServiceThrowsArgumentException_ReturnsBadRequest; Update_ServiceThrowsKeyNotFound_ReturnsNotFoundWithMessage; CreateEveryFourthFridayRule_AsPremiumSystemAdmin_RuleIsAcceptedAndListed; CreateWeekendsForeverRule_AsPremiumSystemAdmin_RuleIsAcceptedAndListedWithHumanReadableSummary; EditRule_ChangeWeekendsToFridayOnly_ListReflectsTheNewWeekday; BuildingARuleWithNoWeekday/AnIntervalOfZero/ANegativeInterval/EndOneDayBeforeStart/NoWeekdayAndIntervalZero/NoWeekdayAndEndBeforeStart/IntervalZeroAndEndBeforeStart/AllThreeDefects (weekday-first ordering rows); BuildingARuleWhoseEndIsItsStart / ALaterEnd / NoEnd KeepsAllValues; ChangingARule_IsRefusedBeforeTheRuleIsLookedUp_GivenAnEndBeforeItsStart; ChangingARule_IsRefusedBeforeTheRuleIsLookedUp_GivenAnIntervalOfZero; Create_InvalidDto_ThrowsArgumentExceptionAndDoesNotPersist (rows: 0 weekdays; interval 1 with True); Update_UnknownId_ThrowsKeyNotFoundWithId; Update_InvalidDto_ThrowsBeforeTouchingRepository; ExpandToBlackoutDays rows (bounds, every-Nth-Friday, open-ended); BecomingARuleWithAnotherWeekday_IsTracked_OnSaveAndReload; RecurringBlackoutRule_RoundTripsThroughContext_WithItsWeekdaySet; Sqlite and Postgres RecurringBlackoutRules store rows passed; GetDelivery_WeekendRuleWithoutEnd rows passed. Not shown: refusal HTTP status and message text on routes; no check that a refused rule is absent from listing; stored values beyond round-trip names.
```

observation_gap

#### Waiver

None.

### E4

unmet

#### Observations

```text
Probe backend-tests RecurringBlackoutRule: 116 run, 116 passed, 0 failed (names only, no assertion text or bodies). Names ran incl: CreateRule_WithNoWeekdays_RejectedWithWeekdayRequiredMessage; CreateRule_WithIntervalBelowOne_RejectedWithIntervalMessage; CreateRule_WithEndBeforeStart_RejectedWithDateRangeMessage; Create_ServiceThrowsArgumentException_ReturnsBadRequestWithMessage; Update_ServiceThrowsArgumentException_ReturnsBadRequest; Update_ServiceThrowsKeyNotFound_ReturnsNotFoundWithMessage; CreateEveryFourthFridayRule_AsPremiumSystemAdmin_RuleIsAcceptedAndListed; CreateWeekendsForeverRule_AsPremiumSystemAdmin_RuleIsAcceptedAndListedWithHumanReadableSummary; EditRule_ChangeWeekendsToFridayOnly_ListReflectsTheNewWeekday; BuildingARuleWithNoWeekday/AnIntervalOfZero/ANegativeInterval/EndOneDayBeforeStart/NoWeekdayAndIntervalZero/NoWeekdayAndEndBeforeStart/IntervalZeroAndEndBeforeStart/AllThreeDefects (weekday-first ordering rows); BuildingARuleWhoseEndIsItsStart / ALaterEnd / NoEnd KeepsAllValues; ChangingARule_IsRefusedBeforeTheRuleIsLookedUp_GivenAnEndBeforeItsStart; ChangingARule_IsRefusedBeforeTheRuleIsLookedUp_GivenAnIntervalOfZero; Create_InvalidDto_ThrowsArgumentExceptionAndDoesNotPersist (rows: 0 weekdays; interval 1 with True); Update_UnknownId_ThrowsKeyNotFoundWithId; Update_InvalidDto_ThrowsBeforeTouchingRepository; ExpandToBlackoutDays rows (bounds, every-Nth-Friday, open-ended); BecomingARuleWithAnotherWeekday_IsTracked_OnSaveAndReload; RecurringBlackoutRule_RoundTripsThroughContext_WithItsWeekdaySet; Sqlite and Postgres RecurringBlackoutRules store rows passed; GetDelivery_WeekendRuleWithoutEnd rows passed. Not shown: refusal HTTP status and message text on routes; no check that a refused rule is absent from listing; stored values beyond round-trip names.
```

observation_gap

#### Waiver

None.

### E5

unmet

#### Observations

```text
Probe backend-tests BlackoutPeriod: 95 run, 95 passed, 0 failed (names only, no assertion text or response bodies shown). Names ran incl: CreatingAPeriodWithItsStartAfterItsEnd_IsRefusedWithTheRangeTextAndNothingIsSavedOrAnnounced; ChangingAnExistingPeriodToAStartAfterItsEnd_IsRefusedWithTheRangeTextAndTheStoredPeriodStaysAsItWas; ChangingAPeriodNoStoreHoldsToAStartAfterItsEnd_IsRefusedForTheRangeAndNotAsNotFound; BuildingAPeriodWithItsStartOneDayAfterItsEnd_IsRefusedWithTheRangeText; BuildingAPeriodWithTheLatestDayAsStartAndTheEarliestDayAsEnd_IsRefusedWithTheRangeText; BuildingAPeriodWhoseStartIsOnOrBeforeItsEnd_KeepsTheStartTheEndAndTheDescription (5 rows incl same-day, extremes); Create_StartAfterEnd_ThrowsArgumentException; Update_StartAfterEnd_ThrowsArgumentException; Create_InvalidDates_ReturnsBadRequest; Update_InvalidDates_ReturnsBadRequest; Update_NonExistingId_ReturnsNotFound; Update_NonExistingId_ThrowsKeyNotFoundException; Update_AsNonPremiumUser_Returns403; ABlackoutPeriod_OffersNoPublicWayToSetItsStartItsEndOrItsDescription; ABlackoutPeriod_CanOnlyBeBuiltByGivingItsStartItsEndAndItsDescription; GetAll_WithPeriods_ReturnsOrderedByStartThenEnd; Update_ValidDto_UpdatesExistingPeriod; Create_ValidDto_ReturnsCreatedWithPeriod; Sqlite and Postgres rows of BlackoutPeriods store tests (lookup, existence, reading all, removing) passed. Not shown: refusal HTTP status and message text on routes; stored values; effect on covered days.
```

```text
Probe backend-tests RecurringBlackoutRule: 116 run, 116 passed, 0 failed (names only, no assertion text or bodies). Names ran incl: CreateRule_WithNoWeekdays_RejectedWithWeekdayRequiredMessage; CreateRule_WithIntervalBelowOne_RejectedWithIntervalMessage; CreateRule_WithEndBeforeStart_RejectedWithDateRangeMessage; Create_ServiceThrowsArgumentException_ReturnsBadRequestWithMessage; Update_ServiceThrowsArgumentException_ReturnsBadRequest; Update_ServiceThrowsKeyNotFound_ReturnsNotFoundWithMessage; CreateEveryFourthFridayRule_AsPremiumSystemAdmin_RuleIsAcceptedAndListed; CreateWeekendsForeverRule_AsPremiumSystemAdmin_RuleIsAcceptedAndListedWithHumanReadableSummary; EditRule_ChangeWeekendsToFridayOnly_ListReflectsTheNewWeekday; BuildingARuleWithNoWeekday/AnIntervalOfZero/ANegativeInterval/EndOneDayBeforeStart/NoWeekdayAndIntervalZero/NoWeekdayAndEndBeforeStart/IntervalZeroAndEndBeforeStart/AllThreeDefects (weekday-first ordering rows); BuildingARuleWhoseEndIsItsStart / ALaterEnd / NoEnd KeepsAllValues; ChangingARule_IsRefusedBeforeTheRuleIsLookedUp_GivenAnEndBeforeItsStart; ChangingARule_IsRefusedBeforeTheRuleIsLookedUp_GivenAnIntervalOfZero; Create_InvalidDto_ThrowsArgumentExceptionAndDoesNotPersist (rows: 0 weekdays; interval 1 with True); Update_UnknownId_ThrowsKeyNotFoundWithId; Update_InvalidDto_ThrowsBeforeTouchingRepository; ExpandToBlackoutDays rows (bounds, every-Nth-Friday, open-ended); BecomingARuleWithAnotherWeekday_IsTracked_OnSaveAndReload; RecurringBlackoutRule_RoundTripsThroughContext_WithItsWeekdaySet; Sqlite and Postgres RecurringBlackoutRules store rows passed; GetDelivery_WeekendRuleWithoutEnd rows passed. Not shown: refusal HTTP status and message text on routes; no check that a refused rule is absent from listing; stored values beyond round-trip names.
```

```text
Probe backend-tests BlackoutEntities: 13 run, 13 passed, 0 failed (names only). Names ran incl: ABlackoutPeriod_OffersNoPublicWayToSetItsStartItsEndOrItsDescription; ARecurringBlackoutRule_OffersNoPublicWayToSetItsWeekdaysItsIntervalItsStartItsEndOrItsDescription; ABlackoutPeriod_CanOnlyBeBuiltByGivingItsStartItsEndAndItsDescription; ARecurringBlackoutRule_CanOnlyBeBuiltByGivingItsWeekdaysItsIntervalItsStartItsEndAndItsDescription; AStoredPeriodThatStartsAfterItsEnd_StillLoadsWithTheStartAndEndAsStored; AStoredRuleWithNoWeekdayAnIntervalOfZeroAndAnEndBeforeItsStart_StillLoadsWithEveryValueAsStored; ABlackoutEntity_HandsOutNoCollectionItsCallerCanChange (both types); ABlackoutEntity_StillLetsTheStoreSetItsId (both types); TheClosedCheck rows. Names only: no reflection output, no stored values, no response bodies shown.
```

observation_gap

#### Waiver

None.

### E6

unmet

#### Observations

```text
Probe backend-tests BlackoutEntities: 13 run, 13 passed, 0 failed (names only). Names ran incl: ABlackoutPeriod_OffersNoPublicWayToSetItsStartItsEndOrItsDescription; ARecurringBlackoutRule_OffersNoPublicWayToSetItsWeekdaysItsIntervalItsStartItsEndOrItsDescription; ABlackoutPeriod_CanOnlyBeBuiltByGivingItsStartItsEndAndItsDescription; ARecurringBlackoutRule_CanOnlyBeBuiltByGivingItsWeekdaysItsIntervalItsStartItsEndAndItsDescription; AStoredPeriodThatStartsAfterItsEnd_StillLoadsWithTheStartAndEndAsStored; AStoredRuleWithNoWeekdayAnIntervalOfZeroAndAnEndBeforeItsStart_StillLoadsWithEveryValueAsStored; ABlackoutEntity_HandsOutNoCollectionItsCallerCanChange (both types); ABlackoutEntity_StillLetsTheStoreSetItsId (both types); TheClosedCheck rows. Names only: no reflection output, no stored values, no response bodies shown.
```

```text
Probe ef-model-unchanged: Sqlite and Postgres sections each print 'No changes have been made to the model since the last migration.' Model matches last migration for both providers. Shows nothing about stored-row loading, routes or response shapes.
```

observation_gap

#### Waiver

None.
