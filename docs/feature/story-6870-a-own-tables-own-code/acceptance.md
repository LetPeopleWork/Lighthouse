# Acceptance brief: story\-6870\-a\-own\-tables\-own\-code

## Slices

### S1

##### Covers

P1

P2

```text
Run the write rule over the compiled backend, with the six lines for reports, report notes, the sizing log, usage data consent and the clean-up of orphaned Features no longer on the list of writers outside a module
```

```text
No writer outside a module writes a report, a report note, a sizing log entry or a usage data consent, or deletes orphaned Features and their work, and neither of the other two lists of writers grows
```

```text
Reports, Refinement, Work Items and the Platform lane keep the code that writes their own tables in their own folder, and nothing a user sees or stores changes
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/OnlyTheOwnerWritesItsTablesArchUnitTest\.cs

EveryWriteOfAnotherContextsTableByThePlatformLane\_IsOnThePlatformList\_AndEveryListedWriterStillWrites

```text
A moved class changes a query, a save point, a registration lifetime or a start-up step: this rule reads only who writes which table. Behaviour is held by the existing tests of the four classes (OrphanedFeatureCleanupServiceTests, DeletionTests, ReportRepositoryTest, SizingLogRepositoryTest, UsageDataConsentRepositoryTests); lifetimes by ServiceProviderValidationTest, except a change to transient or a change of one of the three report port forwarders.
```

###### Obligations

None.

### S2

##### Covers

P3

P2

```text
Read the start-up registrations of the seeders in order, without starting the product
```

```text
The thirteen start-up steps are handed out in the order written out by hand, which is the order of today
```

```text
The product fills its tables at the start in the same order as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/StartUpSeederOrderPinTest\.cs

Seeders\_AreHandedOutAtStartUpInTheOrderWrittenOutHere

```text
A move changes the lifetime of a seeder registration, or changes what a seeder writes, while the order stays the same; the existing seeder tests hold what each seeder writes
```

###### Obligations

None.

##### Covers

P3

```text
Run the write rule with the lines for the app settings, optional features, terminology and category list seeders deleted from the list of writers outside a module
```

```text
The rule passes without the four lines, and no other list of writers grows
```

```text
Organisation set-up fills its own tables at the start, and nothing a user sees or stores changes
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/OnlyTheOwnerWritesItsTablesArchUnitTest\.cs

EveryWriteOfATableByCodeInNoModule\_IsOnTheNotYetInAModuleList\_AndEveryListedWriterStillWrites

```text
A moved seeder writes another value or runs at another step: this rule reads only who writes which table
```

###### Obligations

None.

### S3

##### Covers

P4

```text
Run the write rule with the five lines for the two unit saves, the new-field targets, the not-tracked item and the closure record deleted from the list of writers outside a module
```

```text
The rule passes without the five lines
```

```text
No unit setting is written twice, new objects are built whole, and Promises fills the closure record of a Delivery
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/OnlyTheOwnerWritesItsTablesArchUnitTest\.cs

EveryWriteOfATableByCodeInNoModule\_IsOnTheNotYetInAModuleList\_AndEveryListedWriterStillWrites

```text
The write moves to a place the rule does not see and stores another value; the behaviour rows below refuse that.
```

###### Obligations

None.

##### Covers

P2

```text
Save the settings of a unit that works directly on items, and of a unit above it, each with a new blocked rule
```

```text
The answer to each save carries the blocked rule that was sent
```

```text
A saved blocked rule is stored as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamControllerTest\.cs

UpdateTeam\_GivenNewTeamSettings\_UpdatesTeamAsync

```text
The answer is right but the save is never committed; the save step itself is not changed by this work.
```

###### Obligations

None.

##### Covers

P2

```text
Save the settings of a unit above the leaf level with a new blocked rule
```

```text
The answer carries the blocked rule that was sent
```

```text
A saved blocked rule is stored as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioControllerTest\.cs

UpdatePortfolio\_GivenNewPortfolioSettings\_UpdatesPortfolioAsync

```text
The answer is right but the save is never committed; the save step itself is not changed by this work.
```

###### Obligations

None.

##### Covers

P2

```text
Archive a Delivery chosen by rule that holds guessed work and a unit without a forecast
```

```text
The closure record carries the guessed item count, the unit left out, the way the items were chosen, the rule and its version
```

```text
An archived Delivery reads as it did on the day it closed
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerArchiveTest\.cs

ArchiveDelivery\_OfARuleBasedDeliveryWithGuessedAndUnforecastWork\_PinsTheRuleTheGuessAndTheUnitLeftOut

```text
A field this Delivery leaves at its empty value is dropped; the next row asserts those fields.
```

###### Obligations

None.

##### Covers

P2

```text
Archive a Delivery with forecastable work
```

```text
The closure record carries the target date, the work counts, the likelihood, the forecast dates and the item breakdown read for that day
```

```text
An archived Delivery reads as it did on the day it closed
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerArchiveTest\.cs

ArchiveDelivery\_PinsWhatTheProjectorReadsForToday

```text
The record is filled after the save and lost; the stored-record scenarios of the archived Deliveries read it back.
```

###### Obligations

None.

##### Covers

P2

```text
Save a connection with a new field and a write-back that points at it
```

```text
The write-back is stored against the new field
```

```text
A new field and its write-back are saved in one go
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/WriteBackMappingForNewAdditionalFieldIntegrationTest\.cs

Saving\_a\_connection\_with\_a\_new\_field\_and\_a\_mapping\_to\_it\_persists\_the\_mapping\_against\_the\_new\_field

```text
A write-back naming an unknown unsaved field is silently left without a target; the next row refuses that.
```

###### Obligations

None.

##### Covers

P2

```text
Save a connection with a write-back that points at a field nobody holds
```

```text
The save is refused with the same text as before
```

```text
A broken write-back is still refused
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WriteBack\/ConnectionWriteBackRefusalsTest\.cs

Refuse\_with\_the\_exact\_texts\_before\_any\_licence\_check\_when\_updating\_a\_connection\_with\_broken\_mappings

```text
Only the order of several refusals for other faults changes; the same class pins that order.
```

###### Obligations

None.

##### Covers

P2

```text
List the items in progress when one names a parent nobody holds
```

```text
A placeholder answers with the same eight values and the same text
```

```text
Work with an unknown parent is still listed and labelled as not tracked
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/InProgressFeatureResolutionTest\.cs

A\_reference\_nothing\_holds\_is\_answered\_by\_a\_placeholder\_saying\_so

```text
Work without any parent gets another reference; the next row refuses that.
```

###### Obligations

None.

##### Covers

P2

```text
List the items in progress that have no parent
```

```text
Each is answered by a placeholder whose name and reference both say Unknown
```

```text
Work without a parent is listed as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/InProgressFeatureResolutionTest\.cs

Work\_without\_a\_parent\_is\_answered\_by\_an\_Unknown\_placeholder\_each

```text
Another placeholder value changes for this case only; all placeholders are built by the same step, which the previous row asserts.
```

###### Obligations

None.

### S4

##### Covers

P5

```text
Run the write rule over made-up types in Models that rename a gadget they do not own: one that a context owns, one nested in such a type, one that the platform lane owns and one of the shared kernel, which no context owns
```

```text
Each is named once with the gadget table: the first two as writing across contexts, the third as the platform lane, and the last as a writer in no module
```

```text
A developer whose aggregate in Models writes a table of another context sees it named in the build, and a writer without an owner stays in sight
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/AnAggregateInModelsCountsAsItsContextArchUnitTest\.cs

AWriterOfATableItsContextDoesNotOwn\_IsNamedWithThatTable\_OnTheListOfWhoeverOwnsTheWriter

```text
The rule misses a way of writing other than setting a value on a stored object; the other ways are observed by the existing test of the made-up contexts
```

###### Obligations

None.

##### Covers

P5

```text
Run the write rule over a made-up aggregate in Models and a type nested in a context's type, each writing a table that its own context owns
```

```text
Neither is named
```

```text
A developer may let an aggregate in Models, or a nested type, write its own context's table without a failing build
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/AnAggregateInModelsCountsAsItsContextArchUnitTest\.cs

AWriterOfATableItsOwnContextOwns\_IsNotNamed

None.

###### Obligations

None.

##### Covers

P5

```text
Run the write rule over two nested types that rename a gadget of another context: one two levels deep in a context's type, and one in a type of the platform lane
```

```text
Each is named with the gadget table: the first as writing across contexts, the second as the platform lane, and neither as a writer in no module
```

```text
A developer sees a nested writer reported under the context or the platform lane it lives in
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/AnAggregateInModelsCountsAsItsContextArchUnitTest\.cs

AWriterOfATableItsContextDoesNotOwn\_IsNamedWithThatTable\_OnTheListOfWhoeverOwnsTheWriter

None.

###### Obligations

None.

##### Covers

P5

P2

```text
Run the write rule over the compiled backend, with the item forecast and the tracker connection taken off the list of writers in no module
```

```text
The writers found in no module are exactly the ten that stay listed; the two aggregates that write their own context's tables are not named, and no other list changes
```

```text
The list of writers in no module holds only code that really has no context yet, while the product itself is unchanged
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/OnlyTheOwnerWritesItsTablesArchUnitTest\.cs

EveryWriteOfATableByCodeInNoModule\_IsOnTheNotYetInAModuleList\_AndEveryListedWriterStillWrites

None.

###### Obligations

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
Reports, Refinement, Work Items and the Platform lane write only the tables they own, and the architecture rules refuse a write from one of them to a table of another area. Observed with the architecture-rules command for the write-ownership rules.
```

```text
Shows only the write paths the named rules cover. A write made through a path no rule names, or a write seen only at runtime, is not observed.
```

yes

None.

None.

#### E2

##### Promises

P2

```text
The stored data model does not change: the ef-model-unchanged command reports no change to the stored data model.
```

```text
Shows only the shape of the stored data model. It does not show stored data contents, route answers, or the order of start-up steps.
```

yes

None.

None.

#### E3

##### Promises

P2

```text
Routes, answers and the order of start-up steps stay the same as before. Observed with the backend-tests command for the route, answer and start-up tests.
```

```text
Shows only behaviour that a named test exercises. A route, answer or start-up step no test covers is not observed.
```

yes

None.

None.

#### E4

##### Promises

P3

```text
Organisation set-up fills its own tables at the start, in the same order as before. Observed with the backend-tests command for the organisation set-up tests.
```

```text
Shows the order only on the start path a named test exercises. Other start paths, and set-up on a real organisation, are not observed.
```

yes

None.

None.

#### E5

##### Promises

P4

```text
The API writes a setting once, not twice. Observed with the backend-tests command for the setting-save tests.
```

```text
Counts writes only on the paths a named test exercises. A double write on an untested path is not observed, and no user-visible symptom is captured.
```

yes

None.

None.

#### E6

##### Promises

P4

```text
The API does not fill stored objects piece by piece, and fills the closure record of a Delivery in one write. Observed with the backend-tests command for the Delivery closure and stored-object tests.
```

```text
Shows only the paths a named test exercises. A piece-by-piece fill on an untested path, and any user-visible effect, are not observed.
```

yes

None.

None.

#### E7

##### Promises

P5

```text
The build refuses a Models aggregate that writes a table of another context, and allows an aggregate to write its own table. Observed with the architecture-rules command for the aggregate write rules.
```

```text
Shows only the aggregates the named rules match by name or namespace. An aggregate outside that match, or an indirect write through a helper, is not observed.
```

yes

None.

None.

### Waivers

#### E1

```text
Benjamin (maintainer)
```

```text
2026-12-24T09:52:56Z
```

```text
The public commands print test names and results, not which writers are still on the exception list.
```

```text
EveryWriteOfATableByCodeInNoModule_IsOnTheNotYetInAModuleList_AndEveryListedWriterStillWrites and its two sister rules fail when a writer is missing from a list or a listed one no longer writes. The whole-candidate review accepted it.
```

#### E5

```text
Benjamin (maintainer)
```

```text
2026-12-24T09:52:56Z
```

```text
No public output shows how often a setting is written.
```

```text
The write rule names the two unit endpoints if they write the setting again, and the unit save tests check the stored value. The whole-candidate review accepted it.
```

#### E6

```text
Benjamin (maintainer)
```

```text
2026-12-24T09:52:57Z
```

```text
No public output shows how an object is built.
```

```text
The write rule names the controller if it fills the closure record again, and DeliveriesControllerArchiveTest checks the stored closure values. The whole-candidate review accepted it.
```

## Charter

None.

## Examination

### E1

unmet

#### Observations

```text
architecture-rules, whole run (Debug), exit 0: 'Test Run Successful. Total tests: 3035, Passed: 3035'. Run directly from the examiner scratch as Scripts/examine/bin/architecture-rules, because the probe verb ended it at its 60 s timeout (ProbeTimedOut). Passing list rules by name: EveryTableOfTheDatabaseHasExactlyOneOwner_AndEveryCatalogueEntryNamesATable; EveryWriteOfAnotherContextsTableByAnotherContext_IsOnTheCrossContextList_AndEveryListedWriterStillWrites; the same ByThePlatformLane on the Platform list; EveryWriteOfATableByCodeInNoModule_IsOnTheNotYetInAModuleList_AndEveryListedWriterStillWrites; AnUnlistedWriterOfAnotherContextsTable_FailsTheListComparisonNamingWriterAndTable. The output prints no list contents, so it does not show which writers are listed or were deleted.
```

```text
Same architecture-rules run: Reports types live in Modules.Reports layers including Adapters.Persistence with none left under Services; NoFileOfTheMovingReportsSet and RefinementSet _IsLeftUnderTheOldServicesFolders, EveryTypeTheMapListsForThePlatformLane_LivesInItsPlatformArea, EachOfTheSevenContextSeeders_LivesWhereItsContextKeepsIt_AndNowhereElse, Seeders_AreHandedOutAtStartUpInTheOrderWrittenOutHere and HandlersOfAUnitDeletion_..._CleanUpOrphanedFeaturesThenRemoveAccessRowsAndSnapshots all passed. The order itself is not printed.
```

observation_gap

#### Waiver

None.

### E2

met

#### Observations

```text
Probe 'ef-model-unchanged' (exit 0): for Sqlite and for Postgres it printed 'No changes have been made to the model since the last migration.'
```

### E3

met

#### Observations

```text
backend-tests by name fragment, run directly from examiner scratch (same script; probe timeout 60 s), each 'Test Run Successful', 0 failed: StartUp 18, Startup 213, Seeder 133, OrganisationSetup 1037, Route 117. Route tests include EverySettingsRouteExceptTheOrderingPolicyReadRequiresSystemAdmin and latest/v1 contract matches; StartUp includes Seeders_AreHandedOutAtStartUpInTheOrderWrittenOutHere.
```

```text
backend-tests by name fragment, 0 failed: Report 19905 selected, 19903 passed, 2 skipped (a broad fragment); TeamControllerTest 65, PortfolioControllerTest 49, DeliveriesController 110, DeliveryClosure 9, InProgressFeature 20, WriteBackMapping 106, AdditionalField 177, SizingLog 48, UsageData 663, OrphanedFeature 16, Refinement 1701. The unfiltered backend-tests run did not finish within the job limit and is not counted.
```

```text
Same architecture-rules run: Reports types live in Modules.Reports layers including Adapters.Persistence with none left under Services; NoFileOfTheMovingReportsSet and RefinementSet _IsLeftUnderTheOldServicesFolders, EveryTypeTheMapListsForThePlatformLane_LivesInItsPlatformArea, EachOfTheSevenContextSeeders_LivesWhereItsContextKeepsIt_AndNowhereElse, Seeders_AreHandedOutAtStartUpInTheOrderWrittenOutHere and HandlersOfAUnitDeletion_..._CleanUpOrphanedFeaturesThenRemoveAccessRowsAndSnapshots all passed. The order itself is not printed.
```

### E4

met

#### Observations

```text
Same architecture-rules run: Reports types live in Modules.Reports layers including Adapters.Persistence with none left under Services; NoFileOfTheMovingReportsSet and RefinementSet _IsLeftUnderTheOldServicesFolders, EveryTypeTheMapListsForThePlatformLane_LivesInItsPlatformArea, EachOfTheSevenContextSeeders_LivesWhereItsContextKeepsIt_AndNowhereElse, Seeders_AreHandedOutAtStartUpInTheOrderWrittenOutHere and HandlersOfAUnitDeletion_..._CleanUpOrphanedFeaturesThenRemoveAccessRowsAndSnapshots all passed. The order itself is not printed.
```

```text
backend-tests by name fragment, run directly from examiner scratch (same script; probe timeout 60 s), each 'Test Run Successful', 0 failed: StartUp 18, Startup 213, Seeder 133, OrganisationSetup 1037, Route 117. Route tests include EverySettingsRouteExceptTheOrderingPolicyReadRequiresSystemAdmin and latest/v1 contract matches; StartUp includes Seeders_AreHandedOutAtStartUpInTheOrderWrittenOutHere.
```

### E5

unmet

#### Observations

```text
In those runs, unit save tests (UpdateTeam_*, UpdatePortfolio_*), archive tests (ArchiveDelivery_*, Archive_WhenNoSnapshotWasEverRecorded_PinsOneCompleteRecord, ArchiveUnarchiveArchive_..._KeepsTheNewerRecordAndOnlyThat) and the new-field write-back refusal (TargetsANewFieldNotYetStored: refused, nothing stored) passed. No test name seen among the unit save or closure tests states that a setting is written only once, that no stored object is filled piece by piece, or that the closure record is filled in one write.
```

```text
backend-tests by name fragment, 0 failed: Report 19905 selected, 19903 passed, 2 skipped (a broad fragment); TeamControllerTest 65, PortfolioControllerTest 49, DeliveriesController 110, DeliveryClosure 9, InProgressFeature 20, WriteBackMapping 106, AdditionalField 177, SizingLog 48, UsageData 663, OrphanedFeature 16, Refinement 1701. The unfiltered backend-tests run did not finish within the job limit and is not counted.
```

observation_gap

#### Waiver

None.

### E6

unmet

#### Observations

```text
In those runs, unit save tests (UpdateTeam_*, UpdatePortfolio_*), archive tests (ArchiveDelivery_*, Archive_WhenNoSnapshotWasEverRecorded_PinsOneCompleteRecord, ArchiveUnarchiveArchive_..._KeepsTheNewerRecordAndOnlyThat) and the new-field write-back refusal (TargetsANewFieldNotYetStored: refused, nothing stored) passed. No test name seen among the unit save or closure tests states that a setting is written only once, that no stored object is filled piece by piece, or that the closure record is filled in one write.
```

```text
backend-tests by name fragment, 0 failed: Report 19905 selected, 19903 passed, 2 skipped (a broad fragment); TeamControllerTest 65, PortfolioControllerTest 49, DeliveriesController 110, DeliveryClosure 9, InProgressFeature 20, WriteBackMapping 106, AdditionalField 177, SizingLog 48, UsageData 663, OrphanedFeature 16, Refinement 1701. The unfiltered backend-tests run did not finish within the job limit and is not counted.
```

observation_gap

#### Waiver

None.

### E7

met

#### Observations

```text
Same architecture-rules run, aggregate cases passed: OwnedAggregateRenamingAnotherContextsGadget (in Models) is named CrossContext; a part of such an aggregate (PartRenamingAnotherContextsGadget) is named CrossContext; OwnedAggregateRenumberingItsOwnContextsCog is not named (AWriterOfATableItsOwnContextOwns_IsNotNamed); KernelTypeRenamingAGadget (no owner) is on NotYetInAModule; PlatformTypeRenamingAContextsGadget is PlatformByDesign. These are made-up aggregates; the list rules over the compiled backend passed in the same run.
```

```text
architecture-rules, whole run (Debug), exit 0: 'Test Run Successful. Total tests: 3035, Passed: 3035'. Run directly from the examiner scratch as Scripts/examine/bin/architecture-rules, because the probe verb ended it at its 60 s timeout (ProbeTimedOut). Passing list rules by name: EveryTableOfTheDatabaseHasExactlyOneOwner_AndEveryCatalogueEntryNamesATable; EveryWriteOfAnotherContextsTableByAnotherContext_IsOnTheCrossContextList_AndEveryListedWriterStillWrites; the same ByThePlatformLane on the Platform list; EveryWriteOfATableByCodeInNoModule_IsOnTheNotYetInAModuleList_AndEveryListedWriterStillWrites; AnUnlistedWriterOfAnotherContextsTable_FailsTheListComparisonNamingWriterAndTable. The output prints no list contents, so it does not show which writers are listed or were deleted.
```
