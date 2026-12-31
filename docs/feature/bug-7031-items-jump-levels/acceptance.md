# Acceptance brief: bug\-7031\-items\-jump\-levels

## Slices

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

### Waivers

None.

## Charter

None.

## Examination

None.
