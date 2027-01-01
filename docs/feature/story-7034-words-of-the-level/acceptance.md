# Acceptance brief: story\-7034\-words\-of\-the\-level

## Slices

### S1

##### Covers

P1

```text
Open the Delivery dialog of a unit on level 3, and of one on level 2, while its items cannot be loaded.
```

```text
Couldn't load this Strategy's Goals.; on level 2: Couldn't load this Programme's Epics.
```

```text
The dialog names the unit and its items in the words of that level.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliveryWordsOfTheLevel\.test\.tsx

name the unit and its items when the items cannot be loaded

None.

###### Obligations

None.

##### Covers

P1

```text
In the dialog, pick a Release whose items the unit does not track, on level 3 and on level 2.
```

```text
Work is tagged against this Release, but none of those Goals are tracked by this Strategy. Widen what the Strategy covers to bring them in.; on level 2 the same with Epics and Programme.
```

```text
The release tab names the unit and its items in the words of that level.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliveryWordsOfTheLevel\.test\.tsx

name them when the unit tracks none of a Release\'s work

None.

###### Obligations

None.

##### Covers

P1

```text
Open the Delivery timeline with a Team the unit does not list and show the Teams, on level 3 and on level 2.
```

```text
A Team from outside this Strategy; on level 2: A Team from outside this Programme.
```

```text
The timeline names the outsider by the word of the unit's level.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliveryWordsOfTheLevel\.test\.tsx

call a Team the unit does not list an outsider to the unit

```text
The Team word is taken from somewhere other than the Terminology while level 1 is named the same there.
```

###### Obligations

None.

##### Covers

P3

```text
Open the dialog and the release tab of a level-3 unit while the levels load or cannot be read, and the dialog of a level-2 unit while they load.
```

```text
Level 3: Couldn't load the items. Close this dialog and open it again to retry., and the release sentence holds no unit or item word and no gap. Level 2: Couldn't load this Programme's Epics. Close this dialog and open it again to retry.
```

```text
No page waits for a word and no wrong or empty word shows.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliveryWordsOfTheLevel\.test\.tsx

the Delivery dialog while the levels are not read

```text
The level-3 release sentence with the levels unread is reworded clumsily but holds no word and no gap.
```

###### Obligations


##### Covers

P1

P3

```text
Levels read, with the words of the two lowest levels renamed by the organisation.
```

```text
The renamed words show on the dialog, the release tab and the timeline.
```

```text
The organisation reads its own words.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliveryWordsOfTheLevel\.test\.tsx

the Deliveries of a Programme

None.

###### Obligations


##### Covers

P4

```text
Give the word check planted sources and planted project folders: reads and typed words, look-alikes, exempt files, a list of files that may still break it, and texts allowed in one file.
```

```text
Each read and typed word is found and look-alikes and exempt files are let through. An unlisted file that breaks the check is new, also in a nested folder. A listed file that still breaks it may wait; one that is clean or gone is stale, and so is an allowed text its file no longer holds. A tree that cannot be read fails.
```

```text
A developer who goes around the one entry point gets a failing check, and an entry that is no longer needed has to go.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/tests\/unitWordsRule\.test\.ts

findUnitWords planted sources and findUnitWordDrift planted projects

```text
A file is added to the list: the pinned number of entries and the run over the real tree are in the check over the whole tree, which the crafter writes because its list changes in later slices.
```

###### Obligations


##### Covers

P1

```text
Ask the word rules for every level's words when the organisation has one level only.
```

```text
Just that level is named.
```

```text
Nothing names a level the organisation does not have.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/models\/Levels\/wordsOfLevel\.test\.ts

one level only

```text
Not yet written: the crafter writes this unit test at the design's locator, because no Delivery page exists with one level and the acceptance oracle cannot observe it.
```

###### Obligations


### S2

##### Covers

P1

```text
Read the activity list with work of units on the second and third level and of removed units.
```

```text
The row uses the word of the unit's own level; a removed leaf unit keeps the leaf word; a removed upper unit has no unit word.
```

```text
A Strategy is called a Strategy in the activity list.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitWordsOfTheLevel\.test\.tsx

the activity list

None.

###### Obligations

None.

##### Covers

P1

```text
Loading, changing or removing the members of an upper unit fails.
```

```text
The failure message names the word of the unit's level.
```

```text
The message says which kind of unit it is about.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitWordsOfTheLevel\.test\.tsx

a failure about the members of a unit

None.

###### Obligations

None.

##### Covers

P1

```text
A free or premium user points at Refresh on a unit of the first, second or third level.
```

```text
The limit sentence uses the level's word and number; Refresh is off above the second level for a free user and stays on where it is allowed.
```

```text
A free user reads a true limit and cannot press a button the server refuses.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitWordsOfTheLevel\.test\.tsx

Refresh for a free user

None.

###### Obligations

None.

##### Covers

P1

```text
Open a unit that is not there, on a leaf or upper level.
```

```text
The notice names the word of the unit's level, or says this page while the word of a higher level is not read.
```

```text
The reader is told which kind of unit is missing.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitWordsOfTheLevel\.test\.tsx

a unit that is not available

None.

###### Obligations

None.

##### Covers

P1

```text
Open the move menu of an item that cannot be moved.
```

```text
The refusal uses the words of the item's level; an item no unit holds is taken for the second level.
```

```text
The reader learns which unit is in the way.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitWordsOfTheLevel\.test\.tsx

why an item cannot be moved

None.

###### Obligations

None.

##### Covers

P3

```text
Read the activity list, member failure, limit, Refresh button, notices, empty list and move refusal before the levels are read.
```

```text
The two lowest levels show their words at once; a higher level leaves out both the unit word and the item word, saying plain items; no word of another level is borrowed.
```

```text
No wrong word appears while the levels load.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitWordsOfTheLevel\.test\.tsx

while the levels are loading

None.

###### Obligations

None.

##### Covers

P1

```text
Read the list of queued work.
```

```text
Each task says the level of its unit, taken from the right kind of unit; a unit that is gone gives no level.
```

```text
The activity list can use the unit's own word.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/UpdateTaskLevelTest\.cs

GetTasks\_WorkAboutAUnit\_SaysTheUnitsLevel

None.

###### Obligations

None.

##### Covers

P3

```text
Start creating a unit on the third level before its words are read, or after reading them failed.
```

```text
The page heading reads Create and the wizard asks to select the connection to use, with no unit word.
```

```text
The person creating a unit is not told it is another kind of unit.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitWordsOfTheLevel\.test\.tsx

creating a unit above the second level while its words are not read

None.

###### Obligations

None.

##### Covers

P1

```text
Read the upgrade notes about a type on both levels.
```

```text
Both lines use the organisation's own words; guard, green before and after.
```

```text
The upgrade notes use the organisation's words.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.test\.tsx

says both lines in the organisation\'s own words for Teams\, Portfolios\, Work Items and Features

None.

###### Obligations

None.

##### Covers

P1

```text
Read the upgrade note about a moved item.
```

```text
The line uses the organisation's word for the unit of the second level; guard, green before and after.
```

```text
The note names the unit that kept the item.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.test\.tsx

says which item the upgrade gave to the unit with the lower number\, in the organisation\'s words\, and which Deliveries it left

None.

###### Obligations

None.

### S3

##### Covers

P2

P3

```text
Show update all as a premium and as a free user, with three levels, one level, levels not read and levels still loading
```

```text
Button, tooltip and hint name every level; one level names only it; levels not read or still loading give Update All. The one-level row was added after GREEN and proven by a break in production.
```

```text
The reader knows update all covers every level
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Overview\/TextsAboutEveryLevel\.test\.tsx

Update all names every level of the organisation

None.

###### Obligations




##### Covers

P2

P3

```text
Open the overview with no access, with three levels, one level and levels not read
```

```text
The notice lists every level in lower case; levels not read say anything here. The one-level row was added after GREEN and proven by a break in production.
```

```text
The reader learns what they cannot see
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Overview\/TextsAboutEveryLevel\.test\.tsx

The overview without access names every level of the organisation

None.

###### Obligations




##### Covers

P2

P3

```text
Open the overview with a lowest-level unit and none above, with three levels and with levels not read
```

```text
Step 3 uses the level's own plural and the agreed wording
```

```text
The next step reads correctly
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Overview\/TextsAboutEveryLevel\.test\.tsx

The onboarding step above the leaf units words its level

```text
step 3 waits for the levels while they load; the step is hidden then by recorded decision
```

###### Obligations



##### Covers

P2

P3

```text
Open the access page and turn on view-all, with three levels, one level and levels not read
```

```text
The rule label and the question name every level; levels not read say All Units and everything. The one-level row was added after GREEN and proven by a break in production.
```

```text
The reader knows how far the access reaches
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Overview\/TextsAboutEveryLevel\.test\.tsx

The access page names every level of the organisation

None.

###### Obligations




##### Covers

P2

P3

```text
Open Reports with no report and no unit of the reader's own, with three levels, one level and levels not read
```

```text
Empty text and the held-back Create reason name every level; one level only it; levels not read say Unit
```

```text
The reader knows where reports are made and why they cannot
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Overview\/TextsAboutEveryLevel\.test\.tsx

The reports pages name every level of the organisation \> with no report and no unit of the reader\'s own\; names only the one level there is

```text
the empty text at one level names a second level
```

###### Obligations




##### Covers

P2

P3

```text
Pick a report on a unit the reader does not run, with three levels and levels not read
```

```text
The Remove reason names every level; levels not read say Unit
```

```text
The reader knows why Remove is held back
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Overview\/TextsAboutEveryLevel\.test\.tsx

The reports pages name every level of the organisation \> when Remove is held back

```text
at one level the reason is typed apart
```

###### Obligations



##### Covers

P2

P3

```text
Walk to the owner step while roles cannot be loaded, with three levels and levels not read, and while levels are on their way
```

```text
Loading and failure texts name every level, or say Units while levels are not read
```

```text
The reader knows what is loading or failed
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Overview\/TextsAboutEveryLevel\.test\.tsx

The reports pages name every level of the organisation \> when the owners cannot be loaded\; while the owners are on their way

```text
the loading label keeps two levels once three are read
```

###### Obligations



##### Covers

P2

P3

```text
Ask to clear the database, with three levels, one level and levels not read
```

```text
The warning lists every level, only the one level, or no unit word
```

```text
The reader knows what will be deleted
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Overview\/TextsAboutEveryLevel\.test\.tsx

The warning before all data is deleted names every level of the organisation

```text
the list is capitalised only for other plurals than the ones given
```

###### Obligations




##### Covers

P2

P3

```text
Open demo data and ask to load a scenario, with three levels, one level and levels not read
```

```text
Both warnings list every level, or say all existing data. The one-level row was added after GREEN and proven by a break in production.
```

```text
The reader knows what will be replaced
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Overview\/TextsAboutEveryLevel\.test\.tsx

The warnings before demo data replaces everything name every level of the organisation

None.

###### Obligations




##### Covers

P2

```text
Owners still loading after three levels were read
```

```text
The label names every level
```

```text
The reader knows what is loading
```

##### Disposition

NotTested

```text
The Reports page keeps Create reports disabled until roles arrive, and levels already read are not loading, so the public page cannot show this state
```

crafter

##### Covers

P3

```text
Open the overview with a connection and no unit on any level, while the levels are still loading
```

```text
The onboarding panel is there and names the two lowest levels at once. This is a guard that passes today; it fails if the panel waits for the levels
```

```text
The first steps show without waiting
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Overview\/TextsAboutEveryLevel\.test\.tsx

The onboarding step above the leaf units words its level \> names the two lowest levels at once while the levels load and there is no unit yet

```text
the panel shows while loading but another part of the page waits for the levels
```

###### Obligations


### S4

##### Covers

P5

```text
A connection check finds nothing
```

```text
No items were found for this configuration.
```

```text
The same sentence on every level
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WordsOfTheLevel\/RefusalsNameNoUnitTest\.cs

Say\_that\_no\_items\_were\_found\_when\_Jira\_holds\_none\_for\_an\_upper\_unit

None.

###### Obligations

None.

##### Covers

P5

```text
A connection check fails unexpectedly
```

```text
Validation failed due to an unexpected error.
```

```text
The same sentence on every level
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WordsOfTheLevel\/RefusalsNameNoUnitTest\.cs

Say\_that\_validation\_failed\_when\_Linear\_cannot\_answer\_for\_an\_upper\_unit

None.

###### Obligations

None.

##### Covers

P5

```text
Delete a connection that is in use
```

```text
Cannot delete this connection because it is still in use.
```

```text
The refusal names no unit
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ConnectionInUseRefusalTest\.cs

Refuse\_with\_the\_in\_use\_text\_and\_remove\_nothing\_when\_a\_unit\_uses\_the\_connection

None.

###### Obligations

None.

##### Covers

P5

```text
Run reports over the limit
```

```text
A run is too large: pick at most 50, the number coming from the code.
```

```text
The refusal names no unit
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ReportsControllerTest\.cs

A\_run\_over\_the\_ceiling\_is\_refused\_naming\_the\_ceiling

None.

###### Obligations

None.

##### Covers

P5

```text
Add a second CSV unit without a license
```

```text
Without a license the CSV provider allows only 1. Use the licensed version for more.
```

```text
The refusal names no unit
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamsControllerTest\.cs

CreateTeam\_ASecondCsvLeafUnitWithoutPremium\_SaysThatOnlyOneIsAllowed

None.

###### Obligations

None.

##### Covers

P5

```text
Save a refinement state or rule that is not allowed
```

```text
The refusal speaks of To Do and Doing states and of sending an item to discussion.
```

```text
The refusal names no unit
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/RefinementSettingsValidatorTest\.cs

A\_state\_outside\_To\_Do\_and\_Doing\_is\_refused\_by\_name

None.

###### Obligations

None.

##### Covers

P5

```text
Forecast with the forecast filter
```

```text
Excluded 3 items via the forecast filter, singular for one item.
```

```text
The summary names no unit
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastFilterRuleServiceTest\.cs

Items\_the\_rules\_match\_are\_left\_out\_and\_the\_summary\_counts\_them

None.

###### Obligations

None.

##### Covers

P5

```text
Jira cannot give its status or type list
```

```text
The sentence speaks of each item and of the items from the last refresh.
```

```text
The refusal names no unit
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraOriginalNamesRefusedListTest\.cs

An\_id\_the\_list\_still\_lacks\_after\_one\_more\_read\_stops\_the\_refresh\_naming\_the\_id

None.

###### Obligations

None.

##### Covers

P5

```text
Jira hides the filter behind a board
```

```text
The sentence ends: or configure a JQL query instead of a board.
```

```text
The refusal names no unit
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WordsOfTheLevel\/RefusalsNameNoUnitTest\.cs

Tell\_how\_to\_go\_on\_without\_naming\_a\_unit\_when\_Jira\_hides\_the\_filter\_behind\_a\_board

None.

###### Obligations

None.

##### Covers

P5

```text
ServiceNow refuses a query, a kind of work, a board or an upper level
```

```text
Each agreed sentence names no unit.
```

```text
The refusal reads right on every level
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WordsOfTheLevel\/RefusalsNameNoUnitTest\.cs

Say\_that\_ServiceNow\_cannot\_feed\_an\_upper\_level

None.

###### Obligations

None.

##### Covers

P5

```text
An Azure DevOps check of a unit on the lowest level finds nothing
```

```text
No items were found for this configuration.
```

```text
The same sentence on every level
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WordsOfTheLevel\/RefusalsNameNoUnitTest\.cs

Say\_that\_no\_items\_were\_found\_when\_Azure\_DevOps\_holds\_none\_for\_a\_leaf\_unit

None.

###### Obligations

None.

##### Covers

P5

```text
An Azure DevOps check of a unit on a higher level finds nothing
```

```text
No items were found for this configuration.
```

```text
The same sentence on every level
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WordsOfTheLevel\/RefusalsNameNoUnitTest\.cs

Say\_that\_no\_items\_were\_found\_when\_Azure\_DevOps\_holds\_none\_for\_an\_upper\_unit

None.

###### Obligations

None.

##### Covers

P5

```text
An Azure DevOps check of a unit on the lowest level fails unexpectedly
```

```text
Validation failed due to an unexpected error.
```

```text
The same sentence on every level
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WordsOfTheLevel\/RefusalsNameNoUnitTest\.cs

Say\_that\_validation\_failed\_when\_Azure\_DevOps\_cannot\_be\_asked\_for\_a\_leaf\_unit

None.

###### Obligations

None.

##### Covers

P5

```text
An Azure DevOps check of a unit on a higher level fails unexpectedly
```

```text
Validation failed due to an unexpected error.
```

```text
The same sentence on every level
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WordsOfTheLevel\/RefusalsNameNoUnitTest\.cs

Say\_that\_validation\_failed\_when\_Azure\_DevOps\_cannot\_be\_asked\_for\_an\_upper\_unit

None.

###### Obligations

None.

##### Covers

P5

```text
A Jira check of a unit on the lowest level finds nothing
```

```text
No items were found for this configuration.
```

```text
The same sentence on every level
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraBoardQueryAssemblyTest\.cs

ValidateTeamSettings\_JiraAnswersWithNothing\_StillReportsNoWorkItemsFound

None.

###### Obligations

None.

##### Covers

P5

```text
A Jira check of a unit on the lowest level cannot reach Jira
```

```text
Validation failed due to an unexpected error.
```

```text
The same sentence on every level
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraBoardQueryAssemblyTest\.cs

ValidateTeamSettings\_JiraCouldNotBeReached\_KeepsTheUnexpectedErrorWording

None.

###### Obligations

None.

##### Covers

P5

```text
Vote on an item that is not in refinement
```

```text
That item is not in refinement.
```

```text
The refusal names no unit
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/RefinementVotesControllerTest\.cs

AVoteOnAWorkItemOutOfRefinementIsAConflictThatNamesWhy

None.

###### Obligations

None.

##### Covers

P5

```text
Ask for a backtest with the forecast filter
```

```text
The summary reads: Excluded 4 items via the forecast filter.
```

```text
The summary names no unit
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ForecastingOverGraphQl\/BacktestAndRealityCheckOverGraphQlTest\.cs

A\_backtest\_from\_too\_little\_data\_gives\_the\_same\_figures\_as\_before

None.

###### Obligations

None.

##### Covers

P5

```text
Ask for a manual forecast with the forecast filter
```

```text
The summary reads: Excluded 3 items via the forecast filter.
```

```text
The summary names no unit
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ForecastingOverGraphQl\/ManualAndNewItemForecastsOverGraphQlTest\.cs

A\_manual\_forecast\_gives\_the\_figures\_REST\_gave

None.

###### Obligations

None.

### S5

##### Covers

P2

```text
Change an Additional Field on a connection used by units on several levels, on one of them, or in an organisation with one level
```

```text
The question counts each level in its own words, leaves out levels with none, the body lists the same levels, and an organisation with one level reads only that level's words
```

```text
The reader sees how many units of each level will be updated
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/UpdateQuestionPerLevel\.test\.tsx

counts each level apart for a connection used

None.

###### Obligations

None.

##### Covers

P3

```text
Change an Additional Field while the levels are still loading, or when they cannot be read
```

```text
The title is Update all? and the body says everything on this connection, at once and after a failed read
```

```text
No page waits and no wrong word shows
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/UpdateQuestionPerLevel\.test\.tsx

names no unit while the levels are

None.

###### Obligations

None.

##### Covers

P2

```text
The server answers the units of three levels on a connection and a field is removed
```

```text
The question reads Update 3 Parties, 2 Families and 1 Strategy?
```

```text
What the server counted is what the question says
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/UpdateQuestionPerLevel\.test\.tsx

counts what the server says uses the connection on each level

None.

###### Obligations

None.

##### Covers

P2

```text
Ask the connections over GraphQL for the units per level, with units on three levels, on two, and on none
```

```text
Each connection answers its own counts per level, lowest first, only levels that have units, none for an unused one
```

```text
The counts the question shows are the counts of that connection
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/ConnectionUsagePerLevelOverGraphQlTest\.cs

Each\_connection\_answers\_how\_many\_units\_use\_it\_on\_each\_level\_the\_lowest\_level\_first

None.

###### Obligations

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
On a text about one unit, the unit name and its items use the word of that unit's level, on every level of an installation with Team, Portfolio and Strategy.
```

```text
Automated tests check only the texts they were written against; a text reached only after some click or only on a rarely opened page is not seen.
```

yes

None.

None.

#### E2

##### Promises

P2

```text
On a text that names several levels, each level of the installation appears by its own word, and a level the installation does not have never appears.
```

```text
Automated tests see only the level set they configure; a level set that differs from theirs, or a list on a page no test opens, is not seen.
```

yes

None.

None.

#### E3

##### Promises

P2

```text
On an installation with one level only, a text that names several levels names just that one level, with its own word.
```

```text
The one-level case is seen only where a test provides a one-level organisation; the pages of an organisation with one level that a user opens are not checked.
```

yes

None.

None.

#### E4

##### Promises

P3

```text
While the levels are loading or cannot be read, texts about the two lowest levels show their unit word at once, texts about higher levels show no unit word, and no page waits for a word.
```

```text
Automated tests simulate a loading or failing state; a slow connection a user really has, or a page reopened after the levels arrive, is not seen.
```

yes

yes

None.

#### E5

##### Promises

P4

```text
Running the project's own check command fails when code reads the unit or item terms directly or types a unit word into a text, unless that file is on the list, and a file taken off the list is not put back.
```

```text
The check matches only the patterns it was written for; a term read through another name or a text built in another way passes unseen.
```

yes

None.

None.

#### E6

##### Promises

P5

```text
Messages from the backend that a user reads show no unit word, on an installation with any number of levels.
```

```text
Only the backend messages a test triggers are checked; a message shown under a rare failure, or in a language or path no test covers, is not seen.
```

yes

None.

None.

### Waivers

None.

## Charter

None.

## Examination

### E1

unmet

#### Observations

```text
Probe 1: words-of-levels-show one-unit, exit=0, 156 s. Levels printed: Team/Teams (Work Item/Work Items), Portfolio/Portfolios (Feature/Features), Strategy/Strategies (Goal/Goals). Units: Team Zenith, Team Voyager; Project Apollo, Project Orion; Program Artemis, Program Odyssey.
Quotes (page as printed):
[/levels/3/units/5/deliveries] Delivery dialog, level 3: "Add Delivery / Delivery Name / ... / Select Goals / Select All / Clear Selection / Selected / ... AR-001 / Return to the Moon / Implementation / AR-002 / Settle Mars / Backlog / Delivery name is required / Cancel / Save"
[/levels/3/units/5/deliveries] Delivery dialog, its items refused: "Couldn't load this Strategy's Goals. Close this dialog and open it again to retry."
[/levels/2/units/3/deliveries] Delivery dialog, level 2: "... Select Features / Select All / Clear Selection / ... Delivery name is required / Cancel / Save"
[/levels/2/units/3/deliveries] Delivery dialog, its items refused: "Couldn't load this Portfolio's Features. Close this dialog and open it again to retry."
[/levels/3/units/5/deliveries] Delivery timeline, level 3: "Probability / 70% / 85% / 95% / Show / NOTHING / STATUS / ... Not on the timeline (1) / ... No forecast for when work on this begins."
[/levels/2/units/3/deliveries] Delivery timeline, level 2: "Probability / ... Show / NOTHING / TEAMS / STATUS / WARNINGS / ..."
[/levels/3/units/5, /levels/2/units/3, /levels/1/units/1] unit not there: "This Strategy is unavailable or you no longer have access. Contact a System Admin if you need access restored." / "This Portfolio is unavailable or you no longer have access. Contact a System Admin if you need access restored." / "This Team is unavailable or you no longer have access. Contact a System Admin if you need access restored."
[/levels/3/units/5/access] members that cannot be loaded, level 3: "Failed to load strategy members."
[/levels/2/units/3/access] level 2: "Failed to load portfolio members."
[/levels/1/units/1/access] level 1: "Failed to load team members."
[/] Activity list after Update all (names of rows, 10 s): "Forecasting Portfolio 'Project Apollo'", "Forecasting Portfolio 'Project Orion'", "Forecasting Strategy 'Program Artemis'", "Forecasting Strategy 'Program Odyssey'", "Refreshing Portfolio 'Project Apollo'", "Refreshing Portfolio 'Project Orion'", "Refreshing Strategy 'Program Artemis'", "Refreshing Strategy 'Program Odyssey'", "Refreshing Team 'Team Voyager'", "Refreshing Team 'Team Zenith'"
[/features] why an item cannot be moved, as Alex: "Stellar Navigation belongs to no Portfolio or Strategy, so nobody can decide where it sits." / "Return to the Moon belongs to no Portfolio or Strategy, so nobody can decide where it sits."
[/features] as Sam: "Zero-Gravity Manufacturing Platform is also worked on in Project Orion, which you do not run. Moving it would re-sequence their delivery too." / "Lunar Gateway is also worked on in Program Odyssey, which you do not run. Moving it would re-sequence their delivery too."
[/levels/3/units/5] free user, level 3, button tooltip: "This feature requires a premium license. Free users cannot update strategies" (button "Refresh Goals", greyed out)
[/levels/2/units/3] free user, level 2, button tooltip: "This feature requires a premium license. Free users can only update up to 1 portfolio" (button "Refresh Features", greyed out)
[/levels/1/units/1] free user, level 1, button tooltip: "This feature requires a premium license. Free users can only update up to 3 teams" (button "Update Team Data", greyed out)
Texts about the limit in page body: none printed (texts about the limit: [] on all three pages).
Not shown, per probe: Release tab text 'Work is tagged against this Release, ...' (needs a tracker offering Releases; demo data is CSV). Timeline lane 'A Team from outside this ...' at levels 3 and 2 (no such Team in demo data).
Probe-setup lines (printed by the command): Sam roles set; 'Return to the Moon' (level 3) and 'Stellar Navigation' (level 2) removed from their units in DB; two Teams copied into DB for the free-user case.

```

observation_gap

#### Waiver

None.

### E2

unmet

#### Observations

```text
Probe 2: words-of-levels-show several-levels, exit=0, 67 s. Levels printed (after the first section): Team/Teams (Work Item/Work Items), Portfolio/Portfolios (Feature/Features), Strategy/Strategies (Goal/Goals). Units: Team Zenith, Team Voyager; Project Apollo, Project Orion; Program Artemis, Program Odyssey.
Quotes (page as printed):
[/] onboarding, before any data is there: "Teams work on Work Items, which roll up into Features of Portfolios." / "Rename in Organization" / "Add Team" / "Add Portfolio" / "Do you also group Teams into Portfolios?" / "Yes, Teams and Portfolios" / "Teams only — you can add the level above later in Organization."
  (This section is printed BEFORE the command's "Levels" line; the command does not print the level set in force at that moment. The same installation later shows Strategy, see next quote.)
[/] onboarding, after units of level 3 and 2 deleted: "Teams work on Work Items, which roll up into Features of Portfolios, which roll up into Goals of Strategies." / "Group Teams into a Portfolio for metrics and continuous forecasting on that level."
[/] Update all button, name and tooltip: "Update All Teams, Portfolios and Strategies" (greyed false)
[/] overview, no access: "You currently do not have access to any teams, portfolios or strategies. Contact a System Admin to request access." / "Strategies / No Strategies found. Load Demo Data or Check the documentation for more information." / "Portfolios / No Portfolios found. ..." / "Teams / No Teams found. ..."
[/settings/access/system-wide] "Let everyone signed in view everything? / Everyone who can sign in, now and later, can read every Team, Portfolio and Strategy, and can vote and comment on Refinement. / Cancel / Turn on"
[/reports] no Admin: "Reports are created on a Team's, Portfolio's or Strategy's Reports tab, or here with Create reports."; tooltip "You are not Admin of any Team, Portfolio or Strategy."
[/settings/system/database] delete all data: "This will permanently delete all data including teams, portfolios, strategies, forecasts, and configuration. ... This action cannot be undone. / Cancel / Clear Everything"
[/settings/system/demo-data] "Important: Loading demo data will remove all existing teams, portfolios and strategies!" / "⚠️ This action will permanently delete all existing teams, portfolios and strategies! ... / Cancel / Proceed with Loading"
[/settings/organization/connection-mapping] question before an update, after adding an Additional Field, connection with 2 Teams, 2 Portfolios, 2 Strategies (DB counts: level 1: 2, level 2: 2, level 3: 2): "Update 2 Teams, 2 Portfolios and 2 Strategies? / You changed the Additional Fields. ... / Cancel / Save only / Save and update"
  (Not tested: a level with 0 units. The 3/2/1 stimulus of S5 was not run here.)
Free user, no licence, no sign-in: [/] Update all tooltip: "This feature requires a premium license. Please obtain a premium license to update all teams, portfolios and strategies." (greyed true)
Not shown: owner step of 'Create reports' (this person cannot open it).

```

observation_gap

#### Waiver

None.

### E3

met

#### Observations

```text
Probe 3: words-of-levels-show one-level, exit=0, 73 s. Printed: "Levels left: [{"level": 1, "ordinal": 1, "unitSingular": "Team", "unitPlural": "Teams", "itemSingular": "Work Item", "itemPlural": "Work Items", "unitCount": 2}]"
Quotes (page as printed):
[/] Update all button, name and tooltip: "Update All Teams" (greyed false)
[/] overview, no access: "You currently do not have access to any teams. Contact a System Admin to request access." / "Teams / No Teams found. Load Demo Data or Check the documentation for more information."
[/settings/access/system-wide] "Let everyone signed in view everything? / Everyone who can sign in, now and later, can read every Team, and can vote and comment on Refinement. / Cancel / Turn on"
[/reports] "Reports are created on a Team's Reports tab, or here with Create reports."; tooltip "You are not Admin of any Team."
[/settings/system/demo-data] "Important: Loading demo data will remove all existing teams!" / "⚠️ This action will permanently delete all existing teams! ... / Cancel / Proceed with Loading"
[/settings/organization/connection-mapping] question before an update, 1 level, connection with 2 Teams: "Update 2 Teams? / You changed the Additional Fields. Their values only fill in once each Team on this connection has been updated. ... / Cancel / Save only / Save and update"
[/] onboarding with one level, no data: overview instead: "Connect a Work Tracking System first: Settings › System › Connections / Teams / Add Team / No Teams found. ..."
Not shown: delete-all-data question: "locator.waitFor: Timeout 15000ms exceeded ... waiting for getByTestId('confirm-clear-button') to be visible" (a gap of the probe's driving, not a product text).
Not shown: onboarding steps on overview (none rendered for one level).
Not shown: owner step of 'Create reports' (this person cannot open it).

```

### E4

met

#### Observations

```text
Probe 4: words-of-levels-show slow-and-failing, exit=0, 218 s. Three rounds: (a) levels address held back 20 s; (b) levels address answers an error; (c) levels address answers again.
Quotes (page as printed; round a unless stated):
[/levels/3/units/987654] unit not there, level 3: "This page is unavailable or you no longer have access. Contact a System Admin if you need access restored." (round a and b); round c: "This Strategy is unavailable or you no longer have access. ..."
[/levels/2/units/987654] "This Portfolio is unavailable or you no longer have access. ..." (all rounds); [/levels/1/units/987654] "This Team is unavailable or you no longer have access. ..." (all rounds)
[/] Update all button while levels unread: "Update All" (greyed false). Round c: "Update All Teams, Portfolios and Strategies".
[/] overview, no access, levels unread: "You currently do not have access to anything here. Contact a System Admin to request access. / Portfolios / No Portfolios found. Load Demo Data or Check the documentation for more information. / Teams / No Teams found. Load Demo Data or Check the documentation for more information."
[/] content-shown timings, round a: "/: content shown after 1.0 s"; "/: content shown after 3.3 s" (overview text); round b "3.5 s"; round c not timed. Held-back address is 20 s; the probe prints no other overview timing.
[/levels/3/units/5/access] members, level 3 unread: "Failed to load members." (round a, b); round c: "Failed to load strategy members."
[/levels/2/units/3/access] "Failed to load portfolio members." (all rounds); [/levels/1/units/1/access] "Failed to load team members." (all rounds)
[/levels/3/units/5/deliveries] Delivery dialog, level 3, levels unread: "Select items" (no unit word) and its refusal: "Couldn't load the items. Close this dialog and open it again to retry."
[/levels/2/units/3/deliveries] Delivery dialog, level 2, levels unread: "Select Features" and refusal "Couldn't load this Portfolio's Features. Close this dialog and open it again to retry."
Dialog source label shown on both: "Jira Release" (tracker name, allowed by owner decision).
[/settings/organization/connection-mapping] question before an update, levels unread, 2/2/2 units: "Update all? / You changed the Additional Fields. Their values only fill in once everything on this connection has been updated. Save only: ... / Cancel / Save only / Save and update"
Delete all data and demo data questions (levels unread): "This will permanently delete all data including forecasts and configuration." ; "Important: Loading demo data will remove all existing data!"; "This action will permanently delete all existing data!"
Not shown: Release tab text 'Work is tagged against this Release, ...' (needs a tracker offering Releases; demo data is CSV).
Probe note: the command prints "(120 s for this round)", "(55 s ...)", "(23 s ...)" as round durations.

```

### E5

met

#### Observations

```text
Probe 5: words-of-levels-show check, exit=0, 20 s. Runs "pnpm test src/unitWords.enforcement.test.ts" (the word check) four times with the probe adding or changing files for one run each.
Quotes:
[baseline] "✓ |default| src/unitWords.enforcement.test.ts (1 test) 432ms" / "Tests 1 passed (1)" / "exit status 0"
[typed word] added src/zzExamineTypedWord.ts: export const examinedText = "Every Portfolio is listed here"; result "× are read and typed only through the words of a level, outside a list that only shrinks" / "AssertionError: A newcomer takes its words from useWords. A stale entry is deleted and the number below lowered.: expected { …(3) } to deeply equal { newcomers: [], stale: [], …(1) }" / "+ "newcomers": [ "src/zzExamineTypedWord.ts" ]" / "exit status 1"
[term read] added src/zzExamineTermRead.ts: import { TERMINOLOGY_KEYS } from "./models/TerminologyKeys"; export const examinedRead = (getTerm) => getTerm(TERMINOLOGY_KEYS.PORTFOLIO); result: failed, "+ "newcomers": [ "src/zzExamineTermRead.ts" ]", "exit status 1"
[list re-add] "src/components/Common/Connection/UpdateQuestion.tsx", a file not on the list, put on it again: failed, "+ "stale": [ "src/components/Common/Connection/UpdateQuestion.tsx" ]", "exit status 1"
"git status is the same before and after: yes"
The list src/unitWords.offenders.ts (UNIT_WORD_OFFENDERS): commit before the Story (e973f6ddd): file does not exist; commit that added the list (039eeb522): 93 files; now (7babfb8fe): 70 files. Header of the list: "Files that still read a unit or item term, or type a unit word, without going through the words of a level. The list only shrinks: a file that stops doing so is taken off it."
Not shown: whether a term read through a name other than TERMINOLOGY_KEYS, or a text built another way, is caught (the command did not probe it).

```

### E6

unmet

#### Observations

```text
Probe 6: words-of-levels-show refusals, exit=0, 24 s. Backend answers over HTTP (address, status, text).
Quotes:
DELETE /api/latest/worktrackingsystemconnections/1886 | status 409: "Cannot delete this connection because it is still in use."
POST /api/latest/reports/bulk (51 units) | status 400: "detail":"A run is too large: pick at most 50."
PUT /api/latest/teams/1 (Done as refinement state) | status 400: ["'Done' cannot be a refinement state: only To Do and Doing states can be chosen."]
POST /api/latest/teams/1/refinement/work-items/TZ-001/votes | status 409: "title":"That item is not in refinement.","code":"work-item-not-in-refinement"
POST /api/latest/forecast/manual/1 (forecast filter excludes 'User Story') | status 200: excludedSummary ['Excluded 93 items via the forecast filter'] (answer body otherwise left out by the command)
POST /api/latest/worktrackingsystemconnections/validate (Jira URL nothing answers) | status 400: "message":"Could not reach Jira with the provided URL.","technicalDetails":"Connection refused (127.0.0.1:1)","fieldName":"Jira Url"
POST /api/latest/teams (second unit, CSV, no licence) | status 403: "Without a license the CSV provider allows only 1. Use the licensed version for more."
No message in this probe contains "team", "portfolio", "strategy" or "work item" as a unit word.
Not shown by this topic: "No items were found for this configuration.", "Validation failed due to an unexpected error.", the ServiceNow verdicts (listed in the S4 stimulus but not in this output).

```

observation_gap

#### Waiver

None.
