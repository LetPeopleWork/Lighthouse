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
Round 2, probe 1: words-of-levels-show one-unit (workspace bhyujtmo), exit=0, 252 s. Levels printed: Team/Teams (Work Item/Work Items), Portfolio/Portfolios (Feature/Features), Strategy/Strategies (Goal/Goals). Units: Team Zenith, Team Voyager; Project Apollo, Project Orion; Program Artemis, Program Odyssey.
New in this round: "page of a unit" lines per level (every line naming a unit or an item).
Quotes (page as printed):
[/levels/3/units/5] page of a unit, level 3: ["GOALS","Hide Completed Goals","Goal Name"]
[/levels/2/units/3] page of a unit, level 2: ["FEATURES","Hide Completed Features","Feature Name","Team Zenith","Team Zenith","Team Zenith","Team Zenith"]
[/levels/1/units/1] page of a unit, level 1 (Team Zenith): ["Team Zenith","FEATURES","Hide Completed Features","Feature Name","Portfolios","Team Zenith","Team Zenith", ... (11 further "Team Zenith" entries)]
  The Team page (level 1) lists its rows under the heading "FEATURES" with column "Feature Name"; no line on the Team page names a Work Item or "Work Items". The command does not say whether these rows are Work Items of the Team or Features the Team contributes to; the level-1 words printed are Team, Work Item/Work Items by the command's own level line.
[/levels/3/units/5/deliveries] Delivery dialog, level 3: "... Select Goals / Select All / ... Delivery name is required / Cancel / Save"
[/levels/3/units/5/deliveries] items refused: "Couldn't load this Strategy's Goals. Close this dialog and open it again to retry."
[/levels/2/units/3/deliveries] Delivery dialog, level 2: "... Select Features / Select All / ..."
[/levels/2/units/3/deliveries] items refused: "Couldn't load this Portfolio's Features. Close this dialog and open it again to retry."
[/levels/3/units/5/deliveries] Delivery timeline, level 3: "Probability / ... / NOTHING / STATUS / ... Not on the timeline (1) / ... No forecast for when work on this begins."
[/levels/2/units/3/deliveries] Delivery timeline, level 2: "... NOTHING / TEAMS / STATUS / WARNINGS / ..."
[/levels/3/units/987654] "This Strategy is unavailable or you no longer have access. Contact a System Admin if you need access restored."; [/levels/2/units/987654] "This Portfolio is unavailable..."; [/levels/1/units/987654] "This Team is unavailable..."
[members, access] level 3 "Failed to load strategy members."; level 2 "Failed to load portfolio members."; level 1 "Failed to load team members."
[/] Activity after Update all: "Forecasting Strategy 'Program Artemis'", "Refreshing Team 'Team Zenith'", etc.
[/features] move refusals: "Stellar Navigation belongs to no Portfolio or Strategy, so nobody can decide where it sits." / Sam: "Zero-Gravity Manufacturing Platform is also worked on in Project Orion, which you do not run. Moving it would re-sequence their delivery too."
Free user, no licence: [/levels/3/units/5] button "Refresh Goals" greyed, tooltip "This feature requires a premium license. Free users cannot update strategies"; [/levels/2/units/3] "Refresh Features", tooltip "... Free users can only update up to 1 portfolio"; [/levels/1/units/1] "Update Team Data", tooltip "... Free users can only update up to 3 teams". Texts about the limit in body: none.
Not shown: Release tab text 'Work is tagged against this Release, ...' (needs a tracker offering Releases; demo data is CSV). Timeline lane 'A Team from outside this ...' at levels 3 and 2 (no such Team in demo data).

```

product_violation

#### Waiver

None.

### E2

met

#### Observations

```text
Round 2, probe 2: words-of-levels-show several-levels (workspace bhyujtmo), exit=0, 103 s.
New in this round: the command prints the levels in force at each capture.
Quotes (page as printed):
[Before any data] "The installation has these levels at this moment, and no others: level 1 Team/Teams with Work Item/Work Items, level 2 Portfolio/Portfolios with Feature/Features"
[/] onboarding, before any data (two levels in force): "Teams work on Work Items, which roll up into Features of Portfolios." / "Do you also group Teams into Portfolios?" / "Yes, Teams and Portfolios" / "Teams only — you can add the level above later in Organization."
Printed level line for the later state: "Levels (unit, item): Team/Teams with Work Item/Work Items, Portfolio/Portfolios with Feature/Features, Strategy/Strategies with Goal/Goals"
[/] Update all button: "Update All Teams, Portfolios and Strategies" (greyed false)
[/] overview, no access: "You currently do not have access to any teams, portfolios or strategies. ... / Strategies / No Strategies found. ... / Portfolios / No Portfolios found. ... / Teams / No Teams found. ..."
[/settings/access/system-wide] "Let everyone signed in view everything? / Everyone who can sign in, now and later, can read every Team, Portfolio and Strategy, and can vote and comment on Refinement. / Cancel / Turn on"
[/reports] "Reports are created on a Team's, Portfolio's or Strategy's Reports tab, or here with Create reports."; tooltip "You are not Admin of any Team, Portfolio or Strategy."
[/settings/system/database] "This will permanently delete all data including teams, portfolios, strategies, forecasts, and configuration. ... / Clear Everything"
[/settings/system/demo-data] "Important: Loading demo data will remove all existing teams, portfolios and strategies!" / "⚠️ This action will permanently delete all existing teams, portfolios and strategies! ... / Proceed with Loading"
[/settings/organization/connection-mapping] connection with 2 Teams, 2 Portfolios, 2 Strategies (DB: Examined connection level 1: 2, level 2: 2, level 3: 2): "Update 2 Teams, 2 Portfolios and 2 Strategies? / You changed the Additional Fields. Their values only fill in once each Team, Portfolio and Strategy on this connection has been updated. ... / Cancel / Save only / Save and update"
[/settings/organization/connection-mapping] connection after moving level 3 units and one level 2 unit away (DB: Demo Data CSV Connector level 2: 1, level 3: 2; Examined connection level 1: 2, level 2: 1): "Update 2 Teams and 1 Portfolio? / You changed the Additional Fields. Their values only fill in once each Team and Portfolio on this connection has been updated. ... / Cancel / Save only / Save and update"  (no Strategy named; Strategy count on the question's connection is 0 -> left out)
[/reports, Sam as Viewer of Program Artemis] same as above.
[level line after deletion] "The installation still has these levels: level 1 Team/Teams ..., level 2 Portfolio/Portfolios ..., level 3 Strategy/Strategies with Goal/Goals"
[/] onboarding after units of level 3 and 2 deleted: "Teams work on Work Items, which roll up into Features of Portfolios, which roll up into Goals of Strategies." / "Group Teams into a Portfolio for metrics and continuous forecasting on that level."
[/] Update all, free user: tooltip "This feature requires a premium license. Please obtain a premium license to update all teams, portfolios and strategies." (greyed true)
Not shown: owner step of 'Create reports' (this person cannot open it).
Not shown: the level 2 unit count in the "Update 2 Teams and 1 Portfolio?" is read from the DB line, not from a name on the page.

```

### E3

met

#### Observations

```text
Round 2, probe 3: words-of-levels-show one-level (workspace bhyujtmo), exit=0, 61 s. Printed: "Levels left: [{"level": 1, "ordinal": 1, "unitSingular": "Team", "unitPlural": "Teams", "itemSingular": "Work Item", "itemPlural": "Work Items", "unitCount": 2}]"
Quotes (page as printed):
[/] Update all: "Update All Teams" (greyed false)
[/] overview, no access: "You currently do not have access to any teams. Contact a System Admin to request access." / "Teams / No Teams found. Load Demo Data or Check the documentation for more information."
[/settings/access/system-wide] "Let everyone signed in view everything? / Everyone who can sign in, now and later, can read every Team, and can vote and comment on Refinement. / Cancel / Turn on"
[/reports] "Reports are created on a Team's Reports tab, or here with Create reports."; tooltip "You are not Admin of any Team."
[/settings/system/database] delete all data, now shown: "This will permanently delete all data including teams, forecasts, and configuration. ... / Cancel / Clear Everything"  (no longer a gap; the round-one waitFor timeout did not recur)
[/settings/system/demo-data] "Important: Loading demo data will remove all existing teams!" / "⚠️ This action will permanently delete all existing teams! ... / Cancel / Proceed with Loading"
[/settings/organization/connection-mapping] one level, connection with 2 Teams: "Update 2 Teams? / You changed the Additional Fields. Their values only fill in once each Team on this connection has been updated. ... / Cancel / Save only / Save and update"
[/] onboarding, one level, no data: overview instead: "Connect a Work Tracking System first: Settings › System › Connections / Teams / Add Team / No Teams found. ..."
Not shown: owner step of 'Create reports' (this person cannot open it).

```

### E4

met

#### Observations

```text
Round 2, probe 4: words-of-levels-show slow-and-failing (workspace bhyujtmo), exit=0, 236 s. Three rounds: (a) levels address held back 20 s (134 s round); (b) levels address answers an error (55 s round); (c) answers again (22 s round). Output is the same as round 1 in every quoted line.
Quotes (page as printed):
[/levels/3/units/987654] (a, b): "This page is unavailable or you no longer have access. Contact a System Admin if you need access restored."; (c): "This Strategy is unavailable or you no longer have access. ..."
[/levels/2/units/987654] "This Portfolio is unavailable or you no longer have access. ..."; [/levels/1/units/987654] "This Team is unavailable or you no longer have access. ..."
[/] Update all while levels unread: "Update All" (greyed false), content shown after 1.1 s (a), 0.7 s (b)
[/] overview, no access, levels unread: content shown after 3.5 s (a and b). Text: "You currently do not have access to anything here. ... / Portfolios / No Portfolios found. ... / Teams / No Teams found. ..."
[/levels/3/units/5/access] levels unread: "Failed to load members." (a, b); (c) "Failed to load strategy members."
[/levels/2/units/3/access] "Failed to load portfolio members."; [/levels/1/units/1/access] "Failed to load team members."
[/levels/3/units/5/deliveries] Delivery dialog, level 3, levels unread: "... Jira Release / Select items / Select All / ..."; its refused items: "Couldn't load the items. Close this dialog and open it again to retry."
[/levels/2/units/3/deliveries] Delivery dialog, level 2: "... Jira Release / Select Features / ..."; refused: "Couldn't load this Portfolio's Features. Close this dialog and open it again to retry."
[/settings/organization/connection-mapping] levels unread: "Update all? / You changed the Additional Fields. Their values only fill in once everything on this connection has been updated. ..."
[/settings/system/database] levels unread: "This will permanently delete all data including forecasts and configuration. ..."; [/settings/system/demo-data] "Important: Loading demo data will remove all existing data!"
Content shown timings (round a): all unit, access, dialog pages 0.5-0.8 s; overview 3.5 s while levels are held 20 s.
Not shown: Release tab text 'Work is tagged against this Release, ...' (needs tracker offering Releases; demo is CSV). Timeline lane 'A Team from outside this ...' not in the output of this topic.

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
Round 2, probe 5: words-of-levels-show refusals (workspace bhyujtmo), exit=0, 21 s. Backend answers over HTTP (address, status, text).
Quotes (page as printed):
DELETE /api/latest/worktrackingsystemconnections/1886 | 409: "Cannot delete this connection because it is still in use."
POST /api/latest/reports/bulk (51 units) | 400: "detail":"A run is too large: pick at most 50."
PUT /api/latest/teams/1 ('Done') | 400: ["'Done' cannot be a refinement state: only To Do and Doing states can be chosen."]
POST /api/latest/teams/1/refinement/work-items/TZ-001/votes | 409: "title":"That item is not in refinement.", "code":"work-item-not-in-refinement"
POST /api/latest/forecast/manual/1 | 200: excludedSummary ['Excluded 93 items via the forecast filter']
POST /api/latest/worktrackingsystemconnections/validate | 400: "message":"Could not reach Jira with the provided URL.", "technicalDetails":"Connection refused (127.0.0.1:1)", "fieldName":"Jira Url"
POST /api/latest/teams/validate (level 1, query finds nothing) | 400: "code":"no_work_items_found", "message":"No items were found for this configuration.", "technicalDetails":"Check your JQL query, selected issue types, and mapped states."
POST /api/latest/teams/validate (level 1, Estimation Field not on connection) | 400: "title":"These settings name a field the connection does not have.", "detail":"The Estimation Field is not an Additional Field of the chosen connection. Nothing was saved."
POST /api/latest/portfolios/validate (level 2, query finds nothing) | 400: "message":"No items were found for this configuration."
POST /api/latest/portfolios/validate (level 2, Estimation Field not on connection) | 400: "detail":"The Estimation Field is not an Additional Field of the chosen connection. Nothing was saved."
POST /api/latest/levels/3/units/validate (level 3, query finds nothing) | 400: "title":"Item type not on the level", "detail":"Initiative is not on the Strategy level of Examined connection. Pick item types from the ones that connection lists for the Strategy level, and save again; nothing was saved.", "code":"portfolio-item-type-not-on-level"
POST /api/latest/levels/3/units/validate (level 3, Estimation Field not on connection) | 400: "detail":"The Estimation Field is not an Additional Field of the chosen connection. Nothing was saved."
POST /api/latest/teams/validate (level 1, tracker does not answer) | 400: "code":"validation_failed", "message":"Validation failed due to an unexpected error.", "technicalDetails":"Connection refused (127.0.0.1:39753)"
POST /api/latest/portfolios/validate (level 2, tracker does not answer) | 400: "message":"Validation failed due to an unexpected error."
POST /api/latest/levels/3/units/validate (level 3, tracker does not answer) | 400: "title":"Item type not on the level", "detail":"Initiative is not on the Strategy level of Examined connection. ..." (the unexpected-error path was NOT reached at level 3; the level-3 item-type refusal answered instead)
POST /api/latest/teams (second unit, CSV, no licence) | 403: "Without a license the CSV provider allows only 1. Use the licensed version for more."
Judgement on the level-naming refusal (host asked): the text "Initiative is not on the Strategy level of Examined connection" names a LEVEL, taking "Strategy" from the organisation's structure. It came from the level-3 endpoint, where Strategy is the correct level word; "Initiative" is a tracker item-type value, which the owner decided stays. Judged: acceptable, no wrong word for its level.
Not shown: ServiceNow verdicts (named in the S4 stimulus; no output line). Not shown: an unexpected-error message at level 3 (the level-3 probe returned the item-type refusal instead).

```

observation_gap

#### Waiver

None.
