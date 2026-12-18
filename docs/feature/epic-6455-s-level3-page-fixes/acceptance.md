# Acceptance brief: epic\-6455\-s\-level3\-page\-fixes

## Slices

### S1

##### Covers

P1

```text
Open the items tab of a unit on level 3 whose list can be read only for that level and number
```

```text
The grid lists the unit's items, the held-elsewhere note names the items another unit holds, the without-parent note shows its count, and no failure look appears
```

```text
A level-3 unit's items tab lists its items and shows both notes instead of failing to load
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UpperUnitFeatureList\.anyLevel\.test\.tsx

lists the unit\'s items and shows both notes on level 3

```text
The tab asks for the unit with no level, or the level 2 route, and still draws rows from a lenient fake
```

###### Obligations


##### Covers

P1

```text
Open a level-2 unit with items and both notes, then move the tab to a level-3 unit with the same number
```

```text
The level-2 unit shows its items and both notes; right after the move none of its items stay shown, and the level-3 unit then shows its own items
```

```text
A unit on another level with the same number never shows another unit's items, and a level-2 unit keeps its notes
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UpperUnitFeatureList\.anyLevel\.test\.tsx

never shows the list of a level\-2 unit for a level\-3 unit with the same number

```text
The list is kept under the unit number alone, so the first answer stays shown as the second's, or the level-2 notes are dropped
```

###### Obligations


##### Covers

P1

```text
Ask the feature service for the list of a level-3 unit
```

```text
The request goes to the level-3 unit items route and rows, parents and active work are read
```

```text
A unit's items come from the route of its own level and number
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/services\/Api\/FeatureService\.test\.ts

should ask for a unit on level 3\'s list at its own address and read rows\, parents and active work from the answer

```text
Every unit goes to the legacy portfolio route or the level segment is fixed to 2
```

###### Obligations


##### Covers

P1

```text
Ask the feature service for the list of a level-2 unit
```

```text
The request goes to the level-2 unit items route
```

```text
A level-2 unit keeps listing its items
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/services\/Api\/FeatureService\.test\.ts

should ask for a unit on level 2\'s list at its own address and read rows\, parents and active work from the answer

```text
The level segment is fixed to 3
```

###### Obligations


##### Covers

P1

```text
Ask the feature service for the list of a team
```

```text
The request goes to the team feature-list route
```

```text
A team's list is unchanged
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/services\/Api\/FeatureService\.test\.ts

should ask for a team\'s list at its own address and read rows\, parents and active work from the answer

```text
Teams are sent to a levels route
```

###### Obligations


### S2

##### Covers

P2

```text
Ask the size of a Program that exists and holds three items, of one holding 101 items, of an Initiative, of an Initiative number on the Programs level, of a number no unit has, and of the Squads level
```

```text
Programs and Initiatives that exist answer with their item count and a threshold of 100, with over-threshold true only above 100; a number held on another level, a missing number and the Squads level are not found
```

```text
A unit on any level above the Squads can be size-checked, so its settings show no failed check
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UnitSizeOnAnyLevelTest\.cs

UnitSizeOnAnyLevelTest

```text
the size is still checked only as an Initiative, so a Program answers not found, or the level is ignored so an Initiative number answers on the Programs level
```

###### Obligations





##### Covers

P2

```text
Open the settings of a unit on the third level whose unit service answers the size only for that level and number, with 101 items, 100 items, a pending answer, and a failed answer
```

```text
The size is asked on the unit's own level and number; 101 items show the note and no could-not-check line; 100 items and a pending answer show neither; a failed answer still shows the could-not-check line; a unit being created asks nothing
```

```text
A unit that exists never shows Couldn't check this size, and the warning still appears above the threshold
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/ModifyUpperUnitSettings\.sizeNote\.test\.tsx

A unit\'s settings say when it holds more than 100 Features

```text
the note asks the old Portfolio size route or the wrong level, so the third-level unit shows the failure line
```

###### Obligations


##### Covers

P2

```text
Read the size of unit 7 on level 3 through the unit service
```

```text
The service asks the size on the level address of the unit and returns the answer as given
```

```text
The settings page reaches the level-aware size answer
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/services\/Api\/UnitService\.test\.ts

reads the size of a unit from its level and number

```text
the service asks the legacy portfolio size address
```

###### Obligations


### S3

##### Covers

P3

```text
A Program holds a Change whose two Epics are held by an Initiative and worked on by Atlas with 3 Work Items and Borealis with 2; the Program is opened
```

```text
The Program names Atlas and Borealis as its Teams
```

```text
The Program page names the Teams working beneath it instead of 0 Teams
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UpperItemTeamsAndSizeTest\.cs

A\_Program\_names\_the\_Teams\_working\_on\_the\_Epics\_below\_its\_Changes

```text
Teams taken only from the Epics directly below, so a unit two levels above them still finds none; the Value Stream and generated-tree tests catch that
```

###### Obligations


##### Covers

P3

```text
The settings of the same Program are opened
```

```text
The settings name Atlas and Borealis as the Program's Teams
```

```text
The Program's settings show the Teams working beneath it
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UpperItemTeamsAndSizeTest\.cs

The\_settings\_of\_a\_Program\_name\_the\_Teams\_working\_on\_the\_Epics\_below\_its\_Changes

```text
Settings answering the Teams from a second walk that disagrees with the page only on deeper trees; only the page side is checked by the generated trees
```

###### Obligations


##### Covers

P3

```text
The items of the same Program are listed
```

```text
The Change Portal shows size 5 and that it has children
```

```text
The Change shows the size of the Epics below it instead of size 0 and no children
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UpperItemTeamsAndSizeTest\.cs

A\_Change\_shows\_the\_size\_of\_the\_Epics\_below\_it\_and\_that\_it\_has\_children

```text
Size counted from Work Items of every Team under the Epics, including default-sized Epics counted by their default; the generated trees include default-sized Epics counting 0
```

###### Obligations


##### Covers

P3

```text
The items of the same Program are listed; the Change Archive has nothing below it
```

```text
Archive shows size 0 and that it has no children yet
```

```text
A Change with nothing below it still says it has no children yet
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UpperItemTeamsAndSizeTest\.cs

A\_Change\_with\_nothing\_below\_it\_shows\_size\_0\_and\_that\_it\_has\_no\_children\_yet

```text
No-children decided by size 0 instead of no item below, which this example cannot tell apart; the generated trees hold items below with no Work Items
```

###### Obligations


##### Covers

P3

```text
A Value Stream holds the Capability Customer, the parent of Portal; the Value Stream is opened and its items listed
```

```text
The Value Stream names Atlas and Borealis, and Customer shows size 5 and that it has children
```

```text
A unit two levels above the Epics finds the same Teams and size
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UpperItemTeamsAndSizeTest\.cs

A\_Value\_Stream\_two\_levels\_above\_the\_Epics\_finds\_the\_same\_Teams\_and\_size

```text
A walk that counts an Epic twice when it is reached by two paths; parents are one level up only, so no such path is built here
```

###### Obligations


##### Covers

P3

```text
The Initiative holding the two Epics is opened and its items listed
```

```text
The Initiative names Atlas and Borealis; Login shows size 3 and Search size 2, both with children
```

```text
The level right above the Teams shows its Teams and Epic sizes as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UpperItemTeamsAndSizeTest\.cs

The\_Initiative\_keeps\_its\_Teams\_and\_the\_size\_and\_children\_of\_its\_Epics

```text
A default-sized Epic shown with its default instead of 0; none is in this example, the generated trees hold some
```

###### Obligations


##### Covers

P3

```text
The same Program is opened by a reader who may not read Borealis
```

```text
The Program names Atlas only
```

```text
A Team the reader may not read stays hidden on an upper unit, as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UpperItemTeamsAndSizeTest\.cs

A\_Team\_the\_reader\_may\_not\_read\_is\_not\_named\_on\_the\_Program

```text
A hidden Team still counted elsewhere on the page, which this test does not look at
```

###### Obligations


##### Covers

P3

```text
Twelve seeded generated trees of up to 12 items on levels 2 to 4, each with an Initiative, a Program and a Value Stream, including a Program item with nothing below, a Value Stream item two levels above the Epics and an Epic held by no unit; every unit is opened and its items listed
```

```text
Each unit names the union of the Teams of the Epics below its items; each upper item shows the summed size of the distinct Epics below it and has no children only when nothing is below; Epics keep their own size and children
```

```text
Teams, sizes and children are right on every level, whatever the shape of the tree
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UpperItemTeamsAndSizeTest\.cs

Every\_unit\_and\_item\_on\_any\_level\_finds\_its\_Teams\_size\_and\_children\_through\_the\_items\_below

```text
A walk that follows a parent two levels up; the generator keeps parents exactly one level up, as the tracker query admits
```

###### Obligations







##### Covers

P3

```text
The units of the Programs level are listed, with the Program holding the Change whose Epics are worked on by Atlas and Borealis
```

```text
The listed Program names Atlas and Borealis as its Teams
```

```text
The list of Programs shows each Program's Teams instead of 0 Teams
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UpperItemTeamsAndSizeTest\.cs

The\_list\_of\_Programs\_names\_the\_Teams\_working\_on\_the\_Epics\_below\_each\_Program

```text
The list naming Teams through the items directly below only, so a Value Stream in its own list would still show none; only the Programs list is checked here
```

###### Obligations


##### Covers

P3

```text
The details of the Change Portal are read, whose Epics below hold 3 and 2 Work Items
```

```text
The details show size 5 and that it has children
```

```text
The item details agree with the item's row on size and children
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UpperItemTeamsAndSizeTest\.cs

The\_details\_of\_a\_Change\_show\_the\_size\_of\_the\_Epics\_below\_it\_and\_that\_it\_has\_children

```text
Details taking size from a second walk that counts an Epic reached twice; no such tree is built here
```

###### Obligations


##### Covers

P3

```text
The compiled product is read for every type outside Forecasting that reaches a Forecasting adapter, including the upper-unit endpoints and their new reader wiring
```

```text
Only the composition root reaches the Forecasting adapters; the endpoints use no Forecasting adapter type
```

```text
None directly; the walk that finds Teams and size stays behind Forecasting's boundary
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastingModuleBoundariesArchUnitTest\.cs

TheForecastingAdapters\_AreReachedFromOutsideOnlyByTheCompositionRoot

```text
An endpoint using a Forecasting application type instead of the Contracts reader, which the API may legally do; the behavioural rows carry the outcome
```

###### Obligations


### S4

##### Covers

P4

```text
Open the settings of a unit on the level right above the Teams
```

```text
Default size, Ownership, Estimation and Dependencies sections are all shown
```

```text
The person sees all four sections on a level-2 unit
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/ModifyUpperUnitSettings\.levelSections\.test\.tsx

shows Default size\, Ownership\, Estimation and Dependencies on the level right above the Teams

```text
The four sections are hidden on level 2 as well, or only some of them show
```

###### Obligations


##### Covers

P4

```text
Open the settings of a unit on level 3 and on level 4
```

```text
None of the four sections shows; name field, cycle times and flow metrics stay
```

```text
The person sees today page without those four sections
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/ModifyUpperUnitSettings\.levelSections\.test\.tsx

shows none of those four sections on \%s and keeps the rest of the page

```text
Only some of the four are hidden, or other sections are hidden with them
```

###### Obligations



##### Covers

P4

```text
Change a level 3 unit whose stored default size values would fail the checks
```

```text
The change is saved and no blocking warning appears
```

```text
The person edits on a level-3 unit are not held back by a hidden section
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/ModifyUpperUnitSettings\.levelSections\.test\.tsx

saves a level 3 unit whose stored size values would fail the Default size checks

```text
Sections are hidden but their checks still block the save, or the checks are dropped on every level
```

###### Obligations

None.

##### Covers

P4

```text
Change a level 2 unit whose default size value is missing
```

```text
The save is held back and a blocking warning shows
```

```text
The person is told what blocks the save on level 2
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/ModifyUpperUnitSettings\.levelSections\.test\.tsx

still holds back the save of a level\-2 unit whose size values fail the checks

```text
The size checks are removed on every level
```

###### Obligations

None.

### S5

##### Covers

P5

```text
A person opens the create wizard of a level-3 unit whose level is named Strategy, picks the connection, loads the board and reaches the name step, with the free limit reached
```

```text
The connection step and data step speak of a strategy, the field is Strategy Name with New Strategy, and the free-limit reason says up to 1 strategy
```

```text
Creating a strategy never tells the person to name a Portfolio
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateWizard\.levelWords\.test\.tsx

The create wizard names a unit with the word of its level shows a level named Strategy as a strategy in every sentence and field

```text
Only the name field is renamed while the two sentences or the free-limit reason still say portfolio
```

###### Obligations


##### Covers

P5

```text
A person opens the create wizard of the Teams level renamed Squad and walks it to the name step, with the free limit reached
```

```text
Sentences speak of a squad, the field is Squad Name with New Squad, and the free-limit reason says up to 3 squads
```

```text
The Teams level shows its own word, not Team
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateWizard\.levelWords\.test\.tsx

The create wizard names a unit with the word of its level shows the Teams level renamed Squad as a squad in every sentence and field

```text
Only upper units follow their level while the Teams wizard keeps the word Team, or the plural is not used above 1
```

###### Obligations


##### Covers

P5

```text
The level names arrive after the wizard is already on its name step with the untouched default
```

```text
The Team words show first, then the untouched name and its label change to the level's word
```

```text
A slow level read still ends with the right word
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateWizard\.levelWords\.test\.tsx

The create wizard names a unit with the word of its level keeps the Team words until the levels arrive and then renames an untouched name

```text
The default is stored as a literal on first render and never follows the late words
```

###### Obligations



##### Covers

P5

```text
A person types their own name and then the level names arrive
```

```text
The typed name stays while the label takes the level's word
```

```text
Typing is never overwritten by a late load
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateWizard\.levelWords\.test\.tsx

The create wizard names a unit with the word of its level keeps the name the person typed when the levels arrive afterwards

```text
The name is reset to the new default whenever words load
```

###### Obligations


##### Covers

P5

```text
A person opens the create wizard of a level-3 unit whose level is named Strategy, walks it to the name step, with the free limit set to 3 and reached
```

```text
The free-limit reason says up to 3 strategies, the plural word of the level
```

```text
A person creating a strategy is told the free limit in the plural word of their level, not in portfolios
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateWizard\.levelWords\.test\.tsx

The create wizard names a unit with the word of its level words the free limit of level three in the plural when it allows several

```text
The plural of the free-limit sentence stays a fixed Portfolios, or the singular is used above 1
```

###### Obligations

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
On a unit of any level above the Teams, opening the items tab shows the unit's items instead of a load failure, together with both notes: the note for items another unit holds and the note for items without a parent.
```

```text
A passing oracle may check one level or one note only; it does not show every upper level, nor that both notes appear together with real items, nor that no error banner flashes.
```

yes

None.

None.

#### E2

##### Promises

P2

```text
In the settings of a unit on any level above the Teams, running the size check completes and shows its result; it never shows a size-check failure for a unit that exists.
```

```text
An oracle on one level cannot show that every upper level works, nor that a transient failure message is absent from what the user sees.
```

yes

None.

None.

#### E3

##### Promises

P3

```text
For a unit more than one level above the Teams, the Teams it contains are found and listed, and each of its items shows its size and its children, though they are reached through the units in between.
```

```text
Data-level checks do not show the user sees the correct Teams, sizes and children on the page; two-level depth only may hide deeper levels.
```

yes

None.

None.

#### E4

##### Promises

P4

```text
Opening the settings of a unit on the level right above the Teams shows Default size, Ownership, Estimation field and Dependencies; on every other upper level these four sections are absent and all other sections look and work as before.
```

```text
A presence check does not show absence on each other level, nor that the remaining page is unchanged, nor that the level right above the Teams did not lose its sections.
```

yes

None.

None.

#### E5

##### Promises

P5

```text
Creating a unit on a level named Strategy, the wizard says 'Select the connection to use for this strategy', offers the name field 'Strategy Name' with the default 'New Strategy', and the free-tier note speaks of strategies; on the Teams level, renamed (for example Squad) or not, it uses the Teams level's own word in the same places.
```

```text
Any step, field label, default name or sentence of the wizard still says Portfolio or Team (for example 'Portfolio Name' or 'New Portfolio') on a level that has its own word.
```

yes

None.

None.

### Waivers

#### E1

```text
Benjamin Huser-Berta (maintainer, 2026-12-18)
```

```text
2026-12-18T08:00:35Z
```

```text
Observation gap: no admitted examine probe shows this screen or answer; the maintainer waived it in chat.
```

```text
S1 oracles UpperUnitFeatureList.anyLevel.test.tsx and FeatureService.test.ts (approved, GREEN); frontend suite 11047 passed
```

#### E2

```text
Benjamin Huser-Berta (maintainer, 2026-12-18)
```

```text
2026-12-18T08:00:36Z
```

```text
Observation gap: no admitted examine probe shows this screen or answer; the maintainer waived it in chat.
```

```text
S2 oracles UnitSizeOnAnyLevelTest.cs, ModifyUpperUnitSettings.sizeNote.test.tsx, UnitService.test.ts (approved, GREEN)
```

#### E3

```text
Benjamin Huser-Berta (maintainer, 2026-12-18)
```

```text
2026-12-18T08:00:36Z
```

```text
Observation gap: no admitted examine probe shows this screen or answer; the maintainer waived it in chat.
```

```text
S3 oracles UpperItemTeamsAndSizeTest.cs and UpperItemOutlooksTest.cs (re-approved, two added tests each fail on a deliberate break); backend fast suite 15925 passed
```

#### E5

```text
Benjamin Huser-Berta (maintainer, 2026-12-18)
```

```text
2026-12-18T08:00:36Z
```

```text
Observation gap: no admitted examine probe shows this screen or answer; the maintainer waived it in chat.
```

```text
S5 oracle CreateWizard.levelWords.test.tsx, 5 rows (approved, GREEN; plural row fails on a deliberate break)
```

## Charter

None.

## Examination

### E1

unmet

#### Observations

```text
Probes frontend-tests (Wizard, CreateWizards, Units, FeatureList paths): all passed (first run 35 files/667 tests). Output shown to me did not include any row naming Strategy Name, New Strategy, Squad Name, held-elsewhere or without-parent notes, size-check could-not-check line, or Teams listing for level 3. UnitDetail.anyLevel test shows items on every upper unit page but notes not observed. backend-tests --help printed nothing; I made no backend probe; feature-proof is for test-only features. No admitted probe exposes the app UI or API for my own stimuli.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer, 2026-12-18)
```

```text
2026-12-18T08:00:35Z
```

```text
Observation gap: no admitted examine probe shows this screen or answer; the maintainer waived it in chat.
```

```text
S1 oracles UpperUnitFeatureList.anyLevel.test.tsx and FeatureService.test.ts (approved, GREEN); frontend suite 11047 passed
```

### E2

unmet

#### Observations

```text
Probes frontend-tests (Wizard, CreateWizards, Units, FeatureList paths): all passed (first run 35 files/667 tests). Output shown to me did not include any row naming Strategy Name, New Strategy, Squad Name, held-elsewhere or without-parent notes, size-check could-not-check line, or Teams listing for level 3. UnitDetail.anyLevel test shows items on every upper unit page but notes not observed. backend-tests --help printed nothing; I made no backend probe; feature-proof is for test-only features. No admitted probe exposes the app UI or API for my own stimuli.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer, 2026-12-18)
```

```text
2026-12-18T08:00:36Z
```

```text
Observation gap: no admitted examine probe shows this screen or answer; the maintainer waived it in chat.
```

```text
S2 oracles UnitSizeOnAnyLevelTest.cs, ModifyUpperUnitSettings.sizeNote.test.tsx, UnitService.test.ts (approved, GREEN)
```

### E3

unmet

#### Observations

```text
Probes frontend-tests (Wizard, CreateWizards, Units, FeatureList paths): all passed (first run 35 files/667 tests). Output shown to me did not include any row naming Strategy Name, New Strategy, Squad Name, held-elsewhere or without-parent notes, size-check could-not-check line, or Teams listing for level 3. UnitDetail.anyLevel test shows items on every upper unit page but notes not observed. backend-tests --help printed nothing; I made no backend probe; feature-proof is for test-only features. No admitted probe exposes the app UI or API for my own stimuli.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer, 2026-12-18)
```

```text
2026-12-18T08:00:36Z
```

```text
Observation gap: no admitted examine probe shows this screen or answer; the maintainer waived it in chat.
```

```text
S3 oracles UpperItemTeamsAndSizeTest.cs and UpperItemOutlooksTest.cs (re-approved, two added tests each fail on a deliberate break); backend fast suite 15925 passed
```

### E4

met

#### Observations

```text
Probe frontend-tests ProjectSettings: ModifyUpperUnitSettings.levelSections.test.tsx passed: shows Default size, Ownership, Estimation, Dependencies on level right above Teams; none on level 3 and level 4 with rest of page kept; level-3 unit with failing stored size values saves; level-2 still holds back invalid save.
```

### E5

unmet

#### Observations

```text
Probes frontend-tests (Wizard, CreateWizards, Units, FeatureList paths): all passed (first run 35 files/667 tests). Output shown to me did not include any row naming Strategy Name, New Strategy, Squad Name, held-elsewhere or without-parent notes, size-check could-not-check line, or Teams listing for level 3. UnitDetail.anyLevel test shows items on every upper unit page but notes not observed. backend-tests --help printed nothing; I made no backend probe; feature-proof is for test-only features. No admitted probe exposes the app UI or API for my own stimuli.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer, 2026-12-18)
```

```text
2026-12-18T08:00:36Z
```

```text
Observation gap: no admitted examine probe shows this screen or answer; the maintainer waived it in chat.
```

```text
S5 oracle CreateWizard.levelWords.test.tsx, 5 rows (approved, GREEN; plural row fails on a deliberate break)
```
