# Acceptance brief: bug\-7031\-items\-jump\-levels

## Slices

### S1

##### Covers

P1

P2

```text
List the items of a unit on the fifth level, where an item is named as parent by two items on the level directly below, one two levels too low, one on its own level and one in no unit
```

```text
Progress is 1 of 2, and the unit rows are Growth 0 of 1 and Retention 1 of 1
```

```text
Overall equals the sum of the unit rows, and no unit of another level is shown
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/AnItemCountsOnlyTheLevelDirectlyBelowTest\.cs

The\_progress\_of\_a\_Goal\_is\_the\_sum\_of\_the\_units\_directly\_below\_that\_hold\_its\_items

None.

###### Obligations

None.

##### Covers

P2

```text
List the same items, where one more item skips a level further down and the skipping items carry the work of another Team
```

```text
Size 3, every date on the day Atlas finishes, no reason without a date, and only Atlas at work
```

```text
Size, dates and Teams at work come only from items reached by going down one level at a time
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/AnItemCountsOnlyTheLevelDirectlyBelowTest\.cs

The\_size\_the\_dates\_and\_the\_Teams\_at\_work\_of\_a\_Goal\_come\_only\_from\_items\_reached\_one\_level\_at\_a\_time

None.

###### Obligations

None.

##### Covers

P3

```text
Open the details of the same item
```

```text
The two items on the level directly below are listed and none is counted as left out
```

```text
The details list the same children the progress counts
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/AnItemCountsOnlyTheLevelDirectlyBelowTest\.cs

The\_details\_of\_a\_Goal\_list\_the\_items\_its\_progress\_counts

None.

###### Obligations

None.

##### Covers

P1

P2

```text
List the items of a unit whose item is named as parent only by items of other levels or of no unit
```

```text
Progress has no total, there are no unit rows, size is 0, the one reason without a date is that it has no children, and no Team is at work
```

```text
The item shows a dash and says it has no children
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/AnItemCountsOnlyTheLevelDirectlyBelowTest\.cs

A\_Goal\_that\_only\_items\_of\_other\_levels\_or\_of\_no\_unit\_name\_as\_parent\_has\_no\_children

None.

###### Obligations

None.

##### Covers

P3

```text
Open the details of that item, which a Work Item of a Team names as parent too
```

```text
An empty list with none left out
```

```text
The details never show Work Items that skip the levels in between
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/AnItemCountsOnlyTheLevelDirectlyBelowTest\.cs

The\_details\_of\_a\_Goal\_without\_children\_are\_empty\_even\_when\_a\_Work\_Item\_names\_it\_as\_parent

None.

###### Obligations

None.

##### Covers

P1

P2

```text
List the items of a unit whose item has one child that a unit directly below and a unit one level lower both hold
```

```text
Progress is 0 of 1 and the only unit row is the unit directly below
```

```text
A unit of a lower level never shows up as a row
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/AnItemCountsOnlyTheLevelDirectlyBelowTest\.cs

A\_Capability\_that\_a\_unit\_of\_another\_level\_holds\_too\_names\_only\_the\_unit\_directly\_below

None.

###### Obligations

None.

##### Covers

P4

```text
Open the details of an item right above the Teams that two Work Items and an item in no unit name as parent
```

```text
The two Work Items are listed and none is counted as left out
```

```text
The details of an item right above the Teams list its Work Items
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/AnItemCountsOnlyTheLevelDirectlyBelowTest\.cs

The\_details\_of\_an\_Epic\_list\_its\_Work\_Items\_when\_an\_item\_of\_no\_unit\_names\_it\_as\_parent\_too

None.

###### Obligations

None.

##### Covers

P4

P2

```text
Open the details of an item with one child the reader may open, two they may not, and an item in no unit that names it as parent; once held by a unit and once held by no unit
```

```text
Two are counted as left out and none of them is named; the item in no unit is listed only when the opened item itself is held by no unit
```

```text
The reader learns how many children they may not open and never their names
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/RightsOnAnswers\/ChildrenTheReaderMayOpenTest\.cs

The\_children\_the\_reader\_may\_not\_open\_are\_counted\_and\_not\_named

None.

###### Obligations

None.

### S2

##### Covers

P5

```text
Every unit on every level is updated from a tracker that is read in full. Its items name parents that other units hold, parents no unit holds, and parents on the highest level.
```

```text
The tracker gets no request that names an item by its key. Today it is asked for five parents by key.
```

```text
An update costs no extra requests to the tracker for parents.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/ParentsComeFromTheItemsOfUnitsTest\.cs

No\_parent\_is\_asked\_for\_by\_its\_key\_of\_a\_tracker\_that\_is\_read\_in\_full

```text
a tracker connector fetches parents by key inside its own reading of a query, because the tracker in this scenario stands above the connectors
```

###### Obligations

None.

##### Covers

P5

```text
Every unit is updated from a tracker that says which items changed. One item of one unit has changed since the last update.
```

```text
The tracker is asked by key for that one changed item only. Today it is asked for five parents too.
```

```text
A quick update stays quick, whatever parents the items name.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/ParentsComeFromTheItemsOfUnitsTest\.cs

Only\_the\_changed\_items\_of\_a\_unit\_are\_asked\_for\_by\_key\_of\_a\_tracker\_that\_says\_what\_changed

```text
a tracker connector fetches parents by key inside its own reading of what changed
```

###### Obligations

None.

##### Covers

P5

P6

```text
The units are updated and a reader opens the item list of a unit on the lowest upper level and of a unit on the highest level.
```

```text
A parent that a unit holds, one or more levels up, is shown with its name and link. A parent that no unit holds is shown by its reference only. Today the parent no unit holds has a name and a link too.
```

```text
A reader still sees the name and link of every parent the organisation holds, and only the reference of any other.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/ParentsComeFromTheItemsOfUnitsTest\.cs

A\_parent\_has\_its\_name\_and\_link\_only\_when\_a\_unit\_holds\_it

```text
another list than the item list of a unit reads its parents in a different way
```

###### Obligations

None.

##### Covers

P6

P5

```text
An item is no longer in the query of its unit, while an item of another unit still names it as parent. The units are updated.
```

```text
The item is no longer stored, and neither is any other item without a unit. The item that names it shows its reference only. Today the item stays stored with its name and link.
```

```text
Items that belong to no unit do not stay behind after an update.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/ParentsComeFromTheItemsOfUnitsTest\.cs

An\_item\_its\_unit\_no\_longer\_finds\_is\_gone\_after\_the\_update\_although\_another\_item\_names\_it\_as\_parent

None.

###### Obligations

None.

##### Covers

P6

```text
An earlier version stored an item only because an item of a unit names it as parent. The clean-up that every start runs is run.
```

```text
Only the item the unit holds is still stored. Today the parent stays.
```

```text
An existing installation is cleaned without any action by the user.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/ParentsComeFromTheItemsOfUnitsTest\.cs

Items\_an\_earlier\_version\_stored\_only\_as\_parents\_are\_gone\_after\_a\_start

```text
the start no longer runs the clean-up, because the scenario runs the clean-up itself and does not start the product
```

###### Obligations

None.

##### Covers

P7

```text
A unit holds two items, one of which an earlier version had stored only as a parent. Both become blocked and the unit is updated.
```

```text
A blocked period is open for both items. Today it is open only for the item that was never stored as a parent.
```

```text
The blocked time of an item is right, whatever way the item first came in.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/ParentsComeFromTheItemsOfUnitsTest\.cs

A\_held\_item\_that\_was\_once\_stored\_only\_as\_a\_parent\_opens\_a\_blocked\_period\_like\_any\_other

None.

###### Obligations

None.

##### Covers

P8

```text
A unit reads a Linear Project that belongs to an Initiative. Linear answers from recorded replies.
```

```text
The Project names no parent, and Linear is asked for Projects without their Initiatives. Today the Project names the Initiative as its parent.
```

```text
A Linear Project shows no parent that Lighthouse can never hold.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/ParentsComeFromTheItemsOfUnitsTest\.cs

A\_Linear\_Project\_names\_no\_parent\_and\_Linear\_is\_not\_asked\_for\_Initiatives

None.

###### Obligations

None.

### S3

##### Covers

P9

```text
Ask for the parent's address from an item link that ends with the item's own reference: a key, a number, a parameter, and a link that has the reference in two places
```

```text
The item's link with the parent's reference in place of the item's own at the end, and nothing else changed
```

```text
A reader opens an unknown parent in the tracker from its reference
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/ParentWorkItemCell\/parentAddress\.test\.ts

The address of a parent known only by its reference takes the place of the item\'s own reference in a link

```text
A link is made or refused either way where the item's reference follows a hyphen or an underscore, or where the parent's reference holds characters an address cannot carry
```

###### Obligations

None.

##### Covers

P9

```text
Ask for the parent's address when the item's link ends with a longer number or key, goes on after the reference, is missing, belongs to an item without a reference, is the bare reference, runs a script in any letter case, or carries a page of its own
```

```text
No address
```

```text
A reader is never sent to a wrong page and never runs a script; the reference is plain text
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/ParentWorkItemCell\/parentAddress\.test\.ts

The address of a parent known only by its reference is not made up when the item\'s link

None.

###### Obligations

None.

##### Covers

P9

```text
Show an item whose own link ends with its reference in the Feature list, the Refinement list, the items dialog and the report, once the parents are answered and its parent is not among them
```

```text
In each of the four places the parent's reference leads to the item's address with the parent's reference in place of its own, and the link opens a new tab as the link of a known parent does
```

```text
A reader can open an unknown parent from every place that links a parent, without leaving the page
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/ParentWorkItemCell\/ParentWorkItemCell\.test\.tsx

The parent of an item is a link to the tracker wherever only its reference is known

None.

###### Obligations

None.

##### Covers

P9

```text
Show an item whose parent is unknown and whose link is missing or does not end with the item's reference
```

```text
The parent's reference as plain text: no link to the item itself and no link without an address
```

```text
A reader sees the reference as before and no dead or wrong link
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/ParentWorkItemCell\/ParentWorkItemCell\.test\.tsx

The parent of an item is plain text when only its reference is known and the item\'s link

None.

###### Obligations

None.

##### Covers

P10

```text
Show an item whose link ends with its reference and whose parent is known
```

```text
The known parent's reference and name, linked to the parent's own address in a new tab, not to one made from the item's link
```

```text
A parent whose name is known looks and works as before
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/ParentWorkItemCell\/ParentWorkItemCell\.test\.tsx

The parent of an item keeps its name and its own link when it is known

None.

###### Obligations

None.

##### Covers

P10

```text
Show an item with a link and without a parent
```

```text
The muted words No Parent and no link
```

```text
An item without a parent looks as before
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/ParentWorkItemCell\/ParentWorkItemCell\.test\.tsx

The parent of an item is a muted \'No Parent\' without a link when the item has none

None.

###### Obligations

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
For an item above the Teams, Overall progress (done and total) counts only the items on the level directly below that name it as parent. An item from a lower or other level that also names it as parent changes neither number. When each counted child sits in exactly one unit the reader may open, the done and total of the unit rows add up to Overall.
```

```text
The check runs on prepared data with a known parent structure. It does not see a child held by more than one unit, where the sum is not promised, or whether every other screen that shows this item's progress gives the same numbers as the one checked.
```

None.

None.

None.

#### E2

##### Promises

P2

```text
Under an item above the Teams, no unit row or named unit comes from any level other than the one directly below, and no item that no unit holds is counted or listed. Adding or removing such an item or unit leaves the item's progress, size, start and target dates and shown Teams unchanged.
```

```text
The check covers the figures and names it reads. It does not see whether every place that shows the item (lists, Deliveries, Active Work, details) was read, or whether a reader can tell why items that showed before are gone.
```

None.

None.

None.

#### E3

##### Promises

P3

```text
The details of an item above the Teams list exactly the children its progress counts: the same items, as many as the Overall total, with as many done as Overall says.
```

```text
The check compares the two answers for one reader and one data set. It does not see how the dialog looks while loading or when loading fails, or a difference between the list and the number after a later data refresh.
```

None.

None.

None.

#### E4

##### Promises

P3

```text
The details of an item above the Teams show no Work Items of Teams that sit below a skipped level, including when no item on the level directly below names it as parent: the dialog then does not fill the list with Team Work Items.
```

```text
The check sees that the Team Work Items are absent. It does not see whether an empty list reads to the user as correct rather than as missing data or a load failure.
```

None.

None.

None.

#### E5

##### Promises

P4

```text
An item on the level right above the Teams shows the same progress and lists the same Work Items in its details as it did before the change.
```

```text
The check holds only for the prepared cases. It does not see every shape of real tracker data, such as parent links that reach across levels, that an existing instance may have relied on.
```

None.

None.

None.

#### E6

##### Promises

P4

```text
A counted child in a unit the reader may not open is still included in the item's progress totals, and neither that child nor its unit is named to that reader, neither in the unit rows nor in the details.
```

```text
The check reads the answers it asks for with one restricted reader. It does not see every surface or role mix through which a hidden child or unit name could be shown.
```

None.

None.

None.

#### E7

##### Promises

P5

P10

```text
After a refresh, a parent held by a unit, on any level, is shown with its name and its link in every list that shows parents, and an item without a parent shows none, as before.
```

```text
The traffic to the tracker is not visible, so it cannot be seen whether a refresh asks for a parent by its key. The check reads the lists it opens on demo or CSV data, not every tracker shape.
```

None.

None.

None.

#### E8

##### Promises

P6

```text
An item that no unit holds is found in no list, search or details of the installation, also when an item of a unit names it as parent; that child still shows the reference of its parent.
```

```text
A throwaway installation starts on the new version, so the cleaning of an existing installation at start or update is not seen, nor what stays in the database without being shown.
```

None.

None.

None.

#### E9

##### Promises

P7

```text
An item that another item first named as parent and that a unit holds later behaves like any other item: it shows with name and link, it can be opened, and it shows as blocked when it meets the blocked rule.
```

```text
An item stored only as a parent by an older version cannot be produced in a new installation, so only the order of arrival in current data is seen, not the carried-over case or whether becoming blocked fails in the background.
```

None.

None.

None.

#### E10

##### Promises

P9

```text
Wherever a parent is shown that is known only by its reference, the reference is a link to that item in the tracker when the own link of the child ends with the reference of the child, and plain text otherwise.
```

```text
Whether the link opens the right page in a real tracker is not visible. Only the link shapes present in the prepared data and the screens opened are checked.
```

None.

None.

None.

#### E11

##### Promises

P8

```text
An item from a Linear Project shows no parent.
```

```text
Demo and CSV installations have no Linear source and a live Linear is not visible at EXAMINE, so nothing a user sees can be checked there.
```

no

None.

None.

### Waivers

None.

## Charter

None.

## Examination

### E1

met

#### Observations

```text
probe items-below-show counts (exit 0): Strategy item G-1 has C-1, C-2 (Growth, open) and C-3 (Retention, done) naming it. Northstar list shows Overall 33.33% (1/3), Growth 0% (0/2), Retention 100% (1/1); progress dialog lists exactly C-1, C-2, C-3 (1 Done). Progress, rows, Active Work (Atlas), Forecasted Start and Completion and dialog stay identical after adding E-4 (two levels below, naming G-1, worked by Borealis), C-9 (in no unit, naming G-1, with E-5 under it) and Work Item ST-54 (three levels below, naming G-1). Billing list shows E-4 with Parent G-1: Enter the market as a link.
```

```text
probe parents (exit 0): parents held by units (G-1, C-1, C-2, E-1, E-2, E-31..E-35) show ID: name with link in unit lists, children dialogs, View Data dialogs of all four levels, Refinement tab and metrics report; items naming no parent show 'No Parent' (report: empty). Refinement tab only: parent E-34 (held, no tracker link) is rendered as 'a link without an address'.
```

### E2

met

#### Observations

```text
probe items-below-show counts (exit 0): Strategy item G-1 has C-1, C-2 (Growth, open) and C-3 (Retention, done) naming it. Northstar list shows Overall 33.33% (1/3), Growth 0% (0/2), Retention 100% (1/1); progress dialog lists exactly C-1, C-2, C-3 (1 Done). Progress, rows, Active Work (Atlas), Forecasted Start and Completion and dialog stay identical after adding E-4 (two levels below, naming G-1, worked by Borealis), C-9 (in no unit, naming G-1, with E-5 under it) and Work Item ST-54 (three levels below, naming G-1). Billing list shows E-4 with Parent G-1: Enter the market as a link.
```

```text
probe nothing-below (exit 0): G-2 is named only by E-6 (two levels below, has work), C-8 (in no unit) and Work Item ST-162. G-2 shows 0 of 0, no unit row, no Teams, dialog '0 item(s) / No items to display', same figures as G-3 which nobody names. G-1 dialog lists C-1, C-2, C-3 only.
```

### E3

met

#### Observations

```text
probe items-below-show counts (exit 0): Strategy item G-1 has C-1, C-2 (Growth, open) and C-3 (Retention, done) naming it. Northstar list shows Overall 33.33% (1/3), Growth 0% (0/2), Retention 100% (1/1); progress dialog lists exactly C-1, C-2, C-3 (1 Done). Progress, rows, Active Work (Atlas), Forecasted Start and Completion and dialog stay identical after adding E-4 (two levels below, naming G-1, worked by Borealis), C-9 (in no unit, naming G-1, with E-5 under it) and Work Item ST-54 (three levels below, naming G-1). Billing list shows E-4 with Parent G-1: Enter the market as a link.
```

```text
probe nothing-below (exit 0): G-2 is named only by E-6 (two levels below, has work), C-8 (in no unit) and Work Item ST-162. G-2 shows 0 of 0, no unit row, no Teams, dialog '0 item(s) / No items to display', same figures as G-3 which nobody names. G-1 dialog lists C-1, C-2, C-3 only.
```

### E4

met

#### Observations

```text
probe nothing-below (exit 0): G-2 is named only by E-6 (two levels below, has work), C-8 (in no unit) and Work Item ST-162. G-2 shows 0 of 0, no unit row, no Teams, dialog '0 item(s) / No items to display', same figures as G-3 which nobody names. G-1 dialog lists C-1, C-2, C-3 only.
```

### E5

met

#### Observations

```text
probe nothing-below (exit 0): level right above the Teams. Checkout list E-1 85.71% (12/14), dialog 14 Work Items of which 12 Done; E-2 0% (0/1), dialog 1 (ST-53); E-7 with no Work Items 0 of 0, dialog 0. Same E-1 progress and 14 items on the Team Atlas page. All match the prepared Work Items naming them.
```

### E6

met

#### Observations

```text
probe reader (exit 0): sign-in on. Alex sees G-1 33.33% (1/3), rows Growth and Retention, dialog 3. Sam (not Retention, not Atlas) sees Overall 33.33% (1/3), row Growth 0/2 only, dialog lists C-1, C-2 and says '1 more item you can't open'; C-3 and Retention are not named; Active Work says 'This Goal is actively being worked on.' without Team names.
```

### E7

met

#### Observations

```text
probe parents (exit 0): parents held by units (G-1, C-1, C-2, E-1, E-2, E-31..E-35) show ID: name with link in unit lists, children dialogs, View Data dialogs of all four levels, Refinement tab and metrics report; items naming no parent show 'No Parent' (report: empty). Refinement tab only: parent E-34 (held, no tracker link) is rendered as 'a link without an address'.
```

```text
probe items-below-show counts (exit 0): Strategy item G-1 has C-1, C-2 (Growth, open) and C-3 (Retention, done) naming it. Northstar list shows Overall 33.33% (1/3), Growth 0% (0/2), Retention 100% (1/1); progress dialog lists exactly C-1, C-2, C-3 (1 Done). Progress, rows, Active Work (Atlas), Forecasted Start and Completion and dialog stay identical after adding E-4 (two levels below, naming G-1, worked by Borealis), C-9 (in no unit, naming G-1, with E-5 under it) and Work Item ST-54 (three levels below, naming G-1). Billing list shows E-4 with Parent G-1: Enter the market as a link.
```

### E8

met

#### Observations

```text
probe not-held (exit 0): C-70 (never in any file) and C-9 (held once by Growth, then removed) give no row of their own in Overview search, Features page search, and the list search of all eight units; G-1 children dialog and Growth Work In Progress dialog omit C-9. Their children show Parent C-70 and C-9 as reference-only links.
```

### E9

met

#### Observations

```text
probe held-later (exit 0): C-50 first only named by E-9: not in Growth list, E-9 shows C-50 as reference link, blocked tile 0. After Growth holds it: listed with name and link, Parent G-1, E-9 shows 'C-50: Arrived later' as link, dialog lists E-9. After tag Blocked and refresh: Blocked tile 1, Blocked Work Items dialog lists C-50 with name and link; its 'Blocked since' is (empty). No other item is blocked for comparison.
```

### E10

met

#### Observations

```text
probe parents (exit 0): reference-only parents on every level. Child link ending with own reference: parent is a link with the reference swapped (AMB-90, G-90, C-90, E-90, 4700 on a _workitems/edit URL). Child link ?number=N (AMB-91, G-91, C-91, E-91) or no child link (AMB-92, G-92, C-92, E-92): plain text. Same in unit lists, View Data dialogs, Refinement tab and metrics report.
```

```text
probe not-held (exit 0): C-70 (never in any file) and C-9 (held once by Growth, then removed) give no row of their own in Overview search, Features page search, and the list search of all eight units; G-1 children dialog and Growth Work In Progress dialog omit C-9. Their children show Parent C-70 and C-9 as reference-only links.
```

### E11

unmet

#### Observations

```text
nwdes examine read docs/portfolios/edit.md and portfolios/detail.md: docs say 'Linear: Not read. A Linear project has no parent in Lighthouse.'; no Linear source exists in a throwaway installation and the command shows none. detail.md also says an item above the Portfolios with no items below shows '-'.
```

observation_gap

#### Waiver

None.
