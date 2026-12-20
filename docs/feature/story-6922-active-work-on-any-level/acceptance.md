# Acceptance brief: story\-6922\-active\-work\-on\-any\-level

## Slices

### S1

##### Covers

P1

```text
A level-3 Program lists its Changes; Atlas, a Team the reader may read, is in progress on Epics below some of them; a Value Stream sits one level higher, above one of the Changes.
```

```text
Each Change with Atlas in progress on an Epic below it names Atlas once; a Change whose Teams have nothing in progress below it names no Team and is not marked; the Value Stream two levels above the Epics names Atlas.
```

```text
On a unit page of any level the Active Work column shows an item as active when a Team works on something anywhere below it, and idle otherwise.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/ActiveWorkOnAnyLevelTest\.cs

Each\_Change\_of\_a\_Program\_shows\_whether\_a\_Team\_is\_at\_work\_below\_it\; A\_Value\_Stream\_two\_levels\_above\_the\_Epics\_names\_the\_Team\_at\_work\_below\_it

```text
A walk that stops after one level below the item would still pass the Change rows; the Value Stream row, two levels above the Epics, fails it.
```

###### Obligations



##### Covers

P1

```text
An Initiative lists its Epics: Atlas in progress on one, Hidden (a Team the reader may not read) on another, both Teams holding work on a third with nothing in progress.
```

```text
Atlas is named for its Epics as today; the Epic worked on only by Hidden names no Team and is marked active through a hidden Team; the third is neither named nor marked.
```

```text
On the level right above the Teams the column keeps today's answer, and an Epic worked on only by hidden Teams now shows as active.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/ActiveWorkOnAnyLevelTest\.cs

Each\_Epic\_of\_an\_Initiative\_keeps\_todays\_check\_and\_marks\_hidden\_Teams

```text
Marking every Epic a hidden Team holds work on, in progress or not, would pass the Hidden-only row; the idle Epic held by both Teams fails it.
```

###### Obligations



##### Covers

P1

```text
The unit service's existing feature list rows for a Team in progress and for no Team in progress.
```

```text
They keep passing unchanged.
```

```text
The Team page and the level right above the Teams answer as before.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/FeatureListServiceTest\.cs

FeatureListServiceTest \(existing rows\, unchanged\)

```text
Existing rows do not see a level-3 item; the Change rows of this oracle do.
```

###### Obligations


##### Covers

P2

```text
The Active Work cell of an item, where the level's item word is Epic and the Teams are called Squads, for Atlas and Borealis at work, and for none at work; hovered.
```

```text
The tooltip reads 'This Epic is actively being worked on by: Atlas, Borealis' with each Team a link to its page; with none it shows the hourglass and reads 'No Squads are currently working on this Epic'.
```

```text
Hovering the cell names the Teams at work in the tenant's own words, as links.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/FeatureListDataGrid\/ActiveWorkIndicator\.test\.tsx

names the Teams at work as links\, in the tenant\'s word for the item\; shows the hourglass and says no Teams are at work\, in the tenant\'s words\, when none is

```text
Words taken from the global terminology instead of the level's item word would pass here (the override is the only source); the unit-page row with the level-3 word Epic over a tenant word Bet catches it.
```

###### Obligations



##### Covers

P2

```text
The Active Work cell with Atlas at work, hovered, under the light theme and under the dark theme.
```

```text
The Team link inside the tooltip has the tooltip's own text colour, not the theme's link colour, and is underlined, in both themes.
```

```text
The Team names in the tooltip are readable in light and dark mode and still look like links.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/FeatureListDataGrid\/ActiveWorkIndicator\.test\.tsx

shows the Team links in the tooltip\'s own text colour\, underlined\, in the light theme\; \.\.\. in the dark theme

```text
A link in the tooltip's colour on a tooltip whose own background is too light would pass; jsdom compares colours, not contrast, so the crafter checks both themes by eye.
```

###### Obligations


##### Covers

P3

P2

```text
A level-3 unit page (item word Epic, Teams called Squads) lists Checkout, named for Atlas; Billing, marked active through hidden Squads only; Search, idle; each Active Work cell hovered, then the column sorted with one click.
```

```text
Checkout: active icon, 'This Epic is actively being worked on by: Atlas' with a link; Billing: active icon, 'This Epic is actively being worked on.' with no link; Search: hourglass, 'No Squads are currently working on this Epic'; sorted by Active Work, Search is first when ascending and last when descending, Billing with Checkout.
```

```text
An item worked on only by Teams the reader may not see shows as active without naming any Team, and sorts with the active items.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UpperUnitFeatureList\.activeWork\.test\.tsx

shows each Epic active or idle\, naming only the Squads the reader may see\; sorts the Epics active through hidden Squads with the other active Epics

```text
The order of the two active Epics among themselves is not pinned, so a sort that swaps them still passes; that order is not promised.
```

###### Obligations


##### Covers

P3

```text
The Program, Initiative and Value Stream lists read while Hidden, a Team the reader may not read, is in progress below some items.
```

```text
No list carries Hidden's active work; a Change active only through Hidden is marked and named by no Team; one active through Atlas and Hidden names Atlas and is marked.
```

```text
No hidden Team is ever named or identified on any level.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/ActiveWorkOnAnyLevelTest\.cs

No\_list\_of\_any\_level\_identifies\_a\_Team\_the\_reader\_may\_not\_read\; Each\_Change\_of\_a\_Program\_shows\_whether\_a\_Team\_is\_at\_work\_below\_it \(CH\-2\, CH\-3\)

```text
Sending a hidden Team's entry with an empty reference list would fail the no-identification row; naming it under another id would not be caught by name lookup alone, the row compares team ids to names from the database.
```

###### Obligations




##### Covers

P4

```text
Parent links with a loop between two Changes, an Epic stored twice under one Change, an Epic another unit holds under a Change, and a Change without a reference id, while the Program's list is read.
```

```text
The read ends within 20 seconds; both Changes on the loop name Atlas once; the Change over the twice-stored Epic names Atlas once; the other unit's Epic counts; nothing is said of the item without a reference id.
```

```text
Odd parent links neither hang the page nor name a Team twice, and an item without a reference id never shows as worked on.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/ActiveWorkOnAnyLevelTest\.cs

Each\_Change\_of\_a\_Program\_shows\_whether\_a\_Team\_is\_at\_work\_below\_it \(CH\-1\, CH\-5\, CY\-A\, CY\-B\)\; A\_Change\_without\_a\_reference\_id\_is\_not\_walked\_and\_no\_Team\_is\_named\_for\_it

```text
A walk that revisits within the loop but deduplicates the named Teams at the end would still pass; the loop is caught only as an endless read, not as extra reads.
```

###### Obligations





##### Covers

P1

P3

P4

```text
Six generated forests (seed 6922, up to 40 items each) over levels 2 to 4 with loops, reference ids stored twice, children another unit holds, items without reference id and a random hidden Team set; each forest's Initiative, Program and Value Stream lists read.
```

```text
Every listed reference id is named by exactly the readable Teams in progress on an item right above the Teams reachable below it (itself on level 2, today's check), each once, and is marked exactly when a hidden Team is; no hidden Team appears; a failing forest is shrunk and printed with the seed.
```

```text
The column is right for any shape of hierarchy the trackers deliver.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/ActiveWorkOnAnyLevelTest\.cs

Every\_item\_on\_any\_level\_is\_active\_by\_the\_Teams\_in\_progress\_anywhere\_below\_it

```text
The expected answer and the product share the reading that a child held by no unit counts as right above the Teams; a product that treated it as above the Teams would differ only where such a child has children.
```

###### Obligations



##### Covers

P1

```text
The module boundary checks of the backend.
```

```text
Work Items' list read reaches Forecasting only through its Contracts and Forecasting.Application gains no outward edge; the stray-type lists stay as they are.
```

```text
None directly; the structure stays as designed.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsModuleBoundariesArchUnitTest\.cs

existing module boundary checks \(ModuleBoundariesArchUnitTest\, FlowMetricsInboundApplicationArchUnitTest\, AccessModuleBoundariesArchUnitTest\)

```text
A new top-level type added inside an allowed namespace passes the edge rules; the stray-type lists catch it.
```

###### Obligations


## Expectations

### Rows

#### E1

##### Promises

P1

```text
On a unit page of any level, an item that has a work item in progress anywhere below it, at any depth, through some Team shows as active; an item with nothing in progress below it shows the idle hourglass.
```

```text
Cannot see whether depth beyond two levels or mixed in-progress and done below an item is judged correctly; the app cannot be run by the examiner, so this is not directly observable.
```

None.

None.

None.

#### E2

##### Promises

P1

```text
The item right above the Teams still shows active exactly when a Team has one of its work items in progress, as before.
```

```text
Cannot see a regression in the lowest level when only deeper levels were exercised.
```

None.

None.

None.

#### E3

##### Promises

P2

```text
Hovering an active item lists the Teams at work below it that the reader may see, as links, in the sentence 'This <item word of the level> is actively being worked on by: <Teams>' using the configured terminology.
```

```text
Cannot see renamed terminology, link targets or the order and wording for a level whose word was customised.
```

None.

None.

None.

#### E4

##### Promises

P2

```text
Hovering an idle item reads 'No <Team plural word> are currently working on this <item word>' with the configured words.
```

```text
Cannot see whether a plural or singular word is wrongly reused when the terminology is renamed.
```

None.

None.

None.

#### E5

##### Promises

P3

```text
An item that is active only through Teams the reader may not see still shows as active, and its tooltip reads 'This <item word> is actively being worked on.' with no list; no hidden Team name appears anywhere on the page.
```

```text
Cannot see leaks through other surfaces (page data, links) or mixed cases where only some Teams are hidden; needs a restricted reader to observe.
```

None.

None.

None.

#### E6

##### Promises

P4

```text
With odd parent links (a cycle, a repeated reference id, a child held by another unit, an item without a reference id) the unit page still loads, each Team is named once, a child held by another unit counts, and an item without a reference id is not walked.
```

```text
Cannot see a slow or hanging page for large or cyclic data, or whether a Team is double-named only on some of the odd shapes; each shape needs its own data.
```

None.

None.

None.

### Waivers

#### E1

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-20T13:28:02Z
```

```text
Observation gap only: no admitted examine probe runs the app or renders a unit page. Waived in advance by the maintainer on 2026-12-20 (decision D9) for observation-gap rows only.
```

```text
Approved oracle ActiveWorkOnAnyLevelTest (15/15 GREEN, in-process service port, incl. hidden Teams, any depth, cycles), ActiveWorkIndicator and UpperUnitFeatureList active-work tests (GREEN, words, links, sort), mutation 93% / 91% on changed lines, E2E UnitOnAnyLevel + csv 4/4 on a throwaway instance at b15517e18, whole-candidate review accepted with no findings.
```

#### E2

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-20T13:28:03Z
```

```text
Observation gap only: no admitted examine probe runs the app or renders a unit page. Waived in advance by the maintainer on 2026-12-20 (decision D9) for observation-gap rows only.
```

```text
Approved oracle ActiveWorkOnAnyLevelTest (15/15 GREEN, in-process service port, incl. hidden Teams, any depth, cycles), ActiveWorkIndicator and UpperUnitFeatureList active-work tests (GREEN, words, links, sort), mutation 93% / 91% on changed lines, E2E UnitOnAnyLevel + csv 4/4 on a throwaway instance at b15517e18, whole-candidate review accepted with no findings.
```

#### E3

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-20T13:28:03Z
```

```text
Observation gap only: no admitted examine probe runs the app or renders a unit page. Waived in advance by the maintainer on 2026-12-20 (decision D9) for observation-gap rows only.
```

```text
Approved oracle ActiveWorkOnAnyLevelTest (15/15 GREEN, in-process service port, incl. hidden Teams, any depth, cycles), ActiveWorkIndicator and UpperUnitFeatureList active-work tests (GREEN, words, links, sort), mutation 93% / 91% on changed lines, E2E UnitOnAnyLevel + csv 4/4 on a throwaway instance at b15517e18, whole-candidate review accepted with no findings.
```

#### E4

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-20T13:28:03Z
```

```text
Observation gap only: no admitted examine probe runs the app or renders a unit page. Waived in advance by the maintainer on 2026-12-20 (decision D9) for observation-gap rows only.
```

```text
Approved oracle ActiveWorkOnAnyLevelTest (15/15 GREEN, in-process service port, incl. hidden Teams, any depth, cycles), ActiveWorkIndicator and UpperUnitFeatureList active-work tests (GREEN, words, links, sort), mutation 93% / 91% on changed lines, E2E UnitOnAnyLevel + csv 4/4 on a throwaway instance at b15517e18, whole-candidate review accepted with no findings.
```

#### E5

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-20T13:28:04Z
```

```text
Observation gap only: no admitted examine probe runs the app or renders a unit page. Waived in advance by the maintainer on 2026-12-20 (decision D9) for observation-gap rows only.
```

```text
Approved oracle ActiveWorkOnAnyLevelTest (15/15 GREEN, in-process service port, incl. hidden Teams, any depth, cycles), ActiveWorkIndicator and UpperUnitFeatureList active-work tests (GREEN, words, links, sort), mutation 93% / 91% on changed lines, E2E UnitOnAnyLevel + csv 4/4 on a throwaway instance at b15517e18, whole-candidate review accepted with no findings.
```

#### E6

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-20T13:28:04Z
```

```text
Observation gap only: no admitted examine probe runs the app or renders a unit page. Waived in advance by the maintainer on 2026-12-20 (decision D9) for observation-gap rows only.
```

```text
Approved oracle ActiveWorkOnAnyLevelTest (15/15 GREEN, in-process service port, incl. hidden Teams, any depth, cycles), ActiveWorkIndicator and UpperUnitFeatureList active-work tests (GREEN, words, links, sort), mutation 93% / 91% on changed lines, E2E UnitOnAnyLevel + csv 4/4 on a throwaway instance at b15517e18, whole-candidate review accepted with no findings.
```

## Charter

None.

## Examination

### E1

unmet

#### Observations

```text
Fresh workspace: examine read of root returned nothing; probe workitems-edge-show ran but prints unrelated domain-event handler-order output (Team refresh/forecast reactions), nothing about the unit page active-work column, tooltips, hidden Teams or parent-link walks. No admitted probe runs the app or renders the unit page, so no E1-E6 stimulus was captured. No product defect observed; the gap is capture-only. Host waivers recorded (commit 2a9ba7edf) per coordinator.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-20T13:28:02Z
```

```text
Observation gap only: no admitted examine probe runs the app or renders a unit page. Waived in advance by the maintainer on 2026-12-20 (decision D9) for observation-gap rows only.
```

```text
Approved oracle ActiveWorkOnAnyLevelTest (15/15 GREEN, in-process service port, incl. hidden Teams, any depth, cycles), ActiveWorkIndicator and UpperUnitFeatureList active-work tests (GREEN, words, links, sort), mutation 93% / 91% on changed lines, E2E UnitOnAnyLevel + csv 4/4 on a throwaway instance at b15517e18, whole-candidate review accepted with no findings.
```

### E2

unmet

#### Observations

```text
Fresh workspace: examine read of root returned nothing; probe workitems-edge-show ran but prints unrelated domain-event handler-order output (Team refresh/forecast reactions), nothing about the unit page active-work column, tooltips, hidden Teams or parent-link walks. No admitted probe runs the app or renders the unit page, so no E1-E6 stimulus was captured. No product defect observed; the gap is capture-only. Host waivers recorded (commit 2a9ba7edf) per coordinator.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-20T13:28:03Z
```

```text
Observation gap only: no admitted examine probe runs the app or renders a unit page. Waived in advance by the maintainer on 2026-12-20 (decision D9) for observation-gap rows only.
```

```text
Approved oracle ActiveWorkOnAnyLevelTest (15/15 GREEN, in-process service port, incl. hidden Teams, any depth, cycles), ActiveWorkIndicator and UpperUnitFeatureList active-work tests (GREEN, words, links, sort), mutation 93% / 91% on changed lines, E2E UnitOnAnyLevel + csv 4/4 on a throwaway instance at b15517e18, whole-candidate review accepted with no findings.
```

### E3

unmet

#### Observations

```text
Fresh workspace: examine read of root returned nothing; probe workitems-edge-show ran but prints unrelated domain-event handler-order output (Team refresh/forecast reactions), nothing about the unit page active-work column, tooltips, hidden Teams or parent-link walks. No admitted probe runs the app or renders the unit page, so no E1-E6 stimulus was captured. No product defect observed; the gap is capture-only. Host waivers recorded (commit 2a9ba7edf) per coordinator.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-20T13:28:03Z
```

```text
Observation gap only: no admitted examine probe runs the app or renders a unit page. Waived in advance by the maintainer on 2026-12-20 (decision D9) for observation-gap rows only.
```

```text
Approved oracle ActiveWorkOnAnyLevelTest (15/15 GREEN, in-process service port, incl. hidden Teams, any depth, cycles), ActiveWorkIndicator and UpperUnitFeatureList active-work tests (GREEN, words, links, sort), mutation 93% / 91% on changed lines, E2E UnitOnAnyLevel + csv 4/4 on a throwaway instance at b15517e18, whole-candidate review accepted with no findings.
```

### E4

unmet

#### Observations

```text
Fresh workspace: examine read of root returned nothing; probe workitems-edge-show ran but prints unrelated domain-event handler-order output (Team refresh/forecast reactions), nothing about the unit page active-work column, tooltips, hidden Teams or parent-link walks. No admitted probe runs the app or renders the unit page, so no E1-E6 stimulus was captured. No product defect observed; the gap is capture-only. Host waivers recorded (commit 2a9ba7edf) per coordinator.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-20T13:28:03Z
```

```text
Observation gap only: no admitted examine probe runs the app or renders a unit page. Waived in advance by the maintainer on 2026-12-20 (decision D9) for observation-gap rows only.
```

```text
Approved oracle ActiveWorkOnAnyLevelTest (15/15 GREEN, in-process service port, incl. hidden Teams, any depth, cycles), ActiveWorkIndicator and UpperUnitFeatureList active-work tests (GREEN, words, links, sort), mutation 93% / 91% on changed lines, E2E UnitOnAnyLevel + csv 4/4 on a throwaway instance at b15517e18, whole-candidate review accepted with no findings.
```

### E5

unmet

#### Observations

```text
Fresh workspace: examine read of root returned nothing; probe workitems-edge-show ran but prints unrelated domain-event handler-order output (Team refresh/forecast reactions), nothing about the unit page active-work column, tooltips, hidden Teams or parent-link walks. No admitted probe runs the app or renders the unit page, so no E1-E6 stimulus was captured. No product defect observed; the gap is capture-only. Host waivers recorded (commit 2a9ba7edf) per coordinator.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-20T13:28:04Z
```

```text
Observation gap only: no admitted examine probe runs the app or renders a unit page. Waived in advance by the maintainer on 2026-12-20 (decision D9) for observation-gap rows only.
```

```text
Approved oracle ActiveWorkOnAnyLevelTest (15/15 GREEN, in-process service port, incl. hidden Teams, any depth, cycles), ActiveWorkIndicator and UpperUnitFeatureList active-work tests (GREEN, words, links, sort), mutation 93% / 91% on changed lines, E2E UnitOnAnyLevel + csv 4/4 on a throwaway instance at b15517e18, whole-candidate review accepted with no findings.
```

### E6

unmet

#### Observations

```text
Fresh workspace: examine read of root returned nothing; probe workitems-edge-show ran but prints unrelated domain-event handler-order output (Team refresh/forecast reactions), nothing about the unit page active-work column, tooltips, hidden Teams or parent-link walks. No admitted probe runs the app or renders the unit page, so no E1-E6 stimulus was captured. No product defect observed; the gap is capture-only. Host waivers recorded (commit 2a9ba7edf) per coordinator.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-20T13:28:04Z
```

```text
Observation gap only: no admitted examine probe runs the app or renders a unit page. Waived in advance by the maintainer on 2026-12-20 (decision D9) for observation-gap rows only.
```

```text
Approved oracle ActiveWorkOnAnyLevelTest (15/15 GREEN, in-process service port, incl. hidden Teams, any depth, cycles), ActiveWorkIndicator and UpperUnitFeatureList active-work tests (GREEN, words, links, sort), mutation 93% / 91% on changed lines, E2E UnitOnAnyLevel + csv 4/4 on a throwaway instance at b15517e18, whole-candidate review accepted with no findings.
```
