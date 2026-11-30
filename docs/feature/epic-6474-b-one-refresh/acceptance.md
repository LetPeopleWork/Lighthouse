# Acceptance brief: epic\-6474\-b\-one\-refresh

## Slices

### S1

##### Covers

P1

```text
An installation of the previous release where Roadmap holds 12 Work Items per Feature with a percentile of 70 over 60 days and Checkout holds the defaults; this release starts
```

```text
Checkout and Roadmap each hold a default-size guess with exactly the values they held, and each Portfolio's forecast fingerprint in Forecasting equals its column
```

```text
After the upgrade no Feature changes size and no forecast is needlessly recomputed or kept stale
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/FeatureLevelSettingsInRecordsTest\.cs

Every\_Portfolio\_of\_an\_upgraded\_installation\_holds\_its\_default\_size\_guess\_and\_its\_forecast\_fingerprint\_with\_the\_values\_it\_held\_before

```text
a seeder that copies the values but leaves a fingerprint record differing from a column it never sees again; the record-equals-column check after the upgrade catches it
```

###### Obligations



##### Covers

P1

```text
The settings of every Portfolio are read as the previous release read them; this release starts; they are read again the way the Portfolio settings page asks for them
```

```text
Each Portfolio's settings payload is byte for byte the one read before the upgrade, the Size Estimate, Feature Owner and Dependency fields and what they follow included
```

```text
The Portfolio settings page and the clients show the same values after the upgrade
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/FeatureLevelSettingsInRecordsTest\.cs

Every\_Portfolios\_settings\_read\_exactly\_as\_before\_the\_upgrade

```text
a payload read from the columns rather than the record; the record-alone scenario catches that
```

###### Obligations


##### Covers

P1

```text
An upgraded installation where Roadmap holds 12 Work Items per Feature; Roadmap's settings are saved with 25; afterwards the previous release writes its columns alone
```

```text
The save answers saved; Roadmap's columns hold 25, its Features without children are sized 25, and its default-size guess still holds 25 once the previous release wrote 99 into the columns alone
```

```text
A saved default size is shown after reload and sizes the Features without children, and nothing else of the Portfolio changes
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/FeatureLevelSettingsInRecordsTest\.cs

Saving\_a\_Portfolios\_default\_size\_changes\_it\_the\_columns\_the\_previous\_release\_reads\_and\_the\_size\_of\_its\_Features\_without\_children

```text
a save that writes the record and the columns but also resets the follow-the-default sources to the values sent; only fields the scenario sends are compared
```

###### Obligations


##### Covers

P1

```text
An upgraded installation where Roadmap holds 25 Work Items per Feature and its Features without children are sized 25; Work Items' record alone is changed to 30
```

```text
Roadmap's columns still hold 25, its Features without children are sized 30 and its settings read 30
```

```text
The default size the user set is the one that sizes Features and shows in the settings
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/FeatureLevelSettingsInRecordsTest\.cs

A\_default\_size\_guess\_changed\_on\_its\_own\_sizes\_the\_Features\_without\_children\_and\_reads\_in\_the\_settings\_while\_the\_column\_still\_holds\_the\_old\_value

```text
a size taken from the record for Features but the percentile history still read from the column; the percentile is off here, so only the Work Items per Feature are pinned
```

###### Obligations


##### Covers

P1

```text
Two people read Roadmap's settings at the same moment; the first saves 30 Work Items per Feature; the second then saves 40 from the same read
```

```text
The second save is refused as a concurrency conflict (409); Roadmap's default-size guess and its columns both still hold 30
```

```text
One of two overlapping saves wins and the other is told of the conflict and changes nothing
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/FeatureLevelSettingsInRecordsTest\.cs

Of\_two\_saves\_from\_the\_same\_settings\_read\_the\_later\_is\_refused\_and\_changes\_neither\_the\_default\_size\_guess\_nor\_the\_columns

```text
a refused save that leaves the staged record pending on a later save of the same unit of work; each save here runs in its own scope
```

###### Obligations


##### Covers

P1

```text
An upgraded installation; a Portfolio Checkout Revamp is created on Jira, its default-size guess staged on it, with 40 Work Items per Feature, percentile off at 50 over 30 days, real child count overridden in Done
```

```text
The create answers saved; its settings carry the values it was created with, and its default-size guess keeps them once the previous release wrote 99 into the columns alone
```

```text
A Portfolio created after the upgrade shows and uses the default size it was created with, and its settings open
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/FeatureLevelSettingsInRecordsTest\.cs

A\_Portfolio\_created\_after\_the\_upgrade\_keeps\_the\_default\_size\_it\_was\_created\_with\_in\_its\_own\_record

```text
a record that keeps only the Work Items per Feature apart from the columns; the other four fields are written equal to the record
```

###### Obligations


##### Covers

P1

```text
An installation of the previous release where Roadmap holds 12 Work Items per Feature with a percentile of 70 over 60 days, before this release's seeders run; Work Items is asked for Roadmap's default-size guess
```

```text
Work Items answers the values in Roadmap's own columns
```

```text
A Portfolio from demo data, an import or a host not yet upgraded still shows and uses its own default size
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/FeatureLevelSettingsInRecordsTest\.cs

A\_Portfolio\_the\_upgrade\_has\_not\_reached\_yet\_answers\_the\_default\_size\_its\_own\_columns\_hold

```text
a fallback that answers the columns but a settings read that throws for such a Portfolio; the settings read is pinned after the upgrade only
```

###### Obligations


##### Covers

P1

```text
An upgraded installation where Roadmap was saved with 30; the rolled-back previous release saves 45 in the columns only; this release starts again
```

```text
Roadmap's default-size guess holds 45 and its Features without children are sized 45
```

```text
A default size changed while the previous release ran is kept after the next upgrade
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/FeatureLevelSettingsInRecordsTest\.cs

After\_a\_rollback\_and\_a\_new\_upgrade\_the\_default\_size\_guess\_is\_the\_one\_the\_previous\_release\_saved

```text
a seeder that overwrites only the Work Items per Feature of an existing record; the other four fields stay equal in this scenario
```

###### Obligations


##### Covers

P1

```text
An upgraded installation where Checkout was forecast and its inputs recorded; Forecasting's fingerprint is invalidated; the previous release writes the column alone back to the inputs of that forecast; Checkout is forecast again with nothing changed
```

```text
The forecast computes: the skip reads Forecasting's record, not the column
```

```text
A forecast is never kept stale, and is not recomputed without cause
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/FeatureLevelSettingsInRecordsTest\.cs

A\_forecast\_is\_skipped\_only\_on\_the\_fingerprint\_Forecasting\_holds\_and\_not\_on\_the\_column\_kept\_for\_the\_previous\_release

```text
a skip that reads the record but a recording that writes only the column; the CAS and Team refresh rows check the record against the column
```

###### Obligations




##### Covers

P1

```text
An upgraded installation where Checkout holds its Features; a Checkout forecast runs, its inputs are invalidated before it records them, and it then tries to record them; Checkout is forecast again
```

```text
The recording is refused, the next forecast computes, and the fingerprint in Forecasting equals the column
```

```text
A forecast is never kept stale because a change landed while it ran
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/FeatureLevelSettingsInRecordsTest\.cs

A\_fingerprint\_changed\_between\_a\_forecast\_reading\_its\_inputs\_and\_recording\_them\_stands\_and\_the\_next\_forecast\_computes

```text
a compare-and-set on the record only while the column is written without it; the record-equals-column check catches a diverging column
```

###### Obligations



##### Covers

P1

```text
An upgraded installation where Checkout was forecast and its inputs recorded; a refresh of Team Payments, which works on Checkout, is asked for; Checkout is forecast again
```

```text
The next forecast computes and the fingerprint in Forecasting equals the column
```

```text
After a Team refresh its Portfolios' forecasts are recomputed on the new data
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/FeatureLevelSettingsInRecordsTest\.cs

A\_Team\_refresh\_makes\_the\_next\_forecast\_of\_its\_Portfolio\_compute

```text
an invalidation that writes a token equal to an earlier one; each invalidation here is followed by a single forecast
```

###### Obligations



##### Covers

P1

```text
An upgraded installation where Checkout was forecast and its inputs recorded; the rolled-back previous release invalidates Checkout's column only; this release starts again; Checkout is forecast
```

```text
The forecast computes and the fingerprint in Forecasting equals the column
```

```text
After a rollback and a new upgrade no forecast is skipped on a stale fingerprint
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/FeatureLevelSettingsInRecordsTest\.cs

After\_a\_rollback\_and\_a\_new\_upgrade\_the\_fingerprint\_is\_the\_one\_the\_previous\_release\_left

```text
a seeder that takes the column only for Portfolios whose record is empty; the recorded fingerprint here is not empty, so it catches it
```

###### Obligations


##### Covers

P1

```text
The demo data and the upgrade fixture are refreshed and every number each unit shows is read
```

```text
Every number equals the recorded one
```

```text
Nobody's forecasts or metrics change when the Feature-level settings move
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/NumbersStayTheSameTest\.cs

Every\_units\_numbers\_stay\_as\_recorded\_and\_two\_recordings\_agree

```text
a change that alters only numbers the recorder does not read
```

###### Obligations



##### Covers

P1

```text
The architecture check runs over every module of the built product
```

```text
Other modules reach Work Items and Forecasting only through their Contracts, the two new stores included
```

```text
The product keeps the boundaries that let each part change on its own; nothing a user sees
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsArchUnitTest\.cs

ContextContractsArchUnitTest

```text
a rule broken by a type the check does not scan
```

###### Obligations


##### Covers

P1

```text
The architecture check runs over every module of the built product
```

```text
The new Feature-level domain types live in their module's Domain folder, not in Models
```

```text
The product keeps the boundaries that let each part change on its own; nothing a user sees
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextOwnedModelsTypesLiveInTheirModuleArchUnitTest\.cs

ContextOwnedModelsTypesLiveInTheirModuleArchUnitTest

```text
a rule broken by a type the check does not scan
```

###### Obligations


##### Covers

P1

```text
The architecture check runs over every module of the built product
```

```text
The migrations that add the two records only add tables and columns
```

```text
The product keeps the boundaries that let each part change on its own; nothing a user sees
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ExpandOnlyMigrationGuardTest\.cs

ExpandOnlyMigrationGuardTest

```text
a rule broken by a type the check does not scan
```

###### Obligations


##### Covers

P1

```text
The architecture check runs over every module of the built product
```

```text
Every domain event lives with its publisher
```

```text
The product keeps the boundaries that let each part change on its own; nothing a user sees
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DomainEventsLiveWithTheirPublisherArchUnitTest\.cs

DomainEventsLiveWithTheirPublisherArchUnitTest

```text
a rule broken by a type the check does not scan
```

###### Obligations


##### Covers

P1

```text
The architecture check runs over every module of the built product
```

```text
Organisation set-up reaches Forecasting only through the events Forecasting reacts to, and no outside type besides the API, the composition root and Refinement reaches the fingerprint store
```

```text
The product keeps the boundaries that let each part change on its own; nothing a user sees
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastingModuleBoundariesArchUnitTest\.cs

ForecastingModuleBoundariesArchUnitTest

```text
the settings service invalidating the fingerprint itself through a type the check does not scan
```

###### Obligations


##### Covers

P1

```text
The architecture check runs over every module of the built product
```

```text
The refresh-requested event is on the contracts membership map as an event published by Organisation set-up
```

```text
The product keeps the boundaries that let each part change on its own; nothing a user sees
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembershipArchUnitTest\.cs

ContextContractsMembershipArchUnitTest

```text
the event placed in the contracts folder of another module
```

###### Obligations


##### Covers

P1

```text
The architecture check runs over every module of the built product
```

```text
The refresh-requested event has exactly one handler, the Forecasting invalidation, pinned in the ordered block
```

```text
The product keeps the boundaries that let each part change on its own; nothing a user sees
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DomainEventHandlerOrderPinTest\.cs

DomainEventHandlerOrderPinTest

```text
a second handler registered for the event outside the pin
```

###### Obligations


##### Covers

P1

```text
The architecture check runs over every module of the built product
```

```text
The composition root names the invalidation handler in its ordered block and names nothing below a module otherwise
```

```text
The product keeps the boundaries that let each part change on its own; nothing a user sees
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ProgramNamesModulesOnlyArchUnitTest\.cs

ProgramNamesModulesOnlyArchUnitTest

```text
the handler registered only by the test harness and never by the product
```

###### Obligations


### S2

##### Covers

P2

```text
On the upgrade installation every Team and then every Portfolio is refreshed one unit at a time through the one refresh
```

```text
Every pinned number and When forecast equals the recorded file; each Team is queued as a Team update and publishes its refreshed data once; each Portfolio is queued as a Features update, publishes its refreshed Features, then queues its forecast once, which publishes its updated forecasts
```

```text
Nobody sees a different number, forecast or refresh event after the two refreshes become one
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/OneRefreshPerUnitTest\.cs

Every\_Team\_and\_Portfolio\_shows\_the\_recorded\_numbers\_and\_publishes\_todays\_events\_in\_order\_when\_refreshed\_one\_unit\_at\_a\_time

```text
the forecast is queued from a handler of the refreshed Features before the Delivery save, as long as the queue and event order stays the same; no Delivery exists on the fixture to mark the save
```

###### Obligations



##### Covers

P2

```text
A Team is asked for again while its refresh runs
```

```text
The Team refreshes exactly once more, after the running refresh
```

```text
A refresh asked for during a running one is neither lost nor run twice
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/OneRefreshPerUnitTest\.cs

A\_Team\_asked\_for\_again\_while\_it\_refreshes\_refreshes\_exactly\_once\_more

```text
the follow-up runs through the scenario queue, so coalescing beyond one follow-up is the queue's own and is not observed here
```

###### Obligations


##### Covers

P2

```text
With Premium, a Team marked as needing item types and another Team are refreshed
```

```text
The marked Team publishes no refreshed data and keeps its Work Items and last refresh time; the other Team reads its Work Items
```

```text
A unit that cannot refresh yet keeps what it showed, and the others still refresh
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/OneRefreshPerUnitTest\.cs

A\_Team\_that\_needs\_item\_types\_is\_skipped\_and\_keeps\_its\_data\_while\_another\_Team\_refreshes

```text
the skipped Team is still queued as long as none of its steps runs
```

###### Obligations


##### Covers

P2

```text
Without Premium, on an installation with five Teams, a Team is refreshed
```

```text
The Team publishes no refreshed data and keeps its Work Items and last refresh time
```

```text
Beyond the free tier a Team is not refreshed and keeps what it showed
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/OneRefreshPerUnitTest\.cs

A\_Team\_beyond\_the\_three\_Teams\_of\_the\_free\_tier\_is\_skipped\_and\_keeps\_its\_data\_without\_Premium

```text
no refresh happens at all; this row passes before the change and only guards the skip, the eligible contrast sits in the item-types row
```

###### Obligations


##### Covers

P2

```text
The one rule is asked for a Team or a Portfolio, with and without Premium, at and just above the level's free-tier limit
```

```text
Skipped as beyond the free tier only without Premium and above three Teams or one Portfolio; otherwise refresh
```

```text
The free tier limits stay three Teams and one Portfolio
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/OneRefreshPerUnitTest\.cs

A\_unit\_refreshes\_unless\_its\_level\_holds\_more\_units\_than\_the\_free\_tier\_allows\_without\_Premium

```text
a limit checked as at-or-above on a count of zero, which the finite table does not reach
```

###### Obligations





##### Covers

P2

```text
The architecture rules run over the built product
```

```text
No new edge or caller on a list that only shrinks; the level steps stay the listed update pipelines; new Work Items types reach other contexts only through Contracts
```

```text
The structure the product is checked against does not loosen
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsModuleBoundariesArchUnitTest\.cs

WorkItemsModuleBoundariesArchUnitTest

```text
an edge that a rule's existing allow-list already names
```

###### Obligations


### S3

##### Covers

P3

```text
An installation of the previous release with Team refresh 60/180 and Feature refresh 30/120 (and both 60/180) starts
```

```text
Teams 240 and Portfolios 150 minutes (240 and 240 for the shipped defaults)
```

```text
After the upgrade no Team or Portfolio refreshes less often than before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/OneFreshnessValueTest\.cs

Each\_level\_keeps\_its\_own\_interval\_plus\_refresh\_after\_when\_the\_installation\_is\_upgraded

```text
A seeder that writes the right sums once but overwrites a value an admin saved later on the next start
```

###### Obligations




##### Covers

P3

```text
A new installation starts
```

```text
300 minutes on both levels
```

```text
A new organisation shows 300 minutes for Teams and Portfolios
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/OneFreshnessValueTest\.cs

Every\_level\_holds\_300\_minutes\_when\_the\_installation\_is\_new

```text
The six old refresh rows still written on a new install, unused
```

###### Obligations



##### Covers

P3

```text
The admin saves 0 or -5 minutes for Teams
```

```text
Refused with At least 1 minute; Teams keeps 240 and Portfolios 150
```

```text
An impossible value is refused and nothing changes
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/OneFreshnessValueTest\.cs

A\_value\_below\_one\_minute\_is\_refused\_and\_every\_stored\_value\_is\_kept

```text
The same refusal text answered by a 200 status on the wire (not observed at the port)
```

###### Obligations




##### Covers

P3

```text
The admin saves 1 or 90 minutes for Teams
```

```text
Teams holds the saved value, Portfolios keeps 150
```

```text
The saved value is what the page shows next time
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/OneFreshnessValueTest\.cs

A\_value\_of\_at\_least\_one\_minute\_is\_stored\_for\_its\_level\_only

```text
A save that stores the value but publishes no change event
```

###### Obligations



##### Covers

P3

```text
The loop runs with Start Delay 3 minutes from the server configuration; at the first check the Team data is 68 minutes old (Teams 240) and the Portfolio data 120 minutes old (Portfolios 150); the clock moves past the delay and the loop goes to sleep again
```

```text
Nothing is requested before the loop first sleeps, and that first sleep lasts at least the 3 minutes; once the first check has ended the Portfolio is requested (due from 113) and the Team is not
```

```text
A Portfolio is refreshed before its data gets older than its value, starting after the configured delay and not before it
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/OneFreshnessValueTest\.cs

A\_Portfolio\_is\_requested\_at\_the\_first\_check\_after\_the\_configured\_start\_delay\_before\_its\_data\_reaches\_its\_level\_value

```text
A loop that sleeps the Start Delay in several shorter sleeps without checking in between
```

###### Obligations


##### Covers

P3

```text
After the first check has ended the admin lowers Teams to 90 while the clock stands still; the Team data is 68 minutes old
```

```text
The Team was not requested before the save, and is requested at the check the save wakes (90 - 22 = 68)
```

```text
A lowered value takes effect at once
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/OneFreshnessValueTest\.cs

A\_Team\_is\_requested\_at\_the\_check\_that\_saving\_a\_lower\_value\_wakes\_without\_waiting\_for\_the\_next\_check

```text
A loop that wakes on any event, not only a freshness change
```

###### Obligations




##### Covers

P3

```text
Generated Interval and Refresh After 1..100000 (seed 6627), plus 60/180, 30/120, 1/1
```

```text
The level value is their sum
```

```text
No level refreshes less often after the upgrade
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/OneFreshnessValueTest\.cs

A\_level\_value\_taken\_from\_the\_previous\_release\_is\_its\_interval\_plus\_its\_refresh\_after

```text
A sum that is right but applied to the wrong level (seeder examples catch it)
```

###### Obligations


##### Covers

P3

```text
Generated values 1..100000 plus 1, 3, 4, 90, 240, 300 and ages 0..3 x value (seed 6627)
```

```text
Check period within 1..value; due at value minus check period; a unit not due is no older than the value at the next check
```

```text
Data never gets older than its value between two checks
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/OneFreshnessValueTest\.cs

A\_unit\_that\_is\_not\_due\_stays\_younger\_than\_its\_level\_value\_until\_the\_next\_check

```text
A check period of value / 2, which the design allows
```

###### Obligations




##### Covers

P3

```text
The Refresh and ordering settings are shown with Teams 240 and Portfolios 150 under the words Squads and Initiatives
```

```text
Rows Squads: and Initiatives: with their values in order, Refresh data that is older than twice, the note Each is refreshed before its data gets older than this., no Interval, Refresh After or Start Delay and no Update Settings button
```

```text
One understandable value per level in the organisation's own words, with nothing left to press to save it
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Refresh\/RefreshSettingUpdater\.test\.tsx

shows one freshness value per level\, named in the configured words\, and none of the old refresh fields or their Update button

```text
The word minutes missing after the field
```

###### Obligations

None.

##### Covers

P3

```text
The admin types 0 for Squads and leaves the field
```

```text
At least 1 minute is shown and nothing is sent within 2 seconds
```

```text
The page says why the value is not taken
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Refresh\/RefreshSettingUpdater\.test\.tsx

refuses a value below 1 minute and does not save it when the admin leaves the field

```text
A value of 0 saved later by another action
```

###### Obligations


##### Covers

P3

```text
The settings service has not answered yet
```

```text
The spinner, no rows
```

```text
A slow connection shows a loading look, not empty settings
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Refresh\/RefreshSettingUpdater\.test\.tsx

shows the spinner while the values are on their way

```text
A spinner shown over stale rows
```

###### Obligations

None.

##### Covers

P3

```text
The settings service fails
```

```text
Error loading data. Please try again later., no rows
```

```text
A failed load is not mistaken for missing settings
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Refresh\/RefreshSettingUpdater\.test\.tsx

shows the could\-not\-load look when the values cannot be loaded

```text
Any error text in the same look
```

###### Obligations

None.

##### Covers

P3

```text
The settings route is asked to store 0 minutes for Teams, which the level refuses with At least 1 minute
```

```text
Status 400 with the body At least 1 minute
```

```text
A client sending an impossible value gets a clear refusal
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/AppSettingsControllerTest\.cs

A\_freshness\_value\_the\_level\_refuses\_is\_answered\_with\_400\_and\_the\_reason

```text
A route that answers 400 with the right reason but whose wire JSON names differ, which no host row here observes
```

###### Obligations



##### Covers

P3

```text
The settings route is asked to store 90 minutes for Teams, which the level stores
```

```text
Status 200 with no body
```

```text
A valid value sent by a client is confirmed
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/AppSettingsControllerTest\.cs

A\_freshness\_value\_the\_level\_stores\_is\_answered\_with\_200

```text
A route that answers 200 also for a refusal, which the 400 row catches
```

###### Obligations


##### Covers

P3

```text
The admin changes the Squads value from 240 to 90 and leaves the field
```

```text
90 minutes is saved for the Team level and nothing is saved for the Portfolio level
```

```text
A changed value is kept for its level
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Refresh\/RefreshSettingUpdater\.test\.tsx

saves a valid value for its level once the admin has changed it

```text
A page that saves a value on every keystroke, including the digits typed on the way to 90
```

###### Obligations


##### Covers

P3

```text
The admin types 90 for Squads and stays in the field for 2 seconds
```

```text
The field shows 90 and nothing is sent
```

```text
Nothing is saved while the admin is still typing
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Refresh\/RefreshSettingUpdater\.test\.tsx

sends nothing while the admin is still in the field

```text
A page that never saves at all, which the row saving 90 on leaving the field refuses
```

###### Obligations

None.

##### Covers

P3

```text
The admin types 91 and then 240 again for Squads, whose saved value is 240, and leaves the field
```

```text
The field shows 240 and nothing is sent within 2 seconds
```

```text
Leaving a field without a change sends nothing
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Refresh\/RefreshSettingUpdater\.test\.tsx

sends nothing when the admin leaves the field with the value it already had

```text
A page that compares with the value first loaded instead of the value last saved, so after a save of 90 it sends 90 again on the next leave
```

###### Obligations

None.

##### Covers

P3

```text
The admin types 0 for Squads and leaves the field, then types 120 for Initiatives and leaves that field
```

```text
At least 1 minute is shown once, and exactly one save is sent, 120 minutes for the Portfolio level
```

```text
A wrong value on one level does not stop another level from saving
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Refresh\/RefreshSettingUpdater\.test\.tsx

still saves a valid change on one level while another level holds a value below 1 minute

```text
A page that sends the second save later than 2 seconds after leaving the field
```

###### Obligations


##### Covers

P3

```text
Saving fails; the admin types 90 for Squads, whose saved value is 240, and leaves the field
```

```text
90 minutes is sent for the Team level, the field shows 240 again, the rows stay on the page and the could-not-load look is not shown
```

```text
After a failed save the page shows the value that is really saved
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Refresh\/RefreshSettingUpdater\.test\.tsx

shows the last saved value again when saving fails

```text
A page that shows the last saved value again without any sign that the save failed, as the decision adds no new message
```

###### Obligations

None.

### S4

##### Covers

P4

```text
Ask the access service whether a person who is Team Admin of one Team and Viewer of the Portfolio with the same number, a key limited to Viewer on that Team, and a System Admin may read and edit Teams and that Portfolio
```

```text
The Team Admin edits her Team only and reads the Portfolio without editing it; the key reads its Team and is refused on another Team and on the Portfolio with the same number; the System Admin reads and edits everything and manages access
```

```text
Every person and key can do exactly what they could before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/OwnersThroughTheUnitTest\.cs

OwnersThroughTheUnitTest\.An\_Admin\_of\_one\_Team\_edits\_it\_only\_and\_reads\_the\_Portfolio\_they\_view\_without\_editing\_it\; A\_key\_limited\_to\_viewing\_one\_Team\_reads\_that\_Team\_and\_is\_refused\_elsewhere\; A\_System\_Admin\_still\_reads\_and\_edits\_every\_unit

```text
A change to group-mapping or every-unit rules is not observed here
```

###### Obligations





##### Covers

P4

```text
Evaluate the free-tier limit of the leaf level for 3 and 4 Teams, of the Feature level for 1 and 2 Portfolios, a route limit of 2 for 2 and 3 Teams, and the refusal message with the words Squad/Squads and Portfolio/Portfolios
```

```text
3 Teams allowed, 4 refused; 1 Portfolio allowed, 2 refused; the route limit refuses only above 2; Free users can use up to 3 Squads. and Free users can use up to 1 Portfolio.
```

```text
A free licence still holds three Teams and one Portfolio, and its refusal names the units in the organisation's word
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/OwnersThroughTheUnitTest\.cs

OwnersThroughTheUnitTest\.A\_free\_licence\_holds\_three\_Teams\_and\_refuses\_a\_fourth\; A\_free\_licence\_holds\_one\_Portfolio\_and\_refuses\_a\_second\; A\_route\_that\_counts\_before\_the\_create\_refuses\_only\_above\_its\_own\_limit\; The\_refusal\_for\_the\_leaf\_level\_names\_the\_organisations\_plural\_word\; The\_refusal\_for\_a\_limit\_of\_one\_names\_the\_level\_in\_the\_singular\_word

```text
A plural chosen by another rule than the limit being 1, for example a limit below 2, is accepted
```

###### Obligations




##### Covers

P4

```text
Translate every stored owner kind, report owner kind and Team or Portfolio permission scope with a number to its unit and back, ask for the unit of the System and AllUnits scopes, and read the stored numbers of all three kinds
```

```text
Each names the unit on the level of its own name with the same number and reads back unchanged; System and AllUnits are refused; Team 0 Portfolio 1 for owners and reports, System 0 Team 1 Portfolio 2 AllUnits 3 for scopes
```

```text
Everything an installation already stored keeps its meaning and number
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/OwnersThroughTheUnitTest\.cs

OwnersThroughTheUnitTest\.A\_stored\_owner\_kind\_names\_the\_unit\_on\_its\_level\_and\_reads\_back\_unchanged\; A\_stored\_report\_owner\_kind\_names\_the\_unit\_on\_its\_level\_and\_reads\_back\_unchanged\; A\_stored\_unit\_permission\_scope\_names\_the\_unit\_on\_its\_level\_and\_reads\_back\_unchanged\; A\_permission\_scope\_that\_is\_not\_a\_unit\_is\_refused\_as\_a\_unit\; The\_stored\_owner\_report\_and\_permission\_kinds\_keep\_their\_numbers

```text
A refusal by any exception type is accepted
```

###### Obligations





##### Covers

P4

```text
Ask the report owners Team 5 and Portfolio 5 for their unit
```

```text
Team 5 names the Team unit 5 and Portfolio 5 names the Portfolio unit 5, never the Team with the same number
```

```text
A report and its history stay with the unit they were made for
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/OwnersThroughTheUnitTest\.cs

OwnersThroughTheUnitTest\.A\_report\_owner\_names\_its\_own\_unit\_and\_a\_Portfolio\_is\_never\_the\_Team\_with\_the\_same\_number

```text
A report or snapshot reader that keeps its own owner switch instead of the unit is not observed here
```

###### Obligations


##### Covers

P4

```text
Without Premium, add a Team with 3 stored, add a Team with 3 stored where Teams are called Squads, add a Portfolio with 1 stored, add a Team with 2 stored; with Premium add a Team with 4 stored
```

```text
403 Free users can use up to 3 Teams.; 403 Free users can use up to 3 Squads.; 403 Free users can use up to 1 Portfolio.; the third Team and the Premium fifth Team are not refused with 403
```

```text
The create pages show the refusal in the organisation's word, with the same status and limits as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/FreeTierLimitWireContractTest\.cs

FreeTierLimitWireContractTest\, all five rows

```text
Another status than 403 on the two allowed rows is accepted
```

###### Obligations






##### Covers

P4

```text
Read the Then and Now report owner and 90 days of blocked-count history of the Portfolio Checkout Revamp through their read services, where the Team Payments Crew has the same number and its own blocked count
```

```text
The report belongs to Checkout Revamp and every one of the 90 days reads the Portfolio's blocked count 4, never the Team's 9
```

```text
Saved reports and history stay where they were
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/OwnersThroughTheUnitTest\.cs

OwnersThroughTheUnitTest\.A\_Portfolios\_report\_and\_its\_ninety\_days\_of\_blocked\_history\_stay\_with\_it\_when\_a\_Team\_has\_the\_same\_number

```text
A reader that looks up the owner by kind and number without the unit still passes; the test guards the outcome, not the route through the unit
```

###### Obligations


##### Covers

P4

```text
Load the compiled backend and compare what each part of the code reaches and publishes with the lists the code declares
```

```text
The shared kernel reaches no feature module; the access and licensing rules reach only the shared kernel and the base library; the kernel catalogue, the access and licensing lists and every published set match the compiled code both ways, and each check names a planted type that breaks it
```

```text
Access, free-tier limits and reports keep resolving owners through one shared unit id that no feature module can reach around
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogueArchUnitTest\.cs

KernelCatalogueArchUnitTest\, ModuleBoundariesArchUnitTest\, AccessModuleBoundariesArchUnitTest\, AccessApplicationLayoutArchUnitTest\, AccessAndLicensingMembershipArchUnitTest\, ContextContractsMembershipArchUnitTest\, OrganisationSetupPublishesItsContractsArchUnitTest\, LicensingModuleBoundariesArchUnitTest

```text
A kernel type that reaches a feature module through a generic argument or an attribute the type scan does not read
```

###### Obligations


## Expectations

### Rows

#### E1

##### Promises

P1

```text
After the upgrade, every Portfolio's settings page and API answer shows the same values as before (default-size guess, size estimate, feature owner, dependency fields and their follow-the-default sources, ignore-dependencies, owning team), and a saved change is still shown after reload.
```

```text
An oracle that checks the payload shape does not see a default-size guess or forecast fingerprint lost or reset for an existing Portfolio during the move, or a changed value that reads back stale.
```

None.

None.

None.

#### E2

##### Promises

P1

```text
A Portfolio's forecast answers (how-many and when) are the same after the upgrade as before it, and a forecast is not needlessly recomputed or wrongly kept stale because the stored input fingerprint moved.
```

```text
A payload or schema oracle does not see whether the moved fingerprint still tells the system correctly when forecast inputs changed; the user sees only a forecast that is stale or recomputed without cause.
```

None.

None.

None.

#### E3

##### Promises

P2

```text
Refreshing a Team and refreshing a Portfolio each run the steps that belong to their level, and the numbers a user sees for every unit (pinned numbers) are the same as before, with no step run twice or skipped.
```

```text
An oracle that checks one refresh path does not see a step skipped or duplicated for one level, or a pinned number that changes only for some units.
```

None.

None.

None.

#### E4

##### Promises

P2

```text
A refresh publishes the same events in the same order as before, and units still queue for update under the same keys, so a user triggering a refresh sees the same progress and results and no duplicate or lost update.
```

```text
Event order and queue keys are seen only across a whole refresh; an oracle on single steps does not see a reordering, a missing event, or two refreshes of one unit running at once.
```

None.

None.

None.

#### E5

##### Promises

P3

```text
Settings, Organization, Refresh shows one value per level (not two refresh types with three numbers each), in minutes, named in the configured words, with 300 on a new install, and Start Delay is no longer shown as an organisation setting.
```

```text
A test of the stored values does not see the screen: labels in the configured words, one row per level, and the absence of the old fields and of Start Delay.
```

None.

None.

None.

#### E6

##### Promises

P3

```text
After the upgrade, each level's value equals its old Interval plus Refresh After, so no Team or Portfolio refreshes less often than before.
```

```text
A fresh-install oracle does not see an upgraded installation with non-default old numbers, including different values per level and edge values.
```

None.

None.

None.

#### E7

##### Promises

P3

```text
A unit's refresh is requested no later than the moment its data reaches its level's value (checked first after Start Delay, and at a value of 1 minute not later than that minute); a slow or failed tracker fetch may still leave data older, and the user is not told otherwise.
```

```text
Timing needs a clock-driven observation across units of different ages and levels; a single-moment check does not see a unit that waits too long, or one refreshed too early after startup.
```

None.

None.

None.

#### E8

##### Promises

P4

```text
Permissions, free-tier limits, report owners and snapshot owners behave as before for every Team and Portfolio; stored values, wire values, statuses and API answers are unchanged and System Admin is unchanged.
```

```text
An oracle on one unit level does not see a permission, limit, report owner or snapshot owner that changes for the other level, or a changed status or wire value.
```

None.

None.

None.

#### E9

##### Promises

P4

```text
When a free-tier limit blocks adding a unit, the message names that level's configured unit word, in plural, or singular when the limit is 1.
```

```text
A check with default words does not see a renamed unit word or a limit of 1, and does not see the same message wrongly worded for the other level. This is a changed value, not a regression.
```

None.

None.

None.

### Waivers

#### E1

```text
Maintainer (standing authorisation given in chat on 2026-11-30, recorded by the host)
```

```text
2026-11-30T20:15:06Z
```

```text
No admitted public probe shows a Portfolio's settings page or settings payload after an upgrade; the forecast probe (which reads the default-size guess through every forecast) is identical 128/128 against feature B's own base.
```

```text
S1 oracle FeatureLevelSettingsInRecordsTest (upgrade from the previous release through UpgradeFixture, every Portfolio setting read back, save and reload), slice review and mutation results-S1.md; forecast-answers-compare e9e2bc369 vs cc553de54 IDENTICAL 128/128.
```

#### E4

```text
Maintainer (standing authorisation given in chat on 2026-11-30, recorded by the host)
```

```text
2026-11-30T20:15:06Z
```

```text
No admitted public probe shows event order or queue keys; the observable refresh reactions are identical against feature B's own base.
```

```text
S2 oracle OneRefreshPerUnitTest (one refresh per unit, upgrade and restart), DomainEventHandlerOrderPinTest, UnitUpdaterTest; refresh-reactions-compare e9e2bc369 vs cc553de54 IDENTICAL on 3 observable reactions; refresh-answers-compare IDENTICAL 343/343.
```

#### E5

```text
Maintainer (standing authorisation given in chat on 2026-11-30, recorded by the host)
```

```text
2026-11-30T20:15:07Z
```

```text
No admitted public probe shows the Settings Refresh tab.
```

```text
S3 oracle RefreshSettingUpdater.test.tsx (one row per level in the configured words, minutes, save on leaving the field) and AppSettingsControllerTest DataFreshness rows; Playwright PeriodicRefreshSettings.spec.ts run locally (1 passed) on the page.
```

#### E6

```text
Maintainer (standing authorisation given in chat on 2026-11-30, recorded by the host)
```

```text
2026-11-30T20:15:07Z
```

```text
No admitted public probe shows the stored level values after an upgrade.
```

```text
S3 oracle OneFreshnessValueTest upgrade rows (each level = old Interval + Refresh After, 300 on a new install) with PreviousReleaseRefreshSettings.cs; LevelFreshnessSeederTest; mutation results-S3.md.
```

#### E7

```text
Maintainer (standing authorisation given in chat on 2026-11-30, recorded by the host)
```

```text
2026-11-30T20:15:07Z
```

```text
No admitted public probe shows when a refresh is requested against the clock.
```

```text
S3 oracle OneFreshnessValueTest SleepsOfTheLoop (first check after Start Delay, due at the level value, 1-minute level), UnitUpdaterTest on a fake TimeProvider; mutation results-S3.md.
```

#### E8

```text
Maintainer (standing authorisation given in chat on 2026-11-30, recorded by the host)
```

```text
2026-11-30T20:15:07Z
```

```text
No admitted public probe shows free-tier limits, report owners or snapshot owners; the access answers it does show are identical against feature B's own base.
```

```text
S4 oracle OwnersThroughTheUnitTest (permissions, free-tier limits, report and 90-day blocked history owners beside a same-number unit), FreeTierLimitWireContractTest, architecture tests; access-answers-compare e9e2bc369 vs cc553de54 identical; mutation results-S4.md.
```

#### E9

```text
Maintainer (standing authorisation given in chat on 2026-11-30, recorded by the host)
```

```text
2026-11-30T20:15:07Z
```

```text
No admitted public probe shows the free-tier refusal text.
```

```text
S4 wire contract FreeTierLimitWireContractTest (403 body 'Free users can use up to 3 Teams.', the configured word Squads, 'up to 1 Portfolio.'), LicenseGuardAttributeTest incl. the fallback before the levels are built, FreeTierLimitTest singular/plural.
```

## Charter

None.

## Examination

### E1

unmet

#### Observations

```text
No admitted public probe shows: Portfolio settings payload read/save, Settings Organization Refresh tab (words, one row per level, 300 default, Start Delay removal), upgrade sums Interval+Refresh After, request timing at value/1 minute, free-tier message wording, event order and queue keys across a refresh, report/snapshot owners. Workspace public/ is empty. Observation gap, owner: host/acceptance designer.
```

observation_gap

#### Waiver

```text
Maintainer (standing authorisation given in chat on 2026-11-30, recorded by the host)
```

```text
2026-11-30T20:15:06Z
```

```text
No admitted public probe shows a Portfolio's settings page or settings payload after an upgrade; the forecast probe (which reads the default-size guess through every forecast) is identical 128/128 against feature B's own base.
```

```text
S1 oracle FeatureLevelSettingsInRecordsTest (upgrade from the previous release through UpgradeFixture, every Portfolio setting read back, save and reload), slice review and mutation results-S1.md; forecast-answers-compare e9e2bc369 vs cc553de54 IDENTICAL 128/128.
```

### E2

met

#### Observations

```text
Re-run with base e9e2bc369 (feature B parent) vs candidate cc553de54 via public probes: forecast-answers-compare IDENTICAL 128 of 128 (features 9, feature-list 22, deliveries 7 all 0 different); refresh-answers-compare IDENTICAL 343 of 343 (work-items 180, parent-placement 2136, blocked-count-history 22 all 0 different). The earlier differences came from old bases and are withdrawn (O1, O2 superseded).
```

### E3

met

#### Observations

```text
Re-run with base e9e2bc369 (feature B parent) vs candidate cc553de54 via public probes: forecast-answers-compare IDENTICAL 128 of 128 (features 9, feature-list 22, deliveries 7 all 0 different); refresh-answers-compare IDENTICAL 343 of 343 (work-items 180, parent-placement 2136, blocked-count-history 22 all 0 different). The earlier differences came from old bases and are withdrawn (O1, O2 superseded).
```

### E4

unmet

#### Observations

```text
No admitted public probe shows: Portfolio settings payload read/save, Settings Organization Refresh tab (words, one row per level, 300 default, Start Delay removal), upgrade sums Interval+Refresh After, request timing at value/1 minute, free-tier message wording, event order and queue keys across a refresh, report/snapshot owners. Workspace public/ is empty. Observation gap, owner: host/acceptance designer.
```

observation_gap

#### Waiver

```text
Maintainer (standing authorisation given in chat on 2026-11-30, recorded by the host)
```

```text
2026-11-30T20:15:06Z
```

```text
No admitted public probe shows event order or queue keys; the observable refresh reactions are identical against feature B's own base.
```

```text
S2 oracle OneRefreshPerUnitTest (one refresh per unit, upgrade and restart), DomainEventHandlerOrderPinTest, UnitUpdaterTest; refresh-reactions-compare e9e2bc369 vs cc553de54 IDENTICAL on 3 observable reactions; refresh-answers-compare IDENTICAL 343/343.
```

### E5

unmet

#### Observations

```text
No admitted public probe shows: Portfolio settings payload read/save, Settings Organization Refresh tab (words, one row per level, 300 default, Start Delay removal), upgrade sums Interval+Refresh After, request timing at value/1 minute, free-tier message wording, event order and queue keys across a refresh, report/snapshot owners. Workspace public/ is empty. Observation gap, owner: host/acceptance designer.
```

observation_gap

#### Waiver

```text
Maintainer (standing authorisation given in chat on 2026-11-30, recorded by the host)
```

```text
2026-11-30T20:15:07Z
```

```text
No admitted public probe shows the Settings Refresh tab.
```

```text
S3 oracle RefreshSettingUpdater.test.tsx (one row per level in the configured words, minutes, save on leaving the field) and AppSettingsControllerTest DataFreshness rows; Playwright PeriodicRefreshSettings.spec.ts run locally (1 passed) on the page.
```

### E6

unmet

#### Observations

```text
No admitted public probe shows: Portfolio settings payload read/save, Settings Organization Refresh tab (words, one row per level, 300 default, Start Delay removal), upgrade sums Interval+Refresh After, request timing at value/1 minute, free-tier message wording, event order and queue keys across a refresh, report/snapshot owners. Workspace public/ is empty. Observation gap, owner: host/acceptance designer.
```

observation_gap

#### Waiver

```text
Maintainer (standing authorisation given in chat on 2026-11-30, recorded by the host)
```

```text
2026-11-30T20:15:07Z
```

```text
No admitted public probe shows the stored level values after an upgrade.
```

```text
S3 oracle OneFreshnessValueTest upgrade rows (each level = old Interval + Refresh After, 300 on a new install) with PreviousReleaseRefreshSettings.cs; LevelFreshnessSeederTest; mutation results-S3.md.
```

### E7

unmet

#### Observations

```text
No admitted public probe shows: Portfolio settings payload read/save, Settings Organization Refresh tab (words, one row per level, 300 default, Start Delay removal), upgrade sums Interval+Refresh After, request timing at value/1 minute, free-tier message wording, event order and queue keys across a refresh, report/snapshot owners. Workspace public/ is empty. Observation gap, owner: host/acceptance designer.
```

observation_gap

#### Waiver

```text
Maintainer (standing authorisation given in chat on 2026-11-30, recorded by the host)
```

```text
2026-11-30T20:15:07Z
```

```text
No admitted public probe shows when a refresh is requested against the clock.
```

```text
S3 oracle OneFreshnessValueTest SleepsOfTheLoop (first check after Start Delay, due at the level value, 1-minute level), UnitUpdaterTest on a fake TimeProvider; mutation results-S3.md.
```

### E8

unmet

#### Observations

```text
No admitted public probe shows: Portfolio settings payload read/save, Settings Organization Refresh tab (words, one row per level, 300 default, Start Delay removal), upgrade sums Interval+Refresh After, request timing at value/1 minute, free-tier message wording, event order and queue keys across a refresh, report/snapshot owners. Workspace public/ is empty. Observation gap, owner: host/acceptance designer.
```

observation_gap

#### Waiver

```text
Maintainer (standing authorisation given in chat on 2026-11-30, recorded by the host)
```

```text
2026-11-30T20:15:07Z
```

```text
No admitted public probe shows free-tier limits, report owners or snapshot owners; the access answers it does show are identical against feature B's own base.
```

```text
S4 oracle OwnersThroughTheUnitTest (permissions, free-tier limits, report and 90-day blocked history owners beside a same-number unit), FreeTierLimitWireContractTest, architecture tests; access-answers-compare e9e2bc369 vs cc553de54 identical; mutation results-S4.md.
```

### E9

unmet

#### Observations

```text
No admitted public probe shows: Portfolio settings payload read/save, Settings Organization Refresh tab (words, one row per level, 300 default, Start Delay removal), upgrade sums Interval+Refresh After, request timing at value/1 minute, free-tier message wording, event order and queue keys across a refresh, report/snapshot owners. Workspace public/ is empty. Observation gap, owner: host/acceptance designer.
```

observation_gap

#### Waiver

```text
Maintainer (standing authorisation given in chat on 2026-11-30, recorded by the host)
```

```text
2026-11-30T20:15:07Z
```

```text
No admitted public probe shows the free-tier refusal text.
```

```text
S4 wire contract FreeTierLimitWireContractTest (403 body 'Free users can use up to 3 Teams.', the configured word Squads, 'up to 1 Portfolio.'), LicenseGuardAttributeTest incl. the fallback before the levels are built, FreeTierLimitTest singular/plural.
```
