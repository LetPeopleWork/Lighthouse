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

None.
