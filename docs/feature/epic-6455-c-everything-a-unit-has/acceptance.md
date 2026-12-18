# Acceptance brief: epic\-6455\-c\-everything\-a\-unit\-has

## Slices

### S1

##### Covers

P1

```text
A Program on level 3, an Initiative on level 2 and two Value Streams on level 4 are each refreshed on the same day; their history is then read.
```

```text
Every snapshot a refresh stores carries the unit's own level and number, and each unit's history shows a point for that day.
```

```text
A unit on any level above the Teams keeps its own metrics history.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UpperUnitMetricsOnAnyLevelTest\.cs

A\_Programs\_refresh\_keeps\_its\_daily\_history\_under\_the\_Program\_level\; An\_Initiatives\_refresh\_keeps\_its\_daily\_history\_under\_the\_Initiative\_level\; Two\_Value\_Streams\_refreshed\_on\_the\_same\_day\_each\_keep\_their\_own\_history

```text
The history read ignores the stored level, so a wrong level read by owner kind alone still shows a point; the stored-level assertion catches it.
```

###### Obligations





##### Covers

P1

```text
A Program holds three closed Changes: one with three Epics below it (one done), one with two, one with nothing below; the Epics hold 5, 4, 4, 3 and 4 Work Items. The size percentiles and size scatter of the Program and of the Initiative holding the Epics are read.
```

```text
The Program's sizes are 3 and 2 with the empty Change left out, its percentiles all 2; the Initiative keeps the Work Item counts 5, 4, 4, 3, 4 and percentiles 5.
```

```text
On level 3 and up Size counts the items one level below; right above the Teams it still counts Work Items.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UpperUnitMetricsOnAnyLevelTest\.cs

The\_size\_percentiles\_of\_a\_Program\_count\_the\_Epics\_below\_its\_closed\_Changes\; The\_size\_scatter\_of\_a\_Program\_shows\_each\_Change\_with\_the\_number\_of\_Epics\_below\_it\; The\_size\_metrics\_of\_an\_Initiative\_keep\_counting\_the\_Work\_Items\_of\_its\_Epics

```text
Percentiles of 3 and 2 equal those of 2 and 2, so counting only open children passes the percentile row; the scatter row catches it.
```

###### Obligations





##### Covers

P1

```text
The Metrics tab of a level-3 unit opens on its Flow Overview in an organization whose level-2 items are Epics and level-3 items Initiatives.
```

```text
The in-progress title reads 'Initiatives in Progress', a Size title names the Epics as 'Size (Epics)', and no 'Portfolio & Features' chip shows.
```

```text
Every metric title and chip names the unit's own items in the organization's words.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioMetricsView\.levelWords\.test\.tsx

names the unit\'s own items in its titles and chips\, and sizes them by the items one level below

```text
Only the Flow Overview category is rendered, so a wrong word on a widget of another category passes.
```

###### Obligations

None.

##### Covers

P1

```text
The top bar is rendered where the items right above the Teams are called Features, and where they are called Epics.
```

```text
The way in reads 'Features Ranking' or 'Epics Ranking', sits between Overview and Reports and leads to the ranking page.
```

```text
The top-bar page reads as the ranking of the items right above the Teams in the organization's words.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/App\/Header\/Header\.featuresNav\.test\.tsx

offers a third way in beside Overview and Reports\; sits between Overview and Reports\; leads to the Features view\; reads as the ranking of the items right above the Teams in this instance\'s words

```text
A word taken from the levels instead of the Terminology passes, since the test supplies both alike.
```

###### Obligations

None.

##### Covers

P1

```text
The Overview of an installation with Teams, Portfolios (items Features) and Programs (items Changes), whose units hold 5, 12 and 3 items.
```

```text
The Programs table reads '3 Changes', the Portfolios table '12 Features', the Teams table '5 Features'; the search box placeholder is 'Search'.
```

```text
Each Overview table counts its own level's items in its own words, the Teams in the level-2 word, and the search box says Search.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.everyLevel\.test\.tsx

counts each level\'s own items in its own words\, the Teams in the words of the items right above them\; asks for a search with the one word Search

```text
The singular word for a count of 1 is not exercised.
```

###### Obligations

None.

##### Covers

P1

```text
The size note of a level-3 unit is shown in an organization whose level-3 units are Strategies and their items Initiatives, while the unit holds 140 items above a limit of 100.
```

```text
The note reads 'This Strategy holds 140 Initiatives', and names no Portfolio and no Features.
```

```text
The size note names the unit and its items in the words of the unit's own level.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/UnitSizeNote\.levelWords\.test\.tsx

names the unit and its items in the words of the unit\'s own level

```text
The could-not-load message keeps the level-2 word, since only the over-limit note is rendered.
```

###### Obligations

None.

## Expectations

None.

## Charter

None.

## Examination

None.
